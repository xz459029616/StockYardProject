SET NAMES utf8mb4;
-- ============================================================
-- 第二张对比源表：计量秤实时库存表（meter_stock）
-- ------------------------------------------------------------
-- 对应任务：S1.31 计量秤实时入库；S1.5 双库对比的"计量库存"一路
-- 对应前期准备：P5（计量秤接口协议与采集频率）、P3（统计时点对齐）
-- 对应风险：R11/R12/REQ-044（皮带计量分段不可靠、异常批次不参与统计）
--
-- 设计要点（为什么要单独建这张表，而不是复用 calib_record / inventory_compare）：
--   1) calib_record 是 3D 扫描仪的标定流水，提供双库对比的 scan_qty（扫描库存）；
--   2) inventory_compare 是对比"结果表 / 偏差台账"，不是数据源；
--   3) 计量秤是独立设备、实时采集（P5），语义与扫描仪完全不同，必须独立落库，
--      否则统计时点无法对齐（R12）、异常批次无法剔除（R11）。
--
-- 净库存口径（对齐 S1.31）：net_qty = stock_balance - realtime_reduce
--   即"仓料余量 - 当前实时减少的料"，作为双库对比的 meter_qty。
--
-- 幂等执行：CREATE TABLE IF NOT EXISTS + INSERT IGNORE（唯一键 uk_meter_reading 兜底），
--           可重复运行，不会破坏已有数据。
-- ============================================================

USE stockyard_ledger;

CREATE TABLE IF NOT EXISTS `meter_stock` (
    `id`              bigint NOT NULL AUTO_INCREMENT,
    `pile_no`         varchar(64) CHARACTER SET utf8mb4 NOT NULL COMMENT '堆号，与 calib_record/stockpile 对齐',
    `scale_no`        varchar(64) CHARACTER SET utf8mb4 NOT NULL COMMENT '计量秤设备编号（P5 多设备区分）',
    `stat_date`       date NOT NULL COMMENT '统计日期，与 inventory_compare.stat_date 对齐（P3 时点）',
    `reading_at`      datetime(3) NOT NULL COMMENT '采集时刻（交接班时点，P3）',
    `stock_balance`   decimal(18,3) NOT NULL DEFAULT 0 COMMENT '仓料余量 t（计量秤原始读数）',
    `realtime_reduce` decimal(18,3) NOT NULL DEFAULT 0 COMMENT '当前实时减少量 t',
    `net_qty`         decimal(18,3) NOT NULL DEFAULT 0 COMMENT '净库存 t = 仓料余量 - 实时减少量，即对比用 meter_qty',
    `batch_no`        varchar(64) CHARACTER SET utf8mb4 NULL COMMENT '关联作业批次号（皮带分段/防混料溯源，R11）',
    `source`          varchar(32) CHARACTER SET utf8mb4 NOT NULL DEFAULT 'Interface' COMMENT '数据来源：Interface/Opc/Manual/Compensated（P5 协议标识）',
    `quality_flag`    int NOT NULL DEFAULT 0 COMMENT '质量标记：0正常 1异常剔除 2断电补偿已确认 3人工补录；对比只取0/2',
    `created_at`      datetime(3) NOT NULL COMMENT '入库时间（UTC）',
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_meter_reading` (`pile_no`, `scale_no`, `reading_at`),
    KEY `idx_meter_pile_date` (`pile_no`, `stat_date`),
    KEY `idx_meter_stat_quality` (`stat_date`, `quality_flag`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='计量秤实时库存（双库对比第二路数据源，只增不改）';

-- ============================================================
-- 示例数据（覆盖正常 / 警告 / 严重 / 异常剔除 / 人工补录）
-- 说明：
--   * net_qty 严格等于 stock_balance - realtime_reduce；
--   * reading_at 落在交接班时点（P3 建议：08:00 / 16:00 / 00:00）；
--   * scan_qty 取 stockpile.tonnage（3D 扫描仪标定吨位），双库对比时按 pile_no+stat_date 对齐；
--   * quality_flag=1（异常剔除）的记录不参与对比——落实 R11"异常批次不参与统计"。
-- 期望对比结果（diff_rate = (scan-meter)/meter*100，代码以百分比为准）：
--   A-01 正常   scan 18760.250 / meter 18820.100 → -0.32%
--   A-02 警告   scan 15000.000 / meter 14300.000 → +4.90%
--   A-03 严重   scan 20000.000 / meter 18500.000 → +8.11%
--   A-04 异常记录 quality=1，不参与；A-05 人工补录 quality=3，参与并留痕
-- ============================================================
INSERT IGNORE INTO `meter_stock`
    (`pile_no`, `scale_no`, `stat_date`, `reading_at`, `stock_balance`, `realtime_reduce`, `net_qty`, `batch_no`, `source`, `quality_flag`, `created_at`)
VALUES
    ('A-01', 'SCALE-01', '2026-10-21', '2026-10-21 08:00:00.000', 19000.000, 179.900, 18820.100, 'B20261021-01', 'Interface', 0, '2026-10-21 08:00:01.000'),
    ('A-01', 'SCALE-01', '2026-10-21', '2026-10-21 16:00:00.000', 18950.000, 129.900, 18820.100, 'B20261021-01', 'Interface', 0, '2026-10-21 16:00:01.000'),
    ('A-02', 'SCALE-02', '2026-10-21', '2026-10-21 08:00:00.000', 15200.000, 900.000, 14300.000, 'B20261021-02', 'Interface', 0, '2026-10-21 08:00:01.000'),
    ('A-03', 'SCALE-03', '2026-10-21', '2026-10-21 08:00:00.000', 20000.000, 1500.000, 18500.000, 'B20261021-03', 'Interface', 0, '2026-10-21 08:00:01.000'),
    ('A-04', 'SCALE-04', '2026-10-21', '2026-10-21 08:00:00.000', 17600.000, 800.000, 16800.000, 'B20261021-04', 'Interface', 1, '2026-10-21 08:00:01.000'),
    ('A-05', 'SCALE-05', '2026-10-21', '2026-10-21 08:00:00.000', 12100.000, 350.000, 11750.000, 'B20261021-05', 'Manual',    3, '2026-10-21 09:12:00.000');
