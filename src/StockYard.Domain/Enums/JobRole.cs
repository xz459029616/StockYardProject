namespace StockYard.Domain.Enums;

/// <summary>
/// 岗位角色。
/// </summary>
/// <remarks>
/// <para><strong>为什么按岗位而不是按组织架构设角色？</strong>
/// 料场系统的使用者就是四个明确的岗位，权限边界与业务边界完全重合：
/// 人员1 管调度、只关心作业下发与进度；人员2 管库存、只关心台账与偏差；
/// 人员3 管标定、只关心标定工作台；人员4 管报表、只关心日报与交接班。</para>
/// <para>按岗位授权的好处是<b>零培训成本</b>——拿到账号就知道自己该看什么，
/// 不需要额外维护组织架构与权限的映射关系。</para>
/// </remarks>
public enum JobRole
{
    /// <summary>
    /// 人员1：BS 网页调机作业。
    /// </summary>
    /// <remarks>
    /// 关注：作业下发、作业进度看板、物料预警。
    /// 不需要：标定页、库存偏差归因、报表配置。
    /// </remarks>
    Scheduler = 1,

    /// <summary>
    /// 人员2：库存与产能分析。
    /// </summary>
    /// <remarks>
    /// 关注：料堆台账、双库对比与偏差归因、产能分析。
    /// 不需要：标定页、作业下发。
    /// </remarks>
    Inventory = 2,

    /// <summary>
    /// 人员3：WPF 标定操作（现为 Vue 标定页）。
    /// </summary>
    /// <remarks>
    /// 关注：标定工作台、异常波动复核。
    /// 不需要：作业下发、报表配置、偏差归因。
    /// </remarks>
    Operator = 3,

    /// <summary>
    /// 人员4：报表与交接班。
    /// </summary>
    /// <remarks>
    /// 关注：日报、交接班看板、物料预警。
    /// 不需要：标定页、作业下发。
    /// </remarks>
    Reporter = 4,

    /// <summary>
    /// 管理员：全部权限，另含参数模板与用户管理。
    /// </summary>
    Administrator = 9,

    /// <summary>
    /// 第三方系统只读档位（预留）：只允许查询类接口。
    /// </summary>
    /// <remarks>
    /// <para>独立编号段（10）与四个内部岗位区分。当前没有账号使用本档位，
    /// 第三方正式账号用 <c>ThirdParty</c>（11，完整增删改查）。</para>
    /// <para>需要把某个第三方账号降级为只读取数时，直接把 sys_user.role 改成 10 即可，
    /// 不用改代码：所有写操作角色常量都不含本值，且
    /// <c>ReadOnlyAccountGuardMiddleware</c> 会兜底拦截它的任何非 GET 请求。</para>
    /// </remarks>
    ThirdPartyReadOnly = 10,

    /// <summary>
    /// 第三方系统接口账号：拥有完整增删改查权限。
    /// </summary>
    /// <remarks>
    /// <para>外部系统既要取数，也要写入标定、下发作业、修改与删除参数模板，
    /// 所以本角色被显式加入 <c>ApiRoles</c> 的每一项写操作常量。</para>
    /// <para>它不对应现场岗位、不出现在前端菜单，只通过 API 使用；
    /// 不属于 <c>ThirdPartyReadOnly</c>，因此不受只读兜底中间件限制。</para>
    /// </remarks>
    ThirdParty = 11
}
