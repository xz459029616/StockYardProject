SET NAMES utf8mb4;
CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    ALTER DATABASE CHARACTER SET utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `calib_record` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `pile_no` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `version_no` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
        `volume` decimal(18,3) NOT NULL,
        `tonnage` decimal(18,3) NOT NULL,
        `boundary_json` longtext CHARACTER SET utf8mb4 NULL,
        `operator_id` varchar(64) CHARACTER SET utf8mb4 NULL,
        `scan_no` varchar(64) CHARACTER SET utf8mb4 NULL,
        `recheck_flag` tinyint(1) NOT NULL,
        `created_at` datetime(3) NOT NULL,
        CONSTRAINT `PK_calib_record` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `inventory_compare` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `pile_no` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `stat_date` date NOT NULL,
        `scan_qty` decimal(18,3) NOT NULL,
        `meter_qty` decimal(18,3) NOT NULL,
        `diff_qty` decimal(18,3) NOT NULL,
        `diff_rate` decimal(10,4) NOT NULL,
        `level` int NOT NULL,
        `cause_type` int NULL,
        `cause_note` varchar(512) CHARACTER SET utf8mb4 NULL,
        `trend_flag` tinyint(1) NOT NULL,
        `handled_by` varchar(64) CHARACTER SET utf8mb4 NULL,
        `handled_at` datetime(3) NULL,
        CONSTRAINT `PK_inventory_compare` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `mix_check` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `batch_no` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `hopper_weight` decimal(18,3) NOT NULL,
        `belt_qty` decimal(18,3) NOT NULL,
        `residue_qty` decimal(18,3) NOT NULL,
        `action` int NOT NULL,
        `waived_by` varchar(64) CHARACTER SET utf8mb4 NULL,
        `waived_reason` varchar(512) CHARACTER SET utf8mb4 NULL,
        `approved_by` varchar(64) CHARACTER SET utf8mb4 NULL COMMENT '独立审批人（与操作人不同），V3 起豁免必填',
        `created_at` datetime(3) NOT NULL,
        CONSTRAINT `PK_mix_check` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `param_template` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `template_name` varchar(128) CHARACTER SET utf8mb4 NOT NULL,
        `pile_no` varchar(64) CHARACTER SET utf8mb4 NULL,
        `order_type` int NOT NULL,
        `params_json` longtext CHARACTER SET utf8mb4 NULL,
        `created_by` varchar(64) CHARACTER SET utf8mb4 NULL,
        `created_at` datetime(3) NOT NULL,
        CONSTRAINT `PK_param_template` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `shift_handover` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `shift_from` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
        `shift_to` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
        `handover_by` varchar(64) CHARACTER SET utf8mb4 NULL,
        `receiver_by` varchar(64) CHARACTER SET utf8mb4 NULL,
        `pending_items_json` longtext CHARACTER SET utf8mb4 NULL,
        `notes` varchar(1024) CHARACTER SET utf8mb4 NULL,
        `confirmed_at` datetime(3) NULL,
        CONSTRAINT `PK_shift_handover` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `stockpile` (
        `pile_no` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `pile_type` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `volume` decimal(18,3) NOT NULL,
        `tonnage` decimal(18,3) NOT NULL,
        `calib_ver` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
        `cloud_path` varchar(512) CHARACTER SET utf8mb4 NULL,
        `updated_at` datetime(3) NOT NULL,
        CONSTRAINT `PK_stockpile` PRIMARY KEY (`pile_no`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `sys_user` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `user_name` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `real_name` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `password_hash` varchar(128) CHARACTER SET utf8mb4 NOT NULL,
        `role` int NOT NULL,
        `shift` varchar(32) CHARACTER SET utf8mb4 NULL,
        `is_enabled` tinyint(1) NOT NULL DEFAULT TRUE,
        `failed_login_count` int NOT NULL DEFAULT 0,
        `locked_until` datetime(3) NULL,
        `last_login_at` datetime(3) NULL,
        `created_at` datetime(3) NOT NULL,
        CONSTRAINT `PK_sys_user` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE TABLE `work_order` (
        `id` bigint NOT NULL AUTO_INCREMENT,
        `order_no` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
        `machine_no` varchar(64) CHARACTER SET utf8mb4 NULL,
        `pile_no` varchar(64) CHARACTER SET utf8mb4 NULL,
        `order_type` int NOT NULL,
        `plan_qty` decimal(18,3) NOT NULL,
        `actual_qty` decimal(18,3) NOT NULL,
        `status` int NOT NULL,
        `issued_by` varchar(64) CHARACTER SET utf8mb4 NULL,
        `issued_at` datetime(3) NOT NULL,
        `finished_at` datetime(3) NULL,
        CONSTRAINT `PK_work_order` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_calib_record_pile_created` ON `calib_record` (`pile_no`, `created_at`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE UNIQUE INDEX `uk_ver` ON `calib_record` (`pile_no`, `version_no`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_compare_level` ON `inventory_compare` (`level`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_compare_pile_date` ON `inventory_compare` (`pile_no`, `stat_date`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_mix_check_batch_created` ON `mix_check` (`batch_no`, `created_at`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_param_template_name` ON `param_template` (`template_name`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_param_template_pile` ON `param_template` (`pile_no`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_handover_shift` ON `shift_handover` (`shift_from`, `shift_to`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_stockpile_pile_type` ON `stockpile` (`pile_type`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_user_role` ON `sys_user` (`role`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE UNIQUE INDEX `uk_user_name` ON `sys_user` (`user_name`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_work_order_machine_status` ON `work_order` (`machine_no`, `status`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE INDEX `idx_work_order_pile` ON `work_order` (`pile_no`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    CREATE UNIQUE INDEX `uk_work_order_no` ON `work_order` (`order_no`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261030010956_InitialLedgerSchema') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261030010956_InitialLedgerSchema', '8.0.10');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

-- ============================================================
-- 迁移 20261102021702_AddWorkOrderPairingMetrics
-- 指令-反馈配对与三项评价指标（需求 S3.2）
-- ============================================================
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

-- 扫描仪定时标定任务队列（本地暂存 + 自动重传），幂等建表。
CREATE TABLE IF NOT EXISTS `scanner_calib_task` (
    `id` bigint NOT NULL AUTO_INCREMENT,
    `batch_no` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `trigger_at` datetime(3) NOT NULL,
    `fetch_at` datetime(3) NOT NULL,
    `trigger_status` int NOT NULL DEFAULT 0,
    `fetch_status` int NOT NULL DEFAULT 0,
    `write_status` int NOT NULL DEFAULT 0,
    `attempts` int NOT NULL DEFAULT 0,
    `payload_json` longtext CHARACTER SET utf8mb4 NULL,
    `last_error` varchar(1024) CHARACTER SET utf8mb4 NULL,
    `created_at` datetime(3) NOT NULL,
    `updated_at` datetime(3) NOT NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_scanner_task_batch` (`batch_no`),
    KEY `idx_scanner_task_fetch` (`fetch_status`, `fetch_at`),
    KEY `idx_scanner_task_retry` (`write_status`, `updated_at`)
) CHARACTER SET=utf8mb4;

-- 计量秤实时库存（第二张对比源表，只增不改），幂等建表。
-- 承接 S1.31；为 S1.5 双库对比提供 meter_qty。详细设计与示例数据见 database/meter_stock.sql。
CREATE TABLE IF NOT EXISTS `meter_stock` (
    `id`              bigint NOT NULL AUTO_INCREMENT,
    `pile_no`         varchar(64) CHARACTER SET utf8mb4 NOT NULL COMMENT '堆号',
    `scale_no`        varchar(64) CHARACTER SET utf8mb4 NOT NULL COMMENT '计量秤设备编号',
    `stat_date`       date NOT NULL COMMENT '统计日期，与 inventory_compare.stat_date 对齐',
    `reading_at`      datetime(3) NOT NULL COMMENT '采集时刻（交接班时点）',
    `stock_balance`   decimal(18,3) NOT NULL DEFAULT 0 COMMENT '仓料余量 t',
    `realtime_reduce` decimal(18,3) NOT NULL DEFAULT 0 COMMENT '当前实时减少量 t',
    `net_qty`         decimal(18,3) NOT NULL DEFAULT 0 COMMENT '净库存 t = 仓料余量 - 实时减少量，即 meter_qty',
    `batch_no`        varchar(64) CHARACTER SET utf8mb4 NULL COMMENT '关联作业批次号',
    `source`          varchar(32) CHARACTER SET utf8mb4 NOT NULL DEFAULT 'Interface' COMMENT '数据来源',
    `quality_flag`    int NOT NULL DEFAULT 0 COMMENT '0正常 1异常剔除 2断电补偿已确认 3人工补录',
    `created_at`      datetime(3) NOT NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_meter_reading` (`pile_no`, `scale_no`, `reading_at`),
    KEY `idx_meter_pile_date` (`pile_no`, `stat_date`),
    KEY `idx_meter_stat_quality` (`stat_date`, `quality_flag`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='计量秤实时库存(双库对比第二路数据源,只增不改)';

-- 作业计划量（S2.4 作业进度看板 - 计划侧）。只存计划，
-- 实际量由服务端从 work_order 自动配对，绝不写回计划表；详见 database/work_progress.sql。
CREATE TABLE IF NOT EXISTS `work_plan` (
    `id`                bigint NOT NULL AUTO_INCREMENT,
    `plan_date`         date NOT NULL COMMENT '计划日期',
    `task_type`         int NOT NULL COMMENT '0翻车机来料 1汽车矿任务 2挖机任务量 3大机作业计划',
    `pile_no`           varchar(64) CHARACTER SET utf8mb4 NULL COMMENT '关联堆号',
    `machine_no`        varchar(64) CHARACTER SET utf8mb4 NULL COMMENT '关联设备编号',
    `plan_qty`          decimal(18,3) NOT NULL COMMENT '计划作业量 t',
    `source_kind`       int NOT NULL DEFAULT 0 COMMENT '0自动(APS) 1人工(纸面台账补录)',
    `source_name`       varchar(128) CHARACTER SET utf8mb4 NOT NULL COMMENT '来源系统/台账名称',
    `source_updated_at` datetime(3) NOT NULL COMMENT '来源侧更新时间',
    `entered_by`        varchar(64) CHARACTER SET utf8mb4 NULL COMMENT '人工补录人',
    `remark`            varchar(512) CHARACTER SET utf8mb4 NULL COMMENT '备注',
    `created_at`        datetime(3) NOT NULL,
    PRIMARY KEY (`id`),
    KEY `idx_work_plan_date_type` (`plan_date`, `task_type`),
    KEY `idx_work_plan_machine` (`machine_no`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='S2.4 作业进度看板-计划侧（实际量由 work_order 自动配对）';

COMMIT;

