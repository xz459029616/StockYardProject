-- ============================================================
-- 皮带秤「增量上传」字段补全 + 双源核对说明
-- ------------------------------------------------------------
-- 背景：第三方现在按定时方式调用 POST /api/meter/compare/batch 上传皮带秤数据。
--       上传内容既有「仓料余量 - 实时减少量」这类存量快照，
--       也有「某一时刻多了多少料 / 少了多少料」这类区间增量。
--       原 meter_stock 只能表达存量快照（net_qty = stock_balance - realtime_reduce），
--       增量没有落库位置，导致只能按库存对库存，无法做「标定基线 + 增量积分」核对。
--
-- 本脚本只新增一列 delta_qty（可空），可重复执行，不改动已有数据：
--   delta_qty > 0 表示本区间入料，< 0 表示本区间出料；
--   delta_qty 为 NULL 时按原来的 net_qty 差分推算增量（兼容历史数据）。
-- ============================================================

USE stockyard_ledger;
SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS sp_stockyard_add_meter_delta;
DELIMITER //
CREATE PROCEDURE sp_stockyard_add_meter_delta()
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = 'stockyard_ledger'
          AND TABLE_NAME = 'meter_stock'
          AND COLUMN_NAME = 'delta_qty'
    ) THEN
        ALTER TABLE `meter_stock`
            ADD COLUMN `delta_qty` decimal(18,3) NULL DEFAULT NULL
            COMMENT '本区间净增减量 t（+入料/-出料）；为空时由 net_qty 差分推算'
            AFTER `net_qty`;
    END IF;
END//
DELIMITER ;

CALL sp_stockyard_add_meter_delta();
DROP PROCEDURE IF EXISTS sp_stockyard_add_meter_delta;

-- 核对口径说明（供联调时人工执行）：
--   基线：基线时刻前最近一条标定 calib_record.tonnage；
--   增量：基线时刻到核对时刻之间 meter_stock.delta_qty 之和（剔除 quality_flag=1）；
--   推算库存 = 基线吨位 + 增量累计；
--   核对库存 = 下一轮（或窗口内最新）标定吨位；
--   偏差率 = (核对库存 - 推算库存) / 推算库存 × 100%。
SELECT COUNT(*) AS meter_rows,
       SUM(delta_qty IS NOT NULL) AS delta_rows,
       SUM(quality_flag = 1) AS abnormal_rows
FROM meter_stock;
