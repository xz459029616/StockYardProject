namespace StockYard.Api.Authorization;

/// <summary>
/// 写操作允许的角色常量，供 <c>[Authorize(Roles = ...)]</c> 使用。
/// </summary>
/// <remarks>
/// <para>内部角色与前端 <c>router/index.ts</c> 的 <c>meta.roles</c>、
/// <c>DefaultLayout.vue</c> 的 <c>allMenus.roles</c> 一一对应，
/// 避免「前端能点、后端 403」或「前端隐藏了、后端却放行」。</para>
/// <para><b>ThirdParty（11）在每一项里</b>：第三方系统需要完整的增删改查，
/// 不能只给查询权限。<b>ThirdPartyReadOnly（10）不在任何一项里</b>：
/// 它是预留的低权限档位，由 <see cref="Middlewares.ReadOnlyAccountGuardMiddleware"/>
/// 统一兜底，只能发起 GET/HEAD/OPTIONS 请求；把某个账号的 role 改成 10 即可降级。</para>
/// <para>值用逗号分隔且不带空格，兼容所有 ASP.NET Core 版本的角色解析。</para>
/// </remarks>
public static class ApiRoles
{
    /// <summary>标定上报（对应标定页）。</summary>
    public const string Calibration = "Operator,Administrator,Inventory,ThirdParty";

    /// <summary>双库对比补算与偏差归因（对应双库对比页）。</summary>
    public const string Compare = "Administrator,Inventory,Scheduler,ThirdParty";

    /// <summary>计量秤实时读数上报与批量补传（对应 P5 计量秤接口 / S1.31）。</summary>
    public const string Meter = "Operator,Administrator,Inventory,ThirdParty";

    /// <summary>防混料校验 / 执行 / 豁免（对应防混料页）。</summary>
    public const string MixCheck = "Operator,Administrator,ThirdParty";

    /// <summary>作业下发与完工回填（对应作业下发页）。</summary>
    public const string WorkOrder = "Operator,Administrator,Scheduler,ThirdParty";

    /// <summary>参数模板增删改（对应参数模板页）。</summary>
    public const string ParamTemplate = "Operator,Administrator,Scheduler,ThirdParty";

    /// <summary>
    /// 交接班：前端不限制岗位，此处列出全部内部角色 + 第三方全权限账号，
    /// 唯独排除预留的只读档位 ThirdPartyReadOnly（10）。
    /// </summary>
    public const string AllInternal = "Scheduler,Inventory,Operator,Reporter,Administrator,ThirdParty";

    /// <summary>
    /// 操作员权限（默认权限）：仅岗位 1、2、3、4 拥有，
    /// 权限名称为「操作员」，仅用于修改本人密码；不含管理员（9）与第三方账号（10/11）。
    /// </summary>
    public const string OperatorPermission = "Scheduler,Inventory,Operator,Reporter";

    /// <summary>
    /// 系统管理员专属：创建账号、修改自己或重置其他内部用户密码、查看可管理用户列表。
    /// </summary>
    public const string SystemAdmin = "Administrator";

    /// <summary>
    /// 账号管理（创建账号）：仅管理员（9）可用，可创建 1~4 岗位账号（不含 api_partner）；
    /// 岗位 1~4 只能修改自己的密码，不能创建账号。
    /// </summary>
    public const string AccountManagement = SystemAdmin;
}
