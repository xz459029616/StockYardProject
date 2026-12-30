using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 岗位工作台服务（任务 S3.5 / REQ-028、REQ-029）。
/// </summary>
/// <remarks>
/// <para><strong>协作本质</strong>：四岗位各看各的页面，但底层读同一份台账——
/// 本服务所有指标都来自 stockpile / calib_record / work_order / inventory_compare
/// 等既有台账，不引入任何独立数据源。</para>
/// <para><strong>身份贯通</strong>：工作台展示当前登录人工号/姓名/班组，
/// 最近操作记录带操作人，可追溯到标定、指令、豁免、归因等记录（REQ-029）。</para>
/// </remarks>
public sealed class WorkbenchService
{
    private readonly IStockpileRepository _stockpiles;
    private readonly ICalibrationRepository _calibrations;
    private readonly IWorkOrderRepository _orders;
    private readonly ICompareRepository _compares;
    private readonly IMixCheckRepository _mixChecks;
    private readonly ICalibrationAnomalyRepository _anomalies;
    private readonly IPileAdviceRepository _advices;
    private readonly ISysUserRepository _users;
    private readonly ILogger<WorkbenchService> _logger;

    public WorkbenchService(
        IStockpileRepository stockpiles,
        ICalibrationRepository calibrations,
        IWorkOrderRepository orders,
        ICompareRepository compares,
        IMixCheckRepository mixChecks,
        ICalibrationAnomalyRepository anomalies,
        IPileAdviceRepository advices,
        ISysUserRepository users,
        ILogger<WorkbenchService> logger)
    {
        _stockpiles = stockpiles;
        _calibrations = calibrations;
        _orders = orders;
        _compares = compares;
        _mixChecks = mixChecks;
        _anomalies = anomalies;
        _advices = advices;
        _users = users;
        _logger = logger;
    }

    /// <summary>
    /// 生成指定账号的岗位工作台。
    /// </summary>
    /// <param name="userKey">当前登录人的 JWT 主体标识：数字时按主键查，否则按工号查。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<WorkbenchDto>> GetAsync(
        string userKey, CancellationToken cancellationToken = default)
    {
        // JWT 的 sub / nameIdentifier 存的是用户主键（数字），
        // ClaimTypes.Name 才是工号。两种都支持，避免调用方取错声明查不到人。
        SysUser? user;
        if (long.TryParse(userKey, out var userId))
        {
            user = await _users.GetByIdAsync(userId, cancellationToken);
        }
        else
        {
            user = await _users.GetByUserNameAsync(userKey, cancellationToken);
        }
        if (user is null)
        {
            return Result<WorkbenchDto>.Fail(ApiErrorCodes.NotFound, "当前登录用户不存在。");
        }

        // ---------- 同源台账指标 ----------
        var piles = await _stockpiles.ListAsync(cancellationToken);
        var now = DateTime.Now;
        var orders = await _orders.GetByIssuedPeriodAsync(now.AddDays(-30), now.AddDays(1), cancellationToken);
        var compares = await _compares.GetByStatPeriodAsync(now.AddDays(-30), now.AddDays(1), cancellationToken);
        var calibrations = await _calibrations.GetByPeriodAsync(now.AddDays(-30), now.AddDays(1), null, cancellationToken);
        var mixes = await _mixChecks.GetByPeriodAsync(now.AddDays(-30), now.AddDays(1), cancellationToken);
        var anomalies = await _anomalies.PagedAsync(null, null, RecheckStatus.Pending, 1, 200, cancellationToken);
        var advices = await _advices.PagedAsync(null, AdviceStatus.Pending, 1, 200, cancellationToken);

        var metrics = new WorkbenchMetricsDto
        {
            PileCount = piles.Count,
            TotalTonnage = Math.Round(piles.Sum(x => x.Tonnage), 3),
            CalibrationCount = calibrations.Count,
            RunningOrderCount = orders.Count(x => x.Status is WorkOrderStatus.Pending or WorkOrderStatus.InProgress),
            DeviationCount = compares.Count(x => x.Level is CompareLevel.Warning or CompareLevel.Severe),
            PendingCauseCount = compares.Count(x => x.CauseType is null or CauseType.Undetermined),
            PendingAnomalyCount = (int)anomalies.Total,
            PendingAdviceCount = (int)advices.Total
        };

        // ---------- 岗位视图 ----------
        var dto = new WorkbenchDto
        {
            Role = user.Role,
            RoleName = JobRoleName(user.Role),
            UserName = user.UserName,
            RealName = user.RealName,
            Shift = user.Shift,
            Metrics = metrics,
            Modules = BuildModules(user.Role),
            GeneratedAt = DateTime.Now
        };

        // ---------- 最近操作记录（身份可追溯） ----------
        var activities = new List<WorkbenchActivityDto>();

        activities.AddRange(calibrations.OrderByDescending(x => x.CreatedAt).Take(5).Select(x =>
            new WorkbenchActivityDto
            {
                Kind = "标定",
                Title = $"{x.PileNo} 标定完成",
                Detail = $"版本 {x.VersionNo}，体积 {x.Volume:0.###} m³，吨位 {x.Tonnage:0.###} t",
                Operator = x.OperatorId ?? "系统定时",
                At = x.CreatedAt
            }));

        activities.AddRange(orders
            .Where(x => !string.IsNullOrWhiteSpace(x.IssuedBy))
            .OrderByDescending(x => x.IssuedAt).Take(5).Select(x =>
            new WorkbenchActivityDto
            {
                Kind = "作业指令",
                Title = $"{x.OrderNo} 已下发",
                Detail = $"{x.MachineNo} / {x.PileNo}，计划 {x.PlanQty:0.###} t",
                Operator = x.IssuedBy ?? string.Empty,
                At = x.IssuedAt
            }));

        activities.AddRange(mixes.Where(x => x.Action == MixAction.Waive)
            .OrderByDescending(x => x.CreatedAt).Take(5).Select(x =>
            new WorkbenchActivityDto
            {
                Kind = "豁免",
                Title = $"批次 {x.BatchNo} 豁免放行",
                Detail = $"余料 {x.ResidueQty:0.###} kg，原因：{x.WaivedReason}",
                Operator = x.WaivedBy ?? string.Empty,
                At = x.CreatedAt
            }));

        activities.AddRange(compares.Where(x => x.HandledBy is not null)
            .OrderByDescending(x => x.HandledAt).Take(5).Select(x =>
            new WorkbenchActivityDto
            {
                Kind = "偏差归因",
                Title = $"{x.PileNo} 偏差已归因",
                Detail = $"偏差率 {x.DiffRate:0.##}%，归因：{x.CauseType}",
                Operator = x.HandledBy ?? string.Empty,
                At = x.HandledAt ?? x.StatDate
            }));

        dto.RecentActivities = activities
            .OrderByDescending(x => x.At)
            .Take(12)
            .ToList();

        _logger.LogInformation(
            "岗位工作台生成：User={User}, Role={Role}，模块 {Modules} 个，最近操作 {Activities} 条",
            user.UserName, user.Role, dto.Modules.Count, dto.RecentActivities.Count);

        return Result<WorkbenchDto>.Ok(dto);
    }

    /// <summary>
    /// 按岗位分配可见模块（S3.5：四岗位各看各的，底层同源）。
    /// </summary>
    private static List<WorkbenchModuleDto> BuildModules(JobRole role)
    {
        var all = new List<WorkbenchModuleDto>
        {
            New("work-progress", "作业进度看板", "翻车机/汽车矿/挖机任务与大机执行的计划实际对比", "/work-progress", "DataLine"),
            New("alert", "物料预警", "按可支撑天数查看缺料/料多预警", "/dashboard", "Bell"),
            New("pile", "料堆台账", "同源台账：堆号、吨位、标定版本", "/pile", "Files"),
            New("compare", "双库对比", "扫描库存与计量库存的偏差与归因", "/compare", "DataAnalysis"),
            New("anomaly", "异常波动拦截", "标定体积异常检测与复核", "/anomaly", "Warning"),
            New("calibration", "标定工作台", "标定流水上报与历史查询", "/calibration", "Aim"),
            New("report", "日报与交接班", "自动生成日报与交接班确认", "/report", "Document"),
            New("handover", "交接班看板", "本班待办、尾料与注意事项", "/handover", "Sunny"),
            New("residue-report", "余料分布与阈值校准", "余料分布统计与豁免次数统计", "/residue-report", "TrendCharts"),
            New("tuning", "参数调优台账", "调参记录与效果统计", "/tuning", "Tools"),
            New("pile-advice", "扩堆减堆协同", "自动建议与人工确认", "/pile-advice", "TrendCharts")
        };

        // 与 router meta.roles / ApiRoles 保持一致：岗位视图只展示本岗位需要的入口。
        var keys = role switch
        {
            JobRole.Scheduler => new[] { "work-progress", "alert", "pile", "report", "pile-advice" },
            JobRole.Inventory => new[] { "pile", "compare", "alert", "pile-advice", "residue-report" },
            JobRole.Operator => new[] { "calibration", "anomaly", "work-progress", "residue-report", "tuning" },
            JobRole.Reporter => new[] { "report", "handover", "alert", "compare" },
            JobRole.Administrator => all.Select(x => x.Key).ToArray(),
            _ => Array.Empty<string>()
        };

        return all.Where(x => keys.Contains(x.Key)).ToList();
    }

    private static WorkbenchModuleDto New(string key, string title, string desc, string route, string icon)
        => new() { Key = key, Title = title, Description = desc, Route = route, Icon = icon };

    /// <summary>岗位中文名（与前端 types/auth.ts 保持一致）。</summary>
    private static string JobRoleName(JobRole role) => role switch
    {
        JobRole.Scheduler => "调度员（人员1）",
        JobRole.Inventory => "库存分析员（人员2）",
        JobRole.Operator => "标定员（人员3）",
        JobRole.Reporter => "报表员（人员4）",
        JobRole.Administrator => "系统管理员",
        _ => "未知岗位"
    };
}
