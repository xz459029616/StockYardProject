using StockYard.Application.SmartOperation;
using StockYard.Shared;

namespace StockYard.Application.Tests;

/// <summary>
/// 智能作业业务规则单测（覆盖原 LglcThreeJSViewer 的关键算法与已修复缺陷）。
/// </summary>
public class SmartOperationRulesTests
{
    private static readonly IReadOnlyList<SmartPileDto> DemoPiles = SmartDemoPiles.Create();

    [Theory]
    [InlineData("true", true)]
    [InlineData("1", true)]
    [InlineData("ON", true)]
    [InlineData("enabled", true)]
    [InlineData("false", false)]
    [InlineData("0", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ParseBool_兼容PLC各种真值表示(string? value, bool expected)
    {
        Assert.Equal(expected, SmartOperationRules.ParseBool(value));
    }

    [Fact]
    public void DetermineOperationMode_半自动与全自动四种组合均正确()
    {
        Assert.Equal(("半自动堆料", 0), ToTypeAndCode(SmartOperationRules.DetermineOperationMode(true, false, true, false, false, false)));
        Assert.Equal(("半自动取料", 1), ToTypeAndCode(SmartOperationRules.DetermineOperationMode(true, false, false, true, false, false)));
        Assert.Equal(("全自动堆料", 0), ToTypeAndCode(SmartOperationRules.DetermineOperationMode(false, true, false, false, true, false)));
        Assert.Equal(("全自动取料", 1), ToTypeAndCode(SmartOperationRules.DetermineOperationMode(false, true, false, false, false, true)));
        Assert.False(SmartOperationRules.DetermineOperationMode(true, true, true, false, true, false).Valid);
        Assert.False(SmartOperationRules.DetermineOperationMode(false, false, false, false, false, false).Valid);
    }

    [Fact]
    public void GetTargetPileByPosition_1到30全部命中且上下区料条正确()
    {
        var expected = new Dictionary<string, (string Upper, string Lower)>
        {
            ["2"] = ("A", "B"),
            ["3"] = ("B", "C1"),
            ["4"] = ("C2", "D"),
            ["5"] = ("D", "E")
        };

        foreach (var (machineNo, strips) in expected)
        {
            for (var pos = 1; pos <= 30; pos++)
            {
                var pile = SmartOperationRules.GetTargetPileByPosition(machineNo, pos, DemoPiles);
                Assert.NotNull(pile);
                Assert.Equal(pos <= 15 ? strips.Upper : strips.Lower, pile!.BarCode);
            }

            Assert.Null(SmartOperationRules.GetTargetPileByPosition(machineNo, 0, DemoPiles));
            Assert.Null(SmartOperationRules.GetTargetPileByPosition(machineNo, 31, DemoPiles));
        }
    }

    [Fact]
    public void GetAngleSign_第二料条取负号()
    {
        Assert.Equal(1, SmartOperationRules.GetAngleSign("2", "A"));
        Assert.Equal(-1, SmartOperationRules.GetAngleSign("2", "B"));
        Assert.Equal(1, SmartOperationRules.GetAngleSign("3", "B"));
        Assert.Equal(-1, SmartOperationRules.GetAngleSign("3", "C1"));
        Assert.Equal(-1, SmartOperationRules.GetAngleSign("5", "E"));
    }

    [Fact]
    public void AnalyzeOperation_无历史记录时不再误判为正常操作()
    {
        var pile = DemoPiles.First(p => p.Code == "B01");
        var (isNormal, analysis, recommendation) = SmartOperationRules.AnalyzeOperation("2", pile, 0, null);
        Assert.False(isNormal);
        Assert.Contains("无历史操作记录", analysis);
        Assert.Contains("3D 模型", recommendation);
    }

    [Fact]
    public void AnalyzeOperation_同机同作业为正常异机或异作业为异常()
    {
        var pile = DemoPiles.First(p => p.Code == "B01");
        var record = new SmartHistoryRecordDto { MachineNo = 2, OperationMode = 0 };
        Assert.True(SmartOperationRules.AnalyzeOperation("2", pile, 0, record).IsNormal);
        Assert.False(SmartOperationRules.AnalyzeOperation("3", pile, 0, record).IsNormal);
        Assert.False(SmartOperationRules.AnalyzeOperation("2", pile, 1, record).IsNormal);
    }

    [Fact]
    public void BuildRecordFromClick_作业代码按堆料0取料1且定点堆角度取配置()
    {
        var pile = DemoPiles.First(p => p.Code == "B01");
        var request = new SmartPileClickRequest
        {
            PileCode = "B01",
            X = 100,
            Y = -20,
            Z = -3,
            ActualPosition = 100,
            Point2Y = -40
        };
        var config = new SmartMachineConfigDto { StackingStartAngle = -30, StackingEndAngle = -60 };

        var stacking = SmartOperationRules.BuildRecordFromClick(pile, request, "2", 0, config);
        Assert.Equal(0, stacking.OperationMode);
        Assert.Equal(-20, stacking.StartAngle);
        Assert.Equal(-40, stacking.EndAngle);

        var fixedPile = DemoPiles.First(p => p.Code == "A01");
        var reclaim = SmartOperationRules.BuildRecordFromClick(fixedPile, request, "2", 1, config);
        Assert.Equal(1, reclaim.OperationMode);
    }

    [Fact]
    public void BuildPlcTags_地址含前缀且定点堆Y2等于Y1()
    {
        var record = new SmartHistoryRecordDto
        {
            XPosition = 120,
            ZPosition = -2,
            StartAngle = 30,
            EndAngle = 60
        };
        var fixedPile = DemoPiles.First(p => p.Code == "A01");
        var tags = SmartOperationRules.BuildPlcTags(
            "2", "LGLC_B_150012.PLC.", fixedPile, "全自动堆料", record, writeMaterialName: true);

        Assert.Equal(6, tags.Count);
        Assert.Equal("LGLC_B_150012.PLC.dldqlj2DlZyQsWzX1", tags[0].Address);
        Assert.Equal("120", tags[0].WriteValue);
        // A 跨 sign=+1，定点堆堆料 Y2=Y1
        Assert.Equal("30", tags[1].WriteValue);
        Assert.Equal("30", tags[3].WriteValue);
        Assert.Equal("LGLC_B_150012.PLC.BZDDCDyLm_2", tags[5].Address);

        var lowerPile = DemoPiles.First(p => p.Code == "B01");
        var semiTags = SmartOperationRules.BuildPlcTags(
            "2", "LGLC_B_150012.PLC.", lowerPile, "半自动取料", record, writeMaterialName: false);
        Assert.Equal("LGLC_B_150012.PLC.BZDDCYX_2", semiTags[0].Address);
        Assert.Equal("-30", semiTags[1].WriteValue);
        Assert.Equal("-60", semiTags[3].WriteValue);
        Assert.Equal(5, semiTags.Count);
    }

    [Fact]
    public void BuildMaterialViews_输出6条料条与默认初始模型()
    {
        var materials = SmartOperationRules.BuildMaterialViews(DemoPiles);
        Assert.Equal(6, materials.Count);
        Assert.Equal("/storagemodels/A101.glb", materials[0].ModelFile);
        Assert.Equal("/storagemodels/E101.glb", materials[5].ModelFile);
        Assert.All(materials, m => Assert.Equal(15, m.Piles.Count));
    }

    [Fact]
    public void VerifyClickPosition_合法坐标通过且逐项拦截越界()
    {
        var pile = DemoPiles.First(p => p.Code == "B01"); // 5 ~ 35m
        var machine = (ArmLength: 33.2, Offset: 7.413, MinAngle: -9.3, MaxAngle: 13.0);
        var config = new SmartMachineConfigDto { MaxPitchAngle = 13, MixPitchAngle = -9 };
        SmartPileClickRequest ValidRequest() => new()
        {
            PileCode = "B01",
            X = 20 + machine.ArmLength + machine.Offset,
            Y = -20,
            Z = -3,
            ActualPosition = 20,
            Point2Y = -40
        };

        Assert.True(SmartOperationRules.VerifyClickPosition(pile, ValidRequest(), "2", machine, config).Valid);

        var outside = ValidRequest();
        outside.ActualPosition = 40;
        Assert.Contains("不在料堆", SmartOperationRules.VerifyClickPosition(pile, outside, "2", machine, config).Error);

        var badX = ValidRequest();
        badX.X = 200;
        Assert.Contains("走行位置核对不通过", SmartOperationRules.VerifyClickPosition(pile, badX, "2", machine, config).Error);

        var badY1 = ValidRequest();
        badY1.Y = -80;
        Assert.Contains("不能大于结束角", SmartOperationRules.VerifyClickPosition(pile, badY1, "2", machine, config).Error);

        var badY2 = ValidRequest();
        badY2.Point2Y = -120;
        Assert.Contains("回转结束角", SmartOperationRules.VerifyClickPosition(pile, badY2, "2", machine, config).Error);

        var tightConfig = new SmartMachineConfigDto { MaxPitchAngle = 1.5, MixPitchAngle = -9 };
        var badPitch = ValidRequest();
        badPitch.Z = 5;
        Assert.Contains("俯仰角", SmartOperationRules.VerifyClickPosition(pile, badPitch, "2", machine, tightConfig).Error);

        var nan = ValidRequest();
        nan.X = double.NaN;
        Assert.Contains("无效数值", SmartOperationRules.VerifyClickPosition(pile, nan, "2", machine, config).Error);

        var wrongSign = ValidRequest();
        wrongSign.Y = 20;
        wrongSign.Point2Y = 40;
        Assert.Contains("规则", SmartOperationRules.VerifyClickPosition(pile, wrongSign, "2", machine, config).Error);
    }

    [Fact]
    public void GetAngleSign_按大机与料条上下区返回正负()
    {
        var rules = new (string Machine, string BarCode, int Sign)[]
        {
            ("2", "A", 1), ("2", "B", -1),
            ("3", "B", 1), ("3", "C1", -1),
            ("4", "C2", 1), ("4", "D", -1),
            ("5", "D", 1), ("5", "E", -1)
        };

        foreach (var (machine, barCode, sign) in rules)
        {
            Assert.Equal(sign, SmartOperationRules.GetAngleSign(machine, barCode));
        }

        var tags = SmartOperationRules.BuildPlcTags(
            "3", "PREFIX.",
            DemoPiles.First(p => p.Code == "C101"),
            "半自动取料",
            new SmartHistoryRecordDto { XPosition = 100, StartAngle = -15, EndAngle = -20, ZPosition = -2 },
            writeMaterialName: true);
        Assert.Contains(tags, t => t.Address.EndsWith("Y1") && t.WriteValue == "-15");
        Assert.Contains(tags, t => t.Address.EndsWith("Y2") && t.WriteValue == "-20");
    }

    [Fact]
    public void ParseStackingPoints_同时兼容有尾逗号与无尾逗号()
    {
        Assert.Empty(SmartOperationRules.ParseStackingPoints(null));
        Assert.Empty(SmartOperationRules.ParseStackingPoints("  "));

        var withTrailing = SmartOperationRules.ParseStackingPoints("1 2 3, 4 5 6, 7 8 9,");
        Assert.Equal(3, withTrailing.Count);
        Assert.Equal((7, 8, 9), (withTrailing[2].X, withTrailing[2].Y, withTrailing[2].Z));

        var withoutTrailing = SmartOperationRules.ParseStackingPoints("1 2 3,4 5 6,7 8 9");
        Assert.Equal(3, withoutTrailing.Count);
        Assert.Equal(withTrailing[2].X, withoutTrailing[2].X);

        Assert.Single(SmartOperationRules.ParseStackingPoints("bad point, 1.5 -2.5 3.5"));
    }

    [Fact]
    public void CalculateStartLayer_按已步进距离递进并在五层后重置()
    {
        Assert.Equal(1, SmartOperationRules.CalculateStartLayer(Array.Empty<SmartHistoryRecordDto>()));

        var unfinished = new[] { new SmartHistoryRecordDto { LayerCount = 2, TotalStepDistance = 10, AlreadyStepDistance = 4 } };
        Assert.Equal(2, SmartOperationRules.CalculateStartLayer(unfinished));

        var finished = new[] { new SmartHistoryRecordDto { LayerCount = 2, TotalStepDistance = 10, AlreadyStepDistance = 10 } };
        Assert.Equal(3, SmartOperationRules.CalculateStartLayer(finished));

        var fifth = new[] { new SmartHistoryRecordDto { LayerCount = 5, TotalStepDistance = 10, AlreadyStepDistance = 10 } };
        Assert.Equal(1, SmartOperationRules.CalculateStartLayer(fifth));
    }

    [Fact]
    public void PrepareLayerParameters_输出五层且历史层与模型层分别取值()
    {
        var pile = DemoPiles.First(p => p.Code == "B01");
        var points = Enumerable.Range(0, 15)
            .Select(i => new SmartPoint3Dto { X = 10 + i, Y = -10 - i, Z = -2 })
            .ToList();
        var records = new[]
        {
            new SmartHistoryRecordDto
            {
                LayerCount = 1, StartAngle = -15, EndAngle = -45, ZPosition = -3,
                RotateDirection = 1, XStartPosition = 80, TotalStepDistance = 8, AlreadyStepDistance = 8
            }
        };
        var config = new SmartMachineConfigDto { ReclaimingStartAngle = -20, ReclaimingEndAngle = -60 };

        var layers = SmartOperationRules.PrepareLayerParameters("2", pile, points, records, 2, config);
        Assert.Equal(5, layers.Count);
        Assert.Equal(-15, layers[0].RotateAngleStart);
        Assert.Equal(-45, layers[0].RotateAngleEnd);
        Assert.Equal(80, layers[0].XStartPosition);
        Assert.True(layers[1].RotateAngleStart < 0);
        Assert.Equal(-60, layers[1].RotateAngleEnd);
        Assert.All(layers.Skip(1), l => Assert.Equal(-60, l.RotateAngleEnd));
        Assert.True(layers[2].TotalStepDistance > layers[1].TotalStepDistance);
    }

    [Fact]
    public void BuildStackerParameterTags_输出五个全自动堆料参数()
    {
        var tags = SmartOperationRules.BuildStackerParameterTags("3", "PREFIX.", 6.5);
        Assert.Equal(5, tags.Count);
        Assert.Equal("PREFIX.dldqlj3DlSdHtBjMs", tags[0].Address);
        Assert.Equal("7.0", tags[0].WriteValue);
        Assert.Equal("PREFIX.dldqlj3DlSdZxHt", tags[4].Address);
        Assert.Equal("6.5", tags[4].WriteValue);
    }

    [Fact]
    public void BuildReclaimerParameterTags_输出五层乘七加两个点位()
    {
        var layers = Enumerable.Range(1, 5)
            .Select(i => new SmartLayerParameterDto { LayerNumber = i, RotateAngleEnd = 20 + i })
            .ToList();
        var tags = SmartOperationRules.BuildReclaimerParameterTags("4", "PREFIX.", layers, 2);
        Assert.Equal(37, tags.Count);
        Assert.Equal("PREFIX.QSLD_DYChjzdjdycy", tags[0].Address);
        Assert.Equal("PREFIX.QSLD_DEChjzdjdycy", tags[7].Address);
        Assert.Equal("PREFIX.QSLD_DQDjcKs", tags[35].Address);
        Assert.Equal("2", tags[35].WriteValue);
        Assert.Equal("PREFIX.QSLD_dcjbsjsj", tags[36].Address);
        Assert.Equal("7.0", tags[36].WriteValue);
    }

    [Fact]
    public void 料条机号归属与八条回转角正负规则完全一致()
    {
        var expected = new Dictionary<string, (string[] Machines, int[] Signs)>
        {
            ["A"] = (new[] { "2" }, new[] { 1 }),
            ["B"] = (new[] { "2", "3" }, new[] { -1, 1 }),
            ["C1"] = (new[] { "3" }, new[] { -1 }),
            ["C2"] = (new[] { "4" }, new[] { 1 }),
            ["D"] = (new[] { "4", "5" }, new[] { -1, 1 }),
            ["E"] = (new[] { "5" }, new[] { -1 })
        };

        Assert.Equal(expected.Keys.OrderBy(k => k), SmartOperationRules.MaterialConfigs.Select(m => m.BarCode).OrderBy(k => k));
        foreach (var (barCode, (machines, signs)) in expected)
        {
            Assert.Equal(machines, SmartOperationRules.GetMachineNumbersForStrip(barCode));
            for (var i = 0; i < machines.Length; i++)
            {
                Assert.Equal(signs[i], SmartOperationRules.GetAngleSign(machines[i], barCode));
            }
        }
    }

    [Theory]
    [InlineData("2", "A", 1, 15, 1)]
    [InlineData("2", "B", 16, 30, 16)]
    [InlineData("3", "B", 1, 15, 1)]
    [InlineData("3", "C1", 16, 30, 16)]
    [InlineData("4", "C2", 1, 15, 1)]
    [InlineData("4", "D", 16, 30, 16)]
    [InlineData("5", "D", 1, 15, 1)]
    [InlineData("5", "E", 16, 30, 16)]
    public void 动态料位区间默认料位与目标料堆严格对应(
        string machineNo, string barCode, int min, int max, int defaultPosition)
    {
        Assert.Contains(machineNo, SmartOperationRules.GetMachineNumbersForStrip(barCode));
        Assert.Equal((min, max), SmartOperationRules.GetPositionRange(machineNo, barCode));
        Assert.Equal(defaultPosition, SmartOperationRules.GetDefaultPositionForStrip(machineNo, barCode));
        Assert.True(SmartOperationRules.IsPositionInStripRegion(machineNo, defaultPosition, barCode));
        Assert.False(SmartOperationRules.IsPositionInStripRegion(machineNo, min == 1 ? 20 : 5, barCode));

        var pile = SmartOperationRules.GetTargetPileByPosition(machineNo, defaultPosition, DemoPiles);
        Assert.NotNull(pile);
        Assert.Equal(barCode, pile!.BarCode);
    }

    [Fact]
    public void BuildPlcTags_writeMaterialName按语义控制料名点位()
    {
        var record = new SmartHistoryRecordDto { XPosition = 120, ZPosition = -2, StartAngle = 30, EndAngle = 60 };
        var pile = DemoPiles.First(p => p.Code == "A01");

        var withName = SmartOperationRules.BuildPlcTags(
            "2", "PREFIX.", pile, "半自动堆料", record, writeMaterialName: true);
        var withoutName = SmartOperationRules.BuildPlcTags(
            "2", "PREFIX.", pile, "半自动堆料", record, writeMaterialName: false);

        Assert.Equal(6, withName.Count);
        Assert.Contains(withName, t => t.Address == "PREFIX.BZDDCDyLm_2" && t.WriteValue.StartsWith("A01["));
        Assert.Equal(5, withoutName.Count);
        Assert.DoesNotContain(withoutName, t => t.Address.Contains("BZDDCDyLm"));
    }

    [Fact]
    public void GetPositionByPileCode_与GetTargetPileByPosition对全部料堆严格互逆()
    {
        var rules = new (string Machine, string BarCode, int StartPosition)[]
        {
            ("2", "A", 1), ("2", "B", 16),
            ("3", "B", 1), ("3", "C1", 16),
            ("4", "C2", 1), ("4", "D", 16),
            ("5", "D", 1), ("5", "E", 16)
        };

        foreach (var (machine, barCode, startPosition) in rules)
        {
            var piles = DemoPiles.Where(p => p.BarCode == barCode).OrderBy(p => p.Code).ToList();
            for (var i = 0; i < piles.Count; i++)
            {
                var expectedPosition = startPosition + i;
                Assert.Equal(expectedPosition, SmartOperationRules.GetPositionByPileCode(machine, piles[i].Code, DemoPiles));
                Assert.Equal(piles[i].Code, SmartOperationRules.GetTargetPileByPosition(machine, expectedPosition, DemoPiles)?.Code);
            }
        }

        Assert.Equal(0, SmartOperationRules.GetPositionByPileCode("2", "C101", DemoPiles));
    }

    private static (string Type, int Code) ToTypeAndCode((bool Valid, string Type, int Code) result)
    {
        Assert.True(result.Valid, result.Type);
        return (result.Type, result.Code);
    }
}
