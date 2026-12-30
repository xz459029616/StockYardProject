using Microsoft.Extensions.Logging;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 标定（存量）与皮带秤（增量）双源核对服务。
/// </summary>
/// <remarks>
/// <para>为什么需要它：标定每小时间隔给出料堆的体积/密度/吨位；皮带秤实时给出某一时刻
/// 入料或出料的增量。两者语义不同，直接把「标定吨位」和「皮带秤净库存」相减只是
/// 库存对库存，无法回答「这一小时进出料对不对」。</para>
/// <para>正确口径：以窗口开始前的标定吨位为基线，把窗口内皮带秤增量按时间积分，
/// 得到推算库存；再用窗口内下一轮标定吨位（或台账当前吨位，明确标注）作为核对值。</para>
/// <para>本服务只读，不写 inventory_compare——避免把不同语义的核对结果混进偏差台账。</para>
/// </remarks>
public sealed class DualSourceInsightService
{
    /// <summary>皮带秤上报周期：5 分钟一条。</summary>
    private const int BeltIntervalMinutes = 5;

    /// <summary>标定扫描周期：1 小时一轮。</summary>
    private const int CalibrationIntervalMinutes = 60;

    /// <summary>扫描出结果延迟：10 分钟。</summary>
    private const int CalibrationResultDelayMinutes = 10;

    private readonly IStockpileRepository _stockpileRepository;
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly IMeterStockRepository _meterRepository;
    private readonly IScannerCalibTaskRepository _taskRepository;
    private readonly ILogger<DualSourceInsightService> _logger;

    public DualSourceInsightService(
        IStockpileRepository stockpileRepository,
        ICalibrationRepository calibrationRepository,
        IMeterStockRepository meterRepository,
        IScannerCalibTaskRepository taskRepository,
        ILogger<DualSourceInsightService> logger)
    {
        _stockpileRepository = stockpileRepository;
        _calibrationRepository = calibrationRepository;
        _meterRepository = meterRepository;
        _taskRepository = taskRepository;
        _logger = logger;
    }

    /// <summary>获取双源核对结果。</summary>
    /// <param name="from">窗口起点（本地时间）；为空时按 hours 倒推。</param>
    /// <param name="to">窗口终点（本地时间）；为空时取当前时间。</param>
    /// <param name="pileNo">仅核对指定堆；为空核对全部。</param>
    /// <param name="hours">from 为空时的窗口长度（小时）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<DualSourceInsightDto> GetAsync(
        DateTime? from = null,
        DateTime? to = null,
        string? pileNo = null,
        int hours = 24,
        CancellationToken cancellationToken = default)
    {
        var end = to ?? DateTime.Now;
        var start = from ?? end.AddHours(-Math.Clamp(hours, 1, 24 * 30));
        if (start > end)
        {
            (start, end) = (end, start);
        }

        var piles = await _stockpileRepository.ListAsync(cancellationToken);

        // 时基约定（现场确认）：meter_stock.reading_at 由第三方传本地北京时间（24 小时制），
        // calib_record.scan_no 内的时刻也是本地时间，start/end 来自 DateTime.Now 同样是本地时间。
        // 四者同一时基（本地北京时间），直接查询/比较即可，不做任何时区转换。
        // created_at 也是服务端 DateTime.Now 写入的本地时间，与此一致。
        var readings = await _meterRepository.GetByPeriodAsync(start, end, cancellationToken);

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            piles = piles.Where(x => x.PileNo == pileNo).ToList();
            readings = readings.Where(x => x.PileNo == pileNo).ToList();
        }

        var result = new DualSourceInsightDto
        {
            GeneratedAt = DateTime.Now,
            From = start,
            To = end
        };

        var knownPiles = piles.Select(x => x.PileNo)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var meterOnlyPiles = readings.Select(x => x.PileNo)
            .Where(x => !knownPiles.Contains(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // 异常剔除比例、未匹配堆号都直接展示——这就是"结果看着没问题"最容易骗人的地方。
        result.Health = new DualSourceHealthDto
        {
            MeterReadingCount = readings.Count,
            AbnormalReadingCount = readings.Count(x => x.QualityFlag == MeterQualityFlag.Abnormal),
            UnmatchedPileNos = meterOnlyPiles,
            BeltIntervalMinutes = BeltIntervalMinutes,
            CalibrationIntervalMinutes = CalibrationIntervalMinutes,
            CalibrationResultDelayMinutes = CalibrationResultDelayMinutes
        };

        var baselineLookbackStart = start.AddDays(-30);
        var requestedPiles = string.IsNullOrWhiteSpace(pileNo)
            ? piles.Select(x => x.PileNo).Concat(meterOnlyPiles).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : piles.Select(x => x.PileNo).Concat(meterOnlyPiles).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        foreach (var pileIdentifier in requestedPiles)
        {
            var pile = piles.FirstOrDefault(x =>
                string.Equals(x.PileNo, pileIdentifier, StringComparison.OrdinalIgnoreCase));

            var calibs = (await _calibrationRepository.GetByPeriodAsync(
                    baselineLookbackStart, end, pileIdentifier, cancellationToken))
                .OrderBy(x => x.CreatedAt)
                .ToList();

            var calibViews = calibs.Select(ToCalibView).ToList();

            // 基线：窗口开始前最近一次标定。若窗口内才第一次标定，则明确标注"窗口内首次标定为基线"。
            var baseline = calibViews.LastOrDefault(x => x.AtLocal <= start);
            var baselineNote = string.Empty;
            if (baseline is null && calibViews.Count > 0)
            {
                baseline = calibViews[0];
                baselineNote = "窗口内无更早标定，以窗口内首次标定为基线";
            }

            var latest = calibViews.LastOrDefault(x => x.AtLocal <= end);
            var pileReadings = readings
                .Where(x => string.Equals(x.PileNo, pileIdentifier, StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.ReadingAt)
                .ToList();
            var effective = pileReadings
                .Where(x => x.QualityFlag != MeterQualityFlag.Abnormal)
                .OrderBy(x => x.ReadingAt)
                .ToList();

            var item = new DualSourcePileDto
            {
                PileNo = pileIdentifier,
                PileType = pile?.PileType,
                IsKnownPile = pile is not null,
                Baseline = baseline,
                LatestCalibration = latest,
                ReadingCount = effective.Count,
                AbnormalReadingCount = pileReadings.Count - effective.Count,
                ActualSource = latest is not null ? "窗口内最新标定吨位" : "料堆台账当前吨位（非窗口内新标定）"
            };

            var points = new List<DualSourcePointDto>();
            if (baseline is not null)
            {
                points.Add(new DualSourcePointDto
                {
                    At = baseline.AtLocal,
                    Kind = "calibration",
                    CalibrationQty = baseline.Tonnage,
                    Density = baseline.Density,
                    PredictedQty = baseline.Tonnage
                });
            }

            points.AddRange(calibViews
                .Where(x => x.AtLocal >= start && x.AtLocal <= end)
                .Select(x => new DualSourcePointDto
                {
                    At = x.AtLocal,
                    Kind = "calibration",
                    CalibrationQty = x.Tonnage,
                    Density = x.Density
                }));

            // 增量口径：优先用第三方直接上传的 delta_qty；没有时才用相邻 net_qty 差分。
            // runningByScale 按秤维护上一条净库存，跨标定段连续，保证"逐段累加"与"整窗累计"一致。
            var explicitDelta = effective.Any(x => x.DeltaQty.HasValue);
            var runningByScale = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var deltas = new List<(MeterStock Reading, decimal Delta)>();
            var cumulative = 0m;
            foreach (var reading in effective)
            {
                decimal delta;
                if (explicitDelta)
                {
                    delta = reading.DeltaQty ?? 0m;
                }
                else if (runningByScale.TryGetValue(reading.ScaleNo, out var previous))
                {
                    delta = reading.NetQty - previous;
                    runningByScale[reading.ScaleNo] = reading.NetQty;
                }
                else
                {
                    // 该秤第一次读数，只作为差分起点，不产生增量。
                    delta = 0m;
                    runningByScale[reading.ScaleNo] = reading.NetQty;
                }

                cumulative += delta;
                deltas.Add((reading, delta));
                points.Add(new DualSourcePointDto
                {
                    At = reading.ReadingAt,
                    Kind = "meter",
                    Delta = delta,
                    PredictedQty = baseline is null ? null : baseline.Tonnage + cumulative
                });
            }

            item.CumulativeDelta = cumulative;

            // 逐轮标定核对：每来一次标定，就用"上一轮标定吨位 + 两轮之间的皮带秤增量"核一次。
            item.Checks = new List<DualSourceCheckDto>();
            for (var i = 1; i < calibViews.Count; i++)
            {
                var previousCalib = calibViews[i - 1];
                var currentCalib = calibViews[i];
                if (currentCalib.AtLocal < start)
                {
                    continue;
                }

                var segment = deltas
                    .Where(x => x.Reading.ReadingAt > previousCalib.AtLocal
                                && x.Reading.ReadingAt <= currentCalib.AtLocal)
                    .ToList();
                var segmentDelta = segment.Sum(x => x.Delta);

                // 5 分钟一条、1 小时一轮，正常每段 12 条；段长不足一小时（首次/末次）按比例折算。
                var segmentMinutes = (currentCalib.AtLocal - previousCalib.AtLocal).TotalMinutes;
                var expectedReadings = (int)Math.Round(
                    Math.Max(0d, segmentMinutes) / BeltIntervalMinutes,
                    MidpointRounding.AwayFromZero);

                var check = new DualSourceCheckDto
                {
                    BaselineAt = previousCalib.AtLocal,
                    BaselineTonnage = previousCalib.Tonnage,
                    CalibrationAt = currentCalib.AtLocal,
                    ResultAt = currentCalib.ResultAtLocal,
                    ScanAtTrusted = currentCalib.ScanAtTrusted,
                    VersionNo = currentCalib.VersionNo,
                    Volume = currentCalib.Volume,
                    Density = currentCalib.Density,
                    DeltaQty = segmentDelta,
                    ReadingCount = segment.Count,
                    ExpectedReadingCount = expectedReadings,
                    ReadingGap = expectedReadings > 0 && segment.Count < expectedReadings / 2,
                    AbnormalReadingCount = pileReadings.Count(x =>
                        x.QualityFlag == MeterQualityFlag.Abnormal
                        && x.ReadingAt > previousCalib.AtLocal
                        && x.ReadingAt <= currentCalib.AtLocal),
                    PredictedQty = previousCalib.Tonnage + segmentDelta,
                    ActualQty = currentCalib.Tonnage
                };
                check.DiffQty = check.ActualQty - check.PredictedQty;
                check.DiffRate = check.PredictedQty != 0m
                    ? check.DiffQty / check.PredictedQty * 100m
                    : null;
                var notes = new List<string>();
                if (segment.Count == 0)
                {
                    notes.Add("两次标定之间无皮带秤读数");
                }
                else if (check.ReadingGap)
                {
                    notes.Add($"皮带秤读数仅 {segment.Count}/{expectedReadings} 条，可能有上报缺口");
                }

                if (!currentCalib.ScanAtTrusted)
                {
                    notes.Add("人工标定无批次号，采样时刻按入库时间回退 10 分钟估算");
                }

                check.Note = string.Join("；", notes);

                item.Checks.Add(check);
                if (item.Checks.Count >= 24)
                {
                    break;
                }
            }

            // 核对值：优先下一轮标定；没有新标定时退回台账当前吨位，但状态必须标注。
            // 用标定时刻判断是否为"新标定"，不能只比 Id（内存/测试场景 Id 可能都为 0）。
            var hasNewerCalibration = latest is not null && baseline is not null
                                      && latest.AtLocal > baseline.AtLocal;
            if (latest is not null && hasNewerCalibration)
            {
                item.ActualQty = latest.Tonnage;
            }
            else if (pile is not null)
            {
                item.ActualQty = pile.Tonnage;
            }

            if (baseline is not null)
            {
                item.PredictedQty = baseline.Tonnage + item.CumulativeDelta;
            }

            if (item.PredictedQty.HasValue && item.ActualQty.HasValue)
            {
                item.DiffQty = item.ActualQty.Value - item.PredictedQty.Value;
                item.DiffRate = item.PredictedQty.Value != 0m
                    ? item.DiffQty.Value / item.PredictedQty.Value * 100m
                    : null;
            }

            if (!item.IsKnownPile)
            {
                item.Status = "未匹配台账";
                item.Note = "皮带秤堆号在 stockpile 中不存在，无法与标定对齐；请核对设备映射。";
            }
            else if (baseline is null)
            {
                item.Status = "缺少基线标定";
                item.Note = "窗口前 30 天内没有标定记录，无法建立推算基线。";
            }
            else if (effective.Count == 0)
            {
                item.Status = "无有效皮带秤读数";
                item.Note = "窗口内有效读数为空，不能做增量积分。";
            }
            else
            {
                item.Status = item.AbnormalReadingCount > 0 ? "含异常剔除" : "已核对";
                item.Note = baselineNote;
                if (!hasNewerCalibration)
                {
                    item.Note = string.IsNullOrEmpty(item.Note)
                        ? "窗口内无新一轮标定，核对值取台账当前吨位，仅供参考。"
                        : item.Note + "；核对值取台账当前吨位，仅供参考。";
                }
            }

            item.Points = points.OrderBy(x => x.At).ToList();
            result.Piles.Add(item);
        }

        result.Health.CalibrationCountInWindow = result.Piles
            .SelectMany(x => x.Points)
            .Count(x => x.Kind == "calibration" && x.At >= start && x.At <= end);
        var lastCalibrations = result.Piles
            .Where(x => x.LatestCalibration is not null)
            .Select(x => x.LatestCalibration!)
            .ToList();
        // 有可信批次号的按扫描时刻，否则退回回推时刻——都要能提示"标定是不是该来了"。
        var trusted = lastCalibrations.Where(x => x.ScanAtTrusted).Select(x => x.AtLocal).ToList();
        result.Health.LastCalibrationAtLocal = trusted.Count > 0
            ? trusted.Max()
            : lastCalibrations.Select(x => x.AtLocal).OrderByDescending(x => x).FirstOrDefault();

        var failedTasks = await _taskRepository.GetRecentFailuresAsync(
            DateTime.Now.AddDays(-1), 5, cancellationToken);
        result.Health.RecentCalibTaskErrors = failedTasks
            .Where(x => !string.IsNullOrWhiteSpace(x.LastError))
            .Select(x => $"{x.BatchNo}: {x.LastError}")
            .ToList();

        result.Health.TimingNote =
            $"皮带秤每 {BeltIntervalMinutes} 分钟一条；标定每 {CalibrationIntervalMinutes} 分钟扫描一次，" +
            $"约 {CalibrationResultDelayMinutes} 分钟后出结果。核对分段按【扫描时刻】切分，" +
            "本轮核对值 = 上一轮扫描时刻到本轮扫描时刻之间的皮带秤增量累计。";
        result.Health.Message = BuildHealthMessage(result.Health);
        _logger.LogInformation(
            "双源核对完成：窗口 {From:yyyy-MM-dd HH:mm} ~ {To:yyyy-MM-dd HH:mm}，堆 {Piles}，读数 {Readings}，异常 {Abnormal}。",
            start, end, result.Piles.Count, result.Health.MeterReadingCount, result.Health.AbnormalReadingCount);

        return result;
    }

    private static string BuildHealthMessage(DualSourceHealthDto health)
    {
        var messages = new List<string>();
        if (health.CalibrationCountInWindow == 0)
        {
            messages.Add("窗口内无新增标定");
        }
        if (health.MeterReadingCount == 0)
        {
            messages.Add("窗口内无皮带秤读数");
        }
        if (health.AbnormalReadingCount > 0)
        {
            messages.Add($"{health.AbnormalReadingCount} 条皮带秤读数被异常剔除");
        }
        if (health.UnmatchedPileNos.Count > 0)
        {
            messages.Add($"{health.UnmatchedPileNos.Count} 个堆号不在料堆台账");
        }
        if (health.RecentCalibTaskErrors.Count > 0)
        {
            messages.Add("标定定时任务最近失败");
        }
        if (health.LastCalibrationAtLocal.HasValue
            && (DateTime.Now - health.LastCalibrationAtLocal.Value) > TimeSpan.FromMinutes(70))
        {
            messages.Add("最新标定已超过 1 小时未更新");
        }

        return messages.Count == 0 ? "双源数据齐备" : string.Join("；", messages);
    }

    private static DualSourceCalibrationDto ToCalibView(CalibrationRecord record)
    {
        // created_at 已统一为本地北京时间，无需再转时区。
        var resultAt = record.CreatedAt;
        var (scanAt, trusted) = ParseScanAt(record.ScanNo, resultAt);
        return new DualSourceCalibrationDto
        {
            Id = record.Id,
            VersionNo = record.VersionNo,
            AtLocal = scanAt,
            ResultAtLocal = resultAt,
            ScanAtTrusted = trusted,
            Volume = record.Volume,
            Tonnage = record.Tonnage,
            Density = record.Volume > 0m ? record.Tonnage / record.Volume : null
        };
    }

    /// <summary>
    /// 从标定批次号解析扫描时刻。支持的格式（均视为可信，因为批号里带的是设备实际采集时刻）：
    /// <list type="bullet">
    ///   <item>SCANyyyyMMddHHmmss:第三方批次号（约定格式）</item>
    ///   <item>Calibration_yyyyMMddHHmmss（第三方当前实际上报格式）</item>
    /// </list>
    /// 人工标定没有这些前缀，只能把入库时刻回退 10 分钟近似，并明确标记为不可信。
    /// </summary>
    private static (DateTime ScanAt, bool Trusted) ParseScanAt(string? scanNo, DateTime resultAt)
    {
        if (!string.IsNullOrWhiteSpace(scanNo))
        {
            var prefix = scanNo.Split(':', 2)[0];
            ReadOnlySpan<char> digits = default;

            // 约定格式：SCANyyyyMMddHHmmss[:批次号]
            if (prefix.Length == 18 && prefix.StartsWith("SCAN", StringComparison.OrdinalIgnoreCase))
            {
                digits = prefix.AsSpan(4);
            }
            // 第三方实际格式：Calibration_yyyyMMddHHmmss / PileStock_yyyyMMddHHmmss
            // 下划线后固定 14 位日期时间，用下划线位置切分，不依赖前缀长度。
            else
            {
                var sep = prefix.IndexOf('_');
                if (sep >= 0 && sep + 1 + 14 == prefix.Length)
                {
                    digits = prefix.AsSpan(sep + 1);
                }
            }

            if (!digits.IsEmpty
                && digits.Length == 14
                && DateTime.TryParseExact(
                    digits, "yyyyMMddHHmmss",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var parsed))
            {
                return (DateTime.SpecifyKind(parsed, DateTimeKind.Local), true);
            }
        }

        return (resultAt.AddMinutes(-CalibrationResultDelayMinutes), false);
    }
}
