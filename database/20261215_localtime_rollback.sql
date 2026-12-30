-- ============================================================
-- 回滚脚本：把 20261215_localtime_convert.sql 的转换撤销（所有系统时间 -8 小时）
-- 仅在确认转换有误时执行；执行前同样建议备份。
-- 注意：执行本脚本后，_migration_log 里的完成标记也会清除，便于重新转换。
-- ============================================================

UPDATE `calib_record` SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR) WHERE created_at IS NOT NULL;
UPDATE `meter_stock`  SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR) WHERE created_at IS NOT NULL;
UPDATE `stockpile`    SET updated_at = DATE_SUB(updated_at, INTERVAL 8 HOUR) WHERE updated_at IS NOT NULL;
UPDATE `mix_check`    SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR) WHERE created_at IS NOT NULL;

UPDATE `work_order`
   SET issued_at       = CASE WHEN issued_at IS NOT NULL THEN DATE_SUB(issued_at, INTERVAL 8 HOUR) END,
       finished_at     = CASE WHEN finished_at IS NOT NULL THEN DATE_SUB(finished_at, INTERVAL 8 HOUR) END,
       paired_calib_at = CASE WHEN paired_calib_at IS NOT NULL THEN DATE_SUB(paired_calib_at, INTERVAL 8 HOUR) END;

UPDATE `sys_user`
   SET created_at    = DATE_SUB(created_at, INTERVAL 8 HOUR),
       last_login_at = CASE WHEN last_login_at IS NOT NULL THEN DATE_SUB(last_login_at, INTERVAL 8 HOUR) END;

UPDATE `inventory_compare` SET handled_at = CASE WHEN handled_at IS NOT NULL THEN DATE_SUB(handled_at, INTERVAL 8 HOUR) END;
UPDATE `pile_advice`  SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR), decided_at = CASE WHEN decided_at IS NOT NULL THEN DATE_SUB(decided_at, INTERVAL 8 HOUR) END;
UPDATE `tuning_record` SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR);
UPDATE `calib_anomaly` SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR), recheck_at = CASE WHEN recheck_at IS NOT NULL THEN DATE_SUB(recheck_at, INTERVAL 8 HOUR) END;
UPDATE `param_template` SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR);
UPDATE `work_plan` SET created_at = DATE_SUB(created_at, INTERVAL 8 HOUR);

UPDATE `scanner_calib_task`
   SET trigger_at = CASE WHEN trigger_at IS NOT NULL THEN DATE_SUB(trigger_at, INTERVAL 8 HOUR) END,
       fetch_at   = CASE WHEN fetch_at IS NOT NULL THEN DATE_SUB(fetch_at, INTERVAL 8 HOUR) END,
       created_at = DATE_SUB(created_at, INTERVAL 8 HOUR),
       updated_at = DATE_SUB(updated_at, INTERVAL 8 HOUR);

UPDATE `shift_handover` SET confirmed_at = CASE WHEN confirmed_at IS NOT NULL THEN DATE_SUB(confirmed_at, INTERVAL 8 HOUR) END;

DELETE FROM `_migration_log` WHERE name='localtime_convert_20261215_done';
SELECT '回滚完成' AS result;
