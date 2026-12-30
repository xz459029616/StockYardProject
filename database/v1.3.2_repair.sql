-- ============================================================
-- v1.3.2 现场库修复脚本（幂等，可重复执行）
-- 背景：现场库由旧版本手工建表，存在两处结构缺失，导致 /api/calibration
--       上报返回业务码 50001（HTTP 仍是 200）：
--       1) calib_record / work_order 等 7 张表的 id 主键没有 AUTO_INCREMENT
--          -> EF 插入报 "Field 'id' doesn't have a default value"
--       2) work_order 缺少 20261102021702_AddWorkOrderPairingMetrics 的 6 个指标列
--          -> 后台任务与配对服务报 "Unknown column 'w.deviation_cause'"
-- 本脚本与 database/deploy.sql 中的定义保持一致，执行前建议先 mysqldump 备份。
-- ============================================================

-- ---------- 1) 补齐业务表 id 自增 ----------
DROP PROCEDURE IF EXISTS sp_fix_auto_increment;
DELIMITER //
CREATE PROCEDURE sp_fix_auto_increment()
BEGIN
    DECLARE done INT DEFAULT 0;
    DECLARE tbl VARCHAR(64);
    DECLARE cur CURSOR FOR
        SELECT TABLE_NAME
        FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND COLUMN_NAME = 'id'
          AND COLUMN_KEY = 'PRI'
          AND EXTRA NOT LIKE '%auto_increment%'
          AND TABLE_NAME NOT LIKE '%bak%';
    DECLARE CONTINUE HANDLER FOR NOT FOUND SET done = 1;

    OPEN cur;
    read_loop: LOOP
        FETCH cur INTO tbl;
        IF done = 1 THEN LEAVE read_loop; END IF;
        SET @ddl = CONCAT('ALTER TABLE `', tbl, '` MODIFY COLUMN `id` BIGINT NOT NULL AUTO_INCREMENT');
        PREPARE stmt FROM @ddl;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
    END LOOP;
    CLOSE cur;
END //
DELIMITER ;
CALL sp_fix_auto_increment();
DROP PROCEDURE sp_fix_auto_increment;

-- ---------- 2) 补齐 work_order 配对指标列与索引 ----------
DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'work_order' AND COLUMN_NAME = 'deviation_rate') THEN

        ALTER TABLE `work_order`
            ADD COLUMN `deviation_rate` decimal(9,3) NULL COMMENT '偏差率%（标定增量配对后回填）' AFTER `finished_at`,
            ADD COLUMN `response_minutes` int NULL COMMENT '响应时间分钟（完成时间-下发时间）' AFTER `deviation_rate`,
            ADD COLUMN `supershoot_ratio` decimal(9,5) NULL COMMENT '超调幅度（正值超调负值欠量）' AFTER `response_minutes`,
            ADD COLUMN `deviation_cause` int NULL COMMENT '偏差原因：0参数错 1传感器抖动 2提前离场 3形态异常 4待定' AFTER `supershoot_ratio`,
            ADD COLUMN `paired_calib_ver` varchar(64) NULL COMMENT '配对到的标定版本号（用于追溯实际量来源）' AFTER `deviation_cause`,
            ADD COLUMN `paired_calib_at` datetime(3) NULL COMMENT '配对到的标定时间' AFTER `paired_calib_ver`;

    END IF;

    IF NOT EXISTS(SELECT 1 FROM information_schema.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'work_order' AND INDEX_NAME = 'idx_work_order_pairing') THEN

        CREATE INDEX `idx_work_order_pairing` ON `work_order` (`pile_no`, `status`, `issued_at`);

    END IF;

    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261102021702_AddWorkOrderPairingMetrics') THEN

        INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
        VALUES ('20261102021702_AddWorkOrderPairingMetrics', '8.0.10');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;
