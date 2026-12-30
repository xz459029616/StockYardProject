-- ============================================================
-- 防混料豁免「独立审批人」字段补全（V3）
-- ------------------------------------------------------------
-- 背景：豁免（跳批放行）属高风险操作。原表只有 waived_by（操作人），
--       一个人即可自己申请、自己放行，留痕再完整也只是"自己给自己签字"。
--       V3 要求审批人与操作人分离，故新增 approved_by 列。
--
-- 本脚本只新增一列（可空），可重复执行，不改动已有数据：
--   历史记录的 approved_by 为 NULL，表示旧流程无独立审批；
--   新流程由服务端校验 approved_by 必填且与 waived_by 不同。
-- ============================================================

USE stockyard_ledger;
SET NAMES utf8mb4;

DROP PROCEDURE IF EXISTS sp_stockyard_add_mix_approval;
DELIMITER //
CREATE PROCEDURE sp_stockyard_add_mix_approval()
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = 'stockyard_ledger'
          AND TABLE_NAME = 'mix_check'
          AND COLUMN_NAME = 'approved_by'
    ) THEN
        ALTER TABLE `mix_check`
            ADD COLUMN `approved_by` varchar(64) CHARACTER SET utf8mb4 NULL
            COMMENT '独立审批人（与操作人不同），V3 起豁免必填'
            AFTER `waived_reason`;
    END IF;
END //
DELIMITER ;
CALL sp_stockyard_add_mix_approval();
DROP PROCEDURE sp_stockyard_add_mix_approval;
