using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using StockYard.Application.Interfaces;
using StockYard.Shared;

namespace StockYard.Application.SmartOperation;

/// <summary>
/// 从 MachineConfigurations.xml 读取大机-料条堆取料角度配置。
/// </summary>
public sealed class SmartMachineConfigProvider : ISmartMachineConfigProvider
{
    private readonly ILogger<SmartMachineConfigProvider> _logger;
    private readonly Lazy<IReadOnlyList<SmartMachineConfigDto>> _configs;

    /// <summary>创建配置读取器。</summary>
    /// <param name="logger">日志。</param>
    public SmartMachineConfigProvider(ILogger<SmartMachineConfigProvider> logger)
    {
        _logger = logger;
        _configs = new Lazy<IReadOnlyList<SmartMachineConfigDto>>(Load);
    }

    /// <inheritdoc />
    public SmartMachineConfigDto? Find(int machineNo, string pileCode, string? materialType)
    {
        var candidates = _configs.Value
            .Where(c => c.MachineNo == machineNo &&
                        string.Equals(c.PileCode, pileCode, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(materialType))
        {
            var exact = candidates.FirstOrDefault(c =>
                string.Equals(c.MaterialType, materialType, StringComparison.OrdinalIgnoreCase));
            if (exact is not null)
            {
                return exact;
            }
        }

        return candidates.FirstOrDefault(c => c.MaterialType == "通用") ?? candidates[0];
    }

    /// <inheritdoc />
    public SmartMachineConfigDto? FindByPileCode(int machineNo, string pileCode)
    {
        var stripCode = SmartOperationRules.MaterialConfigs
            .Select(m => m.BarCode)
            .Where(code => pileCode.StartsWith(code, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(code => code.Length)
            .FirstOrDefault();

        return stripCode is null ? null : Find(machineNo, stripCode, null);
    }

    private IReadOnlyList<SmartMachineConfigDto> Load()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "MachineConfigurations.xml"),
            Path.Combine(Directory.GetCurrentDirectory(), "MachineConfigurations.xml")
        };

        var path = candidates.FirstOrDefault(File.Exists);
        if (path is null)
        {
            _logger.LogWarning("未找到 MachineConfigurations.xml，3D 作业将使用默认角度参数");
            return Array.Empty<SmartMachineConfigDto>();
        }

        try
        {
            var doc = XDocument.Load(path);
            var list = new List<SmartMachineConfigDto>();
            foreach (var machine in doc.Descendants("MachineConfig"))
            {
                if (!int.TryParse((string?)machine.Attribute("MachineNo"), out var machineNo))
                {
                    continue;
                }

                foreach (var item in machine.Descendants("PileConfig"))
                {
                    list.Add(new SmartMachineConfigDto
                    {
                        MachineNo = machineNo,
                        PileCode = (string?)item.Attribute("PileCode") ?? string.Empty,
                        PileName = (string?)item.Attribute("PileName") ?? string.Empty,
                        StackingStartAngle = ReadDouble(item, "StackingStartAngle"),
                        StackingEndAngle = ReadDouble(item, "StackingEndAngle"),
                        ReclaimingStartAngle = ReadDouble(item, "ReclaimingStartAngle"),
                        ReclaimingEndAngle = ReadDouble(item, "ReclaimingEndAngle"),
                        MaxHeight = ReadDouble(item, "MaxHeight"),
                        MaxPitchAngle = ReadDouble(item, "MaxPitchAngle"),
                        MixPitchAngle = ReadDouble(item, "MixPitchAngle"),
                        MaterialType = (string?)item.Attribute("MaterialType") ?? "通用"
                    });
                }
            }

            _logger.LogInformation("已加载大机物料角度配置 {Count} 条（{Path}）", list.Count, path);
            return list;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "解析 MachineConfigurations.xml 失败");
            return Array.Empty<SmartMachineConfigDto>();
        }
    }

    private static double ReadDouble(XElement element, string name)
    {
        return double.TryParse((string?)element.Attribute(name),
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out var value)
            ? value
            : 0;
    }
}
