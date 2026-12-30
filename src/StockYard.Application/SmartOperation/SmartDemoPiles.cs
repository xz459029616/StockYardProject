using StockYard.Shared;

namespace StockYard.Application.SmartOperation;

/// <summary>
/// 离线默认料堆数据：第三方业务接口暂不可用时，供前期 3D 点击与 PLC 定位联调使用。
/// </summary>
/// <remarks>
/// <para>每条料条生成 15 个料堆，正好覆盖 PLC 料位号 1~30（上区 1~15、下区 16~30），
/// 使模拟下发任意料位号都能在 3D 模型中定位到具体料堆。</para>
/// </remarks>
public static class SmartDemoPiles
{
    /// <summary>数据来源标识。</summary>
    public const string Source = "初始默认模型数据（离线演示）";

    private static readonly string[] Materials = { "球团矿", "粉矿", "块矿" };

    private static readonly Dictionary<string, string> StripMaterialTypes = new()
    {
        ["A"] = "定点堆",
        ["B"] = "球矿",
        ["C1"] = "定点堆",
        ["C2"] = "定点堆",
        ["D"] = "通用",
        ["E"] = "定点堆"
    };

    /// <summary>生成默认料堆集合。</summary>
    /// <returns>90 个默认料堆。</returns>
    public static IReadOnlyList<SmartPileDto> Create()
    {
        var result = new List<SmartPileDto>();
        foreach (var (_, barCode, name, _, _) in SmartOperationRules.MaterialConfigs)
        {
            var materialType = StripMaterialTypes.GetValueOrDefault(barCode, "通用");
            for (var i = 0; i < 15; i++)
            {
                var material = Materials[(i + barCode.Length) % Materials.Length];
                var start = i * 33 + 5;
                var end = start + 30;
                var volume = 1200 + ((i * 137 + barCode.Length * 91) % 900);
                result.Add(new SmartPileDto
                {
                    Code = $"{barCode}{i + 1:D2}",
                    Name = $"{name} {i + 1:D2}号堆",
                    BarCode = barCode,
                    StartStation = start,
                    EndStation = end,
                    Volume = volume,
                    RealityQuantity = volume * 1.65,
                    Height = 6 + (i % 5),
                    MaterialName = material,
                    MaterialType = materialType
                });
            }
        }

        return result;
    }
}
