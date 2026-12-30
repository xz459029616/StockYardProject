using System.Text.Json;

namespace StockYard.Shared;

/// <summary>
/// 全局 JSON 序列化选项。
/// </summary>
/// <remarks>
/// <para><b>为什么必须有这一份共享定义</b>：ASP.NET Core 的 MVC 默认用 camelCase，
/// 但中间件里直接调 <c>JsonSerializer.Serialize(payload)</c> 用的是默认选项（PascalCase）。
/// 两者不一致时，前端按 <c>'code' in body</c> 判断成败就会在异常路径上失效——
/// 表现为"服务端 500 了，前端却当成成功但数据为空"，故障被彻底静默。</para>
///
/// <para>这里把选项抽出来，让 MVC 与中间件用<b>同一份</b>，从根上杜绝不一致。</para>
/// </remarks>
public static class ApiJsonOptions
{
    /// <summary>统一的序列化选项。</summary>
    public static readonly JsonSerializerOptions Default = Create();

    private static JsonSerializerOptions Create()
    {
        // 故意不注册 JsonStringEnumConverter。
        //
        // 前端所有枚举（CompareLevel / CauseType / WorkOrderStatus / AlertLevel /
        // MixAction / DeviationCauseType）都按后端枚举的「数值」比较，
        // SignalR 推送通道同样输出数值。此前 HTTP 因 string converter 返回
        // "Normal" / "Completed" / "BeltWeighError"，导致：
        //   1) 对比页汇总卡 counts[r.level] 恒为 undefined，三张卡永远 0；
        //   2) 预警级别、偏差行高亮、归因标签全部走 default 分支；
        //   3) 作业单状态按钮（row.status === 0）永不出现；
        //   4) 同一条预警 HTTP 与 SignalR 两条通道类型不一致，轮换显示会跳变。
        // 统一输出数值即可让两端契约与前端类型定义一致。
        return new JsonSerializerOptions(JsonSerializerDefaults.Web);
    }
}
