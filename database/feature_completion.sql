-- ============================================================
-- 功能补全：S1.4 异常波动拦截 / S3.3 参数调优台账 / S2.7 扩堆减堆建议
-- ------------------------------------------------------------
-- 依据《智能料场开发任务计划表》3-开发任务计划表、4-MySQL表结构、15-需求跟踪矩阵
-- 设计原则（与项目三原则一致）：
--   1) 检测/建议记录只增不改，复核与决策通过新增记录状态字段表达，不改原始流水；
--   2) 不修改 calib_record（标定流水仍只增不改）；
--   3) 所有记录可追溯到标定版本 / 作业指令 / 操作人。
-- 幂等：CREATE TABLE IF NOT EXISTS + INSERT IGNORE，可重复执行。
-- ============================================================

USE stockyard_ledger;
SET NAMES utf8mb4;

-- ---------- S1.4 标定异常波动检测记录 ----------
CREATE TABLE IF NOT EXISTS `calib_anomaly` (
    `id`              bigint NOT NULL AUTO_INCREMENT,
    `pile_no`         varchar(64)  NOT NULL COMMENT '堆号',
    `version_no`      varchar(64)  NOT NULL COMMENT '本次标定版本号，可追溯 calib_record',
    `prev_version_no` varchar(64)  NULL     COMMENT '上一版本标定版本号',
    `current_volume`  decimal(18,3) NOT NULL COMMENT '本次体积 m³',
    `prev_volume`     decimal(18,3) NULL     COMMENT '上次体积 m³',
    `change_rate`     decimal(10,4) NULL     COMMENT '体积变化率 %，正为增加',
    `level`           int NOT NULL DEFAULT 0 COMMENT '0正常 1提示(±15%) 2拦截(±30%或体积≤0)',
    `trend_flag`      tinyint NOT NULL DEFAULT 0 COMMENT '连续3次同向累计>10% 置1',
    `recheck_status`  int NOT NULL DEFAULT 0 COMMENT '0待复核 1已复核 2已豁免',
    `recheck_by`      varchar(64) NULL,
    `recheck_at`      datetime(3) NULL,
    `recheck_note`    varchar(512) NULL,
    `reason`          varchar(512) NULL COMMENT '判定依据说明',
    `created_at`      datetime(3) NOT NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uk_calib_anomaly` (`pile_no`, `version_no`),
    KEY `idx_anomaly_level` (`level`, `recheck_status`),
    KEY `idx_anomaly_created` (`created_at`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='S1.4 标定异常波动检测记录（只增不改，复核只更新本表状态）';

-- ---------- S3.3 参数调优台账 ----------
CREATE TABLE IF NOT EXISTS `tuning_record` (
    `id`               bigint NOT NULL AUTO_INCREMENT,
    `scene`            varchar(128) NOT NULL COMMENT '工艺场景：切入/取放料/堆料等',
    `pile_no`          varchar(64)  NULL COMMENT '关联堆号',
    `order_type`       int          NULL COMMENT '0堆料 1取料 2扩堆 3减堆',
    `old_params_json`  text NOT NULL COMMENT '调整前参数',
    `new_params_json`  text NOT NULL COMMENT '调整后参数',
    `reason`           varchar(512) NOT NULL COMMENT '调整依据',
    `adjusted_by`      varchar(64)  NOT NULL COMMENT '调整人',
    `actual_effect_json` text NULL COMMENT '实际效果（如偏差率前后对比）',
    `conclusion`       varchar(512) NULL COMMENT '结论：有效/无效/待观察',
    `related_order_no` varchar(64)  NULL COMMENT '关联指令号（S3.2 闭环）',
    `created_at`       datetime(3) NOT NULL,
    PRIMARY KEY (`id`),
    KEY `idx_tuning_scene` (`scene`, `created_at`),
    KEY `idx_tuning_pile` (`pile_no`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='S3.3 参数调优台账（调参记录完整可查、同类场景可检索）';

-- ---------- S2.7 扩堆减堆建议 ----------
CREATE TABLE IF NOT EXISTS `pile_advice` (
    `id`              bigint NOT NULL AUTO_INCREMENT,
    `pile_no`         varchar(64) NOT NULL,
    `advice_type`     int NOT NULL COMMENT '0扩堆 1减堆',
    `current_tonnage` decimal(18,3) NOT NULL COMMENT '生成建议时的库存吨位',
    `suggested_qty`   decimal(18,3) NOT NULL COMMENT '建议增减量 t',
    `available_days`  decimal(10,2) NULL COMMENT '按近期消耗估算可支撑天数',
    `reason`          varchar(512) NOT NULL COMMENT '建议依据',
    `basis_json`      text NULL COMMENT '计算依据快照（阈值/消耗窗口/偏差趋势）',
    `status`          int NOT NULL DEFAULT 0 COMMENT '0待确认 1已采纳 2已忽略',
    `decided_by`      varchar(64) NULL,
    `decided_at`      datetime(3) NULL,
    `created_at`      datetime(3) NOT NULL,
    PRIMARY KEY (`id`),
    KEY `idx_advice_status` (`status`, `created_at`),
    KEY `idx_advice_pile` (`pile_no`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='S2.7 扩堆减堆建议与采纳率台账（仅建议不下发，保留人工确认）';

-- ---------- 模拟数据（前期联调用，正式上线可用 TRUNCATE 清理） ----------
INSERT IGNORE INTO `calib_anomaly`
    (`pile_no`,`version_no`,`prev_version_no`,`current_volume`,`prev_volume`,`change_rate`,`level`,`trend_flag`,`recheck_status`,`reason`,`created_at`)
VALUES
    ('A-01','V20261103-01','V20261102-02',13000.500,12955.000,0.3510,0,0,0,'体积变化 0.35%，在 ±15% 提示线内','2026-11-03 01:45:49.000'),
    ('A-02','V20261105-01','V20261103-01',8600.000,8600.000,0.0000,0,0,1,'体积无变化，已复核','2026-11-05 01:07:07.000'),
    ('B-01','V20261105-01','V20261103-01',6700.000,6700.000,0.0000,0,0,0,'体积无变化','2026-11-05 01:07:07.000'),
    ('B-02','V20261029-01',NULL,2100.000,NULL,NULL,2,0,0,'体积数据缺失或为0，直接拦截并复核','2026-11-02 06:30:51.000');

INSERT IGNORE INTO `tuning_record`
    (`scene`,`pile_no`,`order_type`,`old_params_json`,`new_params_json`,`reason`,`adjusted_by`,`actual_effect_json`,`conclusion`,`related_order_no`,`created_at`)
VALUES
    ('切入','A-01',1,'{"speed":1.0,"feeder":0.80}','{"speed":1.2,"feeder":0.85}','单次偏差率 4.1%，链速偏低导致切入不足','u1001','{"beforeRate":4.1,"afterRate":1.6}','有效','WO20261103001','2026-11-03 10:12:00.000'),
    ('取放料','A-02',1,'{"speed":1.1,"arm":28}','{"speed":1.1,"arm":30}','取料尾料残留偏多','u1002','{"beforeRate":3.2,"afterRate":2.9}','待观察','WO20261104002','2026-11-04 14:30:00.000'),
    ('堆料','B-01',0,'{"speed":0.9,"load":700}','{"speed":1.0,"load":760}','堆形偏高，需提高给料均匀性','u1003',NULL,'待观察',NULL,'2026-11-05 09:05:00.000');

INSERT IGNORE INTO `pile_advice`
    (`pile_no`,`advice_type`,`current_tonnage`,`suggested_qty`,`available_days`,`reason`,`basis_json`,`status`,`decided_by`,`decided_at`,`created_at`)
VALUES
    ('A-01',0,19400.000,1500.000,2.4,'近7日消耗偏高，可支撑天数低于3天黄色线','{"redDays":1,"yellowDays":3,"windowDays":7}',1,'u1004','2026-11-24 10:30:00.000','2026-11-24 09:00:00.000'),
    ('A-02',1,12800.000,800.000,12.5,'库存高于设定上限，建议减堆释放库容','{"overstockTonnage":18000}',0,NULL,NULL,'2026-11-24 09:00:00.000'),
    ('B-01',0,9500.000,1200.000,2.8,'可支撑天数接近黄色预警线','{"redDays":1,"yellowDays":3,"windowDays":7}',2,'u1004','2026-11-24 11:00:00.000','2026-11-24 09:00:00.000');

SELECT 'calib_anomaly' tbl, COUNT(*) c FROM calib_anomaly
UNION ALL SELECT 'tuning_record', COUNT(*) FROM tuning_record
UNION ALL SELECT 'pile_advice', COUNT(*) FROM pile_advice;
