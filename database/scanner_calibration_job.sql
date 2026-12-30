-- 扫描仪定时标定任务队列（本地暂存 + 自动重传）
-- 只增不改的标定流水仍然是 calib_record；本表只记录任务状态，可更新。
-- 幂等执行：可重复运行，不会破坏已有数据。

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
