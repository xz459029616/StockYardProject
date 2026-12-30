using System.Globalization;
using StockYard.Shared;

namespace StockYard.Application.SmartOperation;

/// <summary>
/// 智能作业纯业务规则：模式判定、PLC 料位映射、历史数据分析、点击记录与 PLC 点位生成。
/// </summary>
/// <remarks>
/// <para>从 LglcThreeJSViewer.HomeController 移植并修复了原实现的缺陷：</para>
/// <list type="bullet">
///   <item>无历史记录时不再错误地标记为"正常操作"并推荐采用历史数据；</item>
///   <item>点击记录 zyMs 按全系统约定使用 0=堆料、1=取料（原代码固定为 1）；</item>
///   <item>不再把料条 ID 当成机号；</item>
///   <item>PLC 点位生成为纯函数，便于单元测试与结果校验。</item>
/// </list>
/// </remarks>
public static class SmartOperationRules
{
    /// <summary>料条配置：ID、编码、名称、初始 GLB 模型、展示色。</summary>
    public static readonly (int Id, string BarCode, string Name, string ModelFile, string Color)[] MaterialConfigs =
    {
        (1, "A", "A跨料条", "/storagemodels/A101.glb", "#4c8bf5"),
        (2, "B", "B跨料条", "/storagemodels/B101.glb", "#2ea043"),
        (3, "C1", "C1跨料条", "/storagemodels/C101.glb", "#d29922"),
        (4, "C2", "C2跨料条", "/storagemodels/C201.glb", "#8957e5"),
        (5, "D", "D跨料条", "/storagemodels/D101.glb", "#18a2b8"),
        (6, "E", "E跨料条", "/storagemodels/E101.glb", "#d1242f")
    };

    /// <summary>每台大机覆盖的两条料条（上半区 1~15、下半区 16~30）。</summary>
    public static readonly IReadOnlyDictionary<string, (string Upper, string Lower)> MachineStrips =
        new Dictionary<string, (string, string)>
        {
            ["2"] = ("A", "B"),
            ["3"] = ("B", "C1"),
            ["4"] = ("C2", "D"),
            ["5"] = ("D", "E")
        };

    /// <summary>解析 PLC/Redis 布尔值（兼容 true/1/yes/on/enabled/enable）。</summary>
    /// <param name="value">原始值。</param>
    /// <returns>是否为真。</returns>
    public static bool ParseBool(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Trim().ToLowerInvariant() is "true" or "1" or "yes" or "on" or "enabled" or "enable";
    }

    /// <summary>判定当前大机操作模式。</summary>
    /// <param name="isSemiAuto">半自动远程模式。</param>
    /// <param name="isFullAuto">全自动远程模式。</param>
    /// <param name="isSemiStacking">半自动堆料行走。</param>
    /// <param name="isSemiReclaiming">半自动取料行走。</param>
    /// <param name="isStacking">全自动堆料反馈。</param>
    /// <param name="isReclaiming">全自动取料反馈。</param>
    /// <returns>(是否有效, 模式文本, 作业代码 0=堆料 1=取料)。</returns>
    public static (bool Valid, string Type, int Code) DetermineOperationMode(
        bool isSemiAuto,
        bool isFullAuto,
        bool isSemiStacking,
        bool isSemiReclaiming,
        bool isStacking,
        bool isReclaiming)
    {
        if (isSemiAuto && !isFullAuto)
        {
            if (isSemiStacking) return (true, "半自动堆料", 0);
            if (isSemiReclaiming) return (true, "半自动取料", 1);
            return (false, "未选择半自动堆行或者取行", -1);
        }

        if (isFullAuto && !isSemiAuto)
        {
            if (isStacking) return (true, "全自动堆料", 0);
            if (isReclaiming) return (true, "全自动取料", 1);
            return (false, "未选择全自动堆料或者取料", -1);
        }

        return (false, "当前大机无法确定模式，请检查远程半自动/全自动与堆取料状态", -1);
    }

    /// <summary>按大机与料位号（1~30）定位目标料堆。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="position">料位号（1~30）。</param>
    /// <param name="piles">全部料堆。</param>
    /// <param name="upperRegionMax">上半区最大料位号，默认 15。</param>
    /// <returns>匹配料堆；超出范围返回 null。</returns>
    public static SmartPileDto? GetTargetPileByPosition(
        string machineNo,
        double position,
        IReadOnlyList<SmartPileDto> piles,
        int upperRegionMax = 15)
    {
        if (!MachineStrips.TryGetValue(machineNo, out var strips))
        {
            return null;
        }

        var pos = (int)Math.Truncate(position);
        if (pos < 1 || pos > 30)
        {
            return null;
        }

        var barCode = pos <= upperRegionMax ? strips.Upper : strips.Lower;
        var index = pos <= upperRegionMax ? pos - 1 : pos - upperRegionMax - 1;

        var candidates = piles
            .Where(p => string.Equals(p.BarCode, barCode, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Code, StringComparer.Ordinal)
            .ToList();

        return index >= 0 && index < candidates.Count ? candidates[index] : null;
    }

    /// <summary>按机号与具体料堆编号反推 PLC 料位号（与 GetTargetPileByPosition 严格互逆）。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="pileCode">料堆编号，如 B07。</param>
    /// <param name="piles">全部料堆。</param>
    /// <param name="upperRegionMax">上半区最大料位号，默认 15。</param>
    /// <returns>料位号（1~30）；机号不负责该料堆或找不到时返回 0。</returns>
    public static int GetPositionByPileCode(
        string machineNo, string pileCode, IReadOnlyList<SmartPileDto> piles, int upperRegionMax = 15)
    {
        if (!MachineStrips.ContainsKey(machineNo) || string.IsNullOrWhiteSpace(pileCode))
        {
            return 0;
        }

        for (var pos = 1; pos <= 30; pos++)
        {
            var pile = GetTargetPileByPosition(machineNo, pos, piles, upperRegionMax);
            if (pile is not null && string.Equals(pile.Code, pileCode, StringComparison.OrdinalIgnoreCase))
            {
                return pos;
            }
        }

        return 0;
    }

    /// <summary>获取料条 ID（1~6）；未知返回 -1。</summary>
    /// <param name="barCode">料条编码。</param>
    /// <returns>料条 ID。</returns>
    public static int GetMaterialId(string barCode)
    {
        return MaterialConfigs.FirstOrDefault(m =>
            string.Equals(m.BarCode, barCode, StringComparison.OrdinalIgnoreCase)).Id is var id && id > 0
            ? id
            : -1;
    }

    /// <summary>获取可作业指定料条的大机号（A→2、B→2/3、C1→3、C2→4、D→4/5、E→5）。</summary>
    /// <param name="barCode">料条编码。</param>
    /// <returns>机号列表；未知料条返回空列表。</returns>
    public static IReadOnlyList<string> GetMachineNumbersForStrip(string barCode)
    {
        return MachineStrips
            .Where(kv => string.Equals(kv.Value.Upper, barCode, StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(kv.Value.Lower, barCode, StringComparison.OrdinalIgnoreCase))
            .Select(kv => kv.Key)
            .OrderBy(no => no, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>获取指定机号在指定料条上的 PLC 料位区间（上半区 1~15，下半区 16~30）。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="barCode">料条编码。</param>
    /// <param name="upperRegionMax">上半区最大料位号，默认 15。</param>
    /// <returns>料位最小/最大值；机号与料条不匹配时返回 (0, 0)。</returns>
    public static (int Min, int Max) GetPositionRange(
        string machineNo, string barCode, int upperRegionMax = 15)
    {
        if (!MachineStrips.TryGetValue(machineNo, out var strips))
        {
            return (0, 0);
        }

        if (string.Equals(barCode, strips.Upper, StringComparison.OrdinalIgnoreCase))
        {
            return (1, upperRegionMax);
        }

        if (string.Equals(barCode, strips.Lower, StringComparison.OrdinalIgnoreCase))
        {
            return (upperRegionMax + 1, 30);
        }

        return (0, 0);
    }

    /// <summary>获取指定机号与料条对应的默认 PLC 料位号（该机号对应上下区的首位料位）。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="barCode">料条编码。</param>
    /// <param name="upperRegionMax">上半区最大料位号，默认 15。</param>
    /// <returns>料位号；机号与料条不匹配时返回 0。</returns>
    public static int GetDefaultPositionForStrip(
        string machineNo, string barCode, int upperRegionMax = 15)
    {
        return GetPositionRange(machineNo, barCode, upperRegionMax).Min;
    }

    /// <summary>判断 PLC 料位号是否落在该机号对应指定料条的上下区区间内。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="position">料位号（1~30）。</param>
    /// <param name="barCode">料条编码。</param>
    /// <param name="upperRegionMax">上半区最大料位号，默认 15。</param>
    /// <returns>是否属于该机号在该料条上的料位区间。</returns>
    public static bool IsPositionInStripRegion(
        string machineNo, double position, string barCode, int upperRegionMax = 15)
    {
        var (min, max) = GetPositionRange(machineNo, barCode, upperRegionMax);
        return min > 0 && position >= min && position <= max;
    }

    /// <summary>获取每台大机相对于指定料条的回转角符号系数。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="barCode">料条编码。</param>
    /// <returns>+1 或 -1。</returns>
    public static int GetAngleSign(string machineNo, string barCode)
    {
        if (MachineStrips.TryGetValue(machineNo, out var strips))
        {
            if (string.Equals(barCode, strips.Upper, StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(barCode, strips.Lower, StringComparison.OrdinalIgnoreCase)) return -1;
        }

        return 1;
    }

    /// <summary>分析上一次操作与当前操作是否连续正常，并给出推荐。</summary>
    /// <param name="machineNo">当前机号。</param>
    /// <param name="pile">目标料堆。</param>
    /// <param name="currentOperationCode">当前作业代码：0=堆料，1=取料。</param>
    /// <param name="record">历史记录，可为 null。</param>
    /// <returns>分析结果。</returns>
    public static (bool IsNormal, string Analysis, string Recommendation) AnalyzeOperation(
        string machineNo,
        SmartPileDto pile,
        int currentOperationCode,
        SmartHistoryRecordDto? record)
    {
        var currentText = currentOperationCode == 0 ? "堆料" : "取料";
        var pileText = $"{pile.Code}[{pile.MaterialName}]";

        if (record is null)
        {
            return (
                false,
                $"当前{machineNo}号机对{pileText}进行{currentText}操作，该料堆无历史操作记录",
                "无可用历史数据，请在 3D 模型中定位料堆并下发作业参数"
            );
        }

        var lastMachineNo = record.MachineNo.ToString(CultureInfo.InvariantCulture);
        var lastText = record.OperationMode switch
        {
            0 => "堆料",
            1 => "取料",
            2 => "远程单动",
            _ => "未知作业"
        };

        var sameMachine = string.Equals(lastMachineNo, machineNo, StringComparison.Ordinal);
        var sameOperation = record.OperationMode == currentOperationCode;

        if (sameMachine && sameOperation)
        {
            return (
                true,
                $"当前{machineNo}号机对{pileText}进行{currentText}，上一次操作也是{lastMachineNo}号机对{pileText}进行{lastText}",
                "当前大机建议采用历史数据进行操作"
            );
        }

        string reason;
        if (!sameMachine && sameOperation)
        {
            reason = $"上一次为{lastMachineNo}号机{lastText}，当前为{machineNo}号机操作（不同机器）";
        }
        else if (sameMachine && !sameOperation)
        {
            reason = $"上一次为{lastMachineNo}号机{lastText}，当前为{machineNo}号机{currentText}（操作类型不同）";
        }
        else
        {
            reason = $"上一次为{lastMachineNo}号机{lastText}，当前为{machineNo}号机{currentText}（机器与操作类型均不同）";
        }

        return (
            false,
            $"{machineNo}号机对{pileText}进行{currentText}，{reason}",
            "不建议直接采用历史数据，请在 3D 模型中重新定位料堆"
        );
    }

    /// <summary>根据点击数据与大机配置构造作业记录。</summary>
    /// <param name="pile">料堆。</param>
    /// <param name="request">点击提交数据。</param>
    /// <param name="machineNo">机号。</param>
    /// <param name="operationCode">作业代码：0=堆料，1=取料。</param>
    /// <param name="config">大机角度配置。</param>
    /// <returns>作业记录。</returns>
    public static SmartHistoryRecordDto BuildRecordFromClick(
        SmartPileDto pile,
        SmartPileClickRequest request,
        string machineNo,
        int operationCode,
        SmartMachineConfigDto? config)
    {
        var isStacking = operationCode == 0;
        var isFixedPoint = pile.Code is "A" or "C1" or "C2";

        double startAngle;
        double endAngle;
        if (isFixedPoint)
        {
            startAngle = isStacking
                ? config?.StackingStartAngle ?? 0
                : config?.ReclaimingStartAngle ?? 0;
            endAngle = startAngle;
        }
        else
        {
            startAngle = request.Y;
            endAngle = request.Point2Y ?? request.Y;
        }

        return new SmartHistoryRecordDto
        {
            MachineNo = int.TryParse(machineNo, out var parsed) ? parsed : 0,
            OperationMode = operationCode,
            OperationModeText = isStacking ? "堆料" : "取料",
            XPosition = request.ActualPosition,
            YPosition = request.Y,
            ZPosition = request.Z,
            StartAngle = startAngle,
            EndAngle = endAngle,
            LayerCount = 1,
            CreateTime = DateTime.Now
        };
    }

    /// <summary>生成写入 PLC 的点位列表。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="opcPrefix">OPC 节点前缀（以 . 结尾）。</param>
    /// <param name="pile">目标料堆。</param>
    /// <param name="modeText">操作模式文本（半自动/全自动 × 堆料/取料）。</param>
    /// <param name="record">作业位置记录。</param>
    /// <param name="writeMaterialName">是否同时写入料堆料名点位。</param>
    /// <returns>待写入点位列表。</returns>
    public static IReadOnlyList<SmartPlcTagDto> BuildPlcTags(
        string machineNo,
        string opcPrefix,
        SmartPileDto pile,
        string modeText,
        SmartHistoryRecordDto record,
        bool writeMaterialName)
    {
        var (xTag, y1Tag, y2Tag, z1Tag, z2Tag) = GetTagNames(modeText);
        if (xTag is null)
        {
            return Array.Empty<SmartPlcTagDto>();
        }

        var sign = GetAngleSign(machineNo, pile.BarCode);
        var isFixedPoint = pile.BarCode is "A" or "C1" or "C2";
        var isStacking = modeText.Contains("堆料", StringComparison.Ordinal);

        var tags = new List<SmartPlcTagDto>();
        void Add(string tag, double value) => tags.Add(new SmartPlcTagDto
        {
            Index = tags.Count,
            Address = opcPrefix + tag,
            WriteValue = value.ToString("0.######", CultureInfo.InvariantCulture)
        });

        Add(string.Format(CultureInfo.InvariantCulture, xTag, machineNo), record.XPosition);
        Add(string.Format(CultureInfo.InvariantCulture, y1Tag, machineNo), Math.Abs(record.StartAngle) * sign);
        Add(string.Format(CultureInfo.InvariantCulture, z1Tag, machineNo), record.ZPosition);

        // 定点料堆堆料：Y2=Y1、Z2=Z1；其余情况 Y2 取终止角。
        Add(string.Format(CultureInfo.InvariantCulture, y2Tag, machineNo), isFixedPoint && isStacking
            ? Math.Abs(record.StartAngle) * sign
            : Math.Abs(record.EndAngle) * sign);
        Add(string.Format(CultureInfo.InvariantCulture, z2Tag, machineNo), record.ZPosition);

        if (writeMaterialName)
        {
            tags.Add(new SmartPlcTagDto
            {
                Index = tags.Count,
                Address = opcPrefix + $"BZDDCDyLm_{machineNo}",
                WriteValue = $"{pile.Code}[{pile.MaterialName}]"
            });
        }

        return tags;
    }

    /// <summary>把原始料堆数据整理成 6 条料条视图（含默认模型路径）。</summary>
    /// <param name="piles">原始料堆。</param>
    /// <returns>料条视图列表。</returns>
    public static IReadOnlyList<SmartMaterialDto> BuildMaterialViews(IReadOnlyList<SmartPileDto> piles)
    {
        return MaterialConfigs.Select(config =>
        {
            var stripPiles = piles
                .Where(p => string.Equals(p.BarCode, config.BarCode, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.StartStation)
                .ToList();

            return new SmartMaterialDto
            {
                Id = config.Id,
                BarCode = config.BarCode,
                Name = config.Name,
                ModelFile = config.ModelFile,
                Color = config.Color,
                Status = stripPiles.Count == 0 ? "暂无数据" : "正常",
                Volume = stripPiles.Sum(p => p.Volume),
                Weight = stripPiles.Sum(p => p.RealityQuantity),
                Piles = stripPiles.Select((p, i) => new SmartPileViewDto
                {
                    Id = i + 1,
                    Name = p.Name,
                    Number = p.Code,
                    Start = p.StartStation,
                    End = p.EndStation,
                    Volume = p.Volume,
                    Weight = p.RealityQuantity,
                    MaterialType = string.IsNullOrWhiteSpace(p.MaterialType) ? "通用" : p.MaterialType
                }).ToList()
            };
        }).ToList();
    }

    /// <summary>
    /// 核对 3D 点击下发位置与角度是否合法（防止坐标错发、越界或 Y1 超过 Y2）。
    /// </summary>
    /// <param name="pile">目标料堆。</param>
    /// <param name="request">点击参数。</param>
    /// <param name="machineNo">机号。</param>
    /// <param name="machine">大机几何参数（走行位置 = 实际位置 + 臂长 + 偏移）。</param>
    /// <param name="config">大机角度配置，可空。</param>
    /// <returns>(是否合法, 错误原因)。</returns>
    public static (bool Valid, string? Error) VerifyClickPosition(
        SmartPileDto pile,
        SmartPileClickRequest request,
        string machineNo,
        (double ArmLength, double Offset, double MinAngle, double MaxAngle) machine,
        SmartMachineConfigDto? config)
    {
        var numbers = new[] { request.X, request.Y, request.Z, request.ActualPosition, request.Point2Y ?? 0 };
        if (numbers.Any(n => !double.IsFinite(n)))
        {
            return (false, "坐标包含无效数值（NaN / Infinity）");
        }

        const double positionTolerance = 0.5;
        if (request.ActualPosition < pile.StartStation - positionTolerance ||
            request.ActualPosition > pile.EndStation + positionTolerance)
        {
            return (false, $"点击实际位置 {request.ActualPosition:0.##}m 不在料堆 {pile.Code} 区间 {pile.StartStation:0.##}~{pile.EndStation:0.##}m 内");
        }

        var expectedX = request.ActualPosition + machine.ArmLength + machine.Offset;
        if (Math.Abs(request.X - expectedX) > 2.0)
        {
            return (false, $"走行位置核对不通过：期望 {expectedX:0.##}m，实际 {request.X:0.##}m");
        }

        if (Math.Abs(request.Y) > 90)
        {
            return (false, $"回转起始角 {request.Y:0.##}° 超出合理范围");
        }

        // 回转角正负由「机号 + 料条上下区」规则决定，避免上下区符号反向
        var angleSign = GetAngleSign(machineNo, pile.BarCode);
        var signText = angleSign > 0 ? "正角" : "负角";
        if (Math.Abs(request.Y) > 0.01 && Math.Sign(request.Y) != angleSign)
        {
            return (false, $"回转起始角 {request.Y:0.##}° 与 {machineNo}号机/{pile.BarCode}跨规则（{signText}）不符");
        }

        var endAngle = request.Point2Y ?? request.Y;
        if (Math.Abs(endAngle) > 90)
        {
            return (false, $"回转结束角 {endAngle:0.##}° 超出合理范围");
        }
        if (Math.Abs(endAngle) > 0.01 && Math.Sign(endAngle) != angleSign)
        {
            return (false, $"回转结束角 {endAngle:0.##}° 与 {machineNo}号机/{pile.BarCode}跨规则（{signText}）不符");
        }

        if (Math.Abs(request.Y) > Math.Abs(endAngle) + 0.5)
        {
            return (false, $"回转起始角 |{request.Y:0.##}|° 不能大于结束角 |{endAngle:0.##}|°");
        }

        if (config is not null)
        {
            // 配置中 MaxPitchAngle 为上限位、MixPitchAngle 为下限位，按上下限分别核对而非取绝对值
            var lower = Math.Min(config.MaxPitchAngle, config.MixPitchAngle);
            var upper = Math.Max(config.MaxPitchAngle, config.MixPitchAngle);
            if (upper - lower > 0.01 && (request.Z < lower - 1 || request.Z > upper + 1))
            {
                return (false, $"俯仰角 {request.Z:0.##}° 超出 {machineNo}号机限位 {lower:0.##}~{upper:0.##}°");
            }
        }
        else if (request.Z < machine.MinAngle - 1 || request.Z > machine.MaxAngle + 1)
        {
            return (false, $"俯仰角 {request.Z:0.##}° 超出大机限位 {machine.MinAngle}~{machine.MaxAngle}°");
        }

        return (true, null);
    }

    /// <summary>
    /// 解析第三方取料点字符串（格式："x y z,x y z,"），修复原实现无条件删除最后一个字符的缺陷。
    /// </summary>
    /// <param name="pointString">原始点串。</param>
    /// <returns>三维点列表。</returns>
    public static IReadOnlyList<SmartPoint3Dto> ParseStackingPoints(string? pointString)
    {
        if (string.IsNullOrWhiteSpace(pointString))
        {
            return Array.Empty<SmartPoint3Dto>();
        }

        var trimmed = pointString.Trim().TrimEnd(',');
        var result = new List<SmartPoint3Dto>();
        foreach (var part in trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var coords = part.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (coords.Length >= 3 &&
                double.TryParse(coords[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) &&
                double.TryParse(coords[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) &&
                double.TryParse(coords[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var z))
            {
                result.Add(new SmartPoint3Dto { X = x, Y = y, Z = z });
            }
        }

        return result;
    }

    /// <summary>按原 CalculateStartLayer 规则计算取料起始层（1~5）。</summary>
    /// <param name="records">取料历史记录。</param>
    /// <returns>起始层号。</returns>
    public static int CalculateStartLayer(IReadOnlyList<SmartHistoryRecordDto> records)
    {
        if (records.Count == 0)
        {
            return 1;
        }

        var latest = records.OrderByDescending(r => r.LayerCount).First();
        if (latest.AlreadyStepDistance >= latest.TotalStepDistance - 0.01)
        {
            var next = latest.LayerCount + 1;
            return next > 5 ? 1 : next;
        }

        return Math.Clamp(latest.LayerCount, 1, 5);
    }

    /// <summary>准备 5 层取料参数（历史层用历史数据，其余层用模型点或配置）。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="pile">料堆。</param>
    /// <param name="points">模型取料点（每 3 个点一层）。</param>
    /// <param name="records">历史记录。</param>
    /// <param name="startLayer">起始层。</param>
    /// <param name="config">大机配置。</param>
    /// <returns>5 层参数。</returns>
    public static IReadOnlyList<SmartLayerParameterDto> PrepareLayerParameters(
        string machineNo,
        SmartPileDto pile,
        IReadOnlyList<SmartPoint3Dto> points,
        IReadOnlyList<SmartHistoryRecordDto> records,
        int startLayer,
        SmartMachineConfigDto? config)
    {
        var result = new List<SmartLayerParameterDto>();
        var sign = GetAngleSign(machineNo, pile.BarCode);

        for (var layer = 1; layer <= 5; layer++)
        {
            var param = new SmartLayerParameterDto
            {
                LayerNumber = layer,
                RotateAngleFirst = config?.ReclaimingStartAngle ?? 0,
                RotateAngleStart = config?.ReclaimingStartAngle ?? 0,
                RotateAngleEnd = config?.ReclaimingEndAngle ?? 0,
                PitchAngle = -2
            };

            var history = records.FirstOrDefault(r => r.LayerCount == layer);
            var layerPoints = points.Skip((layer - 1) * 3).Take(3).ToList();

            if (layer <= startLayer && history is not null)
            {
                param.RotateAngleFirst = history.StartAngle;
                param.RotateAngleStart = history.StartAngle;
                param.RotateAngleEnd = history.EndAngle;
                param.RotateDirectionFirst = history.RotateDirection == 0 ? 1 : history.RotateDirection;
                param.PitchAngle = history.ZPosition;
                param.XStartPosition = history.XStartPosition;
                param.TotalStepDistance = history.TotalStepDistance;
            }
            else if (layer > startLayer && layerPoints.Count >= 2)
            {
                var refPoint = layerPoints[1];
                // 配置中的 ReclaimingEndAngle 自带符号，不能再乘 sign（否则下半区料条符号反转）
                var endAngle = config?.ReclaimingEndAngle ?? 26;
                var angleSign = Math.Sign(endAngle) == 0 ? sign : Math.Sign(endAngle);
                var magnitude = Math.Clamp(10 + Math.Abs(refPoint.Y) * 0.5, 10, Math.Abs(endAngle));
                param.RotateAngleStart = magnitude * angleSign;
                param.RotateAngleEnd = endAngle;
                param.RotateAngleFirst = param.RotateAngleStart;
                param.PitchAngle = Math.Clamp(refPoint.Z, -10, 12);
                param.XStartPosition = refPoint.X;
                // 与原版 CalculateStepDistance 一致：层数越高步进距离越大（height / 5 * layer）
                var height = pile.Height > 0 ? pile.Height : 10;
                param.TotalStepDistance = height / 5.0 * layer;
            }

            result.Add(param);
        }

        return result;
    }

    /// <summary>全自动堆料 5 个运行参数点位（对应原 SetSemiAutomaticRunParametersStacker）。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="opcPrefix">OPC 前缀。</param>
    /// <param name="height">料高高度-走行后退值。</param>
    /// <returns>点位列表。</returns>
    public static IReadOnlyList<SmartPlcTagDto> BuildStackerParameterTags(
        string machineNo,
        string opcPrefix,
        double height)
    {
        return new[]
        {
            new SmartPlcTagDto { Address = opcPrefix + $"dldqlj{machineNo}DlSdHtBjMs", WriteValue = "7.0" },
            new SmartPlcTagDto { Address = opcPrefix + $"dldqlj{machineNo}DlSdMdTj", WriteValue = "0" },
            new SmartPlcTagDto { Address = opcPrefix + $"dldqlj{machineNo}DlSdTsBjJd", WriteValue = "1" },
            new SmartPlcTagDto { Address = opcPrefix + $"dldqlj{machineNo}DlSdXbTs", WriteValue = "4" },
            new SmartPlcTagDto { Address = opcPrefix + $"dldqlj{machineNo}DlSdZxHt", WriteValue = height.ToString("0.######", CultureInfo.InvariantCulture) }
        };
    }

    /// <summary>全自动取料 5 层 × 7 + 2 个运行参数点位（对应原 SetSemiAutomaticRunParametersReclaimer）。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="opcPrefix">OPC 前缀。</param>
    /// <param name="layers">5 层取料参数。</param>
    /// <param name="startLayer">当前起始层（1~5）。</param>
    /// <returns>点位列表。</returns>
    public static IReadOnlyList<SmartPlcTagDto> BuildReclaimerParameterTags(
        string machineNo,
        string opcPrefix,
        IReadOnlyList<SmartLayerParameterDto> layers,
        int startLayer)
    {
        // 与原版字典顺序一致（每层 7 个点位，共 35 个 + 起始层 + 单次步进时间）
        var layerPrefixes = new[] { "QSLD_DY", "QSLD_DE", "QSLD_DSA", "QSLD_DSI", "QSLD_DW" };
        var suffixes = new[] { "Chjzdjdycy", "Chjzdjcs", "Chjzdjzz", "Chjzfxddycy", "Cfyjd", "Cxzxqsw", "Cbjzjl" };
        var tags = new List<SmartPlcTagDto>();
        string F(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);

        for (var i = 0; i < 5; i++)
        {
            var p = layers.FirstOrDefault(l => l.LayerNumber == i + 1) ?? new SmartLayerParameterDto { LayerNumber = i + 1 };
            var values = new[]
            {
                F(p.RotateAngleFirst), F(p.RotateAngleStart), F(p.RotateAngleEnd),
                p.RotateDirectionFirst.ToString(CultureInfo.InvariantCulture),
                F(p.PitchAngle), F(p.XStartPosition), F(p.TotalStepDistance)
            };
            for (var j = 0; j < suffixes.Length; j++)
            {
                tags.Add(new SmartPlcTagDto
                {
                    Address = opcPrefix + layerPrefixes[i] + suffixes[j],
                    WriteValue = values[j]
                });
            }
        }

        tags.Add(new SmartPlcTagDto
        {
            Address = opcPrefix + "QSLD_DQDjcKs",
            WriteValue = startLayer.ToString(CultureInfo.InvariantCulture)
        });
        tags.Add(new SmartPlcTagDto
        {
            Address = opcPrefix + "QSLD_dcjbsjsj",
            WriteValue = "7.0"
        });

        return tags;
    }

    private static (string? X, string Y1, string Y2, string Z1, string Z2) GetTagNames(string modeText)
    {
        var isSemiAuto = modeText.Contains("半自动", StringComparison.Ordinal);
        var isStacking = modeText.Contains("堆料", StringComparison.Ordinal);

        var x = isSemiAuto
            ? "BZDDCYX_{0}"
            : isStacking ? "dldqlj{0}DlZyQsWzX1" : "dldqlj{0}QlDcQrWz";
        var prefix = isStacking ? "dldqlj{0}DlZyQsWz" : "dldqlj{0}QlZyQsWz";

        return (
            x,
            prefix + "Y1",
            prefix + "Y2",
            prefix + "Z1",
            prefix + "Z2"
        );
    }
}
