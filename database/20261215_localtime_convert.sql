-- ============================================================
-- 系统时间字段 UTC -> 北京时间(UTC+8) 一次性转换脚本 (2026-12-15)
-- ============================================================
-- 背景：系统生成的审计/动作时间字段(CreatedAt/UpdatedAt等)原先由 DateTime.UtcNow
--       写入，存的是 UTC；已改为 DateTime.Now 写入本地北京时间。本脚本把库中
--       历史遗留的 UTC 系统时间统一 +8 小时，与新口径一致。
--
-- 范围：只转"系统生成"的时间字段。以下字段【不转】（第三方/业务时间，本就是北京时间或业务日期）：
--   - meter_stock.reading_at / stat_date（第三方传）
--   - work_plan.source_updated_at / plan_date（第三方源数据）
--   - inventory_compare.stat_date（业务日期）
--
-- 幂等：用 _migration_log 表记录，重复执行不会重复 +8。
-- 执行前请先 mysqldump 备份！
-- ============================================================

CREATE TABLE IF NOT EXISTS `_migration_log` (
  `name` varchar(128) NOT NULL PRIMARY KEY,
  `executed_at` datetime(3) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- 用受控标记：仅当未执行过才真正跑转换（重复执行直接跳过，不会重复 +8）
DROP PROCEDURE IF EXISTS sp_convert_localtime;
DELIMITER //
CREATE PROCEDURE sp_convert_localtime()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `_migration_log` WHERE name='localtime_convert_20261215_done') THEN

        UPDATE `calib_record` SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR) WHERE created_at IS NOT NULL;
        UPDATE `meter_stock`  SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR) WHERE created_at IS NOT NULL;
        UPDATE `stockpile`    SET updated_at = DATE_ADD(updated_at, INTERVAL 8 HOUR) WHERE updated_at IS NOT NULL;
        UPDATE `mix_check`    SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR) WHERE created_at IS NOT NULL;

        UPDATE `work_order`
           SET issued_at       = CASE WHEN issued_at IS NOT NULL THEN DATE_ADD(issued_at, INTERVAL 8 HOUR) END,
               finished_at     = CASE WHEN finished_at IS NOT NULL THEN DATE_ADD(finished_at, INTERVAL 8 HOUR) END,
               paired_calib_at = CASE WHEN paired_calib_at IS NOT NULL THEN DATE_ADD(paired_calib_at, INTERVAL 8 HOUR) END;

        UPDATE `sys_user`
           SET created_at    = DATE_ADD(created_at, INTERVAL 8 HOUR),
               last_login_at = CASE WHEN last_login_at IS NOT NULL THEN DATE_ADD(last_login_at, INTERVAL 8 HOUR) END;
        -- locked_until 不转：账号锁定截止是登录失败时按 DateTime.Now+分钟 动态算的，
        -- 库内残留值无业务意义，转它反而可能误触发解锁判断。

        UPDATE `inventory_compare` SET handled_at = CASE WHEN handled_at IS NOT NULL THEN DATE_ADD(handled_at, INTERVAL 8 HOUR) END;
        UPDATE `pile_advice`  SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR), decided_at = CASE WHEN decided_at IS NOT NULL THEN DATE_ADD(decided_at, INTERVAL 8 HOUR) END;
        UPDATE `tuning_record` SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR);
        UPDATE `calib_anomaly` SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR), recheck_at = CASE WHEN recheck_at IS NOT NULL THEN DATE_ADD(recheck_at, INTERVAL 8 HOUR) END;
        UPDATE `param_template` SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR);
        UPDATE `work_plan` SET created_at = DATE_ADD(created_at, INTERVAL 8 HOUR); -- source_updated_at 不转

        UPDATE `scanner_calib_task`
           SET trigger_at = CASE WHEN trigger_at IS NOT NULL THEN DATE_ADD(trigger_at, INTERVAL 8 HOUR) END,
               fetch_at   = CASE WHEN fetch_at IS NOT NULL THEN DATE_ADD(fetch_at, INTERVAL 8 HOUR) END,
               created_at = DATE_ADD(created_at, INTERVAL 8 HOUR),
               updated_at = DATE_ADD(updated_at, INTERVAL 8 HOUR);

        UPDATE `shift_handover` SET confirmed_at = CASE WHEN confirmed_at IS NOT NULL THEN DATE_ADD(confirmed_at, INTERVAL 8 HOUR) END;

        INSERT INTO `_migration_log`(name, executed_at) VALUES('localtime_convert_20261215_done', NOW());
    END IF;
END //
DELIMITER ;
CALL sp_convert_localtime();
DROP PROCEDURE sp_convert_localtime;

-- 校验：执行后 sys_user.created_at 等应接近真实北京时间日期
SELECT '转换完成' AS result,
       (SELECT MAX(created_at) FROM calib_record) AS calib_max_created,
       (SELECT MAX(last_login_at) FROM sys_user) AS user_max_login,
       NOW() AS db_now;
