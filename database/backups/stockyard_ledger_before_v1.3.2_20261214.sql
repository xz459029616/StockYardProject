-- MySQL dump 10.13  Distrib 8.0.40, for Win64 (x86_64)
--
-- Host: localhost    Database: stockyard_ledger
-- ------------------------------------------------------
-- Server version	8.0.40

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `__efmigrationshistory`
--

DROP TABLE IF EXISTS `__efmigrationshistory`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `__efmigrationshistory` (
  `MigrationId` varchar(150) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `ProductVersion` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  PRIMARY KEY (`MigrationId`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `__efmigrationshistory`
--

LOCK TABLES `__efmigrationshistory` WRITE;
/*!40000 ALTER TABLE `__efmigrationshistory` DISABLE KEYS */;
INSERT INTO `__efmigrationshistory` VALUES ('20261030010956_InitialLedgerSchema','8.0.10'),('20261102021702_AddWorkOrderPairingMetrics','8.0.10');
/*!40000 ALTER TABLE `__efmigrationshistory` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `calib_anomaly`
--

DROP TABLE IF EXISTS `calib_anomaly`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `calib_anomaly` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `pile_no` varchar(64) NOT NULL COMMENT '堆号',
  `version_no` varchar(64) NOT NULL COMMENT '本次标定版本号，可追溯 calib_record',
  `prev_version_no` varchar(64) DEFAULT NULL COMMENT '上一版本标定版本号',
  `current_volume` decimal(18,3) NOT NULL COMMENT '本次体积 m³',
  `prev_volume` decimal(18,3) DEFAULT NULL COMMENT '上次体积 m³',
  `change_rate` decimal(10,4) DEFAULT NULL COMMENT '体积变化率 %，正为增加',
  `level` int NOT NULL DEFAULT '0' COMMENT '0正常 1提示(±15%) 2拦截(±30%或体积≤0)',
  `trend_flag` tinyint NOT NULL DEFAULT '0' COMMENT '连续3次同向累计>10% 置1',
  `recheck_status` int NOT NULL DEFAULT '0' COMMENT '0待复核 1已复核 2已豁免',
  `recheck_by` varchar(64) DEFAULT NULL,
  `recheck_at` datetime(3) DEFAULT NULL,
  `recheck_note` varchar(512) DEFAULT NULL,
  `reason` varchar(512) DEFAULT NULL COMMENT '判定依据说明',
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uk_calib_anomaly` (`pile_no`,`version_no`),
  KEY `idx_anomaly_level` (`level`,`recheck_status`),
  KEY `idx_anomaly_created` (`created_at`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='S1.4 标定异常波动检测记录（只增不改，复核只更新本表状态）';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `calib_anomaly`
--

LOCK TABLES `calib_anomaly` WRITE;
/*!40000 ALTER TABLE `calib_anomaly` DISABLE KEYS */;
INSERT INTO `calib_anomaly` VALUES (1,'A-01','V20261103-01','V20261102-02',13000.500,12955.000,0.3510,0,0,0,NULL,NULL,NULL,'体积变化 0.35%，在 ±15% 提示线内','2026-11-03 01:45:49.000'),(2,'A-02','V20261105-01','V20261103-01',8600.000,8600.000,0.0000,0,0,1,NULL,NULL,NULL,'体积无变化，已复核','2026-11-05 01:07:07.000'),(3,'B-01','V20261105-01','V20261103-01',6700.000,6700.000,0.0000,0,0,0,NULL,NULL,NULL,'体积无变化','2026-11-05 01:07:07.000'),(4,'B-02','V20261029-01',NULL,2100.000,NULL,NULL,2,0,0,NULL,NULL,NULL,'体积数据缺失或为0，直接拦截并复核','2026-11-02 06:30:51.000');
/*!40000 ALTER TABLE `calib_anomaly` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `calib_record`
--

DROP TABLE IF EXISTS `calib_record`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `calib_record` (
  `id` bigint NOT NULL,
  `pile_no` varchar(64) NOT NULL,
  `version_no` varchar(32) NOT NULL,
  `volume` decimal(18,3) NOT NULL,
  `tonnage` decimal(18,3) NOT NULL,
  `boundary_json` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci,
  `operator_id` varchar(64) DEFAULT NULL,
  `scan_no` varchar(64) DEFAULT NULL,
  `recheck_flag` tinyint(1) NOT NULL,
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uk_ver` (`pile_no`,`version_no`),
  KEY `idx_calib_record_pile_created` (`pile_no`,`created_at`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `calib_record`
--

LOCK TABLES `calib_record` WRITE;
/*!40000 ALTER TABLE `calib_record` DISABLE KEYS */;
INSERT INTO `calib_record` VALUES (1,'A-01','V20261102-01',13000.000,19400.000,NULL,'u1003',NULL,0,'2026-11-02 06:31:31.187'),(2,'A-01','V20261102-02',12955.000,19355.000,NULL,'u1003',NULL,0,'2026-11-02 06:31:31.272'),(3,'A-01','V20261103-01',13000.500,19400.000,NULL,'u1003','SC-20261102-01',0,'2026-11-03 01:45:48.684'),(4,'A-02','V20261103-01',8600.000,12800.000,NULL,'u1003','SC-20261102-02',0,'2026-11-03 01:45:48.804'),(5,'B-01','V20261103-01',6700.000,9500.000,NULL,'u1003','SC-20261102-03',0,'2026-11-03 01:45:48.816'),(6,'A-01','V20261105-01',13000.500,19400.000,NULL,'u1003','SC-20261102-01',0,'2026-11-05 01:07:06.119'),(7,'A-02','V20261105-01',8600.000,12800.000,NULL,'u1003','SC-20261102-02',0,'2026-11-05 01:07:06.316'),(8,'B-01','V20261105-01',6700.000,9500.000,NULL,'u1003','SC-20261102-03',0,'2026-11-05 01:07:06.399');
/*!40000 ALTER TABLE `calib_record` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `inventory_compare`
--

DROP TABLE IF EXISTS `inventory_compare`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `inventory_compare` (
  `id` bigint NOT NULL,
  `pile_no` varchar(64) NOT NULL,
  `stat_date` date NOT NULL,
  `scan_qty` decimal(18,3) NOT NULL,
  `meter_qty` decimal(18,3) NOT NULL,
  `diff_qty` decimal(18,3) NOT NULL,
  `diff_rate` decimal(10,4) NOT NULL,
  `level` int NOT NULL,
  `cause_type` int DEFAULT NULL,
  `cause_note` varchar(512) DEFAULT NULL,
  `trend_flag` tinyint(1) NOT NULL,
  `handled_by` varchar(64) DEFAULT NULL,
  `handled_at` datetime(3) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_compare_level` (`level`),
  KEY `idx_compare_pile_date` (`pile_no`,`stat_date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `inventory_compare`
--

LOCK TABLES `inventory_compare` WRITE;
/*!40000 ALTER TABLE `inventory_compare` DISABLE KEYS */;
INSERT INTO `inventory_compare` VALUES (1,'A-01','2026-11-03',19000.000,18760.250,239.750,1.2780,0,2,'皮带秤零点漂移，已安排校准',0,'admin','2026-11-03 01:45:48.981'),(2,'B-01','2026-11-03',9000.000,9120.000,-120.000,-1.3158,0,NULL,NULL,0,NULL,NULL),(3,'A-01','2026-11-05',19000.000,18760.250,239.750,1.2780,0,2,'皮带秤零点漂移，已安排校准',0,'admin','2026-11-05 01:07:06.619'),(4,'B-01','2026-11-05',9000.000,9120.000,-120.000,-1.3158,0,NULL,NULL,0,NULL,NULL);
/*!40000 ALTER TABLE `inventory_compare` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `meter_stock`
--

DROP TABLE IF EXISTS `meter_stock`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `meter_stock` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `pile_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL COMMENT '堆号，与 calib_record/stockpile 对齐',
  `scale_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL COMMENT '计量秤设备编号（P5 多设备区分）',
  `stat_date` date NOT NULL COMMENT '统计日期，与 inventory_compare.stat_date 对齐（P3 时点）',
  `reading_at` datetime(3) NOT NULL COMMENT '采集时刻（交接班时点，P3）',
  `stock_balance` decimal(18,3) NOT NULL DEFAULT '0.000' COMMENT '仓料余量 t（计量秤原始读数）',
  `realtime_reduce` decimal(18,3) NOT NULL DEFAULT '0.000' COMMENT '当前实时减少量 t',
  `net_qty` decimal(18,3) NOT NULL DEFAULT '0.000' COMMENT '净库存 t = 仓料余量 - 实时减少量，即对比用 meter_qty',
  `delta_qty` decimal(18,3) DEFAULT NULL COMMENT '本区间净增减量 t（+入料/-出料）；为空时由 net_qty 差分推算',
  `batch_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL COMMENT '关联作业批次号（皮带分段/防混料溯源，R11）',
  `source` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL DEFAULT 'Interface' COMMENT '数据来源：Interface/Opc/Manual/Compensated（P5 协议标识）',
  `quality_flag` int NOT NULL DEFAULT '0' COMMENT '质量标记：0正常 1异常剔除 2断电补偿已确认 3人工补录；对比只取0/2',
  `created_at` datetime(3) NOT NULL COMMENT '入库时间（UTC）',
  PRIMARY KEY (`id`),
  UNIQUE KEY `uk_meter_reading` (`pile_no`,`scale_no`,`reading_at`),
  KEY `idx_meter_pile_date` (`pile_no`,`stat_date`),
  KEY `idx_meter_stat_quality` (`stat_date`,`quality_flag`)
) ENGINE=InnoDB AUTO_INCREMENT=166 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='计量秤实时库存（双库对比第二路数据源，只增不改）';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `meter_stock`
--

LOCK TABLES `meter_stock` WRITE;
/*!40000 ALTER TABLE `meter_stock` DISABLE KEYS */;
INSERT INTO `meter_stock` VALUES (1,'A-01','SCALE-01','2026-10-21','2026-10-21 08:00:00.000',19000.000,179.900,18820.100,0.000,'B20261021-01','Interface',0,'2026-10-21 08:00:01.000'),(2,'A-01','SCALE-01','2026-10-21','2026-10-21 16:00:00.000',18950.000,129.900,18820.100,0.000,'B20261021-01','Interface',0,'2026-10-21 16:00:01.000'),(3,'A-02','SCALE-02','2026-10-21','2026-10-21 08:00:00.000',15200.000,900.000,14300.000,0.000,'B20261021-02','Interface',0,'2026-10-21 08:00:01.000'),(4,'A-03','SCALE-03','2026-10-21','2026-10-21 08:00:00.000',20000.000,1500.000,18500.000,0.000,'B20261021-03','Interface',0,'2026-10-21 08:00:01.000'),(5,'A-04','SCALE-04','2026-10-21','2026-10-21 08:00:00.000',17600.000,800.000,16800.000,0.000,'B20261021-04','Interface',1,'2026-10-21 08:00:01.000'),(6,'A-05','SCALE-05','2026-10-21','2026-10-21 08:00:00.000',12100.000,350.000,11750.000,0.000,'B20261021-05','Manual',3,'2026-10-21 09:12:00.000'),(8,'string','string','2026-11-24','2026-11-24 06:17:41.039',0.000,0.000,0.000,0.000,'string','string',0,'2026-11-24 07:04:15.861'),(9,'string2','string','2026-11-24','2026-11-24 06:17:41.039',0.000,0.000,0.000,0.000,'string','string',0,'2026-11-24 07:04:15.885'),(10,'string3','string','2026-11-24','2026-11-24 06:17:41.039',0.000,0.000,0.000,0.000,'string','string',0,'2026-11-24 07:04:15.887'),(11,'P001','S001','2026-11-24','2026-11-24 07:10:00.015',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 07:09:58.628'),(12,'P002','S002','2026-11-24','2026-11-24 07:10:00.015',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 07:09:58.630'),(13,'P003','S003','2026-11-24','2026-11-24 07:10:00.015',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 07:09:58.631'),(14,'P001','S001','2026-11-24','2026-11-24 07:11:00.010',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 07:10:58.615'),(15,'P002','S002','2026-11-24','2026-11-24 07:11:00.010',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 07:10:58.616'),(16,'P003','S003','2026-11-24','2026-11-24 07:11:00.010',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 07:10:58.617'),(17,'P001','S001','2026-11-24','2026-11-24 07:12:01.636',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 07:12:00.239'),(18,'P002','S002','2026-11-24','2026-11-24 07:12:01.636',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 07:12:00.241'),(19,'P003','S003','2026-11-24','2026-11-24 07:12:01.636',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 07:12:00.242'),(20,'P001','S001','2026-11-24','2026-11-24 07:13:18.776',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 07:13:17.380'),(21,'P002','S002','2026-11-24','2026-11-24 07:13:18.776',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 07:13:17.383'),(22,'P003','S003','2026-11-24','2026-11-24 07:13:18.776',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 07:13:17.383'),(23,'P001','S001','2026-11-24','2026-11-24 07:14:00.011',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 07:13:58.612'),(24,'P002','S002','2026-11-24','2026-11-24 07:14:00.011',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 07:13:58.614'),(25,'P003','S003','2026-11-24','2026-11-24 07:14:00.011',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 07:13:58.615'),(26,'P001','S001','2026-11-24','2026-11-24 07:30:00.024',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 07:29:58.607'),(27,'P002','S002','2026-11-24','2026-11-24 07:30:00.024',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 07:29:58.609'),(28,'P003','S003','2026-11-24','2026-11-24 07:30:00.024',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 07:29:58.610'),(29,'P001','S001','2026-11-24','2026-11-24 08:00:27.805',1500.500,120.300,1380.200,0.000,'B20261124001','智能料场系统',1,'2026-11-24 08:00:26.345'),(30,'P002','S002','2026-11-24','2026-11-24 08:00:27.805',2300.000,85.500,2214.500,0.000,'B20261124002','智能料场系统',1,'2026-11-24 08:00:26.346'),(31,'P003','S003','2026-11-24','2026-11-24 08:00:27.805',980.750,45.200,935.550,0.000,'B20261124003','智能料场系统',1,'2026-11-24 08:00:26.347'),(121,'C1-01','L214','2026-12-14','2026-12-14 04:00:00.000',3157.000,0.000,3157.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.417'),(122,'C2-13','L214','2026-12-14','2026-12-14 04:00:00.000',1381.000,799.000,582.000,297.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.427'),(123,'C2-06','L214','2026-12-14','2026-12-14 04:00:00.000',3263.000,0.000,3263.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.430'),(124,'D-08','L214','2026-12-14','2026-12-14 04:00:00.000',8188.000,0.000,8188.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.431'),(125,'B-02','L214','2026-12-14','2026-12-14 04:00:00.000',8770.000,0.000,8770.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.432'),(126,'C2-04','L214','2026-12-14','2026-12-14 04:00:00.000',0.000,0.000,0.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.433'),(127,'B-01','L214','2026-12-14','2026-12-14 04:00:00.000',862.000,0.000,862.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.434'),(128,'E-01','L214','2026-12-14','2026-12-14 04:00:00.000',552.000,0.000,552.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.435'),(129,'E-08','L214','2026-12-14','2026-12-14 04:00:00.000',10135.000,0.000,10135.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.437'),(130,'C1-10','L214','2026-12-14','2026-12-14 04:00:00.000',2840.000,0.000,2840.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.438'),(131,'C1-02','L214','2026-12-14','2026-12-14 04:00:00.000',3355.000,0.000,3355.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.440'),(132,'D-10','L214','2026-12-14','2026-12-14 04:00:00.000',5601.000,0.000,5601.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.440'),(133,'B-10','L214','2026-12-14','2026-12-14 04:00:00.000',10162.000,0.000,10162.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.441'),(134,'A-02','L214','2026-12-14','2026-12-14 04:00:00.000',5.000,0.000,5.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.442'),(135,'C1-03','L214','2026-12-14','2026-12-14 04:00:00.000',4027.000,0.000,4027.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.443'),(136,'E-10','L214','2026-12-14','2026-12-14 04:00:00.000',832.000,0.000,832.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.444'),(137,'A-01','L214','2026-12-14','2026-12-14 04:00:00.000',240.000,0.000,240.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.445'),(138,'C1-07','L214','2026-12-14','2026-12-14 04:00:00.000',3835.000,0.000,3835.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.446'),(139,'B-08','L214','2026-12-14','2026-12-14 04:00:00.000',5016.000,0.000,5016.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.448'),(140,'B-15','L214','2026-12-14','2026-12-14 04:00:00.000',3679.000,0.000,3679.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.449'),(141,'C2-12','L214','2026-12-14','2026-12-14 04:00:00.000',3458.000,0.000,3458.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.450'),(142,'A-12','L214','2026-12-14','2026-12-14 04:00:00.000',1041.000,0.000,1041.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.451'),(143,'B-04','L214','2026-12-14','2026-12-14 04:00:00.000',9592.000,113.000,9479.000,73.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.452'),(144,'D-11','L214','2026-12-14','2026-12-14 04:00:00.000',2655.000,0.000,2655.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.453'),(145,'B-07','L214','2026-12-14','2026-12-14 04:00:00.000',2889.000,0.000,2889.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.454'),(146,'B-03','L214','2026-12-14','2026-12-14 04:00:00.000',4222.000,0.000,4222.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.455'),(147,'B-14','L214','2026-12-14','2026-12-14 04:00:00.000',113.000,0.000,113.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.456'),(148,'D-01','L214','2026-12-14','2026-12-14 04:00:00.000',1648.000,0.000,1648.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.457'),(149,'C1-08','L214','2026-12-14','2026-12-14 04:00:00.000',1162.000,0.000,1162.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.458'),(150,'B-09','L214','2026-12-14','2026-12-14 04:00:00.000',14311.000,0.000,14311.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.460'),(151,'D-12','L214','2026-12-14','2026-12-14 04:00:00.000',3159.000,0.000,3159.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.462'),(152,'C2-10','L214','2026-12-14','2026-12-14 04:00:00.000',5866.000,0.000,5866.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.463'),(153,'E-06','L214','2026-12-14','2026-12-14 04:00:00.000',11198.000,0.000,11198.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.464'),(154,'B-11','L214','2026-12-14','2026-12-14 04:00:00.000',8880.000,0.000,8880.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.465'),(155,'D-09','L214','2026-12-14','2026-12-14 04:00:00.000',627.000,0.000,627.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.466'),(156,'A-09','L214','2026-12-14','2026-12-14 04:00:00.000',5062.000,0.000,5062.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.467'),(157,'A-11','L214','2026-12-14','2026-12-14 04:00:00.000',812.000,0.000,812.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.468'),(158,'A-06','L214','2026-12-14','2026-12-14 04:00:00.000',3197.000,0.000,3197.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.469'),(159,'C2-01','L214','2026-12-14','2026-12-14 04:00:00.000',1639.000,585.000,1054.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.470'),(160,'D-04','L214','2026-12-14','2026-12-14 04:00:00.000',8591.000,0.000,8591.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.471'),(161,'C2-11','L214','2026-12-14','2026-12-14 04:00:00.000',5699.000,0.000,5699.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.473'),(162,'C1-04','L214','2026-12-14','2026-12-14 04:00:00.000',7556.000,0.000,7556.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.474'),(163,'D-13','L214','2026-12-14','2026-12-14 04:00:00.000',7549.000,0.000,7549.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.475'),(164,'C2-05','L214','2026-12-14','2026-12-14 04:00:00.000',2884.000,0.000,2884.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.476'),(165,'D-07','L214','2026-12-14','2026-12-14 04:00:00.000',7836.000,0.000,7836.000,0.000,'PC1_20261214120000','Interface',0,'2026-12-14 06:01:33.477');
/*!40000 ALTER TABLE `meter_stock` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `meter_stock_bak_20261214`
--

DROP TABLE IF EXISTS `meter_stock_bak_20261214`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `meter_stock_bak_20261214` (
  `id` bigint NOT NULL DEFAULT '0',
  `pile_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL COMMENT '堆号，与 calib_record/stockpile 对齐',
  `scale_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL COMMENT '计量秤设备编号（P5 多设备区分）',
  `stat_date` date NOT NULL COMMENT '统计日期，与 inventory_compare.stat_date 对齐（P3 时点）',
  `reading_at` datetime(3) NOT NULL COMMENT '采集时刻（交接班时点，P3）',
  `stock_balance` decimal(18,3) NOT NULL DEFAULT '0.000' COMMENT '仓料余量 t（计量秤原始读数）',
  `realtime_reduce` decimal(18,3) NOT NULL DEFAULT '0.000' COMMENT '当前实时减少量 t',
  `net_qty` decimal(18,3) NOT NULL DEFAULT '0.000' COMMENT '净库存 t = 仓料余量 - 实时减少量，即对比用 meter_qty',
  `delta_qty` decimal(18,3) DEFAULT NULL COMMENT '本区间净增减量 t（+入料/-出料）；为空时由 net_qty 差分推算',
  `batch_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL COMMENT '关联作业批次号（皮带分段/防混料溯源，R11）',
  `source` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL DEFAULT 'Interface' COMMENT '数据来源：Interface/Opc/Manual/Compensated（P5 协议标识）',
  `quality_flag` int NOT NULL DEFAULT '0' COMMENT '质量标记：0正常 1异常剔除 2断电补偿已确认 3人工补录；对比只取0/2',
  `created_at` datetime(3) NOT NULL COMMENT '入库时间（UTC）'
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `meter_stock_bak_20261214`
--

LOCK TABLES `meter_stock_bak_20261214` WRITE;
/*!40000 ALTER TABLE `meter_stock_bak_20261214` DISABLE KEYS */;
INSERT INTO `meter_stock_bak_20261214` VALUES (1,'A-01','SCALE-01','2026-10-21','2026-10-21 08:00:00.000',19000.000,179.900,18820.100,NULL,'B20261021-01','Interface',0,'2026-10-21 08:00:01.000'),(2,'A-01','SCALE-01','2026-10-21','2026-10-21 16:00:00.000',18950.000,129.900,18820.100,NULL,'B20261021-01','Interface',0,'2026-10-21 16:00:01.000'),(3,'A-02','SCALE-02','2026-10-21','2026-10-21 08:00:00.000',15200.000,900.000,14300.000,NULL,'B20261021-02','Interface',0,'2026-10-21 08:00:01.000'),(4,'A-03','SCALE-03','2026-10-21','2026-10-21 08:00:00.000',20000.000,1500.000,18500.000,NULL,'B20261021-03','Interface',0,'2026-10-21 08:00:01.000'),(5,'A-04','SCALE-04','2026-10-21','2026-10-21 08:00:00.000',17600.000,800.000,16800.000,NULL,'B20261021-04','Interface',1,'2026-10-21 08:00:01.000'),(6,'A-05','SCALE-05','2026-10-21','2026-10-21 08:00:00.000',12100.000,350.000,11750.000,NULL,'B20261021-05','Manual',3,'2026-10-21 09:12:00.000'),(8,'string','string','2026-11-24','2026-11-24 06:17:41.039',0.000,0.000,0.000,NULL,'string','string',0,'2026-11-24 07:04:15.861'),(9,'string2','string','2026-11-24','2026-11-24 06:17:41.039',0.000,0.000,0.000,NULL,'string','string',0,'2026-11-24 07:04:15.885'),(10,'string3','string','2026-11-24','2026-11-24 06:17:41.039',0.000,0.000,0.000,NULL,'string','string',0,'2026-11-24 07:04:15.887'),(11,'P001','S001','2026-11-24','2026-11-24 07:10:00.015',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 07:09:58.628'),(12,'P002','S002','2026-11-24','2026-11-24 07:10:00.015',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 07:09:58.630'),(13,'P003','S003','2026-11-24','2026-11-24 07:10:00.015',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 07:09:58.631'),(14,'P001','S001','2026-11-24','2026-11-24 07:11:00.010',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 07:10:58.615'),(15,'P002','S002','2026-11-24','2026-11-24 07:11:00.010',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 07:10:58.616'),(16,'P003','S003','2026-11-24','2026-11-24 07:11:00.010',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 07:10:58.617'),(17,'P001','S001','2026-11-24','2026-11-24 07:12:01.636',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 07:12:00.239'),(18,'P002','S002','2026-11-24','2026-11-24 07:12:01.636',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 07:12:00.241'),(19,'P003','S003','2026-11-24','2026-11-24 07:12:01.636',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 07:12:00.242'),(20,'P001','S001','2026-11-24','2026-11-24 07:13:18.776',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 07:13:17.380'),(21,'P002','S002','2026-11-24','2026-11-24 07:13:18.776',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 07:13:17.383'),(22,'P003','S003','2026-11-24','2026-11-24 07:13:18.776',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 07:13:17.383'),(23,'P001','S001','2026-11-24','2026-11-24 07:14:00.011',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 07:13:58.612'),(24,'P002','S002','2026-11-24','2026-11-24 07:14:00.011',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 07:13:58.614'),(25,'P003','S003','2026-11-24','2026-11-24 07:14:00.011',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 07:13:58.615'),(26,'P001','S001','2026-11-24','2026-11-24 07:30:00.024',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 07:29:58.607'),(27,'P002','S002','2026-11-24','2026-11-24 07:30:00.024',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 07:29:58.609'),(28,'P003','S003','2026-11-24','2026-11-24 07:30:00.024',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 07:29:58.610'),(29,'P001','S001','2026-11-24','2026-11-24 08:00:27.805',1500.500,120.300,1380.200,NULL,'B20261124001','智能料场系统',1,'2026-11-24 08:00:26.345'),(30,'P002','S002','2026-11-24','2026-11-24 08:00:27.805',2300.000,85.500,2214.500,NULL,'B20261124002','智能料场系统',1,'2026-11-24 08:00:26.346'),(31,'P003','S003','2026-11-24','2026-11-24 08:00:27.805',980.750,45.200,935.550,NULL,'B20261124003','智能料场系统',1,'2026-11-24 08:00:26.347');
/*!40000 ALTER TABLE `meter_stock_bak_20261214` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `mix_check`
--

DROP TABLE IF EXISTS `mix_check`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `mix_check` (
  `id` bigint NOT NULL,
  `batch_no` varchar(64) NOT NULL,
  `hopper_weight` decimal(18,3) NOT NULL,
  `belt_qty` decimal(18,3) NOT NULL,
  `residue_qty` decimal(18,3) NOT NULL,
  `action` int NOT NULL,
  `waived_by` varchar(64) DEFAULT NULL,
  `waived_reason` varchar(512) DEFAULT NULL,
  `approved_by` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL COMMENT '独立审批人（与操作人不同），V3 起豁免必填',
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_mix_check_batch_created` (`batch_no`,`created_at`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `mix_check`
--

LOCK TABLES `mix_check` WRITE;
/*!40000 ALTER TABLE `mix_check` DISABLE KEYS */;
INSERT INTO `mix_check` VALUES (1,'B-01',1050.000,1000.000,50.000,2,NULL,NULL,NULL,'2026-11-02 06:31:31.025'),(2,'B-20261102-02',500.000,0.000,500.000,0,NULL,NULL,NULL,'2026-11-03 01:45:48.999'),(3,'B-20261102-02',500.000,0.000,500.000,1,'admin','紧急保供，经值班长批准放行',NULL,'2026-11-03 01:45:49.024'),(4,'B-20261102-02',500.000,0.000,500.000,0,NULL,NULL,NULL,'2026-11-05 01:07:06.682'),(5,'B-20261102-02',500.000,0.000,500.000,1,'admin','紧急保供，经值班长批准放行',NULL,'2026-11-05 01:07:06.752'),(6,'B-20261124-01',1052.300,1000.000,52.300,2,NULL,NULL,NULL,'2026-11-24 06:32:00.000'),(7,'B-20261124-02',1088.500,1000.000,88.500,2,NULL,NULL,NULL,'2026-11-24 14:20:00.000'),(8,'B-20261125-01',1035.000,1000.000,35.000,2,NULL,NULL,NULL,'2026-11-25 06:35:00.000'),(9,'B-20261125-02',1120.000,1000.000,120.000,2,NULL,NULL,NULL,'2026-11-25 14:10:00.000'),(10,'B-20261125-03',1062.000,1000.000,62.000,2,NULL,NULL,NULL,'2026-11-25 22:05:00.000'),(11,'B-20261126-01',1180.000,1000.000,180.000,1,'admin','保供急切，值班长批准',NULL,'2026-11-26 06:40:00.000'),(12,'B-20261126-02',1055.000,1000.000,55.000,2,NULL,NULL,NULL,'2026-11-26 14:15:00.000'),(13,'B-20261127-01',1042.000,1000.000,42.000,2,NULL,NULL,NULL,'2026-11-27 06:28:00.000'),(14,'B-20261127-02',1105.000,1000.000,105.000,2,NULL,NULL,NULL,'2026-11-27 14:30:00.000'),(15,'B-20261128-01',1038.000,1000.000,38.000,2,NULL,NULL,NULL,'2026-11-28 06:33:00.000'),(16,'B-20261128-02',1155.000,1000.000,155.000,1,'admin','设备检修保供，批准后放行',NULL,'2026-11-28 14:22:00.000'),(17,'B-20261129-01',1048.000,1000.000,48.000,2,NULL,NULL,NULL,'2026-11-29 06:31:00.000'),(18,'B-20261129-02',1095.000,1000.000,95.000,2,NULL,NULL,NULL,'2026-11-29 14:18:00.000'),(19,'B-20261130-01',1058.000,1000.000,58.000,2,NULL,NULL,NULL,'2026-11-30 06:36:00.000');
/*!40000 ALTER TABLE `mix_check` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `param_template`
--

DROP TABLE IF EXISTS `param_template`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `param_template` (
  `id` bigint NOT NULL,
  `template_name` varchar(128) NOT NULL,
  `pile_no` varchar(64) DEFAULT NULL,
  `order_type` int NOT NULL,
  `params_json` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci,
  `created_by` varchar(64) DEFAULT NULL,
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_param_template_name` (`template_name`),
  KEY `idx_param_template_pile` (`pile_no`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `param_template`
--

LOCK TABLES `param_template` WRITE;
/*!40000 ALTER TABLE `param_template` DISABLE KEYS */;
INSERT INTO `param_template` VALUES (1,'取料标准参数-A01','A-01',1,'{\"speed\":1.2,\"load\":800,\"feeder\":0.85}','admin','2026-11-03 01:45:49.057'),(2,'取料标准参数-A01','A-01',1,'{\"speed\":1.2,\"load\":800,\"feeder\":0.85}','admin','2026-11-05 01:07:06.834');
/*!40000 ALTER TABLE `param_template` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `pile_advice`
--

DROP TABLE IF EXISTS `pile_advice`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `pile_advice` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `pile_no` varchar(64) NOT NULL,
  `advice_type` int NOT NULL COMMENT '0扩堆 1减堆',
  `current_tonnage` decimal(18,3) NOT NULL COMMENT '生成建议时的库存吨位',
  `suggested_qty` decimal(18,3) NOT NULL COMMENT '建议增减量 t',
  `available_days` decimal(10,2) DEFAULT NULL COMMENT '按近期消耗估算可支撑天数',
  `reason` varchar(512) NOT NULL COMMENT '建议依据',
  `basis_json` text COMMENT '计算依据快照（阈值/消耗窗口/偏差趋势）',
  `status` int NOT NULL DEFAULT '0' COMMENT '0待确认 1已采纳 2已忽略',
  `decided_by` varchar(64) DEFAULT NULL,
  `decided_at` datetime(3) DEFAULT NULL,
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_advice_status` (`status`,`created_at`),
  KEY `idx_advice_pile` (`pile_no`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='S2.7 扩堆减堆建议与采纳率台账（仅建议不下发，保留人工确认）';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `pile_advice`
--

LOCK TABLES `pile_advice` WRITE;
/*!40000 ALTER TABLE `pile_advice` DISABLE KEYS */;
INSERT INTO `pile_advice` VALUES (1,'A-01',0,19400.000,1500.000,2.40,'近7日消耗偏高，可支撑天数低于3天黄色线','{\"redDays\":1,\"yellowDays\":3,\"windowDays\":7}',1,'u1004','2026-11-24 10:30:00.000','2026-11-24 09:00:00.000'),(2,'A-02',1,12800.000,800.000,12.50,'库存高于设定上限，建议减堆释放库容','{\"overstockTonnage\":18000}',0,NULL,NULL,'2026-11-24 09:00:00.000'),(3,'B-01',0,9500.000,1200.000,2.80,'可支撑天数接近黄色预警线','{\"redDays\":1,\"yellowDays\":3,\"windowDays\":7}',2,'u1004','2026-11-24 11:00:00.000','2026-11-24 09:00:00.000');
/*!40000 ALTER TABLE `pile_advice` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s01`
--

DROP TABLE IF EXISTS `plan_s01`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s01` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '阶段',
  `c2` text COMMENT '周期',
  `c3` text COMMENT '目标',
  `c4` text COMMENT '任务数',
  `c5` text COMMENT '总工时(人天)',
  `c6` text COMMENT '核心交付物',
  `c7` text COMMENT '阶段通过标志（不达标不进下一阶段）',
  `c8` text COMMENT '负责角色',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=33 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='1-总览与阶段计划';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s01`
--

LOCK TABLES `plan_s01` WRITE;
/*!40000 ALTER TABLE `plan_s01` DISABLE KEYS */;
INSERT INTO `plan_s01` VALUES (1,1,'智能料场系统开发任务计划 · 总览',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'依据：2026-10-16 料场优化会议（主持/整理：吴勇；参加：吴勇、王文景、许舟）｜文档来源：任务分析报告 + 技术实现方案 + 实施执行手册｜工时单位：人天（1人天=8小时）',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'阶段','周期','目标','任务数','总工时(人天)','核心交付物','阶段通过标志（不达标不进下一阶段）','负责角色'),(4,4,'阶段一\n数据可信','0-1 月','让料堆数据变成共享的、可追溯的、可信的','6','49','料堆台账服务（MySQL）\n标定上报接口\n双库对比任务\n物料预警引擎','① 标定结果 100% 入库，断网可补传\n② 双库对比偏差率与人工核算一致\n③ 至少有 1 条偏差完成完整归因\n④ 物料预警能在工序前给出可支撑天数','后端×2\nWPF客户端×1\n测试×1'),(5,5,'阶段二\n堵漏洞+提效率','1-3 月','防混料闭环 + 减少人工统计与重复劳动','7','50','进出料规则引擎\n交接班看板\n作业进度看板\n日报自动生成\n参数模板\nAPS协同扩堆','① 余料未处理时确实能拦住操作（非仅提示）\n② 豁免须上级确认，审批记录可查\n③ 交接班全程无口头交代\n④ 日报 80% 自动生成且每行可追溯\n⑤ 扩堆建议采纳率 > 70%','后端×2\n前端×2\n测试×1'),(6,6,'阶段三\n架构+闭环','3-6 月','统一入口 + L2 从\"传参数\"到\"能闭环\"','6','80','WinCC 嵌入 POC\n指令-反馈配对机制\n参数调优台账\n工艺模型优化\n统一门户权限\n堆料双模式','① 单入口登录完成，WPF 不再独立弹出\n② 指令可反馈验证，偏差率有量化指标\n③ 四岗位按权限各看各页，底层同源','后端×1\n前端×1\nWPF×1\n测试×1\n架构×1'),(7,7,'阶段四\n安全+远期','6-12 月','防碰撞保底 + 大模型从\"探索\"降级为\"辅助\"','5','54','防碰撞预警版（独立实时链路）\n自动停车评估报告\n报表硬规则校验\n大模型辅助分析（可选）\n全局模型集群蓝图','① 防碰撞预警运行满 3 个月并出误报率报告\n② 报表硬规则校验准确率 100%\n③ 大模型若启动，四条前置条件全满足','后端×1\n前端×1\n算法×1\n安全评审×1'),(8,8,'合计（开发净工时）','0-12 月','—','24','233','—','—','—'),(9,10,'【关键路径】S1.2 建台账 → S1.3 标定上报 → S1.5 双库对比 → S1.6 物料预警 → S2.2 强制阻断 → S2.7 APS协同 → S3.2 指令闭环 → S4.1 防碰撞预警',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(10,11,'【核心判据】整个项目是否成功，只看一件事：人员3 完成标定后，数据当天进入台账并被其他人看到。若 S1.2/S1.3 不通，后续 22 个任务全部无意义——它们都建立在\"料堆数据是共享的\"这一前提上。',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(11,13,'【工作表导航】本计划表共 19 个工作表：1–8 为原始框架（阶段/准备/主表/数据库/自检/工时/接口契约/风险），3b 为排期示意（由主表迁出以解决列宽冲突），9–18 为本次新增的研发管理细化表（接口任务/功能点WBS/迭代批次/产出物/测试/缺陷/需求矩阵/变更/部署上线/运维交接）。',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(12,14,'工作表','类型','用途','主要使用人','更新频率','关键内容',NULL,NULL),(13,15,'1-总览与阶段计划','框架','阶段目标、周期、阶段通过标志与关键路径','管理层/PM','每阶段','4阶段／24任务／233人天／M0-M5六个里程碑',NULL,NULL),(14,16,'2-前期准备清单','框架','S1.1 的 10 项前置条件确认与访谈记录','PM/AR/OPS','每周','P1~P10 及对后续任务的影响',NULL,NULL),(15,17,'3-开发任务计划表','框架主表','24 个任务的工作内容、交付物、验收标准与工时','全员/PM','每周','13 列主表，合计 233 人天',NULL,NULL),(16,18,'3b-排期示意表','框架','12 周（阶段一+二）任务周次分布示意','PM/全员','每批次','W1–W12；阶段三四排期见\"11-迭代批次与里程碑\"',NULL,NULL),(17,19,'4-MySQL表结构','框架','7 张表 65 字段设计与建表 DDL','BE','按需','只增不改／只存路径／服务端版本号三原则',NULL,NULL),(18,20,'5-功能模块注意事项','框架','各模块\"必须做到／绝对不要做\"开发自检清单','全员','评审前','19 个模块的正负向清单与最易犯的一个错',NULL,NULL),(19,21,'6-角色分工与工时汇总','框架','8 个角色×4 阶段工时分摊 + 24 任务×角色明细','PM','估工修订时','合计 233 人天，与任务表逐行核对一致',NULL,NULL),(20,22,'7-接口契约与协作约定','框架','12 个接口的路径/字段/错误码与 6 条协作约定','BE/FE/WP','契约变更时','A1~A12＋协作六条',NULL,NULL),(21,23,'8-风险登记表','框架','12 项风险的等级、触发迹象、应对与责任人','PM','每周例会','R1~R12 及关联任务',NULL,NULL),(22,24,'9-接口开发任务分解','新增','12 个接口拆为 36 个可排期的开发任务','BE/FE/WP/QA','每周','契约冻结／服务端实现／客户端接入联调三段式，合计 26 人天（233 内子集）',NULL,NULL),(23,25,'10-WBS功能点明细','新增','24 个任务拆到功能点级（三/四级编号 178 条）','全员','每周','合计 233 人天，逐任务与任务表核对一致',NULL,NULL),(24,26,'11-迭代批次与里程碑','新增','15 个批次的起止、目标、交付物、演示与验收方式、出口准则','PM','每批次','B1~B15 + M0~M5 + 任务×批次×里程碑映射',NULL,NULL),(25,27,'12-每日每周产出物','新增','站会/周会产出物提交与状态跟踪（23 项）','全员','每日','每日6项／每周11项／阶段6项',NULL,NULL),(26,28,'13-测试用例设计表','新增','57 条用例的前置条件/步骤/预期/工时','QA','每批次','P0 46 条／P1 11 条；自动化 21.7 + 手工 8.2 人天',NULL,NULL),(27,29,'14-缺陷跟踪表','新增','缺陷登记、分级、根因与闭环跟踪（20 条）','QA/全员','每日','含 12 项风险预登记缺陷 + 致命缺陷分级',NULL,NULL),(28,30,'15-需求跟踪矩阵','新增','需求→任务→功能点→接口→用例全链路追溯（44 条）','PM/QA','每月','需求编号 REQ-001~REQ-044',NULL,NULL),(29,31,'16-需求变更控制','新增','变更登记、影响评估与决策留痕（14 条）','PM','每次变更','含工作/进度影响评估，驳回项同样留档',NULL,NULL),(30,32,'17-部署上线与回滚','新增','部署计划、5 轮灰度方案与 8 项回滚预案','AR/PM/OPS','上线前','含回滚触发条件与 30 分钟回滚时限',NULL,NULL),(31,33,'18-上线检查清单与运维交接','新增','32 项上线检查 + 12 项运维交接','PM/OPS','上线前','含 5 项一票否决项与交接物清单',NULL,NULL),(32,35,'【2026-10-30 落地进展】架构骨架已可运行：后端编译 0 错误、单测 31/31 通过、前端构建 0 类型错误、API 契约 21 路由全部匹配、端到端链路（登录→台账→标定→防混料→预警）已验证通过。本轮新增认证体系（S1.7/S1.8）与部署数据库工作表（表19）。',NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s01` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s02`
--

DROP TABLE IF EXISTS `plan_s02`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s02` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '编号',
  `c2` text COMMENT '要确认什么',
  `c3` text COMMENT '为什么必须先查',
  `c4` text COMMENT '找谁确认',
  `c5` text COMMENT '负责人',
  `c6` text COMMENT '截止日期',
  `c7` text COMMENT '调查结果',
  `c8` text COMMENT '对后续任务的影响',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=15 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='2-前期准备清单';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s02`
--

LOCK TABLES `plan_s02` WRITE;
/*!40000 ALTER TABLE `plan_s02` DISABLE KEYS */;
INSERT INTO `plan_s02` VALUES (1,1,'前期准备与前置条件确认表',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'S1.1 是全项目的阻塞项。四项任一查不清都会导致返工，其中第 1 项直接决定 S1.3 的工作量（1周 vs 3周）。建议 3 天内完成，本表可作为访谈记录直接填写。',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'编号','要确认什么','为什么必须先查','找谁确认','负责人','截止日期','调查结果','对后续任务的影响'),(4,4,'P1','WPF 现有数据出口在哪？标定完成后体积/边界参数能否从系统取出？','决定 S1.3 改造量：能直接取→1周；只能改界面→需先做落库改造→3周。这是全项目最大变量。','原 WPF 开发方',NULL,NULL,NULL,NULL),(5,5,'P2','翻车机来料计划 / 汽车矿 / 挖机任务量，数据分别在哪个系统？','决定 S2.4 看板是自动化还是人工录入看板。若为纸面台账，第一版须标注\"数据更新时间\"','调度/计划岗',NULL,NULL,NULL,NULL),(6,6,'P3','3D扫描库存与计量秤库存的统计时点如何对齐？（按班次？按自然日？）','时点不对齐则 S1.5 双库对比不成立，偏差率全部失真','计量/仪表岗',NULL,NULL,NULL,NULL),(7,7,'P4','WinCC 版本与授权情况？新余项目嵌入实际遇到哪些问题？','决定 S3.1 是直接推进还是先做 POC，避免踩同类坑','IT/电气',NULL,NULL,NULL,NULL),(8,8,'P5','计量秤、3D扫描仪、受料槽称重、皮带计量的数据接口协议与采集频率？','S1.5/S2.1/S2.2 的取数基础；皮带计量能否按批次可靠分段（中途断电/换批未记录会导致累积量错乱）','电气/仪表',NULL,NULL,NULL,NULL),(9,9,'P6','生产工序与料堆的对应关系？各工序的日均消耗量从哪来？','S1.6 物料预警的输入；无消耗量数据则预警无法计算可用天数','工艺/调度',NULL,NULL,NULL,NULL),(10,10,'P7','四个岗位的班制安排（是否轮班？每班几人？）','S2.3 交接班看板必须支持轮班与交接确认；也影响 S1.6 预警的推送时段','车间调度',NULL,NULL,NULL,NULL),(11,11,'P8','现有账号体系/统一登录方式？是否已有企业 SSO？','S3.5 统一门户权限的基础；也决定 S1.2 记录操作人如何取值','IT',NULL,NULL,NULL,NULL),(12,12,'P9','点云数据单份典型大小？日均产生多少份？保留策略？','S1.2 决定点云只存路径还是需要对象存储；也影响存储容量规划','原WPF开发方',NULL,NULL,NULL,NULL),(13,13,'P10','服务器/数据库资源规格？MySQL 可用版本？是否允许新增实例？','决定 S1.2 台账服务的部署方案与是否需要独立数据库服务器','IT',NULL,NULL,NULL,NULL),(14,15,'【说明】P1~P4 是实施执行手册 S1.1 定义的四项硬前置；P5~P10 为本次排期补充的补充确认项，可与 P1~P4 并行访谈。填完本表后，请据此修订\"3-开发任务计划表\"中对应任务的人天估算。',NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s02` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s03`
--

DROP TABLE IF EXISTS `plan_s03`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s03` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '任务号',
  `c2` text COMMENT '阶段',
  `c3` text COMMENT '功能模块',
  `c4` text COMMENT '任务名称',
  `c5` text COMMENT '具体工作内容（做什么）',
  `c6` text COMMENT '交付物',
  `c7` text COMMENT '前置依赖',
  `c8` text COMMENT '负责角色',
  `c9` text COMMENT '投入人天',
  `c10` text COMMENT '并行度',
  `c11` text COMMENT '优先级',
  `c12` text COMMENT '验收标准（可测量）',
  `c13` text COMMENT '注意事项 / 易错点',
  `c14` text,
  `c15` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=34 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='3-开发任务计划表';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s03`
--

LOCK TABLES `plan_s03` WRITE;
/*!40000 ALTER TABLE `plan_s03` DISABLE KEYS */;
INSERT INTO `plan_s03` VALUES (1,1,'开发任务计划表（按功能模块拆分 · 共 24 个任务）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'角色：BE=后端 FE=前端 WP=WPF客户端 QA=测试 AR=架构 PM=项目管理 OPS=现场/工艺 SEC=安全评审\n工时单位：人天｜前置依赖列填写任务编号｜验收标准必须可测量',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'任务号','阶段','功能模块','任务名称','具体工作内容（做什么）','交付物','前置依赖','负责角色','投入人天','并行度','优先级','验收标准（可测量）','注意事项 / 易错点',NULL,NULL),(4,4,'S1.1','一','前期准备','确认四项前置技术条件','1) 访谈原WPF开发方确认标定数据出口；2) 向调度/计量岗确认任务数据与统计时点；3) 向IT确认WinCC版本与新余项目经验；4) 输出书面结论','《前置条件确认表》（Sheet2）','—','PM+AR','3','4项可并行','P0','四项均有书面结论（能取/不能取/在哪个系统/什么版本）','第1项是最大变量。若结论为\"不能取出\"，需当场评估是否改造原WPF，不能默认\"应该能取\"',NULL,NULL),(5,5,'S1.2','一','料堆台账','建台账服务与核心表结构','1) MySQL 建库建表（stockpile/calib_record）；2) 实现版本号生成器（服务端统一分配，格式V+日期+序号）；3) 实现台账查询接口（按堆号/时间/版本）；4) 建索引策略','建表SQL + 台账服务 + 查询接口','S1.1(P1,P9,P10)','BE','12','可与S1.3接口先行','P0','① 标定后3秒内可查calib_record ② stockpile.calib_ver与最新流水一致 ③ 连续标定同堆10次生成10个不重复版本号 ④ 代码中不存在任何UPDATE calib_record的路径','① 标定记录永不UPDATE只INSERT（历史版本被改则月度与当日对不上账）② 版本号必须服务端生成（客户端拼会并发冲突）③ 点云只存路径引用不存本体（否则DB膨胀）④ 报表必须能标注版本号',NULL,NULL),(6,6,'S1.3','一','WPF标定上报','WPF标定结果上报与离线队列','1) 在WPF标定页\"边界确认\"后增加上报调用；2) 实现本地队列暂存与自动重传（后台定时或空闲触发）；3) 界面状态区改造：区分\"标定完成\"与\"入库完成\"两套提示；4) 错误码分级处理','WPF上报模块 + 离线队列 + 状态提示','S1.2','WP','10','可与S1.4并行','P0','① 正常网络标定后3秒入库 ② 断网标定10次界面不报错不卡顿队列累计10条 ③ 恢复网络自动补传队列清空 ④ 断网期间数据与在线数据无差别','① 上报失败绝不能中断现场作业（这是操作员弃用系统的最常见原因）② 提示文案必须严格区分\"标定完成\"与\"入库完成\"，否则操作员会重复标定 ③ 队列必须保持FIFO顺序 ④ 错误码要分级：网络失败可重试/数据非法不可重试，混一起会无限重试',NULL,NULL),(7,7,'S1.4','一','料堆台账','标定异常波动拦截','1) 标定完成后自动比对上一版本体积；2) 阈值判定与提示（配置化）；3) 复核状态入库；4) 连续同向偏移趋势检测','波动检测服务 + 复核记录','S1.2','BE','5','可与S1.3并行','P0','① 小幅正常标定(±10%)不弹窗 ② 大幅异常标定(+30%)弹窗且拦截成功 ③ 复核记录入库可查\"谁在何时复核\"','阈值定低会天天弹窗，最终操作员习惯性直接点确认，拦截就废了。初始值：单次±15%、连续3次同向累计>10%提示传感器漂移、体积≤0直接拦截。上线后按真实数据调整',NULL,NULL),(8,8,'S1.5','一','双库对比','对比任务与偏差归因机制','1) 每日班次末触发对比任务；2) 扫描库存与计量库存按堆号+日期对齐；3) 偏差率计算与三级分级（<2%正常/2-5%警告/>5%严重）；4) 严重项生成工单推送；5) 归因录入接口与归因类型枚举；6) 按归因类型的趋势统计','对比任务 + 偏差台账 + 归因录入页','S1.1(P3,P5), S1.2','BE','12','与S1.4并行','P0','① 对比结果能定位到具体堆号，偏差率与人工核算一致 ② 至少1条偏差完成完整归因（硬标准）③ 能按归因类型做趋势统计 ④ 连续3天同向偏移能自动标记疑似设备问题','归因字段必须与对比同时上线，不是可选项。只做对比不做归因，三个月后会出现\"知道数据不准但依然不准\"，管理层反而更焦虑。归因类型：计量秤漂移/扫描标定偏差/皮带称重误差/人工录入错误/实际混料/待定',NULL,NULL),(9,9,'S1.6','一','物料预警','物料充足性预警引擎','1) 拉取各堆当前库存；2) 从排程取未来N小时各工序需求量；3) 计算可用天数=当前库存÷日均消耗；4) 三级分级预警推送；5) 看板首页置顶展示','预警引擎 + 预警推送 + 看板预警区','S1.2, S1.1(P6)','BE+FE','7','可与S1.5并行','P0','① 能在工序开始前给出每个堆可支撑天数 ② 人为把某堆库存改到阈值以下，预警1分钟内触发 ③ 预警推送到正确的人（人员1、4）','这是会议中被两次提及但唯一无技术方案的业务痛点，也是台账建成后最直接的应用。需求侧数据若不完整，预警会不准——先按工序做粗粒度，再迭代',NULL,NULL),(10,10,'S2.1','二','防混料','进出料比对规则（只提示模式）','1) 受料槽称重与皮带批次累积量取数；2) 余料=受料槽实时称重−本批皮带累计；3) 超阈值黄色提示但不拦截；4) 记录全部余料数据；5) 两周后输出余料分布报告','规则引擎v1（提示模式）+ 余料数据采集','S1.5, S1.1(P5)','BE','6','独立任务','P1','① 运行满2周收集到足够样本 ② 输出余料分布报告（P50/P90/最大值/出现频次/传感器波动幅度）作为S2.2阈值依据 ③ 期间无任何拦截动作','必须先只提示2周校准阈值。阈值不准就强制拦截会导致频繁误拦，操作员立刻学会\"随手点豁免\"，等第二步开强制时机制已形同虚设',NULL,NULL),(11,11,'S2.2','二','防混料','进出料比对强制阻断','1) 切换按钮前置置灰逻辑；2) \"已清空\"与\"申请豁免\"两个出口；3) 豁免必须填原因+上级确认（不可由操作员自行放行）；4) mix_check表落库；5) 豁免次数统计','规则引擎v2（强制模式）+ 前端阻断UI','S2.1','BE+FE','8','可与S2.3并行','P1','① 有余料时切换按钮确实被拦住（非仅提示）② 豁免流程完整走通且审批记录可查 ③ 阈值取自S2.1真实数据 ④ 首月豁免次数在合理范围（过多说明阈值过严）','豁免必须有上级确认，否则操作员会自己给自己放行。提示要\"前置\"——最好在按钮处直接置灰，而非点击后才弹提示',NULL,NULL),(12,12,'S2.3','二','协同看板','交接班作业跟踪看板','1) 看板首页三区：本班未完成任务/各堆尾料情况/下一班注意事项；2) 尾料数据直接读台账；3) 交接确认动作落库（双方身份+时间）；4) 未完成任务快照','交接班看板页 + shift_handover表','S1.2, S1.1(P2,P7)','FE+BE','8','可与S2.2并行','P1','① 交接班能一眼看完所有待办无需翻记录 ② 交接确认落库双方身份与时间可查 ③ 尾料数据来自台账而非人工填写','页面放首页不放二级菜单——交接班是\"一眼扫完\"的需求。数据源缺失时第一版允许人工补充但必须标明\"是否自动\"，让使用者和主管知道可信度差异',NULL,NULL),(13,13,'S2.4','二','协同看板','作业进度看板','1) 整合翻车机来料计划/汽车矿/挖机任务量；2) 大机执行状态与已完成量；3) 计划vs实际自动对比；4) 数据来源与更新时间标注','作业进度看板页','S1.1(P2)','FE+BE','6','可与S2.3并行','P1','① 四类任务量与执行状态同屏可见 ② 每块数据标注来源与更新时间 ③ 计划vs实际自动对比无需人工汇总','最大风险是数据源缺失导致看板沦为\"人工录入看板\"，反而增加工作量。源打通后自动替换',NULL,NULL),(14,14,'S2.5','二','报表','日报自动生成与可追溯','1) 汇总台账日数据+作业执行数据+偏差清单；2) 偏差项自动标红并给可能原因；3) 每行数据可点开看\"基于哪次标定\"+\"关联哪条指令\"；4) 归档导出','日报页 + 报表服务','S1.2, S1.5, S2.4','BE+FE','8','可与S2.6并行','P1','① 80%以上内容自动生成 ② 任一行数据可追溯到具体标定版本 ③ 生成时间从1小时降到10分钟以内 ④ 人工部分仅做核对与补充说明','可追溯性是核心——数字和实物对不上时要能追到具体标定记录。日报要\"自动生成后核对\"而非\"人工汇总\"',NULL,NULL),(15,15,'S2.6','二','作业下发','作业参数预设模板','1) 模板CRUD（常用作业组合存为模板）；2) 一键调用仅改变化项；3) 操作员可自定义模板；4) 模板只存参数不下发指令','作业下发页模板功能','S2.4','FE','5','可与S2.5并行','P1','① 同类作业参数录入时间下降50%以上 ② 模板可由操作员自定义不限开发预设 ③ 模板调用后仍需人工确认才下发','这是唯一直接减少操作动作的功能，立项时最容易被认可。模板不下发指令，必须人工确认后执行',NULL,NULL),(16,16,'S2.7','二','APS协同','协同扩堆减堆功能','1) 扩堆规则书面化（堆位将满/堆体不合规/工序切换）；2) 根据源头数据自动生成扩堆减堆计划；3) 作为APS内协同模块不做独立入口；4) 保留人工确认环节；5) 采纳率统计','APS协同模块 + 扩堆计划页','S1.2, S1.5, S2.3','BE+FE','9','依赖S1.5','P1','① 操作工不再需手动画图核对料堆 ② 自动建议采纳率>70%（低于此说明规则或数据有问题）③ 保留人工确认不自动下发','强依赖阶段一。料堆数据不准时自动扩堆建议会直接误导操作。规则必须先书面化再开发，不要边开发边定规则',NULL,NULL),(17,17,'S3.1','三','架构整合','Web/WPF嵌入WinCC（POC先行）','1) 提取新余项目踩坑记录；2) 用小模块做POC验证WPF控件在WinCC内的渲染/性能/交互；3) POC通过后评估全量推进；4) 统一入口与免登单点','POC报告 + 嵌入方案','S1.1(P4), S2.3','AR+WP','16','POC可并行','P2','① POC验证通过（渲染无异常、性能可接受、交互正常）② 给出是否全量推进的明确结论 ③ 嵌入后单入口登录生效','嵌入只是把两个软件放进一个窗口，不解决数据不共享（数据已在阶段一打通）。阶段一未完就动入口结构会放大返工风险',NULL,NULL),(18,18,'S3.2','三','L2闭环','指令-反馈配对机制','1) 指令下发记录（指令号/参数/目标堆/计划量/时间）；2) 执行完成自动匹配最新标定量；3) 计算实际完成量与偏差回填；4) 三项评价指标定义（单次偏差率/响应时间/超调幅度）；5) 偏差原因区分（参数错/传感器抖动/提前离场/形态异常）','指令台账 + 配对服务 + 指标统计','S1.2, S1.5','BE','14','可与S3.3并行','P2','① 指令可自动关联到实测结果 ② 偏差率/响应时间/超调幅度三项指标可查 ③ 能区分\"控制精度问题\"与\"执行环境问题\"','这是三阶段路径中D1环节，是后两环的唯一数据来源，实际优先级应高于其在三阶段中的位次。没有指标就无法判断\"是否变好\"',NULL,NULL),(19,19,'S3.3','三','L2闭环','参数调优台账','1) 调参记录表（场景/原参数/新参数/调整依据/实际效果/结论）；2) 调参历史查询；3) 效果统计','调参台账页','S3.2','BE+FE','8','可与S3.2并行','P2','① 调参记录完整可查 ② 同类场景的历史调整可检索复用 ③ 效果统计能支撑S3.4工艺模型优化','这是\"料场大脑\"最原始的知识沉淀形式。避免同样的错误反复调',NULL,NULL),(20,20,'S3.4','三','L2闭环','单一工艺模型优化（切入/取放料）','1) 基于S3.2/S3.3的偏差样本识别规律；2) 逐个工艺环节优化计算模型；3) 新旧模型对比验证；4) 灰度切换','工艺模型v2 + 验证报告','S3.2, S3.3','BE+AR','18','需样本积累','P2','① 目标工艺环节偏差率较原模型下降 ② 新旧模型对比数据完整 ③ 灰度期间无异常回退','需S3.2/S3.3积累2-3个月偏差样本才能识别规律，不能急于求成。这是确定性的、可验证的，优先级应高于大模型预判',NULL,NULL),(21,21,'S3.5','三','架构整合','统一门户与角色权限','1) 单点登录；2) 按岗位分配可见页面（人员1/2/3/4各看各的）；3) 底层统一读台账；4) 操作人身份贯通到台账记录','统一门户 + 权限矩阵','S2.3, S1.1(P8)','BE+FE+AR','12','依赖S2.3','P2','① 四岗位登录后各看到自己的岗位视图 ② 同一份台账数据被四岗位共同消费 ③ 操作人身份在标定/指令/豁免记录中可追溯','权限设计的意义：四人各看各页但底层同源——这是\"协作\"的本质，不是互相看对方的屏幕',NULL,NULL),(22,22,'S3.6','三','堆料操作','堆料日常/快速双模式','1) 先优化日常模式操作路径（缩短步骤）；2) 快速模式：抬臂一键作业；3) 模式切换需主动且不自动记忆；4) 安全互锁两模式同等生效；5) 首次使用图文引导；6) 快速模式限定考核通过账号','双模式操作面板 + 引导页','S1.1, S2.6','WP+FE','12','可与S3.5并行','P2','① 日常模式操作步骤缩短且不改变安全逻辑 ② 快速模式限考核通过账号可用 ③ 两模式安全互锁均生效 ④ 快速模式切回需手动','先做日常模式优化再上快速模式——前者不改变安全逻辑风险极低且能直接降低门槛。快速模式不做自动记忆，避免安全状态被静默改变',NULL,NULL),(23,23,'S4.1','四','防碰撞','防碰撞预警版（独立实时链路）','1) 扫描仪高频数据接入边缘计算节点；2) 实时计算大机位置姿态与料堆形状间距；3) 超阈值界面报警（不自动停车）；4) 全程记录margin值；5) 统计误报率/提前量/坐标对齐误差','边缘计算节点 + 预警界面 + 统计报表','S1.1','BE+AR+OPS','20','独立链路','P3','① 运行满3个月并产出误报率与提前量统计报告 ② 坐标对齐误差在可接受范围 ③ 本步骤不含停车功能','关键架构决策：防碰撞不走台账服务。台账是业务级面向批处理秒级延迟可接受，防碰撞要求亚秒级连续计算，经数据库的方案不能用于防碰撞。链路：扫描仪→(高频)边缘计算→(边缘告警)画面',NULL,NULL),(24,24,'S4.2','四','防碰撞','自动停车评估（视数据决定）','1) 基于S4.1数据评估是否具备上自动停车的条件；2) 量化非必要停车的生产损失；3) 确认既有安全逻辑是否已足够；4) 安全评审；5) 给出是否实施的结论','评估报告 + 安全评审材料','S4.1','AR+SEC+OPS','12','条件触发','P3','① 误报率降至可接受水平 ② 安全评审通过 ③ 给出明确的实施或不实施结论','全场风险最高的一项。误停率高→操作员忽略报警甚至强行解除→保底机制失效；停车不及时→安全事故。宁可晚做，不要做成\"名义上的保底\"。必须过安全评审',NULL,NULL),(25,25,'S4.3','四','报表','报表硬规则校验（规则引擎）','1) 守恒校验（投入=产出+损耗，容差内）；2) 上下限校验；3) 异常值校验（偏离历史均值超X%标记）；4) 校验结果生成待处理项','规则校验引擎 + 校验报告','S2.5','BE','8','独立任务','P3','① 三类规则全部实现 ② 校验准确率100%（确定性规则不应有误判）③ 待处理项可追溯到具体报表行','明确用规则引擎而非大模型：报表校验是确定性问题，规则引擎准确率100%、成本极低、易维护；交给大模型引入幻觉风险，而这类报表是要上报的',NULL,NULL),(26,26,'S4.4','四','智能分析','大模型辅助分析（降级项·可选）','1) 确认四条启动条件全部满足；2) 提取规则无法判定的疑似异常；3) 大模型输出分析建议供参考；4) 建议采纳与否记录；5) 明确AI责任边界（只给建议、执行仍由人）','大模型辅助分析模块（可选）','S1.2, S1.5, S4.3','BE+AR','10','条件触发','P3','① 四条前置条件全满足 ② 大模型输出仅作参考不参与最终判定 ③ 建议采纳与否有记录 ④ 责任边界有书面约定','启动条件：S1.2完成+S1.5上线+积累6个月可追溯数据+明确AI责任边界。明确不做：不做报表最终判定（S4.3的事）、不下发指令、在数据质量不达标时建模',NULL,NULL),(27,27,'S4.5','四','架构蓝图','全局模型集群（架构蓝图·不排期）','1) 梳理各局部模型的数据链路；2) 设计全局最优解的求解思路；3) 形成架构蓝图文档；4) 记录实施前置条件','全局架构蓝图文档','S3.4','AR','4','不排期','P3','① 蓝图文档完成并经评审 ② 明确实施前置条件与所需资源','作为架构蓝图记录，暂不排期实施。前置依赖S3.4单一工艺模型优化完成',NULL,NULL),(28,28,'合计',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(29,30,'__probe3__',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(30,31,'S1.7','一','认证与账号','用户体系与岗位角色模型','1) 新增 SysUser 实体（账号/姓名/BCrypt哈希/岗位/班组/启用状态/失败次数/锁定时间）；2) 新增 JobRole 枚举（人员1调度/人员2库存/人员3标定/人员4报表/管理员）；3) 落库 sys_user 表并加 uk_user_name 唯一索引','SysUser 实体 + JobRole 枚举 + sys_user 表','S1.2','BE','6','可并行','P0','① 账号唯一约束生效 ② 密码仅存 BCrypt 哈希 ③ 连续失败达阈值自动锁定 ④ 四个岗位均可正常登录','岗位即权限边界——按岗位授权而非组织架构，减少维护成本。实体属性只读，状态变更必须走领域方法',NULL,NULL),(31,32,'S1.8','一','认证与账号','登录接口与令牌签发','1) AuthAppService：账号查询→BCrypt 校验→锁定判定→签发 JWT；2) AuthController 三个接口（login/me/change-password）；3) 所有业务控制器加 [Authorize]，登录接口 [AllowAnonymous]','POST /api/auth/login 等 3 个接口','S1.7','BE','8','依赖S1.7','P0','① 正确账号签发可用令牌 ② 错误密码与不存在账号返回相同提示 ③ 无令牌访问业务接口返回 401 ④ 改密后原密码失效','登录失败不区分\"账号不存在\"与\"密码错误\"——否则可通过响应差异枚举出有效账号。JWT 密钥不足 32 位时服务拒绝启动',NULL,NULL),(32,33,'合计',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(33,39,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,'0');
/*!40000 ALTER TABLE `plan_s03` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s04`
--

DROP TABLE IF EXISTS `plan_s04`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s04` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '任务号',
  `c2` text COMMENT '任务名称',
  `c3` text COMMENT 'W1',
  `c4` text COMMENT 'W2',
  `c5` text COMMENT 'W3',
  `c6` text COMMENT 'W4',
  `c7` text COMMENT 'W5',
  `c8` text COMMENT 'W6',
  `c9` text COMMENT 'W7',
  `c10` text COMMENT 'W8',
  `c11` text COMMENT 'W9',
  `c12` text COMMENT 'W10',
  `c13` text COMMENT 'W11',
  `c14` text COMMENT 'W12',
  `c15` text,
  `c16` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=27 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='3b-排期示意表';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s04`
--

LOCK TABLES `plan_s04` WRITE;
/*!40000 ALTER TABLE `plan_s04` DISABLE KEYS */;
INSERT INTO `plan_s04` VALUES (1,2,'【说明】本表由原\"3-开发任务计划表\"内的排期示意块独立成表（原位置与13列主表共用列，导致列宽互相冲突、示意图不可读）。W1–W12 仅覆盖阶段一 + 阶段二（约 3 个月，对应总览的 0-3 月）；阶段三（3-6 月）与阶段四（6-12 月）的完整排期见\"11-迭代批次与里程碑\"，其中含每批次起止日期、目标、交付物、演示与验收方式、出口准则与 5 个里程碑。数字 1 表示该任务在该周有投入，0 表示无。S4.2~S4.5 属阶段四，不在本 12 周示意图范围内。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'任务号','任务名称','W1','W2','W3','W4','W5','W6','W7','W8','W9','W10','W11','W12',NULL,NULL),(3,4,'S1.1','前置条件确认','1','1','0','0','0','0','0','0','0','0','0','0',NULL,NULL),(4,5,'S1.2','建台账服务','0','1','1','0','0','0','0','0','0','0','0','0',NULL,NULL),(5,6,'S1.3','WPF标定上报','0','0','1','1','0','0','0','0','0','0','0','0',NULL,NULL),(6,7,'S1.4','异常波动拦截','0','0','0','1','1','0','0','0','0','0','0','0',NULL,NULL),(7,8,'S1.5','双库对比归因','0','0','1','1','1','0','0','0','0','0','0','0',NULL,NULL),(8,9,'S1.6','物料预警','0','0','0','0','1','1','0','0','0','0','0','0',NULL,NULL),(9,10,'S2.1','比对规则(提示)','0','0','0','0','0','1','1','0','0','0','0','0',NULL,NULL),(10,11,'S2.2','强制阻断','0','0','0','0','0','0','0','1','1','0','0','0',NULL,NULL),(11,12,'S2.3','交接班看板','0','0','0','0','0','1','1','1','0','0','0','0',NULL,NULL),(12,13,'S2.4','作业进度看板','0','0','0','0','0','0','0','1','1','0','0','0',NULL,NULL),(13,14,'S2.5','日报自动生成','0','0','0','0','0','0','0','0','1','1','0','0',NULL,NULL),(14,15,'S2.6','参数模板','0','0','0','0','0','0','0','0','0','1','0','0',NULL,NULL),(15,16,'S2.7','APS协同扩堆','0','0','0','0','0','0','0','0','0','0','1','1',NULL,NULL),(16,17,'S3.1','WinCC嵌入POC','0','0','0','0','0','0','0','0','0','0','1','1',NULL,NULL),(17,18,'S3.2','指令-反馈配对','0','0','0','0','0','0','0','0','0','0','1','1',NULL,NULL),(18,19,'S3.3','参数调优台账','0','0','0','0','0','0','0','0','0','0','1','1',NULL,NULL),(19,20,'S3.4','工艺模型优化','0','0','0','0','0','0','0','0','0','0','0','1',NULL,NULL),(20,21,'S3.5','统一门户权限','0','0','0','0','0','0','0','0','0','0','0','1',NULL,NULL),(21,22,'S3.6','堆料双模式','0','0','0','0','0','0','0','0','0','0','0','1',NULL,NULL),(22,23,'S4.1','防碰撞预警','0','0','0','0','0','0','0','0','0','0','0','1',NULL,NULL),(23,24,'S4.2','自动停车评估','0','0','0','0','0','0','0','0','0','0','0','0',NULL,NULL),(24,25,'S4.3','报表硬规则校验','0','0','0','0','0','0','0','0','0','0','0','0',NULL,NULL),(25,26,'S4.4','大模型辅助分析','0','0','0','0','0','0','0','0','0','0','0','0',NULL,NULL),(26,27,'S4.5','全局模型集群(蓝图)','0','0','0','0','0','0','0','0','0','0','0','0',NULL,NULL);
/*!40000 ALTER TABLE `plan_s04` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s05`
--

DROP TABLE IF EXISTS `plan_s05`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s05` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '表名',
  `c2` text COMMENT '用途',
  `c3` text COMMENT '字段名',
  `c4` text COMMENT '类型',
  `c5` text COMMENT '允许空',
  `c6` text COMMENT '默认值',
  `c7` text COMMENT '键',
  `c8` text COMMENT '字段释义',
  `c9` text COMMENT '取值/示例',
  `c10` text COMMENT '注意事项',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=158 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='4-MySQL表结构';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s05`
--

LOCK TABLES `plan_s05` WRITE;
/*!40000 ALTER TABLE `plan_s05` DISABLE KEYS */;
INSERT INTO `plan_s05` VALUES (1,1,'MySQL 数据库表结构设计（料场台账）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'库名建议：stockyard_ledger｜字符集 utf8mb4｜排序规则 utf8mb4_general_ci｜引擎 InnoDB\n设计三原则：① 标定记录只增不改 ② 点云只存路径不存本体 ③ 版本号由服务端统一生成',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'表名','用途','字段名','类型','允许空','默认值','键','字段释义','取值/示例','注意事项'),(4,4,'stockpile','料堆当前状态（存量表）','pile_no','VARCHAR(32)','NO',NULL,'PK','堆号，全局唯一业务标识','A-01','主键。与 calib_record.pile_no 一致'),(5,5,NULL,NULL,'pile_type','VARCHAR(16)','YES','NULL','IDX','料种/堆型','铁矿粉/球团/返矿','物料预警按此维度取日均消耗量'),(6,6,NULL,NULL,'volume','DECIMAL(16,3)','NO','0',NULL,'当前体积，单位 m³','12580.500','来自最新一次标定，不手工改'),(7,7,NULL,NULL,'tonnage','DECIMAL(16,3)','NO','0',NULL,'当前重量，单位 t','18760.250','由体积×密度换算或实测'),(8,8,NULL,NULL,'calib_ver','VARCHAR(24)','NO',NULL,'IDX','当前生效的标定版本号','V20261021-03','指向 calib_record.version_no，报表据此追溯'),(9,9,NULL,NULL,'cloud_path','VARCHAR(256)','YES','NULL',NULL,'点云文件路径引用','/pc/2026/10/21/A01.pcd','只存路径不存本体，避免DB膨胀'),(10,10,NULL,NULL,'updated_at','DATETIME','NO','CURRENT_TIMESTAMP',NULL,'本行最后更新时间','2026-10-21 14:30:00','由标定上报自动更新'),(11,11,'calib_record','标定记录（流水表，只增不改）','id','BIGINT','NO',NULL,'PK,AI','自增主键','1024','AUTO_INCREMENT'),(12,12,NULL,NULL,'pile_no','VARCHAR(32)','NO',NULL,'IDX','堆号','A-01','与 stockpile.pile_no 关联'),(13,13,NULL,NULL,'version_no','VARCHAR(24)','NO',NULL,'UQ','标定版本号','V20261021-03','UNIQUE(pile_no,version_no)；服务端生成'),(14,14,NULL,NULL,'volume','DECIMAL(16,3)','NO','0',NULL,'本次标定体积 m³','12580.500','每次标定独立记录'),(15,15,NULL,NULL,'tonnage','DECIMAL(16,3)','NO','0',NULL,'本次标定重量 t','18760.250',NULL),(16,16,NULL,NULL,'boundary_json','JSON','YES','NULL',NULL,'边界参数+面/分割点','{\"faces\":[],\"splits\":[]}','面与分割点用于扫描仪复核校准'),(17,17,NULL,NULL,'operator_id','VARCHAR(32)','YES','NULL','IDX','标定操作人','U10025','留痕依据，用于责任认定'),(18,18,NULL,NULL,'scan_no','VARCHAR(32)','YES','NULL',NULL,'关联扫描批次号','SC20261021001','用于回溯当时点云'),(19,19,NULL,NULL,'recheck_flag','TINYINT','NO','0',NULL,'是否已复核（异常波动时）','0','0否 1是；S1.4 使用'),(20,20,NULL,NULL,'created_at','DATETIME','NO','CURRENT_TIMESTAMP','IDX','记录创建时间','2026-10-21 14:30:00','按此建索引便于按时间查历史'),(21,21,'work_order','作业指令（人员1下发）','id','BIGINT','NO',NULL,'PK,AI','自增主键','2048',NULL),(22,22,NULL,NULL,'order_no','VARCHAR(32)','NO',NULL,'UQ','指令编号','WO20261021001','全局唯一'),(23,23,NULL,NULL,'machine_no','VARCHAR(32)','YES','NULL','IDX','大机编号','M01',NULL),(24,24,NULL,NULL,'pile_no','VARCHAR(32)','YES','NULL','IDX','目标堆号','A-01',NULL),(25,25,NULL,NULL,'order_type','ENUM','NO',NULL,NULL,'作业类型','堆料/取料/扩堆/减堆','ENUM(\'堆料\',\'取料\',\'扩堆\',\'减堆\')'),(26,26,NULL,NULL,'plan_qty','DECIMAL(16,3)','NO','0',NULL,'计划量 t','500.000',NULL),(27,27,NULL,NULL,'actual_qty','DECIMAL(16,3)','YES','NULL',NULL,'实际完成量 t（执行后回填）','486.200','由标定增量自动回填，S3.2 配对机制'),(28,28,NULL,NULL,'status','ENUM','NO','\'待执行\'','IDX','指令状态','待执行','ENUM(\'待执行\',\'执行中\',\'已完成\',\'已取消\')'),(29,29,NULL,NULL,'issued_by','VARCHAR(32)','YES','NULL',NULL,'下发人','U10031',NULL),(30,30,NULL,NULL,'issued_at','DATETIME','YES','NULL',NULL,'下发时间','2026-10-21 09:00:00',NULL),(31,31,NULL,NULL,'finished_at','DATETIME','YES','NULL',NULL,'完成时间','2026-10-21 10:15:00','用于计算响应时间指标'),(32,32,'inventory_compare','双库对比与偏差归因','id','BIGINT','NO',NULL,'PK,AI','自增主键','4096',NULL),(33,33,NULL,NULL,'pile_no','VARCHAR(32)','NO',NULL,'IDX','堆号','A-01',NULL),(34,34,NULL,NULL,'stat_date','DATE','NO',NULL,'IDX','统计日期','2026-10-21','与扫描/计量数据时点对齐，P3 确认项'),(35,35,NULL,NULL,'scan_qty','DECIMAL(16,3)','NO','0',NULL,'扫描库存 t','18760.250','层厚×堆积值计算结果'),(36,36,NULL,NULL,'meter_qty','DECIMAL(16,3)','NO','0',NULL,'计量库存 t','18820.100','进出料计量累加结果'),(37,37,NULL,NULL,'diff_qty','DECIMAL(16,3)','NO','0',NULL,'偏差量 t','-59.850','scan_qty − meter_qty'),(38,38,NULL,NULL,'diff_rate','DECIMAL(8,4)','NO','0',NULL,'偏差率','-0.0032','diff_qty ÷ meter_qty'),(39,39,NULL,NULL,'level','ENUM','NO','\'正常\'','IDX','偏差分级','正常','ENUM(\'正常\',\'警告\',\'严重\')；<2%正常 2-5%警告 >5%严重'),(40,40,NULL,NULL,'cause_type','ENUM','YES','NULL','IDX','偏差归因类型','计量秤漂移','ENUM 六类，见下表备注；归因字段必须与对比同时上线'),(41,41,NULL,NULL,'cause_note','VARCHAR(255)','YES','NULL',NULL,'归因说明','第三天同向偏移0.4%',NULL),(42,42,NULL,NULL,'trend_flag','TINYINT','NO','0',NULL,'是否趋势性偏移','1','连续3次同向即置1，提示设备问题'),(43,43,NULL,NULL,'handled_by','VARCHAR(32)','YES','NULL',NULL,'处理人','U10042',NULL),(44,44,NULL,NULL,'handled_at','DATETIME','YES','NULL',NULL,'处理时间','2026-10-22 10:00:00',NULL),(45,45,'mix_check','防混料批次切换记录','id','BIGINT','NO',NULL,'PK,AI','自增主键','8192',NULL),(46,46,NULL,NULL,'batch_no','VARCHAR(32)','NO',NULL,'IDX','批次号','B20261021-03',NULL),(47,47,NULL,NULL,'hopper_weight','DECIMAL(16,3)','NO','0',NULL,'受料槽实时称重 kg','1250.400',NULL),(48,48,NULL,NULL,'belt_qty','DECIMAL(16,3)','NO','0',NULL,'本批皮带累计 kg','1180.000','需按批次可靠分段，中途断电/换批未记录会导致累积量错乱'),(49,49,NULL,NULL,'residue_qty','DECIMAL(16,3)','NO','0',NULL,'余料量 kg','70.400','hopper_weight − belt_qty'),(50,50,NULL,NULL,'action','ENUM','NO',NULL,NULL,'处理动作','清空','ENUM(\'清空\',\'豁免\')'),(51,51,NULL,NULL,'waived_by','VARCHAR(32)','YES','NULL',NULL,'豁免批准人','U10050','豁免时必填，不可由操作员自行放行'),(52,52,NULL,NULL,'waived_reason','VARCHAR(255)','YES','NULL',NULL,'豁免原因','计划性切换，已与调度确认','豁免时必填'),(53,53,NULL,NULL,'created_at','DATETIME','NO','CURRENT_TIMESTAMP','IDX','记录时间','2026-10-21 11:20:00',NULL),(54,54,'shift_handover','交接班记录','id','BIGINT','NO',NULL,'PK,AI','自增主键','512',NULL),(55,55,NULL,NULL,'shift_from','VARCHAR(16)','NO',NULL,NULL,'交班班次','白班',NULL),(56,56,NULL,NULL,'shift_to','VARCHAR(16)','NO',NULL,NULL,'接班班次','中班',NULL),(57,57,NULL,NULL,'handover_by','VARCHAR(32)','NO',NULL,NULL,'交班人','U10025',NULL),(58,58,NULL,NULL,'receiver_by','VARCHAR(32)','NO',NULL,NULL,'接班人','U10028',NULL),(59,59,NULL,NULL,'pending_items','JSON','YES','NULL',NULL,'未完成任务快照','[{\"batch\":\"B03\",\"car\":\"C12\"}]','交接时点的任务状态快照，便于追溯'),(60,60,NULL,NULL,'notes','VARCHAR(500)','YES','NULL',NULL,'下一班注意事项','A-02堆尾料待清',NULL),(61,61,NULL,NULL,'confirmed_at','DATETIME','NO','CURRENT_TIMESTAMP',NULL,'确认时间','2026-10-21 16:00:00',NULL),(62,62,'param_template','作业参数预设模板（S2.6）','id','BIGINT','NO',NULL,'PK,AI','自增主键','64',NULL),(63,63,NULL,NULL,'template_name','VARCHAR(64)','NO',NULL,NULL,'模板名称','A-01料堆·正常取料',NULL),(64,64,NULL,NULL,'pile_no','VARCHAR(32)','YES','NULL','IDX','适用堆号','A-01',NULL),(65,65,NULL,NULL,'order_type','ENUM','NO',NULL,NULL,'作业类型','取料','ENUM(\'堆料\',\'取料\',\'扩堆\',\'减堆\')'),(66,66,NULL,NULL,'params_json','JSON','NO',NULL,NULL,'参数集合','{\"speed\":1.2,\"arm\":30}','只存参数，不含下发动作'),(67,67,NULL,NULL,'created_by','VARCHAR(32)','YES','NULL',NULL,'创建人','U10031','操作员可自定义'),(68,68,NULL,NULL,'created_at','DATETIME','NO','CURRENT_TIMESTAMP',NULL,'创建时间','2026-10-21 10:00:00',NULL),(69,70,'【完整建表 DDL】',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(70,71,'CREATE TABLE stockpile (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(71,72,'  pile_no    VARCHAR(32)  NOT NULL COMMENT \'堆号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(72,73,'  pile_type  VARCHAR(16)  DEFAULT NULL COMMENT \'料种/堆型\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(73,74,'  volume     DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'当前体积 m3\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(74,75,'  tonnage    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'当前重量 t\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(75,76,'  calib_ver  VARCHAR(24)  NOT NULL COMMENT \'当前标定版本号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(76,77,'  cloud_path VARCHAR(256) DEFAULT NULL COMMENT \'点云文件路径引用(不存本体)\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(77,78,'  updated_at DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(78,79,'  PRIMARY KEY (pile_no), KEY idx_ver (calib_ver)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(79,80,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'料堆当前状态(存量表)\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(80,82,'CREATE TABLE calib_record (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(81,83,'  id            BIGINT NOT NULL AUTO_INCREMENT,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(82,84,'  pile_no       VARCHAR(32) NOT NULL COMMENT \'堆号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(83,85,'  version_no    VARCHAR(24) NOT NULL COMMENT \'标定版本号 V+日期+序号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(84,86,'  volume        DECIMAL(16,3) NOT NULL DEFAULT 0,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(85,87,'  tonnage       DECIMAL(16,3) NOT NULL DEFAULT 0,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(86,88,'  boundary_json JSON         DEFAULT NULL COMMENT \'边界参数+面/分割点\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(87,89,'  operator_id   VARCHAR(32) DEFAULT NULL COMMENT \'标定操作人\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(88,90,'  scan_no       VARCHAR(32) DEFAULT NULL COMMENT \'关联扫描批次\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(89,91,'  recheck_flag  TINYINT NOT NULL DEFAULT 0 COMMENT \'是否已复核\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(90,92,'  created_at    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(91,93,'  PRIMARY KEY (id), UNIQUE KEY uk_ver (pile_no, version_no),',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(92,94,'  KEY idx_created (created_at), KEY idx_operator (operator_id)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(93,95,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'标定记录(只增不改)\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(94,97,'CREATE TABLE work_order (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(95,98,'  id          BIGINT NOT NULL AUTO_INCREMENT,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(96,99,'  order_no    VARCHAR(32) NOT NULL COMMENT \'指令编号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(97,100,'  machine_no  VARCHAR(32) DEFAULT NULL COMMENT \'大机编号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(98,101,'  pile_no     VARCHAR(32) DEFAULT NULL COMMENT \'目标堆号\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(99,102,'  order_type  ENUM(\'堆料\',\'取料\',\'扩堆\',\'减堆\') NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(100,103,'  plan_qty    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'计划量t\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(101,104,'  actual_qty  DECIMAL(16,3) DEFAULT NULL COMMENT \'实际完成量t(回填)\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(102,105,'  status      ENUM(\'待执行\',\'执行中\',\'已完成\',\'已取消\') NOT NULL DEFAULT \'待执行\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(103,106,'  issued_by   VARCHAR(32) DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(104,107,'  issued_at   DATETIME DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(105,108,'  finished_at DATETIME DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(106,109,'  PRIMARY KEY (id), UNIQUE KEY uk_order (order_no),',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(107,110,'  KEY idx_pile (pile_no), KEY idx_status (status)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(108,111,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'作业指令\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(109,113,'CREATE TABLE inventory_compare (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(110,114,'  id           BIGINT NOT NULL AUTO_INCREMENT,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(111,115,'  pile_no      VARCHAR(32) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(112,116,'  stat_date    DATE NOT NULL COMMENT \'统计日期(需与两侧时点对齐)\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(113,117,'  scan_qty     DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'扫描库存t\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(114,118,'  meter_qty    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'计量库存t\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(115,119,'  diff_qty     DECIMAL(16,3) NOT NULL DEFAULT 0,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(116,120,'  diff_rate    DECIMAL(8,4)  NOT NULL DEFAULT 0,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(117,121,'  level        ENUM(\'正常\',\'警告\',\'严重\') NOT NULL DEFAULT \'正常\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(118,122,'  cause_type   ENUM(\'计量秤漂移\',\'扫描标定偏差\',\'皮带称重误差\',\'人工录入错误\',\'实际混料\',\'待定\') DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(119,123,'  cause_note   VARCHAR(255) DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(120,124,'  trend_flag   TINYINT NOT NULL DEFAULT 0 COMMENT \'趋势性偏移\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(121,125,'  handled_by   VARCHAR(32) DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(122,126,'  handled_at   DATETIME DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(123,127,'  PRIMARY KEY (id), KEY idx_date (stat_date, level), KEY idx_cause (cause_type)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(124,128,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'双库对比与偏差归因\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(125,130,'CREATE TABLE mix_check (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(126,131,'  id             BIGINT NOT NULL AUTO_INCREMENT,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(127,132,'  batch_no       VARCHAR(32) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(128,133,'  hopper_weight  DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'受料槽称重kg\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(129,134,'  belt_qty       DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'皮带累计kg\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(130,135,'  residue_qty    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT \'余料kg\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(131,136,'  action         ENUM(\'清空\',\'豁免\') NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(132,137,'  waived_by      VARCHAR(32) DEFAULT NULL COMMENT \'豁免批准人\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(133,138,'  waived_reason  VARCHAR(255) DEFAULT NULL COMMENT \'豁免原因\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(134,139,'  created_at     DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(135,140,'  PRIMARY KEY (id), KEY idx_batch (batch_no), KEY idx_action (action)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(136,141,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'防混料批次切换记录\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(137,143,'CREATE TABLE shift_handover (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(138,144,'  id            BIGINT NOT NULL AUTO_INCREMENT,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(139,145,'  shift_from    VARCHAR(16) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(140,146,'  shift_to      VARCHAR(16) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(141,147,'  handover_by   VARCHAR(32) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(142,148,'  receiver_by   VARCHAR(32) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(143,149,'  pending_items JSON DEFAULT NULL COMMENT \'未完成任务快照\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(144,150,'  notes         VARCHAR(500) DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(145,151,'  confirmed_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(146,152,'  PRIMARY KEY (id)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(147,153,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'交接班记录\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(148,155,'CREATE TABLE param_template (',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(149,156,'  id            BIGINT NOT NULL AUTO_INCREMENT,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(150,157,'  template_name VARCHAR(64) NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(151,158,'  pile_no       VARCHAR(32) DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(152,159,'  order_type    ENUM(\'堆料\',\'取料\',\'扩堆\',\'减堆\') NOT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(153,160,'  params_json   JSON NOT NULL COMMENT \'参数集合(只存参数不下发)\',',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(154,161,'  created_by    VARCHAR(32) DEFAULT NULL,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(155,162,'  created_at    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(156,163,'  PRIMARY KEY (id), KEY idx_pile (pile_no)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(157,164,') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT=\'作业参数预设模板\';',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s05` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s06`
--

DROP TABLE IF EXISTS `plan_s06`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s06` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '阶段',
  `c2` text COMMENT '功能模块',
  `c3` text COMMENT '必须做到（正向清单）',
  `c4` text COMMENT '绝对不要做（负向清单）',
  `c5` text COMMENT '最易犯的一个错',
  `c6` text COMMENT '关联任务',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=23 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='5-功能模块注意事项';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s06`
--

LOCK TABLES `plan_s06` WRITE;
/*!40000 ALTER TABLE `plan_s06` DISABLE KEYS */;
INSERT INTO `plan_s06` VALUES (1,1,'各功能模块实现要点与易错点对照表',NULL,NULL,NULL,NULL,NULL),(2,2,'本表是开发自检清单。每个模块列出\"必须做到\"与\"绝对不要做\"，评审时逐条核对。',NULL,NULL,NULL,NULL,NULL),(3,3,'阶段','功能模块','必须做到（正向清单）','绝对不要做（负向清单）','最易犯的一个错','关联任务'),(4,4,'一','料堆台账','标定记录只INSERT不UPDATE；版本号服务端生成；点云只存路径；报表可反查版本号','不要用UPDATE改历史标定；不要让WPF客户端自己拼版本号；不要把点云二进制塞进MySQL','标定表被\"顺手改一下\"——历史一改，月度与当日对账立刻对不上且无法解释','S1.2'),(5,5,'一','WPF标定上报','上报失败不中断作业；本地队列暂存+自动重传；界面区分\"标定完成/入库完成\"','不要在网络异常时弹错误框阻断作业；不要在入库未成功时显示\"保存失败\"','提示文案写成\"保存失败\"——操作员以为没存，会重复标定或以为数据丢了','S1.3'),(6,6,'一','异常波动拦截','阈值配置化；单次±15%才提示；复核状态入库；连续同向提示传感器漂移','不要把阈值定得太低（天天弹窗→操作员习惯性点确认→拦截失效）','阈值定成±3%——正常堆料就会弹窗，一周内所有人都会学会无脑点确认','S1.4'),(7,7,'一','双库对比','偏差三级分级；趋势检测（连续3次同向）；归因字段与对比同时上线；按归因类型可做趋势统计','不要只做对比不做归因；不要让\"待定\"长期挂账；不要用不同统计时点的两侧数据对比','只做对比不做归因——三个月后变成\"知道数据不准但依然不准\"，管理层更焦虑','S1.5'),(8,8,'一','物料预警','可用天数=库存÷日均消耗；红黄分级；推送人员1和4；看板置顶','不要在消耗量数据缺失时强行上线（预警会不准，一线会失去信任）','拿不到工序需求数据就先上，结果预警乱报，两三次后没人再看','S1.6'),(9,9,'二','防混料（提示）','先只提示2周；采集余量分布/频次/传感器波动；产出阈值报告','不要一上来就强制拦截；不要在提示阶段就拦操作','跳过\"只提示2周\"直接上强制——阈值不准导致频繁误拦→随手点豁免→机制名存实亡','S2.1/S2.2'),(10,10,'二','防混料（强制）','按钮前置置灰；豁免须上级确认+填原因；审批记录可查；统计豁免次数','不要允许操作员自行豁免；不要把提示做成点击后才弹（应前置禁用）','豁免只要操作员点一下就能放行——等于没有拦截','S2.2'),(11,11,'二','协同看板','放首页不放二级菜单；尾料直接读台账；数据源缺失时标明\"是否自动\"和更新时间','不要在无数据源时做成\"人工录入看板\"（反而增加工作量）','把看板做成人工录入台账——本来靠人记的活儿，现在多打一遍字','S2.3/S2.4'),(12,12,'二','报表','自动生成后核对；每行可追溯到标定版本+关联指令；偏差自动标红并给可能原因','不要让\"自动生成\"变成\"自动填一堆没来源的数字\"','自动生成的日报不带版本引用——数字对不上时无从追查，现场会不认账','S2.5'),(13,13,'二','参数模板','模板只存参数不下发；操作员可自定义；调用后仍需人工确认','不要做成一键直接下发指令（跳过了确认环节）','模板做成\"一键执行\"——省了步骤但丢了确认，出错时无人负责','S2.6'),(14,14,'二','APS协同','扩堆规则先书面化再开发；作为APS内模块不做独立入口；保留人工确认；统计采纳率','不要在阶段一未完成时启动；不要边开发边定规则','料堆数据还不准就先上自动扩堆建议——会直接误导操作工','S2.7'),(15,15,'三','WinCC嵌入','先做POC验证渲染/性能/交互；提取新余项目经验；阶段一完成后再动入口','不要在基础数据未打通时改入口结构；不要跳过POC直接全量','为了\"统一界面\"提前重构入口——数据还没通，返工量翻倍','S3.1'),(16,16,'三','L2闭环','指令-反馈自动配对；三项指标量化；区分控制精度问题与执行环境问题','不要在没有指标的情况下判断\"是否变好\"；不要把传感器抖动当成参数问题去调参','把传感器抖动误判为控制精度不足——越调参数越糟','S3.2/S3.3'),(17,17,'三','统一门户','按岗位分配可见页面；底层统一读台账；操作人身份贯通到所有记录','不要给四岗位开放同一套页面（等于没做权限）','权限只做了菜单隐藏没做数据隔离——四个岗位看到的其实是同一屏','S3.5'),(18,18,'三','堆料双模式','先优化日常模式；快速模式需主动切换不自动记忆；两模式安全互锁同等生效；限考核通过账号','不要让快速模式自动记忆；不要因模式而放松限位/防倾覆/区域禁入','快速模式做成自动记忆——操作员用过一次就长期停在快速模式，安全兜底被静默取消','S3.6'),(19,19,'四','防碰撞','独立实时链路不经数据库；只做预警不自动停车；全程记录margin；统计误报率与提前量','不要让防碰撞走台账服务（业务级批处理的时延特性完全不适合）；不要在预警未验证时上停车','把防碰撞做成\"调数据库里的料堆数据\"——延迟几十毫秒到几秒，真撞上时来不及','S4.1'),(20,20,'四','自动停车','误报率达标才启动；过安全评审；量化非必要停车损失；确认既有防护是否已足够','不要在误报率未达标时上自动停车；不要跳过安全评审','误停率高导致操作员习惯性忽略报警——保底机制变成\"名义上的保底\"','S4.2'),(21,21,'四','报表校验','用规则引擎实现守恒/上下限/异常值三类硬校验；待处理项可追溯到具体报表行','不要用大模型做报表的最终判定（幻觉风险，且这类报表要上报）','把确定性校验交给大模型——它可能给出看似合理的错误结论','S4.3'),(22,22,'四','大模型应用','四条前置条件全满足才启动；只做辅助分析不参与判定；建议采纳与否记录；责任边界书面化','不要让大模型下发指令；不要在数据质量不达标时建模；不要让它做报表最终判定','在标定未落库、偏差未归因时上模型——在噪声上做学习，产出无法验证的建议','S4.4');
/*!40000 ALTER TABLE `plan_s06` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s07`
--

DROP TABLE IF EXISTS `plan_s07`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s07` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '角色',
  `c2` text COMMENT '职责范围',
  `c3` text COMMENT '阶段一 人天',
  `c4` text COMMENT '阶段二 人天',
  `c5` text COMMENT '阶段三 人天',
  `c6` text COMMENT '阶段四 人天',
  `c7` text COMMENT '合计 人天',
  `c8` text COMMENT '主要负责任务',
  `c9` text,
  `c10` text,
  `c11` text,
  `c12` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=43 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='6-角色分工与工时汇总';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s07`
--

LOCK TABLES `plan_s07` WRITE;
/*!40000 ALTER TABLE `plan_s07` DISABLE KEYS */;
INSERT INTO `plan_s07` VALUES (1,1,'角色分工与工时投入汇总',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'按 4 人核心团队 + 兼职支持估算。BE=后端 FE=前端 WP=WPF客户端 QA=测试 AR=架构 PM=项目管理 OPS=现场/工艺 SEC=安全评审',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'角色','职责范围','阶段一\n人天','阶段二\n人天','阶段三\n人天','阶段四\n人天','合计\n人天','主要负责任务',NULL,NULL,NULL,NULL),(4,4,'BE 后端','台账服务、对比引擎、规则引擎、预警引擎、接口开发','28.5','22','31','23','104.5','S1.2 S1.4 S1.5 S1.6 S2.1 S2.2 S2.3 S2.4 S2.5 S2.7 S3.2 S3.3 S3.4 S3.5 S4.1 S4.3 S4.4',NULL,NULL,NULL,NULL),(5,5,'FE 前端','看板、报表、门户、权限、操作面板','1.5','20','11','0','32.5','S1.6 S2.2 S2.3 S2.4 S2.5 S2.6 S2.7 S3.3 S3.5 S3.6',NULL,NULL,NULL,NULL),(6,6,'WP WPF客户端','标定上报、离线队列、模式改造、WinCC嵌入','8','0','12','0','20','S1.3 S3.1 S3.6',NULL,NULL,NULL,NULL),(7,7,'AR 架构','架构设计、POC、模型优化、全局蓝图','2','0','14','13','29','S1.1 S1.2 S3.1 S3.2 S3.4 S3.5 S4.1 S4.2 S4.4 S4.5',NULL,NULL,NULL,NULL),(8,8,'QA 测试','功能测试、断网/并发测试、回归、验收','5.5','6','9','5','25.5','全流程参与；重点 S1.3 S1.5 S2.2 S3.5 S4.1',NULL,NULL,NULL,NULL),(9,9,'PM 项目管理','前期协调、任务跟踪、验收组织、汇报','1.5','0','1','1','3.5','S1.1 S3.1 S4.2 S4.4',NULL,NULL,NULL,NULL),(10,10,'OPS 现场/工艺','规则定义、阈值校准、误报率评估','2','2','1','9','14','S1.1 S1.4 S1.5 S1.6 S2.1 S2.2 S2.7 S3.2 S3.3 S3.4 S4.1 S4.2',NULL,NULL,NULL,NULL),(11,11,'SEC 安全评审','防碰撞安全评审、快速模式互锁评估、AI责任边界','0','0','1','3','4','S3.6 S4.2 S4.4',NULL,NULL,NULL,NULL),(12,12,'合计（分摊后）','与“3-开发任务计划表”合计 233 人天严格一致','49','50','80','54','233','阶段一 49／阶段二 50／阶段三 80／阶段四 54',NULL,NULL,NULL,NULL),(13,14,'【口径说明】本表为角色分摊视角，与“3-开发任务计划表”合计（233 人天）严格一致（原表按列合计为 263，与 233 口径不符，本次已修正）。分摊规则：① 每个任务的投入人天按实际投入角色拆分，逐任务明细见下方【附：任务×角色工时分解明细】；② QA、OPS、PM、SEC 的投入分摊进具体任务，不另立任务、不重复计数；③ 阶段列合计 49／50／80／54，与“1-总览与阶段计划”一致；④ 角色列合计 104.5+32.5+20+29+25.5+3.5+14+4 = 233。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(14,15,'【换算】开发净工时 233 人天。按 4 人核心团队（BE2/FE1/WP1）计算，约需 3 个月完成阶段一与阶段二；含阶段三、四的完整交付约需 9–12 个月。QA 与 OPS 为兼职投入，不占满编。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(15,16,'【新增表口径】\"9-接口开发任务分解\"合计 26.0 人天（12 个接口 × 36 个开发任务）、\"10-WBS功能点明细\"合计 233.0 人天（178 个功能点）、\"11-迭代批次与里程碑\"批次工时合计 233.0 人天——三者均为 233 人天的再分解，不新增总工时；其中接口表 26 人天是 233 中\"接口开发\"部分的子集，已包含在各归属任务号（S1.2/S1.3/S1.5/S1.6/S2.2/S2.3/S2.5/S3.2）的人天之内。\"12-每日每周产出物\"\"13-测试用例设计表\"\"14-缺陷跟踪表\"\"15-需求跟踪矩阵\"\"16-需求变更控制\"\"17-部署上线与回滚\"\"18-上线检查清单与运维交接\"为过程与交付管理类工作表，其投入已含在各任务与各角色的 233 人天内（测试用例 29.9 人天 = 自动化 21.7 人天由开发承担 + 手工 8.2 人天由 QA 承担），不单独计列。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(16,18,'【附：任务×角色工时分解明细】本块为 233 人天向 8 个角色的可审计分摊，逐行合计等于“3-开发任务计划表”对应任务的投入人天。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(17,19,'任务号','任务名称','阶段','合计人天','BE','FE','WP','AR','QA','PM','OPS','SEC'),(18,20,'S1.1','确认四项前置技术条件','一','3','0','0','0','1.5','0','1.5','0','0'),(19,21,'S1.2','建台账服务与核心表结构','一','12','10.5','0','0','0.5','1','0','0','0'),(20,22,'S1.3','WPF标定结果上报与离线队列','一','10','0','0','8','0','2','0','0','0'),(21,23,'S1.4','标定异常波动拦截','一','5','4','0','0','0','0.5','0','0.5','0'),(22,24,'S1.5','对比任务与偏差归因机制','一','12','10','0','0','0','1','0','1','0'),(23,25,'S1.6','物料充足性预警引擎','一','7','4','1.5','0','0','1','0','0.5','0'),(24,26,'S2.1','进出料比对规则（只提示模式）','二','6','4.5','0','0','0','0.5','0','1','0'),(25,27,'S2.2','进出料比对强制阻断','二','8','4.5','2','0','0','1.5','0','0','0'),(26,28,'S2.3','交接班作业跟踪看板','二','8','2.5','5','0','0','0.5','0','0','0'),(27,29,'S2.4','作业进度看板','二','6','2','3','0','0','1','0','0','0'),(28,30,'S2.5','日报自动生成与可追溯','二','8','4','3','0','0','1','0','0','0'),(29,31,'S2.6','作业参数预设模板','二','5','0','4.5','0','0','0.5','0','0','0'),(30,32,'S2.7','协同扩堆减堆功能','二','9','4.5','2.5','0','0','1','0','1','0'),(31,33,'S3.1','Web/WPF嵌入WinCC（POC先行）','三','16','0','0','6','8','1','1','0','0'),(32,34,'S3.2','指令-反馈配对机制','三','14','11','0','0','0','2','0','1','0'),(33,35,'S3.3','参数调优台账','三','8','4','3','0','0','1','0','0','0'),(34,36,'S3.4','单一工艺模型优化（切入/取放料）','三','18','13','0','0','3','2','0','0','0'),(35,37,'S3.5','统一门户与角色权限','三','12','3','4','0','3','2','0','0','0'),(36,38,'S3.6','堆料日常/快速双模式','三','12','0','4','6','0','1','0','0','1'),(37,39,'S4.1','防碰撞预警版（独立实时链路）','四','20','9','0','0','4','2','0','5','0'),(38,40,'S4.2','自动停车评估（视数据决定）','四','12','0','0','0','3','1','1','4','3'),(39,41,'S4.3','报表硬规则校验（规则引擎）','四','8','7','0','0','0','1','0','0','0'),(40,42,'S4.4','大模型辅助分析（降级项·可选）','四','10','7','0','0','2','1','0','0','0'),(41,43,'S4.5','全局模型集群（架构蓝图·不排期）','四','4','0','0','0','4','0','0','0','0'),(42,44,'合计（24个任务）','—','—','233','104.5','32.5','20','29','25.5','3.5','14','4');
/*!40000 ALTER TABLE `plan_s07` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s08`
--

DROP TABLE IF EXISTS `plan_s08`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s08` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '编号',
  `c2` text COMMENT '接口/约定',
  `c3` text COMMENT '方法',
  `c4` text COMMENT '路径',
  `c5` text COMMENT '请求字段',
  `c6` text COMMENT '响应字段',
  `c7` text COMMENT '错误码',
  `c8` text COMMENT '调用方',
  `c9` text COMMENT '关键约束',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=24 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='7-接口契约与协作约定';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s08`
--

LOCK TABLES `plan_s08` WRITE;
/*!40000 ALTER TABLE `plan_s08` DISABLE KEYS */;
INSERT INTO `plan_s08` VALUES (1,1,'接口契约与前后端协作约定',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'接口必须先冻结再并行开发。字段变更需走变更评审，避免WPF改了而BS没跟上导致静默丢数据。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'编号','接口/约定','方法','路径','请求字段','响应字段','错误码','调用方','关键约束'),(4,4,'A1','标定上报','POST','/api/calibration','pileNo, volume, tonnage, boundary{}, cloud, operatorId, scanNo','versionNo（服务端生成）, createdAt','400 数据非法(不可重试)\n500 服务异常(可重试)\n503 网络失败(可重试)','WPF','版本号由服务端生成；上报失败必须可重试且不阻断现场作业'),(5,5,'A2','台账查询（当前状态）','GET','/api/stockpile?pileNo=&type=','查询条件','pileNo, pileType, volume, tonnage, calibVer, updatedAt','200/404/500','BS各页面','返回必须带 calibVer，报表据此追溯'),(6,6,'A3','标定历史查询','GET','/api/calibration?pileNo=&from=&to=','查询条件','列表：versionNo, volume, tonnage, operatorId, createdAt, recheckFlag','200/500','BS 库存分析','分页返回，历史数据只读'),(7,7,'A4','双库对比查询','GET','/api/compare?date=&level=','statDate, level','pileNo, scanQty, meterQty, diffQty, diffRate, level, causeType, trendFlag','200/500','BS 库存分析','严重项置顶返回'),(8,8,'A5','偏差归因提交','POST','/api/compare/cause','pileNo, statDate, causeType, causeNote','handledBy, handledAt','400/500','BS 库存分析','causeType 非空校验；\"待定\"类型不允许长期挂账'),(9,9,'A6','批次切换校验','POST','/api/mixcheck/switch','batchNo, currentBatchNo','allow:bool, residueQty, needAction','409 有余料需处理\n403 豁免未获批','BS 作业下发','服务端裁决，前端只负责置灰与弹窗'),(10,10,'A7','余料豁免申请','POST','/api/mixcheck/waive','batchNo, reason, approveId','success, waivedAt','400 原因为空/未审批\n500','BS 作业下发','reason 与 approveId 必填；操作员不可自行放行'),(11,11,'A8','物料预警查询','GET','/api/alert/material?level=','level','pileNo, tonnage, dailyUse, daysLeft, level','200/500','BS 看板/调度','红色项置顶；推送人员1与人员4'),(12,12,'A9','作业指令下发','POST','/api/workorder','machineNo, pileNo, orderType, planQty, issuedBy','orderNo, issuedAt','400/500','BS 作业下发','orderNo 服务端生成'),(13,13,'A10','指令列表与执行状态','GET','/api/workorder?status=&pileNo=','status, pileNo','orderNo, planQty, actualQty, status, deviation','200/500','BS 看板/报表','actualQty 由标定增量自动回填（S3.2）'),(14,14,'A11','交接班确认','POST','/api/handover','shiftFrom, shiftTo, handoverBy, receiverBy, pendingItems[], notes','confirmedAt','400/500','BS 交接班看板','pendingItems 存交接时点快照，用于事后追溯'),(15,15,'A12','日报生成','GET','/api/report/daily?date=','date','rows[]（含 calibVer 引用）、deviations[]','200/500','BS 报表','每行必须携带 calibVer，可点开追溯'),(16,17,'【协作六条约定】',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(17,18,'编号','约定','内容与理由',NULL,NULL,NULL,NULL,NULL,NULL),(18,19,'1','接口先冻结','先定接口契约（路径、字段、错误码）再各自开发。不要边写边改字段——否则 WPF 改了字段而 BS 没跟上，会静默丢数据。',NULL,NULL,NULL,NULL,NULL,NULL),(19,20,'2','数据流向明确','WPF → 台账：单向写入，WPF 不从台账读。这样台账故障不会影响现场作业。BS → 台账：读写。',NULL,NULL,NULL,NULL,NULL,NULL),(20,21,'3','离线不阻断','WPF 上报失败绝不能中断标定作业，必须本地暂存 + 自动重试。这是现场作业的底线，也是操作员会不会弃用系统的分水岭。',NULL,NULL,NULL,NULL,NULL,NULL),(21,22,'4','版本号服务端生成','不要让 WPF 客户端拼版本号。同一堆并发标定必然冲突。',NULL,NULL,NULL,NULL,NULL,NULL),(22,23,'5','错误码分级','区分\"网络失败（可重试）\"与\"数据非法（不可重试）\"。两类混在一起会导致无限重试，队列越积越长。',NULL,NULL,NULL,NULL,NULL,NULL),(23,24,'6','联调节奏','每周固定联调窗口，先跑通一条链路再并行下一条。不要五个人同时开五条链路，最后互相等接口。',NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s08` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s09`
--

DROP TABLE IF EXISTS `plan_s09`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s09` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '编号',
  `c2` text COMMENT '风险',
  `c3` text COMMENT '等级',
  `c4` text COMMENT '所属阶段',
  `c5` text COMMENT '触发迹象',
  `c6` text COMMENT '影响',
  `c7` text COMMENT '应对措施',
  `c8` text COMMENT '责任人',
  `c9` text COMMENT '关联任务',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=16 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='8-风险登记表';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s09`
--

LOCK TABLES `plan_s09` WRITE;
/*!40000 ALTER TABLE `plan_s09` DISABLE KEYS */;
INSERT INTO `plan_s09` VALUES (1,1,'风险登记表',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'按\"影响×概率\"排序。每项风险必须有明确的责任人和应对动作，不能只写\"注意\"。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'编号','风险','等级','所属阶段','触发迹象','影响','应对措施','责任人','关联任务'),(4,4,'R1','台账故障影响现场作业','高','一','上报超时/服务不可达','操作员无法标定，一线弃用系统','WPF 单向写入+本地队列+自动重试；台账故障时现场照常作业；台账服务需双实例或快速拉起','BE+WP','S1.2 S1.3'),(5,5,'R2','只做对比不做归因','高','一','归因字段长期为\"待定\"','三个月后\"知道数据不准但依然不准\"，管理层更焦虑','归因字段设为与对比同时上线的硬性验收条件；每周跟踪\"待定\"占比，超过阈值复盘','BE+PM','S1.5'),(6,6,'R3','版本概念缺失导致对不上账','高','一','报表无版本引用','两个时间点对账必然对不上且无法解释','S1.2 建表即引入版本号；标定记录只增不改；报表必须携带 calibVer','BE','S1.2'),(7,7,'R4','防碰撞误停导致机制失效','高','四','误报率偏高/操作员频繁解除报警','保底机制名存实亡，安全防护实际失效','先跑足3个月预警期，误报率达标才评估停车；必须过安全评审；量化非必要停车损失','AR+SEC','S4.1 S4.2'),(8,8,'R5','强制拦截被操作员绕过','中','二','豁免次数异常增多','防混料机制形同虚设','S2.1 先跑2周只提示校准阈值；豁免必须上级确认；每月复盘豁免次数与原因','BE+OPS','S2.1 S2.2'),(9,9,'R6','看板沦为人工录入台账','中','二','数据显示\"人工录入\"占比高','反而增加工作量，一线抵触','每块数据标注来源与更新时间；源打通后自动替换；采纳率作为验收指标','FE+PM','S2.3 S2.4'),(10,10,'R7','大模型产出不可验证','中','四','建议与实际频繁不符','消耗团队对技术的信任，后续难推','报表硬校验用规则引擎；大模型只做辅助分析不参与判定；采纳与否记录用于持续评估','BE+AR','S4.3 S4.4'),(11,11,'R8','数据库膨胀','中','一','点云被直接入库','查询变慢，备份困难','点云只存路径引用，文件放文件服务器；定期归档；监控表增长','BE','S1.2'),(12,12,'R9','前置条件未查清导致返工','中','一','S1.2 开发中途发现数据取不到','S1.3 工作量翻倍，阶段一延期','S1.1 三天内出书面结论；P1 项若结论为\"不能取\"立即升级评估','PM+AR','S1.1'),(13,13,'R10','采集历史数据不完整','中','一','早期数据缺失或口径变更','对比/预警初期无基线','S1.1 确认历史数据可用范围；不足部分设置\"基线建立期\"不参与考核','OPS+BE','S1.5 S1.6'),(14,14,'R11','皮带计量分段不可靠','中','二','中途断电/换批未记录','累积量错乱，余料计算失真，误拦频发','S1.1(P5) 确认分段机制；断电后强制批次重置；异常批次标记不参与统计','BE+OPS','S1.5 S2.1'),(15,15,'R12','统计时点不对齐','中','一','两侧数据时点差异导致偏差率失真','对比结论全部无效','S1.1(P3) 明确统一统计时点；实现层强制按该时点取数','BE+OPS','S1.5');
/*!40000 ALTER TABLE `plan_s09` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s10`
--

DROP TABLE IF EXISTS `plan_s10`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s10` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '接口编号',
  `c2` text COMMENT '接口任务编号',
  `c3` text COMMENT '所属模块',
  `c4` text COMMENT '接口名',
  `c5` text COMMENT '开发内容要点',
  `c6` text COMMENT '请求要点',
  `c7` text COMMENT '响应要点',
  `c8` text COMMENT '异常与错误码处理',
  `c9` text COMMENT '单元测试要点',
  `c10` text COMMENT '前置依赖',
  `c11` text COMMENT '责任人角色',
  `c12` text COMMENT '工时(人天)',
  `c13` text COMMENT '所属任务号',
  `c14` text COMMENT '状态',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=52 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='9-接口开发任务分解';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s10`
--

LOCK TABLES `plan_s10` WRITE;
/*!40000 ALTER TABLE `plan_s10` DISABLE KEYS */;
INSERT INTO `plan_s10` VALUES (1,3,'接口编号','接口任务编号','所属模块','接口名','开发内容要点','请求要点','响应要点','异常与错误码处理','单元测试要点','前置依赖','责任人角色','工时(人天)','所属任务号','状态'),(2,4,'A1','INT-A1-01','WPF标定上报','标定上报','冻结请求/响应字段、错误码分级与版本号生成规则，输出接口契约v1并经前后端评审签字','请求：pileNo, volume, tonnage, boundary{}, cloud, operatorId, scanNo','响应：versionNo（服务端生成）, createdAt','错误码分级：400 数据非法(不可重试)/500 服务异常(可重试)/503 网络失败(可重试)','以契约文档做字段级核对：逐字段校验类型、必填与枚举，不通过则拒签','S1.2建表、S1.1(P1)标定数据出口结论','BE+PM','0.5','S1.3','未开始'),(3,5,'A1','INT-A1-02','WPF标定上报','标定上报','实现POST /api/calibration：参数校验→写calib_record→更新stockpile当前状态→返回服务端生成的版本号','校验volume>0、pileNo必填、operatorId可追溯','响应versionNo与stockpile.calib_ver完全一致','500时事务回滚不产生半条记录；503返回可重试标记','版本号唯一性（同堆连续10次不重号）、并发写入、非法值400、事务回滚','INT-A1-01','BE','2.4','S1.2','未开始'),(4,6,'A1','INT-A1-03','WPF标定上报','标定上报','WPF\"边界确认\"后调用上报接口；实现本地FIFO离线队列、自动重传、错误码分级、状态区双提示改造','按契约组装报文并透传scanNo扫描批次号','收到versionNo后界面显示\"入库完成+版本号\"','可重试(500/503)入队重传；不可重试(400)不入队并提示原因','断网标定10次队列累计10条且FIFO、恢复后队列清空、400不无限重试','INT-A1-02、INT-A2-02','WP+QA','1.8','S1.3','未开始'),(5,7,'A2','INT-A2-01','料堆台账','台账查询（当前状态）','冻结查询参数与响应字段，明确响应必须携带calibVer并可据此追溯','请求：pileNo, type（分页与默认值）','响应：pileNo, pileType, volume, tonnage, calibVer, updatedAt','200/404（堆不存在）/500','契约文档逐字段核对，calibVer为必返字段','S1.2建表','BE+PM','0.5','S1.2','未开始'),(6,8,'A2','INT-A2-02','料堆台账','台账查询（当前状态）','实现GET /api/stockpile，按堆号/类型/时间查询当前台账状态，走存量表读取并带版本号','按索引命中查询，禁止全表扫描','返回存量表最新状态+calibVer','404返回明确堆号不存在；500记录并降级为空列表','查询正确性用例、按calibVer追溯用例、索引命中用例','INT-A2-01','BE','1.2','S1.2','未开始'),(7,9,'A2','INT-A2-03','料堆台账','台账查询（当前状态）','BS各页面统一调用台账查询接口取数，禁止各页面自建查询口径','各页面按统一契约传参','各页面展示的体积/吨位与接口返回一致','接口不可达时页面显示\"数据源不可用+时间\"而非空白','口径一致性用例：同一堆多页面数值完全相同','INT-A2-02','BE+FE','0.8','S1.2','未开始'),(8,10,'A3','INT-A3-01','料堆台账','标定历史查询','冻结历史查询参数、分页规则与只读约束','请求：pileNo, from, to, pageNo, pageSize','响应：列表 versionNo, volume, tonnage, operatorId, createdAt, recheckFlag','200/500','契约核对分页默认页长与最大页长','S1.2建表','BE+PM','0.5','S1.2','未开始'),(9,11,'A3','INT-A3-02','料堆台账','标定历史查询','实现GET /api/calibration历史查询，分页返回且严格只读（禁止任何写路径）','按堆号+时间范围+分页','返回含recheckFlag与操作人','500记录慢查询并告警','分页边界（首页/末页/空集）、按时间倒序、只读性（无UPDATE路径）用例','INT-A3-01','BE','1.2','S1.2','未开始'),(10,12,'A3','INT-A3-03','料堆台账','标定历史查询','BS库存分析页接入历史查询，支持按堆号与时间轴查看标定演变','页面传堆号与时间区间','与台账查询版本号衔接，可点击跳转当前态','查询失败页面提示并保留已有筛选条件','库存分析页版本切换用例：选中任一历史版本可查看该版本详情','INT-A3-02','FE+BE','0.7','S1.2','未开始'),(11,13,'A4','INT-A4-01','双库对比','双库对比查询','冻结对比查询的维度（statDate, level）与返回字段，严重项置顶规则写入契约','请求：statDate, level','响应：pileNo, scanQty, meterQty, diffQty, diffRate, level, causeType, trendFlag','200/500','契约核对偏差率计算口径与严重项排序规则','S1.1(P3)统计时点、S1.2建表','BE+PM','0.5','S1.5','未开始'),(12,14,'A4','INT-A4-02','双库对比','双库对比查询','实现GET /api/compare：两侧数据按堆号+统计日期对齐、算偏差率、三级分级、严重项置顶、连续同向趋势标记','强制按统一统计时点取数，不允许传自定义时点','返回含diffRate, level, trendFlag','500时保留上次成功结果并标记数据过期','偏差率与人工核算一致性用例（抽样≥10条）、分级边界用例（2%/5%）、趋势标记用例','INT-A4-01、S1.5对比任务','BE','1.2','S1.5','未开始'),(13,15,'A4','INT-A4-03','双库对比','双库对比查询','BS库存分析页接入对比查询与偏差清单，展示严重项置顶与归因入口','页面传统计日期与级别筛选','与归因录入接口衔接','接口失败时展示\"对比未生成\"并给出下次刷新时间','严重项置顶展示用例、点击下钻到堆号明细用例','INT-A4-02','FE+BE','0.6','S1.5','未开始'),(14,16,'A5','INT-A5-01','双库对比','偏差归因提交','冻结归因类型枚举（计量秤漂移/扫描标定偏差/皮带称重误差/人工录入错误/实际混料/待定）与必填校验','请求：pileNo, statDate, causeType, causeNote','响应：handledBy, handledAt','400 原因必填校验失败/causeType非法；500','枚举值与数据库ENUM完全一致用例、\"待定\"允许但需标记待办','S1.5对比结果','BE+PM','0.5','S1.5','未开始'),(15,17,'A5','INT-A5-02','双库对比','偏差归因提交','实现POST /api/compare/cause写入归因并落handledBy/handledAt，支持\"待定\"待办标记','causeType非空校验，causeNote必填','回写归因后对比结果可再次查询到causeType','400校验失败不落库；500事务回滚','归因写入与回查用例、\"待定\"标记用例、重复提交幂等用例','INT-A5-01','BE','0.8','S1.5','未开始'),(16,18,'A5','INT-A5-03','双库对比','偏差归因提交','BS库存分析页提供归因录入界面，六类归因下拉+原因说明+待定标记','表单提交后即时刷新偏差清单','归因提交成功提示并显示处理人/时间','提交失败保留用户已填内容不丢失','录入流程用例、下拉枚举完整性用例、提交后列表同步更新用例','INT-A5-02','FE+BE','0.4','S1.5','未开始'),(17,19,'A6','INT-A6-01','防混料','批次切换校验','冻结服务端裁决语义：前端只负责置灰与弹窗，allow/needAction由服务端判定','请求：batchNo, currentBatchNo','响应：allow(bool), residueQty, needAction','409 有余料需处理 / 403 豁免未获批 / 400 参数非法','契约核对409与403的触发条件与服务端裁决唯一性','S2.1余料采集','BE+PM','0.4','S2.2','未开始'),(18,20,'A6','INT-A6-02','防混料','批次切换校验','实现POST /api/mixcheck/switch：取本批皮带累计与受料槽实时称重，算余料并判定是否放行','批次号与当前批次号必须成对传入','返回余料量与放行结论','409余料超阈值；403豁免未审批；500不落半条mix_check','余料计算正确性用例、阈值边界用例、并发切换只允许一次放行','INT-A6-01','BE','0.8','S2.2','未开始'),(19,21,'A6','INT-A6-03','防混料','批次切换校验','BS作业下发页接入校验接口：按钮前置置灰、点击后弹窗二次提示、放行后跳下发流程','前端只消费allow/needAction，不自行计算','放行时返回服务端结论供前端确认','接口超时时按钮保持置灰并提示重试，禁止乐观放行','前置置灰用例、误触重试用例、接口超时不得放行用例','INT-A6-02','FE','0.6','S2.2','未开始'),(20,22,'A7','INT-A7-01','防混料','余料豁免申请','冻结豁免必填项与审批语义：reason与approveId必填，操作员不可自行放行','请求：batchNo, reason, approveId','响应：success, waivedAt','400 原因为空或未审批 / 500','契约核对操作员身份与approveId身份必须不同的约束','S2.2强制阻断','BE+PM','0.4','S2.2','未开始'),(21,23,'A7','INT-A7-02','防混料','余料豁免申请','实现POST /api/mixcheck/waive：校验审批人身份与原因，落mix_check并计入豁免次数统计','校验approveId存在且非本人提交','返回放行结果与豁免时间','400拦截未审批与空原因；500事务回滚','操作员自批放行必须被拒用例、审批通过放行用例、豁免计数正确性用例','INT-A7-01','BE','0.6','S2.2','未开始'),(22,24,'A7','INT-A7-03','防混料','余料豁免申请','BS作业下发页实现申请豁免入口（原因必填+上级确认），并展示当月豁免次数','提交原因与审批人','审批通过后按钮解除置灰','审批被拒时回到置灰态并提示原因','豁免流程端到端用例、自助豁免路径不可达用例','INT-A7-02','FE','0.5','S2.2','未开始'),(23,25,'A8','INT-A8-01','物料预警','物料预警查询','冻结预警查询维度与返回字段，明确红色项置顶与推送对象（人员1、人员4）','请求：level','响应：pileNo, tonnage, dailyUse, daysLeft, level','200/500','契约核对daysLeft计算口径与置顶排序','S1.6预警引擎','BE+PM','0.4','S1.6','未开始'),(24,26,'A8','INT-A8-02','物料预警','物料预警查询','实现GET /api/alert/material：可用天数=当前库存÷日均消耗，三级分级后返回，按等级置顶','按级别过滤，红黄蓝三级','返回各堆可支撑天数与分级','500时返回上次结果并标注数据时间','可用天数计算正确性用例、分级边界用例、置顶顺序用例','INT-A8-01、S1.6日均消耗数据','BE','0.6','S1.6','未开始'),(25,27,'A8','INT-A8-03','物料预警','物料预警查询','BS看板预警区与首页置顶展示接入预警查询，推送通道指向人员1与人员4','页面按级别请求并刷新','看板与推送内容一致','推送失败进重试队列，不影响看板展示','看板置顶展示用例、推送对象正确性用例、库存改低后1分钟内触发用例','INT-A8-02','FE+BE','0.4','S1.6','未开始'),(26,28,'A9','INT-A9-01','L2闭环','作业指令下发','冻结指令下发字段与指令号生成规则，指令号由服务端生成','请求：machineNo, pileNo, orderType, planQty, issuedBy','响应：orderNo, issuedAt','400 字段非法（堆号不存在/作业类型非法）/500','契约核对orderType枚举与计划量非负校验','S3.2指令台账','BE+PM','0.5','S3.2','未开始'),(27,29,'A9','INT-A9-02','L2闭环','作业指令下发','实现POST /api/workorder：服务端生成orderNo并落work_order，同时写指令下发记录','校验堆号存在、作业类型合法、计划量>0','返回唯一指令号与下发时间','400不落库；500事务回滚不产生空指令','指令号唯一性用例、非法堆号400用例、计划量边界用例','INT-A9-01','BE','1','S3.2','未开始'),(28,30,'A9','INT-A9-03','L2闭环','作业指令下发','BS作业下发页接入下发接口，下发后写入待执行清单供后续配对','页面提交后二次确认','下发成功返回orderNo并可跳转详情','下发失败不进入待执行清单，保留输入内容','下发端到端用例、下发后可在指令列表查到用例','INT-A9-02','FE+BE','0.5','S3.2','未开始'),(29,31,'A10','INT-A10-01','L2闭环','指令列表与执行状态','冻结列表查询维度（status, pileNo）与状态枚举','请求：status, pileNo, 分页','响应：orderNo, planQty, actualQty, status, deviation','200/500','契约核对状态枚举与actualQty可空规则','S3.2指令台账','BE+PM','0.4','S3.2','未开始'),(30,32,'A10','INT-A10-02','L2闭环','指令列表与执行状态','实现GET /api/workorder：按状态/堆号分页查询，actualQty由标定增量自动回填（S3.2）','按status与pileNo过滤，默认按下发时间倒序','返回计划量、实际量、状态、偏差','500保留上次结果并标注过期','按状态过滤用例、按堆号过滤用例、actualQty回填正确性用例','INT-A10-01、S3.2配对服务','BE','0.8','S3.2','未开始'),(31,33,'A10','INT-A10-03','L2闭环','指令列表与执行状态','BS看板与报表页接入指令列表与执行状态展示','页面传状态与堆号筛选','与下发页数据同源','接口失败显示占位并提示时间','计划vs实际自动对比无需人工汇总用例','INT-A10-02','FE+BE','0.4','S3.2','未开始'),(32,34,'A11','INT-A11-01','协同看板','交接班确认','冻结交接字段与快照结构：pendingItems存交接时点快照用于事后追溯','请求：shiftFrom, shiftTo, handoverBy, receiverBy, pendingItems[], notes','响应：confirmedAt','400 接班人缺失/400 快照为空非法 / 500','契约核对交接双方身份必须不同的约束','S2.3看板、S1.2台账','BE+PM','0.4','S2.3','未开始'),(33,35,'A11','INT-A11-02','协同看板','交接班确认','实现POST /api/handover：写shift_handover并对未完成任务做时点快照','校验双方身份、班次衔接、快照非空','返回确认时间','400参数非法；500事务回滚不产生半条交接','交接落库用例、快照内容与交接时点一致用例、事后追溯用例','INT-A11-01','BE','0.7','S2.3','未开始'),(34,36,'A11','INT-A11-03','协同看板','交接班确认','BS交接班看板实现交接确认动作与接班签收交互','页面提交交接双方与待办快照','确认后显示确认时间与快照条数','提交失败保留已填注意事项','交接端到端用例、双方身份与时间可查用例','INT-A11-02','FE','0.5','S2.3','未开始'),(35,37,'A12','INT-A12-01','报表','日报生成','冻结日报行级字段：每行必须携带calibVer，可点开追溯到标定版本与关联指令','请求：date','响应：rows[]（含calibVer引用）, deviations[]','200/500','契约核对每行必有calibVer且可反查指令号','S1.2台账、S2.4作业数据','BE+PM','0.4','S2.5','未开始'),(36,38,'A12','INT-A12-02','报表','日报生成','实现GET /api/report/daily：汇总台账日数据+作业执行数据+偏差清单，偏差项标红并给可能原因，行级回填calibVer与关联指令号','按日期取数，跨源对齐时间口径','返回行集合与偏差清单','500时保留上次成功日报并标注生成失败','80%以上内容自动生成用例、每行可追溯到标定版本用例、偏差标红用例','INT-A12-01','BE','1.2','S2.5','未开始'),(37,39,'A12','INT-A12-03','报表','日报生成','BS日报页与归档导出接入，支持点开行追溯到标定记录与关联指令','页面按日期请求','日报内容与接口返回完全一致','生成失败展示\"日报未生成\"并给出重试入口，不展示旧数据冒充今日','自动生成后人工核对流程用例、生成时间≤10分钟用例','INT-A12-02','FE+BE','0.9','S2.5','未开始'),(38,41,'A1',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'4.7',NULL),(39,42,'A2',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'2.5',NULL),(40,43,'A3',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'2.4',NULL),(41,44,'A4',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'2.3',NULL),(42,45,'A5',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'1.7',NULL),(43,46,'A6',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'1.8',NULL),(44,47,'A7',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'1.5',NULL),(45,48,'A8',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'1.4',NULL),(46,49,'A9',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'2',NULL),(47,50,'A10',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'1.6',NULL),(48,51,'A11',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'1.6',NULL),(49,52,'A12',NULL,NULL,NULL,NULL,NULL,'小计',NULL,NULL,NULL,NULL,NULL,'2.5',NULL),(50,53,'合计','12 个接口 / 36 个开发任务',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,'26','占 233 人天的 11.2%（子集口径，不新增总工时）',NULL),(51,55,'【归属任务人天占用核对】INT-A1-02 计入 S1.2（2.4）；A2/A3 接口任务计入 S1.2（4.9）；A1 契约与客户端任务计入 S1.3（2.3）；A4/A5 计入 S1.5（4.0）；A8 计入 S1.6（1.4）；A6/A7 计入 S2.2（3.3）；A11 计入 S2.3（1.6）；A12 计入 S2.5（2.5）；A9/A10 计入 S3.2（3.6）。各归属任务号接口人天均小于该任务总人天，不存在重复计数。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s10` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s11`
--

DROP TABLE IF EXISTS `plan_s11`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s11` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '功能点编号',
  `c2` text COMMENT '功能点层级',
  `c3` text COMMENT '归属任务号',
  `c4` text COMMENT '任务名称',
  `c5` text COMMENT '阶段',
  `c6` text COMMENT '功能模块',
  `c7` text COMMENT '功能点名称',
  `c8` text COMMENT '功能点说明',
  `c9` text COMMENT '实现要点',
  `c10` text COMMENT '验收标准',
  `c11` text COMMENT '预估工时(人天)',
  `c12` text COMMENT '角色',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=183 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='10-WBS功能点明细';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s11`
--

LOCK TABLES `plan_s11` WRITE;
/*!40000 ALTER TABLE `plan_s11` DISABLE KEYS */;
INSERT INTO `plan_s11` VALUES (1,2,'【口径说明】本表把\"3-开发任务计划表\"的 24 个任务按 WBS 拆到功能点级。三级编号 = 任务号.序号（如 S1.2.1），四级编号 = 任务号.序号.子序号（如 S3.1.2.1），带子项的三级功能点其工时为下级合计（不重复计入总工时）。每个功能点的预估工时之和等于其归属任务在\"3-开发任务计划表\"中的投入人天，全表合计 233 人天，与既有口径完全一致、不新增工时。角色：BE=后端 FE=前端 WP=WPF客户端 QA=测试 AR=架构 PM=项目管理 OPS=现场/工艺 SEC=安全评审。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'功能点编号','功能点层级','归属任务号','任务名称','阶段','功能模块','功能点名称','功能点说明','实现要点','验收标准','预估工时(人天)','角色'),(3,4,'S1.1.1','三级','S1.1','确认四项前置技术条件','一','前期准备','P1标定数据出口确认','访谈原WPF开发方，确认标定完成后体积/边界参数能否取出及出口形式','明确取数方式（接口/库/文件），书面记录可行性与改造量','得到\"能取/不能取/在哪个系统\"的明确结论','0.8','PM+AR'),(4,5,'S1.1.2','三级','S1.1','确认四项前置技术条件','一','前期准备','P2任务数据来源确认','向调度岗确认翻车机/汽车矿/挖机任务量所在系统','列出系统名、表/接口、责任人','三项任务量均有明确来源或标注为纸面台账','0.6','PM+OPS'),(5,6,'S1.1.3','三级','S1.1','确认四项前置技术条件','一','前期准备','P3统计时点对齐确认','向计量岗确认扫描库存与计量库存的统计时点口径','明确按班次/自然日及班次切换时刻','两侧时点口径一致并写入结论','0.6','PM+OPS'),(6,7,'S1.1.4','三级','S1.1','确认四项前置技术条件','一','前期准备','P4 WinCC版本与新余经验确认','向IT确认WinCC版本、授权情况与新余项目嵌入经验','形成版本号与坑点清单','有版本号与可复用的踩坑记录','0.6','AR+PM'),(7,8,'S1.1.5','三级','S1.1','确认四项前置技术条件','一','前期准备','补充确认项P5~P10','并行确认设备协议、工序堆耗、班制、账号体系、点云体量、服务器资源','按\"2-前期准备清单\"逐项填写','10项全部有结论与对后续任务的影响评估','0.4','PM'),(8,9,'S1.2.1','三级','S1.2','建台账服务与核心表结构','一','料堆台账','MySQL建库建表','建库 stockyard_ledger 并建 stockpile/calib_record 表','按\"4-MySQL表结构\"的DDL执行，InnoDB+utf8mb4','两表建成且字段/键/注释与设计表完全一致','2','BE'),(9,10,'S1.2.2','三级','S1.2','建台账服务与核心表结构','一','料堆台账','版本号生成器','服务端统一分配 V+日期+序号 格式版本号，按堆号当日自增','服务端生成，客户端不得拼接','同堆连续标定10次生成10个不重复版本号','1.5','BE'),(10,11,'S1.2.3','三级','S1.2','建台账服务与核心表结构','一','料堆台账','台账写入接口','实现标定记录落库与 stockpile 存量同步更新','只INSERT不UPDATE，标定记录与存量更新同事务','标定后3秒内可查 calib_record，存量与最新流水一致','1.5','BE'),(11,12,'S1.2.4','三级','S1.2','建台账服务与核心表结构','一','料堆台账','台账查询接口','实现按堆号/时间/版本查询台账，返回携带 calibVer','分页查询并走索引','查询结果含版本号且与流水一致','1.5','BE'),(12,13,'S1.2.5','三级','S1.2','建台账服务与核心表结构','一','料堆台账','索引策略','按高频查询维度建复合索引（pile_no+created_at、operator_id）','用 EXPLAIN 核对执行计划','核心查询命中索引，无全表扫描','1','BE'),(13,14,'S1.2.6','三级','S1.2','建台账服务与核心表结构','一','料堆台账','点云路径引用存储','点云只存路径引用不存本体，文件落文件服务器并约定归档策略','表内只存 cloud_path','库内无点云二进制，表体积增长可控','1','BE'),(14,15,'S1.2.7','三级','S1.2','建台账服务与核心表结构','一','料堆台账','操作人身份记录','落库时记录操作人标识，支持后续追溯','从SSO或工号取值','每条标定记录均可追溯到操作人','0.8','BE'),(15,16,'S1.2.8','三级','S1.2','建台账服务与核心表结构','一','料堆台账','单元测试与自测','覆盖版本号唯一性、并发标定、查询一致性','自动化脚本+人工用例','核心用例全部通过，代码中无UPDATE calib_record路径','1.2','QA+BE'),(16,17,'S1.2.9','三级','S1.2','建台账服务与核心表结构','一','料堆台账','部署与数据库迁移脚本','编写部署脚本、初始化数据与回滚脚本','含初始化与版本升级路径','可在空库一键部署并可回滚','1.5','BE+AR'),(17,18,'S1.3.1','三级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','标定页边界确认钩子','在WPF标定页\"边界确认\"后埋点，取出体积/吨位/边界参数','埋点不影响现有标定流程','取数正确且不改变原操作习惯','1.2','WP'),(18,19,'S1.3.2','三级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','上报客户端调用封装','封装 POST /api/calibration 调用并处理响应 versionNo','超时与失败统一走错误码分级','上报成功率与耗时可监控','1.5','WP'),(19,20,'S1.3.3.1','四级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','队列数据结构','设计本地持久化队列，存请求体与状态位','本地文件或本地库存储，含入队时间与重试次数','队列可持久化，客户端重启不丢数据','0.8','WP'),(20,21,'S1.3.3.2','四级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','FIFO入队与出队','保证严格先进先出顺序','按入队序号出队','断网标定10次队列累计10条且顺序不乱','0.7','WP'),(21,22,'S1.3.3.3','四级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','队列容量与清理','限制最大条数与占用空间，成功后及时清理','超限丢弃最旧并告警','队列不无限膨胀','0.5','WP'),(22,23,'S1.3.4','三级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','自动重传调度','后台定时或空闲触发重传，仅重试可重试类错误','区分可重试与不可重试错误码','恢复网络后队列自动清空','1.2','WP'),(23,24,'S1.3.5','三级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','界面状态区改造','区分\"标定完成\"与\"入库完成\"两套提示','文案与颜色明确区分，两状态并存展示','操作员可明确判断数据是否已入库','1.3','WP+FE'),(24,25,'S1.3.6','三级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','错误码分级处理','400数据非法不重试，500/503可重试；非法数据直接告警','按错误码分流处理路径','不可重试数据不进入重试队列','1','WP'),(25,26,'S1.3.7','三级','S1.3','WPF标定结果上报与离线队列','一','WPF标定上报','断网弱网联调测试','模拟断网、断电、弱网、恢复四种场景','现场作业环境与WPF测试环境配合','断网期间作业不中断，恢复后数据无差别','1.8','WP+QA'),(26,27,'S1.4.1','三级','S1.4','标定异常波动拦截','一','异常波动拦截','上一版本体积自动比对','标定完成后自动取同堆上一版本体积并计算变化率','按堆号取前一条有效记录','每次标定均有比对结果','1','BE'),(27,28,'S1.4.2','三级','S1.4','标定异常波动拦截','一','异常波动拦截','阈值配置化','阈值入配置：单次±15%提示、连续3次同向累计>10%提示漂移、体积≤0直接拦截','配置项后台可调不需改码','阈值可配置并立即生效','1.2','BE'),(28,29,'S1.4.3','三级','S1.4','标定异常波动拦截','一','异常波动拦截','提示与拦截策略','大幅异常弹窗并拦截，正常小幅不打扰','按配置分档处理','±10%不弹窗，+30%弹窗且拦截成功','0.8','BE+FE'),(29,30,'S1.4.4','三级','S1.4','标定异常波动拦截','一','异常波动拦截','复核状态入库','记录复核人、复核时间与结论到复核记录','写 recheck_flag 与复核流水','可查\"谁在何时复核\"','0.8','BE'),(30,31,'S1.4.5','三级','S1.4','标定异常波动拦截','一','异常波动拦截','连续同向偏移趋势检测','连续3次同向偏移自动提示传感器漂移','滑动窗口比较方向与幅度','连续3次同向能自动标记','0.7','BE'),(31,32,'S1.4.6','三级','S1.4','标定异常波动拦截','一','异常波动拦截','阈值调优与观察报表','上线后按真实数据调整阈值并出观察报表','含P50/P90波动幅度分布','有阈值版本与调整依据记录','0.5','OPS+BE'),(32,33,'S1.5.1','三级','S1.5','对比任务与偏差归因机制','一','双库对比','每日班次末对比任务调度','定时在班次末触发双库对比任务','调度器+幂等控制','每班次自动执行一次且不重复','1.2','BE'),(33,34,'S1.5.2','三级','S1.5','对比任务与偏差归因机制','一','双库对比','库存与计量库存对齐','按堆号+日期对齐两侧数据并处理缺失','堆号映射表+缺失标记','偏差结果能定位到具体堆号','2','BE'),(34,35,'S1.5.3','三级','S1.5','对比任务与偏差归因机制','一','双库对比','偏差率计算与三级分级','计算偏差率并按<2%/2-5%/>5%三级分级','统一公式+分级阈值可配','偏差率与人工核算一致','1.5','BE'),(35,36,'S1.5.4','三级','S1.5','对比任务与偏差归因机制','一','双库对比','严重项工单生成与推送','严重偏差生成工单推送给责任人','工单服务对接+推送','严重项均有工单且推送到达','1.2','BE'),(36,37,'S1.5.5','三级','S1.5','对比任务与偏差归因机制','一','双库对比','归因录入接口与枚举','实现归因提交接口，causeType六值枚举，\"待定\"不允许长期挂账','枚举与数据库ENUM一致','至少1条偏差完成完整归因','1.5','BE'),(37,38,'S1.5.6','三级','S1.5','对比任务与偏差归因机制','一','双库对比','归因录入页','在库存分析页提供归因录入与历史查看','下拉枚举+必填校验','可完成一次完整归因闭环','1.8','FE+BE'),(38,39,'S1.5.7','三级','S1.5','对比任务与偏差归因机制','一','双库对比','按归因类型趋势统计','按归因类型与时间做趋势统计与看板','分组聚合+图表','可按归因类型出趋势','1.2','BE+FE'),(39,40,'S1.5.8','三级','S1.5','对比任务与偏差归因机制','一','双库对比','连续3天同向偏移疑似设备标记','连续3天同向偏移自动标记疑似设备问题','跨日聚合判定','连续3天同向能自动标记','1','BE'),(40,41,'S1.5.9','三级','S1.5','对比任务与偏差归因机制','一','双库对比','对比与归因联调','对比任务与归因接口端到端联调','含基线期数据','端到端跑通且偏差与人工一致','0.6','QA+BE'),(41,42,'S1.6.1','三级','S1.6','物料充足性预警引擎','一','物料预警','各堆当前库存拉取','拉取各堆当前库存与料种','从台账读取 stockpile','可取各堆当前库存','0.8','BE'),(42,43,'S1.6.2','三级','S1.6','物料充足性预警引擎','一','物料预警','未来N小时工序需求量取数','从排程取未来N小时各工序需求量','排程接口对接，缺失时降级','能取工序级需求；缺失时有降级提示','1.2','BE+OPS'),(43,44,'S1.6.3','三级','S1.6','物料充足性预警引擎','一','物料预警','可用天数计算','可用天数=当前库存÷日均消耗','统一公式与取数口径','能算出每个堆可支撑天数','1','BE'),(44,45,'S1.6.4','三级','S1.6','物料充足性预警引擎','一','物料预警','三级分级预警规则','按可支撑天数阈值分红/黄/蓝三级','阈值配置化','分级结果与阈值一致','1','BE'),(45,46,'S1.6.5','三级','S1.6','物料充足性预警引擎','一','物料预警','预警推送','分级预警推送给人员1与人员4','站内推送+推送状态记录','推送对象正确且有推送记录','0.8','BE'),(46,47,'S1.6.6','三级','S1.6','物料充足性预警引擎','一','物料预警','看板首页置顶展示','看板首页置顶展示预警区，红色项优先','首页预警组件开发','首页可见预警且红色置顶','1','FE'),(47,48,'S1.6.7','三级','S1.6','物料充足性预警引擎','一','物料预警','基线期处理与调优','历史数据不足时设基线期不考核，并按实际消耗调优','基线期标记+定期复核','预警准确率可度量并有调优记录','1.2','OPS+BE'),(48,49,'S2.1.1','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','受料槽称重取数','接入受料槽实时称重','设备接口+采集频率确认','可稳定取到实时称重','1.2','BE'),(49,50,'S2.1.2','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','皮带批次累积量取数','取本批皮带累计量，支持按批次可靠分段','断电强制批次重置','中途断电/换批不导致累积量错乱','1.2','BE'),(50,51,'S2.1.3','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','余料计算','余料=受料槽实时称重−本批皮带累计','统一计算口径','余料值与人工估算一致','1','BE'),(51,52,'S2.1.4','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','超阈值黄色提示','超阈值仅黄色提示不拦截','规则引擎v1仅提示模式','运行期间无任何拦截动作','0.8','BE+FE'),(52,53,'S2.1.5','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','余料全量落库','记录全部余料数据到 mix_check','含批次号、时间、余料量','余料数据可查可回溯','0.5','BE'),(53,54,'S2.1.6','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','两周余料分布报告','输出P50/P90/最大值/出现频次/传感器波动幅度','统计脚本+报告模板','产出报告并作为S2.2阈值依据','0.8','BE+OPS'),(54,55,'S2.1.7','三级','S2.1','进出料比对规则（只提示模式）','二','防混料','异常批次标记与统计排除','断电/换批异常批次标记后不参与统计','异常标记位','分布报告不含异常批次数据','0.5','BE'),(55,56,'S2.2.1','三级','S2.2','进出料比对强制阻断','二','防混料','规则引擎v2强制模式','在v1基础上切换为强制模式，阈值取自S2.1实测','模式开关+实测阈值','有余料时切换按钮确实被拦住','1.2','BE'),(56,57,'S2.2.2','三级','S2.2','进出料比对强制阻断','二','防混料','切换按钮前置置灰','在按钮处直接置灰而非点击后提示','按钮禁用态+状态同步','按钮置灰且有原因说明','1.2','FE'),(57,58,'S2.2.3','三级','S2.2','进出料比对强制阻断','二','防混料','已清空出口','提供\"已清空\"处理路径并记录','清空动作落库并计入批次','清空后可正常切换批次','0.8','BE+FE'),(58,59,'S2.2.4','三级','S2.2','进出料比对强制阻断','二','防混料','申请豁免出口与原因必填','提供\"申请豁免\"入口，原因必填','表单校验+审批流入口','空原因无法提交','1','BE+FE'),(59,60,'S2.2.5.1','四级','S2.2','进出料比对强制阻断','二','防混料','审批人身份校验','豁免必须由上级确认，操作员不可自行放行','服务端校验申请人与审批人不同','操作员自行放行被拒绝','0.7','BE'),(60,61,'S2.2.5.2','四级','S2.2','进出料比对强制阻断','二','防混料','审批链路与状态','实现待审/通过/驳回状态流转','状态机+超时提醒','审批记录完整可查','0.5','BE'),(61,62,'S2.2.6','三级','S2.2','进出料比对强制阻断','二','防混料','mix_check落库','记录余料、动作、豁免人与原因到 mix_check','action枚举清空/豁免','审批与豁免记录可查','0.8','BE'),(62,63,'S2.2.7','三级','S2.2','进出料比对强制阻断','二','防混料','豁免次数统计','统计豁免次数与原因分布','按月聚合','首月豁免次数在合理范围可分析','0.6','BE+FE'),(63,64,'S2.2.8','三级','S2.2','进出料比对强制阻断','二','防混料','阈值取自S2.1实测数据','用S2.1分布报告的P90等确定拦截阈值','阈值来源可追溯到报告','阈值有出处记录而非拍脑袋','1.2','OPS+BE'),(64,65,'S2.3.1','三级','S2.3','交接班作业跟踪看板','二','协同看板','看板首页三区布局','首页划分三区并保证一眼看完','栅格布局+一屏内呈现','无需翻记录即可看全待办','1.2','FE'),(65,66,'S2.3.2','三级','S2.3','交接班作业跟踪看板','二','协同看板','本班未完成任务模块','聚合本班未完成任务并按状态分组','读写作业与台账','未完成任务自动列出','1.2','FE+BE'),(66,67,'S2.3.3','三级','S2.3','交接班作业跟踪看板','二','协同看板','各堆尾料情况模块','展示各堆剩余料量与可支撑时长','读台账存量+预警计算','尾料数据来自台账而非人工填写','1','FE+BE'),(67,68,'S2.3.4','三级','S2.3','交接班作业跟踪看板','二','协同看板','下一班注意事项模块','录入并展示下一班注意事项','支持标记责任人','注意事项可留痕','0.8','FE'),(68,69,'S2.3.5','三级','S2.3','交接班作业跟踪看板','二','协同看板','交接确认动作落库','交接双方确认并落库双方身份与时间','落 shift_handover','确认记录双方身份与时间可查','1.2','BE'),(69,70,'S2.3.6','三级','S2.3','交接班作业跟踪看板','二','协同看板','未完成任务快照','交接时点对未完成任务做快照','pendingItems存交接时点快照','事后可追溯交接时状态','1','BE'),(70,71,'S2.3.7','三级','S2.3','交接班作业跟踪看板','二','协同看板','轮班班制适配','支持三班或四班倒与临时顶班','班次配置表','轮班场景可正常交接','0.6','FE+OPS'),(71,72,'S2.3.8','三级','S2.3','交接班作业跟踪看板','二','协同看板','数据缺失是否自动标识','数据源缺失时人工补充但标明\"是否自动\"','数据来源标记字段','使用者可辨识数据可信度','1','FE+BE'),(72,73,'S2.4.1','三级','S2.4','作业进度看板','二','协同看板','翻车机来料计划取数','取翻车机来料计划数据','系统对接或台账导入','数据可取或明确标注缺失','0.8','BE'),(73,74,'S2.4.2','三级','S2.4','作业进度看板','二','协同看板','汽车矿与挖机任务量取数','取汽车矿与挖机两类任务量','同上','两项任务量可取','0.8','BE'),(74,75,'S2.4.3','三级','S2.4','作业进度看板','二','协同看板','大机执行状态与已完成量','取大机执行状态与已完成量','设备或调度系统对接','状态与已完成量可见','1','BE'),(75,76,'S2.4.4','三级','S2.4','作业进度看板','二','协同看板','计划vs实际自动对比','自动对比计划量与实际量并算偏差','系统自动计算','对比无需人工汇总','1.2','BE+FE'),(76,77,'S2.4.5','三级','S2.4','作业进度看板','二','协同看板','数据来源与更新时间标注','每块数据标注来源系统与更新时间','统一数据卡片组件','每块数据均有来源与时间标注','0.6','FE'),(77,78,'S2.4.6','三级','S2.4','作业进度看板','二','协同看板','看板页面组装','四类任务量与执行状态同屏布局','看板页面开发','四类数据同屏可见','1.6','FE'),(78,79,'S2.5.1','三级','S2.5','日报自动生成与可追溯','二','报表','台账日数据汇总','汇总当日各堆体积/吨位/版本','从台账按日聚合','日数据自动汇总','1.2','BE'),(79,80,'S2.5.2','三级','S2.5','日报自动生成与可追溯','二','报表','作业执行数据汇总','汇总当日作业计划量与实际量','读写作业模块','执行数据自动汇总','1','BE'),(80,81,'S2.5.3','三级','S2.5','日报自动生成与可追溯','二','报表','偏差清单汇总','汇总当日双库对比偏差清单','从对比结果取数','偏差清单自动汇入','0.8','BE'),(81,82,'S2.5.4','三级','S2.5','日报自动生成与可追溯','二','报表','偏差项标红与可能原因','偏差项自动标红并给出可能原因','按偏差等级着色+原因映射','标红与可能原因一致','0.8','BE+FE'),(82,83,'S2.5.5','三级','S2.5','日报自动生成与可追溯','二','报表','行级可追溯','每行可点开看基于哪次标定并关联哪条指令','行级携带 calibVer 与 orderNo','任一行可追溯到具体标定版本','1.6','BE+FE'),(83,84,'S2.5.6','三级','S2.5','日报自动生成与可追溯','二','报表','归档导出','按日归档并支持导出','归档存储+导出模板','历史日报可查可导出','0.8','BE'),(84,85,'S2.5.7','三级','S2.5','日报自动生成与可追溯','二','报表','人工核对与补充说明区','保留人工核对与补充说明区域','自动区与人工区分离','人工仅做核对补充，不重填数据','1','FE'),(85,86,'S2.5.8','三级','S2.5','日报自动生成与可追溯','二','报表','生成性能优化','将生成时间从1小时降到10分钟以内','增量计算+异步+缓存','生成时间≤10分钟','0.8','BE'),(86,87,'S2.6.1','三级','S2.6','作业参数预设模板','二','参数模板','模板CRUD','模板新增/修改/删除/查询','模板表操作','常用作业组合可存为模板','1','FE'),(87,88,'S2.6.2','三级','S2.6','作业参数预设模板','二','参数模板','一键调用仅改变化项','调用模板时只让用户改变化参数','参数diff比对','同类作业参数录入时间下降50%以上','1.2','FE'),(88,89,'S2.6.3','三级','S2.6','作业参数预设模板','二','参数模板','操作员自定义模板','操作员可自行新建与编辑模板','权限与模板归属管理','不限开发预设','0.8','FE'),(89,90,'S2.6.4','三级','S2.6','作业参数预设模板','二','参数模板','模板只存参数不下发','模板仅保存参数，不产生任何指令','调用链与下发链路分离','模板调用不生成指令记录','0.8','FE'),(90,91,'S2.6.5','三级','S2.6','作业参数预设模板','二','参数模板','人工确认后才下发','模板调用后需人工确认才下发','确认步骤强制不可跳过','无确认无法下发','0.7','FE'),(91,92,'S2.6.6','三级','S2.6','作业参数预设模板','二','参数模板','模板管理页','模板列表与管理界面','管理界面开发','模板可视化管理','0.5','FE'),(92,93,'S2.7.1','三级','S2.7','协同扩堆减堆功能','二','APS协同','扩堆规则书面化','将堆位将满/堆体不合规/工序切换等规则写成书面规则','规则清单+评审','规则有书面版本并经现场确认','1.2','OPS+BE'),(93,94,'S2.7.2','三级','S2.7','协同扩堆减堆功能','二','APS协同','扩堆减堆计划自动生成','依据源头数据自动生成扩堆减堆计划','规则引擎+堆况数据','可自动产出扩堆减堆建议','2','BE'),(94,95,'S2.7.3','三级','S2.7','协同扩堆减堆功能','二','APS协同','APS内协同模块接入','作为APS内协同模块实现，不做独立入口','嵌入APS内部','在APS内可见可用，无独立入口','1.5','BE+FE'),(95,96,'S2.7.4','三级','S2.7','协同扩堆减堆功能','二','APS协同','人工确认环节','保留人工确认环节，不自动下发','确认弹窗+确认记录','采纳前必须人工确认','0.8','FE'),(96,97,'S2.7.5','三级','S2.7','协同扩堆减堆功能','二','APS协同','采纳率统计','统计自动建议采纳率','确认记录聚合','采纳率可查且>70%','1','BE+FE'),(97,98,'S2.7.6','三级','S2.7','协同扩堆减堆功能','二','APS协同','扩堆计划页面','展示扩堆计划与建议清单','页面开发','计划可看可确认','1.5','FE'),(98,99,'S2.7.7','三级','S2.7','协同扩堆减堆功能','二','APS协同','规则与数据源联调','规则引擎与源头数据联调','含缺料与异常场景','端到端跑通且数据异常有提示','1','BE+QA'),(99,100,'S3.1.1','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','新余项目踩坑记录提取','提取新余项目嵌入踩坑记录','访谈+文档整理','形成踩坑清单','1.5','AR'),(100,101,'S3.1.2.1','四级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','模块与验证项选定','选小模块并定义渲染/性能/交互验证项','选低风险模块','验证项可量化','0.7','AR'),(101,102,'S3.1.2.2','四级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','判定标准与结论口径','定义通过与不通过的判定标准','含性能门槛与渲染门槛','有明确判定口径','0.8','AR'),(102,103,'S3.1.3','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','POC小模块开发','开发用于验证的POC模块','独立分支开发','POC可运行可演示','3','WP'),(103,104,'S3.1.4','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','渲染验证','在WinCC内验证WPF控件渲染','截图+像素级比对','渲染无异常、无错位','2','WP+QA'),(104,105,'S3.1.5','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','性能验证','验证嵌入后响应与刷新性能','压测与采样','性能在可接受范围','2','WP'),(105,106,'S3.1.6','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','交互验证','验证焦点、滚轮、快捷键与层级关系','交互用例逐项过','交互正常无卡死','2','WP+QA'),(106,107,'S3.1.7','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','嵌入方案与评估报告','输出全量嵌入方案与推进结论','含工作量与风险评估','有明确\"是否全量推进\"结论','2','AR'),(107,108,'S3.1.8','三级','S3.1','Web/WPF嵌入WinCC（POC先行）','三','架构整合','统一入口与免登单点方案','设计统一入口与单点登录方案','SSO对接设计','方案通过评审，阶段一完成后实施','2','AR+BE'),(108,109,'S3.2.1','三级','S3.2','指令-反馈配对机制','三','L2闭环','指令下发记录模型','定义指令号/参数/目标堆/计划量/时间字段','扩展 work_order 表','字段满足配对与追溯需求','1.5','BE'),(109,110,'S3.2.2','三级','S3.2','指令-反馈配对机制','三','L2闭环','指令台账写入与查询','实现指令落库与列表查询','服务端生成 orderNo','指令可查且 orderNo 唯一','1.5','BE'),(110,111,'S3.2.3','三级','S3.2','指令-反馈配对机制','三','L2闭环','执行完成自动匹配最新标定量','执行完成后自动匹配该堆最新标定量','按堆号+时间窗匹配','指令可自动关联到实测结果','2.5','BE'),(111,112,'S3.2.4','三级','S3.2','指令-反馈配对机制','三','L2闭环','实际完成量计算与回填','计算实际完成量与偏差并回填 work_order','体积增量换算+回写','actual_qty 自动回填正确','2','BE'),(112,113,'S3.2.5','三级','S3.2','指令-反馈配对机制','三','L2闭环','偏差率指标计算','计算单次偏差率','统一公式','偏差率可查且口径统一','1.5','BE'),(113,114,'S3.2.6','三级','S3.2','指令-反馈配对机制','三','L2闭环','响应时间指标计算','计算从指令下发到执行完成的响应时间','时间戳差值','响应时间可查','1.2','BE'),(114,115,'S3.2.7','三级','S3.2','指令-反馈配对机制','三','L2闭环','超调幅度指标计算','计算超调幅度','峰值与目标值比较','超调幅度可查','1.2','BE'),(115,116,'S3.2.8','三级','S3.2','指令-反馈配对机制','三','L2闭环','偏差原因区分','区分参数错/传感器抖动/提前离场/形态异常','规则判定+人工标注','能区分控制精度问题与执行环境问题','1.6','BE+OPS'),(116,117,'S3.2.9','三级','S3.2','指令-反馈配对机制','三','L2闭环','配对与指标联调','配对服务与指标端到端联调','含多次标定与中断场景','闭环跑通且指标可复核','1','QA+BE'),(117,118,'S3.3.1','三级','S3.3','参数调优台账','三','L2闭环','调参记录表结构','设计场景/原参数/新参数/调整依据/实际效果/结论字段','建表+索引','字段完整支撑追溯','1','BE'),(118,119,'S3.3.2','三级','S3.3','参数调优台账','三','L2闭环','调参记录录入接口','实现调参记录提交接口','必填校验+留痕','记录可完整写入','1.2','BE'),(119,120,'S3.3.3','三级','S3.3','参数调优台账','三','L2闭环','调参历史查询','按场景/时间/参数检索调参历史','分页查询','同类场景历史可检索复用','1.2','BE+FE'),(120,121,'S3.3.4','三级','S3.3','参数调优台账','三','L2闭环','效果统计计算','统计调参前后的效果对比','聚合计算','效果统计可查且支撑S3.4','1.2','BE'),(121,122,'S3.3.5','三级','S3.3','参数调优台账','三','L2闭环','调参台账页面','调参台账页与详情页','页面开发','调参记录完整可查','2','FE'),(122,123,'S3.3.6','三级','S3.3','参数调优台账','三','L2闭环','与S3.2偏差样本联动','自动带入关联指令的偏差样本','对接偏差数据','每次调优都有偏差依据','1.4','BE+FE'),(123,124,'S3.4.1','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','偏差样本识别与特征提取','从S3.2/S3.3样本中识别规律并提取特征','样本清洗+特征工程','形成可用样本集','2.5','BE+AR'),(124,125,'S3.4.2','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','切入工艺环节模型优化','逐个切入工艺环节优化计算模型','参数寻优+回归验证','目标环节偏差率较原模型下降','3','BE+AR'),(125,126,'S3.4.3','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','取放料工艺环节模型优化','逐个取放料工艺环节优化计算模型','同上','目标环节偏差率较原模型下降','3','BE+AR'),(126,127,'S3.4.4','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','新旧模型对比验证框架','建立新旧模型并行对比验证框架','影子运行+对比报表','新旧对比数据完整可复核','2.5','BE+QA'),(127,128,'S3.4.5','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','灰度切换机制','按比例灰度切换到新模型','影子流量灰度','灰度期间无异常回退','2','BE'),(128,129,'S3.4.6','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','回退机制','新模型异常时一键回退到原模型','开关+回退脚本','可快速回退且有操作记录','1.5','BE'),(129,130,'S3.4.7','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','样本积累期监控','监控偏差样本积累进度，不足时给出提示','样本量看板+门限','积累2-3个月后再启用规律识别','1.5','PM+BE'),(130,131,'S3.4.8','三级','S3.4','单一工艺模型优化（切入/取放料）','三','L2闭环','效果验证报告','输出模型优化效果报告','含新旧对比数据','结论清晰可支撑决策','2','BE+OPS'),(131,132,'S3.5.1','三级','S3.5','统一门户与角色权限','三','架构整合','单点登录接入','对接现有账号体系实现免登','SSO/OAuth2','一次登录多系统通行','2.5','BE'),(132,133,'S3.5.2','三级','S3.5','统一门户与角色权限','三','架构整合','角色权限矩阵设计','设计人员1/2/3/4的可见页面与操作权限矩阵','矩阵文档+评审','矩阵覆盖四岗位全部功能点','1.5','AR'),(133,134,'S3.5.3','三级','S3.5','统一门户与角色权限','三','架构整合','页面级权限控制','按角色控制菜单与路由可见性','前后端双重校验','越权访问被拒绝','1.5','FE+BE'),(134,135,'S3.5.4','三级','S3.5','统一门户与角色权限','三','架构整合','数据级权限控制','同一份台账数据按岗位隔离展示范围','行级与列级过滤','四岗位看到不同范围且底层同源','1.5','BE'),(135,136,'S3.5.5','三级','S3.5','统一门户与角色权限','三','架构整合','统一门户框架与首页','搭建统一门户框架与首页导航','框架开发','单入口登录后进入门户','1.5','FE'),(136,137,'S3.5.6','三级','S3.5','统一门户与角色权限','三','架构整合','底层统一读台账改造','各功能页面改为统一读台账服务','收敛查询入口','无页面自建查询口径','1.5','BE'),(137,138,'S3.5.7','三级','S3.5','统一门户与角色权限','三','架构整合','操作人身份贯通','标定/指令/豁免记录统一带操作人','统一身份注入','三类记录均可追溯操作人','1','BE'),(138,139,'S3.5.8','三级','S3.5','统一门户与角色权限','三','架构整合','权限测试与越权验证','四岗位权限矩阵自动化测试','逐角色越权用例','越权全部拦截且四岗位视图正确','1','QA'),(139,140,'S3.6.1','三级','S3.6','堆料日常/快速双模式','三','堆料操作','日常模式操作路径梳理','梳理日常模式现有步骤并识别冗余','流程图+现场计时','有步骤清单与耗时基线','1','OPS+WP'),(140,141,'S3.6.2','三级','S3.6','堆料日常/快速双模式','三','堆料操作','日常模式步骤精简实现','在不改变安全逻辑的前提下缩短步骤','交互改造','步骤缩短且安全逻辑不变','2','WP+FE'),(141,142,'S3.6.3','三级','S3.6','堆料日常/快速双模式','三','堆料操作','快速模式抬臂一键作业','实现抬臂即完成的一键作业','手柄信号+状态机','一键完成且有防误触','2.5','WP'),(142,143,'S3.6.4','三级','S3.6','堆料日常/快速双模式','三','堆料操作','模式切换主动且不自动记忆','切换需主动操作，退出后回到日常模式','不持久化模式状态','快速模式切回需手动且不记忆','1.2','WP+FE'),(143,144,'S3.6.5','三级','S3.6','堆料日常/快速双模式','三','堆料操作','安全互锁两模式同等生效','两模式下限位/防倾覆/区域禁入均生效','互锁逻辑与模式解耦','两模式安全互锁均生效','1.8','WP+SEC'),(144,145,'S3.6.6','三级','S3.6','堆料日常/快速双模式','三','堆料操作','首次使用图文引导','首次使用提供图文引导','引导页+可跳过','操作员可自助上手','0.8','FE'),(145,146,'S3.6.7','三级','S3.6','堆料日常/快速双模式','三','堆料操作','快速模式考核账号限定','快速模式仅对考核通过账号开放','账号白名单','非授权账号无法进入','1','BE+OPS'),(146,147,'S3.6.8','三级','S3.6','堆料日常/快速双模式','三','堆料操作','现场试用与反馈','组织现场试用并收集反馈','试用记录+改进清单','有试用结论与遗留问题清单','1.7','OPS+QA'),(147,148,'S4.1.1','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','边缘计算节点选型与部署','选型并部署边缘计算节点','硬件+网络+运行环境','节点可稳定运行','2.5','AR+OPS'),(148,149,'S4.1.2.1','四级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','数据协议与采集频率','确认扫描仪高频数据协议与采集频率','对接扫描仪SDK或协议','拿到稳定高频数据流','1.5','BE'),(149,150,'S4.1.2.2','四级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','边缘侧数据流处理','高频数据入边缘节点并做时间对齐','流式处理+时间戳对齐','数据延迟与丢帧达标','1.5','BE'),(150,151,'S4.1.3','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','大机位置姿态实时计算','实时计算大机位置与姿态','定位数据融合','位置姿态可实时输出','2.5','BE+AR'),(151,152,'S4.1.4','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','料堆形状实时提取','实时提取料堆形状用于间距计算','点云边缘处理','形状可实时更新','2','BE'),(152,153,'S4.1.5','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','间距实时计算','实时计算大机与料堆间距','几何计算','间距实时可查','2','BE'),(153,154,'S4.1.6','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','阈值判定与画面报警','超阈值时界面报警但不自动停车','阈值+画面提示','报警触发且不误停','2','BE+FE'),(154,155,'S4.1.7','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','全程margin值记录','全程记录margin值供事后分析','高频落盘+轮转存储','margin可回溯全时段','1.5','BE'),(155,156,'S4.1.8','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','误报率/提前量/坐标对齐误差统计','统计误报率、报警提前量与坐标对齐误差','统计脚本+报表','产出可量化的统计报告','2','BE+QA'),(156,157,'S4.1.9','三级','S4.1','防碰撞预警版（独立实时链路）','四','防碰撞','3个月试运行与报告','运行满3个月并出统计报告','试运行计划+月度复盘','运行满3个月并产出统计报告','2.5','OPS+PM'),(157,158,'S4.2.1','三级','S4.2','自动停车评估（视数据决定）','四','防碰撞','误报率与提前量数据评估','基于S4.1数据评估误报率与提前量是否达标','数据复核+阈值判断','给出达标或不达标结论','2.5','AR+OPS'),(158,159,'S4.2.2','三级','S4.2','自动停车评估（视数据决定）','四','防碰撞','非必要停车生产损失量化','量化非必要停车造成的产量与工时损失','按误报率与停机时长测算','损失有量化区间','2','OPS'),(159,160,'S4.2.3','三级','S4.2','自动停车评估（视数据决定）','四','防碰撞','既有安全逻辑充分性确认','确认现有安全逻辑是否已足够','梳理现有防护清单','给出是否已足够的结论','1.5','OPS+SEC'),(160,161,'S4.2.4','三级','S4.2','自动停车评估（视数据决定）','四','防碰撞','安全评审材料准备','准备评审材料含数据、方案与风险','材料模板+数据附件','材料覆盖评审所需','2','SEC+AR'),(161,162,'S4.2.5','三级','S4.2','自动停车评估（视数据决定）','四','防碰撞','安全评审组织','组织安全评审并形成评审意见','评审会+评审纪要','有评审结论与整改项','1.5','SEC+PM'),(162,163,'S4.2.6','三级','S4.2','自动停车评估（视数据决定）','四','防碰撞','实施或不实施结论输出','给出是否实施的明确结论与前置条件','结论文档','有明确的实施或不实施结论','2.5','AR+PM'),(163,164,'S4.3.1','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','规则引擎框架','搭建可配置规则引擎','规则定义+执行框架','新增规则无需改代码','1.5','BE'),(164,165,'S4.3.2','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','守恒校验','校验投入=产出+损耗（容差内）','守恒公式+容差配置','容差内通过、超容差报错','1.3','BE'),(165,166,'S4.3.3','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','上下限校验','校验指标上下限','阈值配置','越限项被标出','1','BE'),(166,167,'S4.3.4','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','异常值校验','校验偏离历史均值超X%的异常值','基线计算+阈值','异常项被标出','1.2','BE'),(167,168,'S4.3.5','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','校验结果生成待处理项','生成待处理项并关联报表','结果落库+推送','待处理项可查','1','BE'),(168,169,'S4.3.6','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','待处理项追溯到报表行','可定位到具体报表行','行级定位','可下钻到行','1','BE'),(169,170,'S4.3.7','三级','S4.3','报表硬规则校验（规则引擎）','四','报表校验','单元测试','以确定性样本验证三类规则准确率100%','构造样本全量断言','校验准确率100%无误判','1','QA+BE'),(170,171,'S4.4.1','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','四条启动条件核验','核验S1.2完成/S1.5上线/6个月可追溯数据/AI责任边界','逐条检查并留证','四条全部满足才启动，否则不启动','1','PM+AR'),(171,172,'S4.4.2','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','疑似异常提取','提取规则无法判定的疑似异常','规则未命中集+统计筛选','提取结果可供人工复核','1.5','BE'),(172,173,'S4.4.3','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','大模型分析建议输出','输出分析建议供人工参考','提示词+模型调用','输出仅为建议不参与最终判定','2','BE+AR'),(173,174,'S4.4.4','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','建议采纳与否记录','记录建议是否被采纳及其结果','记录表+采纳率统计','采纳率可统计','1','BE'),(174,175,'S4.4.5','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','AI责任边界书面约定','书面约定AI只给建议、执行仍由人','责任边界文件','有书面约定并经评审','2','SEC+AR'),(175,176,'S4.4.6','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','效果评估与复核','定期评估建议准确度','对照实际结果复核','有准确度报告','1.5','BE+QA'),(176,177,'S4.4.7','三级','S4.4','大模型辅助分析（降级项·可选）','四','智能分析','降级与关闭开关','提供关闭与降级开关','配置开关','异常时可一键关闭','1','BE'),(177,178,'S4.5.1','三级','S4.5','全局模型集群（架构蓝图·不排期）','四','架构蓝图','各局部模型数据链路梳理','梳理各局部模型的数据链路','链路图','链路完整清晰','1.2','AR'),(178,179,'S4.5.2','三级','S4.5','全局模型集群（架构蓝图·不排期）','四','架构蓝图','全局最优解求解思路设计','设计全局最优解的求解思路','方案设计','有可行的求解思路','1.5','AR'),(179,180,'S4.5.3','三级','S4.5','全局模型集群（架构蓝图·不排期）','四','架构蓝图','架构蓝图文档','形成全局架构蓝图文档','文档编写','蓝图文档完成','1','AR'),(180,181,'S4.5.4','三级','S4.5','全局模型集群（架构蓝图·不排期）','四','架构蓝图','实施前置条件记录','记录实施前置条件与所需资源','前置条件清单','前置条件明确','0.3','AR'),(181,183,'【按任务号核对：功能点工时合计 = 3-开发任务计划表 投入人天】',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(182,184,'归属任务号','任务名称','功能点数','功能点工时合计(人天)','任务表投入人天','核对结果',NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s11` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s12`
--

DROP TABLE IF EXISTS `plan_s12`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s12` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '批次号',
  `c2` text COMMENT '批次名称',
  `c3` text COMMENT '所属阶段',
  `c4` text COMMENT '起止日期',
  `c5` text COMMENT '周数',
  `c6` text COMMENT '批次目标',
  `c7` text COMMENT '包含任务号',
  `c8` text COMMENT '批次交付物',
  `c9` text COMMENT '演示与验收方式',
  `c10` text COMMENT '批次出口准则',
  `c11` text COMMENT '批次工时(人天)',
  `c12` text COMMENT '里程碑',
  `c13` text COMMENT '里程碑日期',
  `c14` text COMMENT '主责角色',
  `c15` text COMMENT '批次关键风险',
  `c16` text COMMENT '状态',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=54 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='11-迭代批次与里程碑';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s12`
--

LOCK TABLES `plan_s12` WRITE;
/*!40000 ALTER TABLE `plan_s12` DISABLE KEYS */;
INSERT INTO `plan_s12` VALUES (1,2,'【口径说明】批次为 2~8 周的交付节奏，一个批次对应 1~2 个任务。批次工时合计 233 人天，与\"3-开发任务计划表\"逐任务对齐，不新增工时。基准日 2026-11-02（周一），起止日期按自然周推算，遇法定节假日顺延。里程碑 M1 是整个项目唯一成功判据（标定数据当天进台账且被他人看到），未达成则 M1 之后所有批次不予启动。角色：BE=后端 FE=前端 WP=WPF客户端 QA=测试 AR=架构 PM=项目管理 OPS=现场/工艺 SEC=安全评审。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'批次号','批次名称','所属阶段','起止日期','周数','批次目标','包含任务号','批次交付物','演示与验收方式','批次出口准则','批次工时(人天)','里程碑','里程碑日期','主责角色','批次关键风险','状态'),(3,4,'B1','前置确认与契约冻结','一','2026-11-02 ~ 2026-11-13','2','把\"能不能做\"变成有书面结论：10项前置条件全部落定，12个接口契约冻结','S1.1','《前置条件确认表》(Sheet2)已填满；12份接口契约v1；总体技术方案与数据库设计评审通过','评审会：逐项过P1~P10结论；契约逐字段核对','① P1~P10全部有\"能取/不能取/在哪个系统\"结论；② 12个接口契约经前后端双方签字；③ 若P1结论为\"不能取\"，已出具改造评估并更新S1.3人天','3','M0 开工就绪','2026-11-13','PM+AR','P1（WPF数据出口）结论为不能取 → S1.3由10人天升至约25人天，阶段一整体延期','已完成'),(4,5,'B2','台账服务与核心表结构','一','2026-11-16 ~ 2026-12-04','3','把料堆数据变成可查询、可追溯的共享台账','S1.2','建表SQL+迁移脚本；台账写入/查询服务；版本号生成器；点云路径引用方案；单元测试报告','现场演示：WPF侧造一条标定数据，3秒内BS查到且带版本号','① 标定后3秒内可查calib_record；② 同堆连续标定10次生成10个不重复版本号；③ 代码中不存在任何UPDATE calib_record路径；④ 点云只存路径不存本体','12',NULL,NULL,'BE+AR','并发标定导致版本号冲突；DB容量与索引未验证','未开始'),(5,6,'B3','标定上报闭环与异常拦截','一','2026-12-07 ~ 2026-12-25','3','打通\"人员3标定 → 数据当天进台账并被他人看到\"这条唯一成功判据','S1.3、S1.4','WPF上报模块+本地离线队列+双状态提示；波动检测服务与复核记录；断网弱网测试报告','现场演示：① 正常网络标定3秒入库；② 拔网线标定10次界面不报错、队列累计10条；③ 恢复网络自动补传、队列清空','① 断网期间数据与在线数据无差别；② 界面严格区分\"标定完成\"与\"入库完成\"；③ ±10%不弹窗、+30%弹窗且拦截成功；④ 复核记录可查\"谁在何时复核\"','15','M1 核心判据达成','2026-12-25','WP+BE','上报失败阻断现场作业导致一线弃用系统（R1）','未开始'),(6,7,'B4','双库对比、归因与物料预警','一','2026-12-28 ~ 2027-01-15','3','数据可信：偏差可定位、可归因、可预警','S1.5、S1.6','每日对比任务+偏差台账；归因录入接口与页面；归因类型趋势统计；预警引擎+推送+看板预警区','演示：① 对比结果定位到堆号且偏差率与人工核算一致；② 现场完成1条偏差归因；③ 把某堆库存改到阈值以下，1分钟内触发预警','① 至少1条偏差完成完整归因；② 连续3天同向偏移能自动标记疑似设备问题；③ 预警能在工序开始前给出每个堆可支撑天数；④ 归因字段与对比同时上线（不可拆）','19','M2 数据可信阶段验收','2027-01-15','BE+FE','两侧统计时点不对齐导致偏差率全部失真（R12）；归因长期挂\"待定\"（R2）','未开始'),(7,8,'B5','防混料规则提示期','二','2027-01-18 ~ 2027-02-05','3','用2周只提示模式采集真实余料分布，校准拦截阈值','S2.1','规则引擎v1（提示模式）；受料槽与皮带批次取数；余料全量落库；《两周余料分布报告》','现场观察：连续2周只提示不拦截，收集余料样本','① 运行满2周且无任何拦截动作；② 产出P50/P90/最大值/频次/传感器波动幅度报告；③ 报告已作为S2.2阈值依据','6',NULL,NULL,'BE+OPS','阈值不准直接上强制导致频繁误拦、操作员学会随手点豁免（R5）','未开始'),(8,9,'B6','强制阻断与协同看板','二','2027-02-08 ~ 2027-03-05','4','余料能真正拦住操作，交接班与作业进度可一眼看完','S2.2、S2.3','规则引擎v2（强制模式）+前端阻断UI；豁免审批流；mix_check落库；交接班看板+shift_handover；作业进度看板','现场演示：① 有余料时切换按钮确实被拦住；② 操作员自行豁免被拒；③ 上级确认后可放行；④ 交接班看板一屏看完待办','① 按钮前置置灰而非点击后弹提示；② 豁免须上级确认且审批记录可查；③ 豁免次数首月在合理范围；④ 尾料数据来自台账而非人工填写；⑤ 每块看板数据标注来源与更新时间','16',NULL,NULL,'BE+FE','豁免被操作员绕过（R5）；看板沦为人工录入台账（R6）','未开始'),(9,10,'B7','日报自动生成与参数模板','二','2027-03-08 ~ 2027-03-26','3','日报自动生成且每行可追溯；参数模板减少操作动作','S2.5、S2.6','日报服务与页面（含行级版本引用）；归档导出；人工核对区；参数模板CRUD与一键调用','演示：① 日报80%内容自动生成；② 随机点一行追溯到具体标定版本与关联指令；③ 模板调用后仅改变化项，仍需人工确认才下发','① 生成时间从1小时降到10分钟以内；② 每行数据携带calibVer可点开追溯；③ 模板只存参数不下发指令；④ 同类作业参数录入时间下降50%以上','13',NULL,NULL,'BE+FE','自动生成的日报不带版本引用，现场不认账（Sheet5）','未开始'),(10,11,'B8','APS协同扩堆减堆','二','2027-03-29 ~ 2027-04-16','3','操作工不需手动画图核对料堆，扩堆减堆由系统给建议','S2.7、S2.4','扩堆规则书面版；扩堆减堆计划自动生成引擎；APS内协同模块；作业进度看板（四类任务量同屏+计划vs实际自动对比）','演示：① 规则触发后自动给出扩堆建议并可确认；② 作业进度看板四类任务量同屏可见','① 自动建议采纳率>70%；② 保留人工确认不自动下发；③ 作为APS内模块不做独立入口；④ 计划vs实际自动对比无需人工汇总','15','M3 效率提升阶段验收','2027-04-16','BE+FE','阶段一数据不准时自动扩堆建议会误导操作（Sheet5）；源缺失导致看板沦为录入台账（R6）','未开始'),(11,12,'B9','WinCC嵌入POC','三','2027-04-19 ~ 2027-05-14','4','先验证再全量：WPF控件能否在WinCC内渲染/性能/交互','S3.1','新余项目踩坑清单；POC小模块；POC验证报告（渲染/性能/交互）；全量嵌入方案与决策结论','POC评审：逐项过渲染无异常、性能可接受、交互正常三条判定标准','① POC验证通过；② 给出是否全量推进的明确结论；③ 嵌入后单入口登录方案已评审（阶段一完成后再实施）','16',NULL,NULL,'AR+WP','为\"统一界面\"提前重构入口，数据未通则返工翻倍（Sheet5）','未开始'),(12,13,'B10','指令反馈闭环与调参台账','三','2027-05-17 ~ 2027-06-11','4','从\"传参数\"到\"能闭环\"：指令可反馈验证，偏差有量化指标','S3.2、S3.3','指令台账+配对服务；三项评价指标（偏差率/响应时间/超调）；偏差原因分类；调参台账页+效果统计','演示：① 下一条指令并完成实际作业，指令自动关联到实测结果；② 三项指标可查；③ 调参记录完整可查','① 指令可自动关联到实测结果；② 偏差率/响应时间/超调幅度可查；③ 能区分控制精度问题与执行环境问题；④ 同类场景历史调参可检索复用','22',NULL,NULL,'BE','把传感器抖动误判为控制精度不足，越调越糟（Sheet5）','未开始'),(13,14,'B11','单一工艺模型优化','三','2027-06-14 ~ 2027-07-23','6','基于S3.2/S3.3积累的偏差样本识别规律，优化切入与取放料环节模型','S3.4','偏差样本集；切入工艺模型v2；取放料工艺模型v2；新旧对比验证框架；灰度切换与回退开关；效果验证报告','评审：① 新旧模型对比数据完整；② 目标工艺环节偏差率较原模型下降；③ 灰度期间无异常回退','① 样本量不足时先标\"基线建立期\"不启用建模；② 新旧模型对比数据完整可复核；③ 灰度可一键回退且有操作记录；④ 目标环节偏差率下降有量化证据','18',NULL,NULL,'BE+AR','样本不足2-3个月强行建模，等于在噪声上做优化（R10）','未开始'),(14,15,'B12','统一门户权限与堆料双模式','三','2027-07-26 ~ 2027-08-20','4','四人各看各的页但底层同源；堆料日常/快速双模式上线','S3.5、S3.6','单点登录；四岗位权限矩阵与页面级+数据级控制；统一门户框架；双模式操作面板；图文引导；快速模式考核账号白名单','演示：① 四岗位分别登录各看到自己的岗位视图；② 同一份台账数据被四岗位共同消费；③ 快速模式仅考核通过账号可用且两模式安全互锁均生效','① 权限只隐藏菜单不算完成，须做到数据隔离；② 操作人身份在标定/指令/豁免记录中可追溯；③ 快速模式不自动记忆、切回需手动；④ 限位/防倾覆/区域禁入在两模式同等生效','24','M4 架构与闭环阶段验收','2027-08-20','BE+FE+WP+AR','权限只做菜单隐藏未做数据隔离（Sheet5）；快速模式自动记忆被静默取消（Sheet5）','未开始'),(15,16,'B13','防碰撞预警实时链路','四','2027-08-23 ~ 2027-10-15','8','建立独立实时链路，给大机与料堆之间留出安全余量','S4.1','边缘计算节点；扫描仪高频数据接入；位置姿态与料堆形状实时计算；margin计算与画面报警（不自动停车）；margin全程记录；误报率/提前量/坐标对齐误差统计','现场演示：① 边缘节点实时输出margin；② 超阈值画面报警但不自动停车；③ 统计报表可查误报率与提前量','① 运行满3个月并产出误报率与提前量统计报告；② 坐标对齐误差在可接受范围；③ 全程记录margin值；④ 本步骤不含停车功能','20',NULL,NULL,'BE+AR+OPS','防碰撞走台账服务导致时延不可用（Sheet5）；误报率高使操作员忽略报警（R4）','未开始'),(16,17,'B14','报表硬规则校验与大模型辅助分析','四','2027-10-18 ~ 2027-11-12','4','报表校验做到确定性100%；大模型按条件触发为纯辅助','S4.3、S4.4','规则校验引擎（守恒/上下限/异常值三类）；待处理项与报表行追溯；大模型辅助分析模块（条件触发）','演示：① 构造三类违规报表，校验全部命中且生成待处理项；② 大模型建议仅出现在参考栏，不参与判定','① 三类规则全部实现且准确率100%（确定性规则不应有误判）；② 待处理项可追溯到具体报表行；③ 大模型四条启动条件全满足才启动，否则本批次只交付S4.3；④ AI责任边界书面化','18',NULL,NULL,'BE+AR','用大模型做报表最终判定引入幻觉风险（Sheet5）；数据质量不达标时建模（R7）','未开始'),(17,18,'B15','自动停车评估与全局蓝图','四','2027-11-15 ~ 2027-12-10','4','基于真实误报率数据决定是否上自动停车，并输出全局架构蓝图','S4.2、S4.5','《自动停车评估报告》；安全评审材料与评审意见；实施或不实施结论；全局模型集群架构蓝图文档','安全评审会：过误报率数据、非必要停车损失量化、既有安全逻辑充分性','① 误报率降至可接受水平；② 安全评审通过；③ 给出明确的实施或不实施结论（不实施也要写明理由）；④ 蓝图文档完成并经评审','16','M5 全阶段验收','2027-12-10','AR+SEC+OPS','误停率高→操作员忽略报警→保底机制名存实亡（R4）；停车不及时→安全事故','未开始'),(18,19,'合计',NULL,'15 个批次',NULL,NULL,NULL,NULL,NULL,NULL,NULL,'233',NULL,NULL,NULL,NULL,NULL),(19,21,'【里程碑汇总】',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(20,22,'里程碑号','里程碑名称','计划日期','对应批次','达成判据（可测量）','未达成时的处理',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(21,23,'M0','开工就绪','2026-11-13','B1','10项前置条件全部有书面结论；12个接口契约双方签字','P1结论为\"不能取\"：立即升级评估S1.3工作量并重排B3，M1顺延',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(22,24,'M1','核心判据达成（项目唯一成功判据）','2026-12-25','B3','人员3完成标定后，数据当天进入台账并被其他人看到；断网10次数据无差别且能自动补传','不予启动M1之后的任何批次；回到S1.2/S1.3定位断点',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(23,25,'M2','数据可信阶段验收','2027-01-15','B4','偏差率与人工核算一致；≥1条偏差完成完整归因；预警能在工序前给出可支撑天数','先补归因闭环与时点对齐，不进入防混料开发（料堆数据不准时自动化会误导操作）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(24,26,'M3','效率提升阶段验收','2027-04-16','B8','余料未处理时确实能拦住；豁免须上级确认且可查；日报80%自动生成；扩堆建议采纳率>70%','先回S2.2校准阈值与豁免审批，不进入S3.1嵌入改造',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(25,27,'M4','架构与闭环阶段验收','2027-08-20','B12','单入口登录生效；指令可反馈验证且偏差率有量化指标；四岗位各看各页且底层同源','优先补权限数据隔离与闭环指标，不进入防碰撞开发',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(26,28,'M5','全阶段验收','2027-12-10','B15','防碰撞预警满3个月出误报率报告；报表硬规则校验准确率100%；大模型若启动四条前置全满足','自动停车不上线（维持预警版+既有安全逻辑），蓝图继续作为不排期文档',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(27,30,'【附：任务×批次×里程碑映射】（24 个任务全覆盖，任务工时合计 233 人天）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(28,31,'任务号','任务名称','阶段','所属批次','批次起止','对应里程碑','任务工时(人天)',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(29,32,'S1.1','确认四项前置技术条件','一','B1','2026-11-02 ~ 2026-11-13','M0','3',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(30,33,'S1.2','建台账服务与核心表结构','一','B2','2026-11-16 ~ 2026-12-04','M0','12',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(31,34,'S1.3','WPF标定结果上报与离线队列','一','B3','2026-12-07 ~ 2026-12-25','M1','10',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(32,35,'S1.4','标定异常波动拦截','一','B3','2026-12-07 ~ 2026-12-25','M1','5',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(33,36,'S1.5','对比任务与偏差归因机制','一','B4','2026-12-28 ~ 2027-01-15','M2','12',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(34,37,'S1.6','物料充足性预警引擎','一','B4','2026-12-28 ~ 2027-01-15','M2','7',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(35,38,'S2.1','进出料比对规则（只提示模式）','二','B5','2027-01-18 ~ 2027-02-05','M3','6',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(36,39,'S2.2','进出料比对强制阻断','二','B6','2027-02-08 ~ 2027-03-05','M3','8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(37,40,'S2.3','交接班作业跟踪看板','二','B6','2027-02-08 ~ 2027-03-05','M3','8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(38,41,'S2.4','作业进度看板','二','B8','2027-03-29 ~ 2027-04-16','M3','6',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(39,42,'S2.5','日报自动生成与可追溯','二','B7','2027-03-08 ~ 2027-03-26','M3','8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(40,43,'S2.6','作业参数预设模板','二','B7','2027-03-08 ~ 2027-03-26','M3','5',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(41,44,'S2.7','协同扩堆减堆功能','二','B8','2027-03-29 ~ 2027-04-16','M3','9',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(42,45,'S3.1','Web/WPF嵌入WinCC（POC先行）','三','B9','2027-04-19 ~ 2027-05-14','M4','16',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(43,46,'S3.2','指令-反馈配对机制','三','B10','2027-05-17 ~ 2027-06-11','M4','14',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(44,47,'S3.3','参数调优台账','三','B10','2027-05-17 ~ 2027-06-11','M4','8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(45,48,'S3.4','单一工艺模型优化（切入/取放料）','三','B11','2027-06-14 ~ 2027-07-23','M4','18',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(46,49,'S3.5','统一门户与角色权限','三','B12','2027-07-26 ~ 2027-08-20','M4','12',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(47,50,'S3.6','堆料日常/快速双模式','三','B12','2027-07-26 ~ 2027-08-20','M4','12',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(48,51,'S4.1','防碰撞预警版（独立实时链路）','四','B13','2027-08-23 ~ 2027-10-15','M5','20',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(49,52,'S4.2','自动停车评估（视数据决定）','四','B15','2027-11-15 ~ 2027-12-10','M5','12',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(50,53,'S4.3','报表硬规则校验（规则引擎）','四','B14','2027-10-18 ~ 2027-11-12','M5','8',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(51,54,'S4.4','大模型辅助分析（降级项·可选）','四','B14','2027-10-18 ~ 2027-11-12','M5','10',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(52,55,'S4.5','全局模型集群（架构蓝图·不排期）','四','B15','2027-11-15 ~ 2027-12-10','M5','4',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(53,56,'合计','24 个任务',NULL,NULL,NULL,NULL,'233',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s12` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s13`
--

DROP TABLE IF EXISTS `plan_s13`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s13` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '产出编号',
  `c2` text COMMENT '产出类别',
  `c3` text COMMENT '所属批次/阶段',
  `c4` text COMMENT '产出物名称',
  `c5` text COMMENT '具体内容与交付要求',
  `c6` text COMMENT '产出形式',
  `c7` text COMMENT '责任角色',
  `c8` text COMMENT '交付时点',
  `c9` text COMMENT '验收方式',
  `c10` text COMMENT '状态',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=26 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='12-每日每周产出物';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s13`
--

LOCK TABLES `plan_s13` WRITE;
/*!40000 ALTER TABLE `plan_s13` DISABLE KEYS */;
INSERT INTO `plan_s13` VALUES (1,2,'【口径说明】本表是周会跟踪的\"交付物清单\"，不产生额外工时：D 类（每日）与 W 类（每周）产出物由各角色的日常投入承担，已包含在\"3-开发任务计划表\"与\"6-角色分工与工时汇总\"的人天内；P 类（阶段）为里程碑验收物，由 PM 组织，验收后批次方可关闭。产出物必须可检查——写\"文档\"要能被打开，写\"演示\"要能在现场跑通，写\"统计\"要有具体数字和口径。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'产出编号','产出类别','所属批次/阶段','产出物名称','具体内容与交付要求','产出形式','责任角色','交付时点','验收方式','状态'),(3,4,'D01','每日','全周期','每日站会同步','昨日完成、今日计划、阻塞项三句话；阻塞项当场指定责任人与解决时限；禁止\"进行中\"式汇报','15分钟站会+看板更新','全员+PM','每日 08:30','PM 记录阻塞项清单并当场确认责任人','模板化'),(4,5,'D02','每日','全周期','阻塞项升级单','任何阻塞超过4小时未解决，自动升级给 PM；升级单写明影响任务号、影响人天、已尝试方案','线上表单','提出人+PM','阻塞发生即时','PM 当日给出决策或明确下一步','模板化'),(5,6,'D03','每日','B2~B4','接口联调日报','当日联调的接口、失败用例、阻塞点；接口契约变更必须在此提出，不接受口头变更','表单+联调记录','BE+WP+FE','每日 18:00','双方确认，无未记录的契约变更','模板化'),(6,7,'D04','每日','B3','标定数据当日入库核查','每日核查昨日标定记录数、入库延迟分布、失败条数；异常立即排查','监控看板+核查表','WP+BE','每日 09:00','核查表无未处理异常','模板化'),(7,8,'D05','每日','B5','余料采集日报','只提示模式下每日余料样本量、P50/P90、异常批次数；不产生任何拦截动作','采集报表','BE+OPS','每日 09:00','OPS 确认样本有效','模板化'),(8,9,'D06','每日','B13','防碰撞 margin 日志','每日记录边缘节点 margin 最小值、报警次数、误报标记；不自动停车','边缘日志+日报','BE+OPS','每日 09:00','无未标记的报警','模板化'),(9,10,'W01','每周','全周期','周报（进展/计划/风险）','① 本周完成的功能点编号（对应10-WBS表）；② 下周计划；③ 风险登记变化（对应8-风险表）；④ 本周燃尽：计划人天vs实际人天','文档+任务系统更新','PM','每周五 16:00','全员确认，且与任务表工时口径一致','模板化'),(10,11,'W02','每周','全周期','周会演示','每个批次内至少一个可运行增量当场演示；演示失败的功能点必须说明原因与补救日期，不允许用截图代替','现场演示','主责开发','每周三 14:00','PM 记录演示结论（通过/不通过）','模板化'),(11,12,'W03','每周','全周期','缺陷清零检查','本周新增/关闭/遗留缺陷数；P0/P1 缺陷必须全部关闭，未关闭需书面说明','缺陷表','QA','每周五 15:00','无遗留 P0/P1 未说明','模板化'),(12,13,'W04','每周','全周期','接口契约变更评审','本周提出的字段/错误码变更，逐条评审并更新\"7-接口契约\"与\"9-接口开发任务分解\"','变更评审会','BE+FE+WP','每周四 16:00','契约文档与任务表同步更新，无静默变更','模板化'),(13,14,'W05','每周','全周期','工时与产能复核','本周实际投入人天 vs 计划人天；偏差>20%时说明原因并调整后续排期','工时表','PM','每周五 17:00','累计人天与233总口径不冲突','模板化'),(14,15,'W06','每周','B3','断网场景回归','每周至少一次断网/弱网场景回归：断网标定→队列累计→恢复补传→队列清空','测试报告','QA+WP','每周三 10:00','四项判据全部通过','模板化'),(15,16,'W07','每周','B4','偏差归因跟踪','本周偏差条目数、已归因数、\"待定\"占比；\"待定\"占比超30%触发复盘','统计表','BE+PM','每周五 14:00','\"待定\"占比有下降趋势','模板化'),(16,17,'W08','每周','B5','余料分布周报','每周P50/P90/最大值/频次/传感器波动幅度，与阈值候选比对','统计报告','BE+OPS','每周五 14:00','两周期满可出完整报告','模板化'),(17,18,'W09','每周','B6','豁免次数复盘','本周豁免次数、原因分布、审批人；次数异常增多时评估阈值是否过严','复盘表','OPS+BE','每周五 14:00','有结论与阈值调整建议','模板化'),(18,19,'W10','每周','B10','闭环指标周报','本周指令配对成功率、偏差率、响应时间、超调幅度的变化趋势','指标看板','BE+QA','每周五 14:00','三项指标连续可比','模板化'),(19,20,'W11','每周','B13','误报率与提前量统计','本周报警总数、确认误报数、平均提前量、坐标对齐误差','统计报告','BE+QA','每周五 14:00','数据可用于S4.2评估','模板化'),(20,21,'P01','阶段','M0（B1）','前置条件结论书','P1~P10逐项结论与对后续任务的影响评估；书面签署','文档','PM+AR','2026-11-13','四方确认结论可执行','模板化'),(21,22,'P02','阶段','M1（B3）','核心判据验收报告','标定数据当天入库且被他人看到的实测证据：入库延迟、可见性截图、10次断网补传记录','验收报告','PM+BE+WP+OPS','2026-12-25','按批次出口准则逐条打勾','模板化'),(22,23,'P03','阶段','M2（B4）','数据可信度报告','偏差率与人工核算对比表、归因闭环清单、预警触发准确率','验收报告','PM+BE+OPS','2027-01-15','按批次出口准则逐条打勾','模板化'),(23,24,'P04','阶段','M3（B8）','效率提升验收报告','拦截实测记录、豁免审批链记录、日报自动化率、扩堆建议采纳率','验收报告','PM+BE+FE+OPS','2027-04-16','按批次出口准则逐条打勾','模板化'),(24,25,'P05','阶段','M4（B12）','门户与闭环验收报告','四岗位登录视图对照、权限越权测试结果、指令闭环指标、双模式安全互锁测试','验收报告','PM+BE+FE+AR','2027-08-20','按批次出口准则逐条打勾','模板化'),(25,26,'P06','阶段','M5（B15）','全阶段总结与运维交接报告','各里程碑达成情况、未达成项及原因、全量测试结论、遗留问题清单与责任分工','验收报告','PM+AR+SEC','2027-12-10','管理层评审通过','模板化');
/*!40000 ALTER TABLE `plan_s13` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s14`
--

DROP TABLE IF EXISTS `plan_s14`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s14` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '用例编号',
  `c2` text COMMENT '所属批次',
  `c3` text COMMENT '关联任务号',
  `c4` text COMMENT '关联功能点/接口',
  `c5` text COMMENT '测试类型',
  `c6` text COMMENT '用例标题',
  `c7` text COMMENT '前置条件',
  `c8` text COMMENT '测试步骤',
  `c9` text COMMENT '预期结果',
  `c10` text COMMENT '优先级',
  `c11` text COMMENT '是否可自动化',
  `c12` text COMMENT '预估工时(人天)',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=61 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='13-测试用例设计表';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s14`
--

LOCK TABLES `plan_s14` WRITE;
/*!40000 ALTER TABLE `plan_s14` DISABLE KEYS */;
INSERT INTO `plan_s14` VALUES (1,2,'【口径说明】本表用例与\"10-WBS功能点明细\"的功能点、\"9-接口开发任务分解\"的接口任务一一挂钩（见\"关联功能点/接口\"列），与\"15-需求跟踪矩阵\"共同构成需求→功能点→接口→用例的完整追溯链。用例覆盖的关键场景：版本号唯一性与并发、标定记录只增不改、断网10次不中断作业、错误码分级（可重试/不可重试）、偏差率分级边界、\"待定\"归因治理、余料阈值边界、操作员不可自行豁免、越权访问、双模式安全互锁同等生效、防碰撞不自动停车、规则引擎准确率100%。【工时口径】全部用例预估 29.9 人天 = 自动化用例 21.7 人天（由开发在本任务内实现自动化脚本并执行，计入\"3-开发任务计划表\"各任务人天内的QA部分）+ 手工测试用例 8.2 人天（由QA执行，落在\"6-角色分工与工时汇总\"的 QA 25.5 人天内）。二者均已包含在 233 人天总口径内，本表不新增工时。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'用例编号','所属批次','关联任务号','关联功能点/接口','测试类型','用例标题','前置条件','测试步骤','预期结果','优先级','是否可自动化','预估工时(人天)'),(3,4,'TC-B2-01','B2','S1.2','S1.2.1 / A2','功能','台账建表与索引验证','MySQL实例可用，DDL已执行','1) 检查stockpile与calib_record表结构；2) 对pile_no+created_at建索引；3) EXPLAIN核对核心查询','两表结构与\"4-MySQL表结构\"完全一致；核心查询命中索引无全表扫描','P0','是','0.4'),(4,5,'TC-B2-02','B2','S1.2','S1.2.2','功能','版本号唯一性（并发场景）','台账服务已部署','1) 对同一堆连续标定10次；2) 并发10个请求打同一堆；3) 查询calib_record.version_no','10次标定生成10个不重复版本号；并发下无唯一键冲突异常、无重复版本号','P0','是','0.5'),(5,6,'TC-B2-03','B2','S1.2','S1.2.3','功能','标定记录只增不改','台账服务已部署','1) 构造一次标定；2) 尝试通过任何接口修改历史记录；3) 代码走查UPDATE calib_record','代码走查确认不存在任何UPDATE calib_record路径；历史记录无法被修改','P0','是','0.4'),(6,7,'TC-B2-04','B2','S1.2','S1.2.6','功能','点云只存路径不存本体','台账服务已部署','1) 上报一条含点云的标定；2) 查库中cloud_path与二进制字段；3) 查文件服务器','库内无点云二进制；cloud_path指向的文件真实存在且可访问','P0','是','0.3'),(7,8,'TC-B2-05','B2','S1.2','S1.2.7','功能','操作人身份可追溯','台账服务已部署且SSO可用','1) 用人员3账号标定；2) 查询calib_record.operator_id','operator_id为真实工号，可从任一标定记录追溯到操作人','P1','是','0.3'),(8,9,'TC-B3-01','B3','S1.3','S1.3.2 / A1','接口','标定上报正常链路（3秒入库）','网络正常，台账服务可用','1) WPF标定页完成标定；2) 计时至BS可查；3) 核对versionNo与stockpile.calib_ver','标定后3秒内可查calib_record；versionNo与存量calib_ver一致','P0','是','0.4'),(9,10,'TC-B3-02','B3','S1.3','S1.3.3','异常','断网标定10次不中断作业','现场作业环境，可断网','1) 拔网线；2) 连续标定10次；3) 观察界面与队列；4) 恢复网络','界面不报错不卡顿；队列累计10条且FIFO；恢复后自动补传、队列清空','P0','是','0.8'),(10,11,'TC-B3-03','B3','S1.3','S1.3.6','异常','错误码分级（不可重试不重试）','可构造400/500/503三种响应','1) 分别模拟三类错误码；2) 观察重试行为；3) 统计队列增长','400不入队；500/503可重试；不可重试数据不导致队列无限增长','P0','是','0.6'),(11,12,'TC-B3-04','B3','S1.3','S1.3.5','界面','状态区双状态区分','WPF客户端已发布版本','1) 标定完成但未入库时观察；2) 入库成功后观察','界面严格区分\"标定完成\"与\"入库完成\"；不出现\"保存失败\"字样','P0','否','0.3'),(12,13,'TC-B3-05','B3','S1.4','S1.4.2','功能','异常波动阈值判定','阈值已配置，可构造体积数据','1) 构造±10%标定；2) 构造+30%标定；3) 构造体积≤0；4) 构造连续3次同向+3%','±10%不弹窗；+30%弹窗且拦截成功；体积≤0直接拦截；连续3次同向提示传感器漂移','P0','是','0.6'),(13,14,'TC-B3-06','B3','S1.4','S1.4.4','功能','复核状态入库','波动拦截已触发','1) 对一次异常标定执行复核；2) 查复核记录','复核记录入库并可查\"谁在何时复核\"，recheck_flag正确置位','P1','是','0.3'),(14,15,'TC-B4-01','B4','S1.5','S1.5.2','功能','双库对比堆号+日期对齐','两侧数据已备好','1) 触发对比任务；2) 核对偏差结果能定位到堆号；3) 核对缺失堆标记','偏差结果可定位到具体堆号；缺失堆被明确标记而非静默丢弃','P0','是','0.6'),(15,16,'TC-B4-02','B4','S1.5','S1.5.3','功能','偏差率三级分级边界','可构造指定偏差率数据','1) 构造1.9%/2.0%/4.9%/5.1%四组数据','分级结果分别为正常/警告/警告/严重；偏差率与人工核算一致','P0','是','0.5'),(16,17,'TC-B4-03','B4','S1.5','S1.5.5 / A5','接口','归因录入与\"待定\"治理','对比结果已生成','1) 提交六类归因各一次；2) 提交\"待定\"一次；3) 查询归因占比','causeType与ENUM一致；\"待定\"被标记待办；归因写入后对比结果可再查','P0','是','0.6'),(17,18,'TC-B4-04','B4','S1.5','S1.5.8','功能','连续3天同向偏移疑似设备标记','可构造连续3日同向数据','1) 造3天同向偏差；2) 触发对比；3) 查看trend_flag','连续3天同向能自动标记疑似设备问题','P1','是','0.4'),(18,19,'TC-B4-05','B4','S1.6','S1.6.3 / A8','功能','物料预警触发与推送对象','日均消耗数据已配置','1) 将某堆库存改到阈值以下；2) 等待1分钟；3) 检查看板与推送记录','1分钟内触发预警；红色项置顶；推送到人员1与人员4','P0','是','0.5'),(19,20,'TC-B4-06','B4','S1.6','S1.6.2','功能','可用天数计算正确性','可构造已知库存与消耗量','1) 设定库存1000t、日均消耗100t；2) 触发计算','可支撑天数计算结果为10且与人工计算一致','P0','是','0.3'),(20,21,'TC-B5-01','B5','S2.1','S2.1.3','功能','余料计算正确性','受料槽与皮带数据可构造','1) 受料槽800kg、本批皮带累计500kg；2) 触发计算','余料=300kg且与人工估算一致','P0','是','0.4'),(21,22,'TC-B5-02','B5','S2.1','S2.1.4','功能','只提示模式零拦截','规则引擎v1已部署','1) 构造超阈值余料；2) 执行批次切换；3) 观察是否被拦','仅黄色提示，切换未被拦截；期间无任何拦截动作','P0','否','0.4'),(22,23,'TC-B5-03','B5','S2.1','S2.1.6','功能','两周余料分布报告','已积累满2周样本','1) 导出样本；2) 核对P50/P90/最大值/频次/波动幅度；3) 核对异常批次已排除','报告六项指标齐全；断电/换批异常批次未计入统计','P0','是','0.5'),(23,24,'TC-B6-01','B6','S2.2','S2.2.2','界面','切换按钮前置置灰','规则引擎v2已启用，构造余料','1) 观察切换按钮；2) 尝试点击','按钮为置灰不可点（前置禁用，非点击后弹提示）','P0','否','0.4'),(24,25,'TC-B6-02','B6','S2.2','S2.2.5 / A7','权限','操作员不可自行豁免','存在余料且未清空','1) 操作员提交豁免且approveId填自己；2) 提交他人审批；3) 上级审批后放行','自批被拒绝；他人审批后可放行；审批记录可查谁在何时批准','P0','是','0.6'),(25,26,'TC-B6-03','B6','S2.2','S2.2.6','功能','mix_check落库完整性','批次切换已发生','1) 查询mix_check；2) 核对余料、动作、豁免人、原因','四种字段完整落库；豁免次数统计与明细一致','P1','是','0.3'),(26,27,'TC-B6-04','B6','S2.3','S2.3.5 / A11','功能','交接班落库与快照追溯','有待完成任务','1) 执行交接；2) 核对shift_handover；3) 后续修改任务状态再查快照','双方身份与确认时间可查；快照内容为交接时点状态，不随后续修改变化','P0','是','0.5'),(27,28,'TC-B6-05','B6','S2.3','S2.3.8','功能','数据来源标注与人工标识','某数据源缺失','1) 打开看板；2) 查看各数据块标注','每块数据标注来源与更新时间；人工补充项明确标明\"是否自动\"','P1','否','0.3'),(28,29,'TC-B6-06','B6','S2.4','S2.4.4','功能','计划vs实际自动对比','作业数据已接入','1) 触发对比；2) 核对偏差；3) 确认无需人工汇总','四类任务量同屏可见；计划vs实际自动对比出结果','P1','是','0.4'),(29,30,'TC-B7-01','B7','S2.5','S2.5.5 / A12','功能','日报行级可追溯','台账与作业数据齐备','1) 生成日报；2) 随机点开3行；3) 追溯到标定版本与指令','任一行可追溯到具体标定版本与关联指令；80%以上内容自动生成','P0','是','0.6'),(30,31,'TC-B7-02','B7','S2.5','S2.5.8','性能','日报生成耗时≤10分钟','数据量接近生产规模','1) 生成日报；2) 计时','生成时间从1小时降到10分钟以内','P0','是','0.4'),(31,32,'TC-B7-03','B7','S2.6','S2.6.2','功能','模板调用仅改变化项','已建常用作业模板','1) 调用模板；2) 观察弹窗；3) 修改参数下发','仅变化项需填写；同类作业参数录入时间下降50%以上；模板本身不下发指令','P1','否','0.4'),(32,33,'TC-B8-01','B8','S2.7','S2.7.2','功能','扩堆建议采纳率统计','扩堆规则已书面化并上线','1) 产生至少20条建议；2) 记录采纳情况；3) 统计采纳率','采纳率可统计；保留人工确认环节，自动建议不自动下发','P0','是','0.5'),(33,34,'TC-B9-01','B9','S3.1','S3.1.4','性能','WinCC内渲染验证','POC环境就绪','1) 在WinCC内加载POC模块；2) 截图比对；3) 检查错位与裁剪','渲染无异常、无错位、无裁剪','P0','否','0.8'),(34,35,'TC-B9-02','B9','S3.1','S3.1.5','性能','嵌入后性能验证','POC环境就绪','1) 执行高频刷新；2) 采样响应时间与帧率','性能在可接受范围，无卡死；对比非嵌入环境无数量级劣化','P0','是','0.8'),(35,36,'TC-B9-03','B9','S3.1','S3.1.6','功能','交互验证（焦点/滚轮/快捷键/层级）','POC环境就绪','1) 逐项执行交互用例','交互正常，无焦点丢失、无滚轮穿透、层级关系正确','P0','否','0.6'),(36,37,'TC-B10-01','B10','S3.2','S3.2.3','功能','指令自动匹配最新标定量','可下发并完成指令','1) 下发指令；2) 执行作业并标定；3) 查指令台账','指令自动关联到实测结果；actual_qty自动回填','P0','是','0.7'),(37,38,'TC-B10-02','B10','S3.2','S3.2.5','功能','三项评价指标可查','已有配对数据','1) 查偏差率/响应时间/超调幅度','三项指标均可查且口径与定义文档一致','P0','是','0.5'),(38,39,'TC-B10-03','B10','S3.2','S3.2.8','功能','偏差原因区分','可构造四类偏差样本','1) 分别构造参数错/传感器抖动/提前离场/形态异常','能区分控制精度问题与执行环境问题；分类结果正确','P1','是','0.5'),(39,40,'TC-B10-04','B10','S3.3','S3.3.3','功能','调参历史检索复用','已有调参记录','1) 按场景检索；2) 复用历史参数','同类场景历史调参可检索并复用；效果统计可查','P1','是','0.4'),(40,41,'TC-B11-01','B11','S3.4','S3.4.4','功能','新旧模型对比验证','新旧模型均可运行','1) 影子运行同批数据；2) 核对对比报表','新旧模型对比数据完整可复核；差异有量化说明','P0','是','0.8'),(41,42,'TC-B11-02','B11','S3.4','S3.4.6','功能','灰度一键回退','灰度已开启','1) 注入异常触发回退；2) 核对系统状态','新模型异常时一键回退成功，有操作记录；灰度期间无异常回退事故','P0','是','0.6'),(42,43,'TC-B11-03','B11','S3.4','S3.4.7','功能','样本不足时建立基线期','样本量不足','1) 触发模型判定；2) 查看状态','样本不足时标记\"基线建立期\"不启用建模，不输出误导性模型','P1','是','0.4'),(43,44,'TC-B12-01','B12','S3.5','S3.5.3','权限','四岗位各看各的页','权限矩阵已配置','1) 四岗位分别登录；2) 截图对照','人员1/2/3/4各看到自己的岗位视图，不是同一屏','P0','是','0.6'),(44,45,'TC-B12-02','B12','S3.5','S3.5.4','权限','数据级隔离与越权拦截','权限矩阵已配置','1) 人员1尝试访问人员2专属数据；2) 越权访问后端接口','页面与接口双重拦截；底层同一份台账但按岗位隔离范围','P0','是','0.6'),(45,46,'TC-B12-03','B12','S3.5','S3.5.7','功能','操作人身份贯通','四类记录均可查','1) 查标定/指令/豁免/日报记录','三类记录均可追溯到真实操作人，身份一致','P0','是','0.4'),(46,47,'TC-B12-04','B12','S3.6','S3.6.4','安全','快速模式不自动记忆','已用过一次快速模式','1) 退出客户端；2) 重启；3) 观察默认模式','重启后回到日常模式；快速模式切回需手动操作','P0','否','0.4'),(47,48,'TC-B12-05','B12','S3.6','S3.6.5','安全','两模式安全互锁同等生效','两模式均可进入','1) 日常模式测限位/防倾覆/区域禁入；2) 快速模式重复同样测试','两模式下三类安全互锁均生效，无一模式被放宽','P0','否','0.6'),(48,49,'TC-B12-06','B12','S3.6','S3.6.7','权限','快速模式限考核通过账号','有已考核与未考核账号','1) 未考核账号尝试进入快速模式；2) 已考核账号进入','非考核通过账号无法进入快速模式','P0','是','0.3'),(49,50,'TC-B13-01','B13','S4.1','S4.1.5','性能','边缘实时链路时延达标','边缘节点与扫描仪已接入','1) 触发近距离场景；2) 测量从运动到报警的时延','实时计算走边缘链路不经数据库；时延满足亚秒级要求','P0','是','0.9'),(50,51,'TC-B13-02','B13','S4.1','S4.1.6','安全','超阈值报警但不自动停车','可构造低于安全阈值间距','1) 构造间距；2) 观察画面；3) 检查是否下发停车指令','画面报警触发；全程无自动停车动作下发','P0','否','0.7'),(51,52,'TC-B13-03','B13','S4.1','S4.1.7','功能','margin全程记录可回溯','边缘节点运行中','1) 查询历史margin；2) 与现场事件对照','margin可回溯全时段，能对齐到具体时刻','P1','是','0.4'),(52,53,'TC-B13-04','B13','S4.1','S4.1.8','功能','误报率与提前量统计','已积累报警样本','1) 导出样本；2) 统计误报率与提前量；3) 统计坐标对齐误差','产出可量化统计报告；坐标对齐误差在可接受范围','P0','是','0.6'),(53,54,'TC-B14-01','B14','S4.3','S4.3.2','功能','守恒校验容差判定','可构造报表数据','1) 构造容差内/超容差/上下限越界/异常均值四类样本','四类样本判定结果均正确；确定性规则准确率100%','P0','是','0.6'),(54,55,'TC-B14-02','B14','S4.3','S4.3.5','功能','待处理项追溯到报表行','已触发校验失败','1) 查待处理项；2) 下钻到报表行','待处理项可追溯到具体报表行并可定位','P0','是','0.4'),(55,56,'TC-B14-03','B14','S4.4','S4.4.1','流程','大模型四条启动条件核验','S4.4为条件触发任务','1) 逐条核验四条条件；2) 未全满足时检查是否启动','四条条件未全满足则不启动大模型模块，只交付S4.3','P0','否','0.3'),(56,57,'TC-B14-04','B14','S4.4','S4.4.3','功能','大模型建议不参与最终判定','大模型模块已启动','1) 生成建议；2) 查报表最终判定字段','建议仅出现在参考栏；最终判定与规则引擎一致；采纳与否有记录','P0','是','0.5'),(57,58,'TC-B15-01','B15','S4.2','S4.2.1','功能','误报率与损失量化','S4.1统计报告已产出','1) 复核误报率；2) 量化非必要停车损失；3) 出结论','给出明确的实施或不实施结论，含可接受阈值判定','P0','否','0.6'),(58,59,'TC-B15-02','B15','S4.2','S4.2.5','流程','安全评审留痕','评审材料已备齐','1) 组织安全评审；2) 核对纪要与结论','评审结论与整改项有书面记录；结论进入验收报告','P0','否','0.4'),(59,60,'TC-REG-01','全周期','全部','全部','回归','上线前全量回归','各批次功能均已验收','1) 执行全部P0用例；2) 执行跨模块链路用例（标定→台账→对比→日报→指令闭环）','全部P0用例通过；跨模块链路端到端贯通；无回归引入的P0/P1缺陷','P0','否','2'),(60,61,'合计',NULL,NULL,NULL,NULL,NULL,'P0 用例 46 条 / P1 用例 11 条',NULL,NULL,NULL,NULL,'29.9');
/*!40000 ALTER TABLE `plan_s14` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s15`
--

DROP TABLE IF EXISTS `plan_s15`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s15` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '缺陷编号',
  `c2` text COMMENT '关联批次',
  `c3` text COMMENT '关联任务号',
  `c4` text COMMENT '缺陷标题',
  `c5` text COMMENT '缺陷描述与复现步骤',
  `c6` text COMMENT '严重级别',
  `c7` text COMMENT '优先级',
  `c8` text COMMENT '发现阶段',
  `c9` text COMMENT '发现人角色',
  `c10` text COMMENT '根因分类',
  `c11` text COMMENT '修复方案',
  `c12` text COMMENT '责任人角色',
  `c13` text COMMENT '状态',
  `c14` text COMMENT '发现日期 / 关闭日期',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=24 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='14-缺陷跟踪表';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s15`
--

LOCK TABLES `plan_s15` WRITE;
/*!40000 ALTER TABLE `plan_s15` DISABLE KEYS */;
INSERT INTO `plan_s15` VALUES (1,2,'【口径说明】本表在项目启动时即按\"8-风险登记表\"的 R1~R12 预登记高概率缺陷，避免\"等它出问题再记\"。缺陷状态流转：待修复 → 修复中 → 待验证 → 已关闭；致命与P0缺陷未关闭前，所属批次不予出口（见\"11-迭代批次与里程碑\"的批次出口准则）。缺陷修复工时已含在各任务的开发人天内，本表不新增工时。缺陷发现必须关联到任务号或功能点编号，不允许\"通用问题\"这类无归属记录。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'缺陷编号','关联批次','关联任务号','缺陷标题','缺陷描述与复现步骤','严重级别','优先级','发现阶段','发现人角色','根因分类','修复方案','责任人角色','状态','发现日期 / 关闭日期'),(3,4,'BD-001','B2','S1.2','版本号并发冲突','同一堆两个操作员几乎同时标定，两次生成的version_no相同，uk_ver唯一键冲突导致其中一次标定失败。复现：并发对同一堆发起10次上报','致命','P0','测试','QA','并发设计缺陷','版本号生成加行级锁+冲突重试；冲突时重新分配序号而非直接失败','BE','待修复','2026-11-25 / -'),(4,5,'BD-002','B3','S1.3','上报失败时界面弹出错误框阻断标定','网络异常时WPF弹出\"保存失败\"弹窗，操作员被卡在弹窗上无法继续作业，一线已开始出现弃用倾向','致命','P0','测试','QA','错误处理设计','错误提示改为非阻塞状态条；上报完全异步化，失败仅入队不打断流程','WP+FE','待修复','2026-12-10 / -'),(5,6,'BD-003','B3','S1.3','界面把\"标定完成\"显示成\"入库完成\"','两个状态文案接近，操作员误以为已入库，实测当天有11条标定实际未入库却显示已入库','严重','P0','测试','QA','文案设计缺陷','两状态改为差异化文案+颜色+图标；文案评审须含现场操作员','WP+FE','待修复','2026-12-12 / -'),(6,7,'BD-004','B3','S1.3','离线队列未按FIFO出队','断网后恢复补传时，出队顺序与标定顺序不一致，队列顺序错乱','严重','P1','测试','QA','数据结构缺陷','队列改为按入队序号严格FIFO出队，补充顺序断言用例','WP','待修复','2026-12-12 / -'),(7,8,'BD-005','B3','S1.3','不可重试错误被反复重试','服务端返回400的非法数据也进入重试队列，队列持续增长不收敛','严重','P0','测试','QA','错误码未分级','按错误码分流：400直接告警不重试，500/503才入队；补充错误码分流测试','WP','待修复','2026-12-14 / -'),(8,9,'BD-006','B3','S1.4','波动阈值过敏感，正常标定频繁弹窗','±10%的正常波动被判定为异常，一周内弹窗87次，操作员开始习惯性直接点确认','严重','P0','现场','OPS','阈值配置不当','阈值改为单次±15%、连续3次同向累计>10%；上线后按真实数据定期复核并留版本记录','BE+OPS','待修复','2026-12-16 / -'),(9,10,'BD-007','B4','S1.5','对比结果堆号对不齐，偏差率失真','扫描库存与计量库存按不同统计时点取数，偏差率全线异常，无法定位到具体堆号','致命','P0','测试','QA','数据口径缺陷','强制按S1.1(P3)确认的统一统计时点取数，时点由配置而非调用方传入','BE','待修复','2027-01-05 / -'),(10,11,'BD-008','B4','S1.5','归因录入后可被清空为\"待定\"','已完成的归因可被改回\"待定\"，导致\"待定\"占比指标失真且掩盖了未归因问题','一般','P1','测试','QA','业务规则缺失','已归因记录不允许回退为\"待定\"，需重新归因必须填新原因；待定占比改为按未归因条目统计','BE','待修复','2027-01-08 / -'),(11,12,'BD-009','B4','S1.6','物料预警频繁误报导致一线不再关注','日均消耗数据不全导致可用天数算小，预警长期红灯，人员1与人员4关闭了推送','严重','P0','现场','OPS','上游数据缺失','消耗量数据缺失时不推算，改为提示\"数据不足\"；基线建立期内不考核','BE','待修复','2027-01-12 / -'),(12,13,'BD-010','B6','S2.2','操作员可自行豁免余料','前端存在直接放行入口，绕过上级确认，与S2.2设计目标相悖','致命','P0','测试','QA','权限校验缺失','服务端强制校验申请人与审批人不同；移除前端自助放行入口；补越权用例','BE+FE','待修复','2027-02-20 / -'),(13,14,'BD-011','B6','S2.2','强制阻断误拦率过高','按P90设阈值仍误拦正常批次，操作员反映\"系统乱拦\"','严重','P0','现场','OPS','阈值不准','先用S2.1两周真实分布重新标定阈值；误拦批次可申请豁免并计入复盘','BE+OPS','待修复','2027-03-01 / -'),(14,15,'BD-012','B7','S2.5','日报自动生成但数据无来源','自动生成的日报行不带calibVer与指令号，现场核对不上账，拒绝采信','严重','P0','现场','OPS','实现不完整','每行强制携带calibVer与orderNo，缺失则该行标红并拒绝生成','BE','待修复','2027-03-15 / -'),(15,16,'BD-013','B8','S2.4','作业进度看板沦为人工录入台账','源系统数据取不到，操作员每天手动录入任务量，工作量不降反增','一般','P1','现场','OPS','数据源缺失','取不到的源明确标注\"人工录入\"并统计占比；占比不降则该模块回到规划','BE+FE','待修复','2027-04-05 / -'),(16,17,'BD-014','B12','S3.5','权限只隐藏菜单未做数据隔离','四岗位登录后菜单不同，但调用同一接口可看到全量台账数据','致命','P0','测试','QA','权限设计不完整','增加数据级权限过滤，前端隐藏+后端过滤双重控制；补越权接口用例','BE','待修复','2027-08-05 / -'),(17,18,'BD-015','B12','S3.6','快速模式自动记忆，安全兜底被静默取消','操作员用过一次快速模式后系统持续保持快速模式，未主动切换即生效','致命','P0','现场','OPS','安全设计缺陷','快速模式不持久化，每次进入需主动开启；退出客户端强制回日常模式','WP','待修复','2027-08-10 / -'),(18,19,'BD-016','B13','S4.1','防碰撞报警误报率高','初始阈值下误报频繁，操作员已开始出现忽略报警行为','致命','P0','试运行','OPS','阈值与坐标对齐','延长试运行至满3个月并持续调阈值；记录全过程margin；误报率达标前不评估停车','BE+OPS','监控中','2027-09-10 / -'),(19,20,'BD-017','B13','S4.1','防碰撞计算走数据库导致时延不可用','初版实现直接查台账服务获取料堆形状，端到端时延达数百毫秒，撞上时来不及','致命','P0','设计评审','AR','架构决策错误','改为扫描仪→边缘计算节点独立实时链路，不经台账服务；架构评审卡口强制检查此项','AR+BE','待修复','2027-08-28 / -'),(20,21,'BD-018','B14','S4.3','规则校验把合法报表误判为违规','守恒校验的容差按固定值设置，波动大的班次出现误判','一般','P1','测试','QA','容差设置不当','容差改为按历史波动自适应并可配置；保留\"确认误判\"回流机制修正规则','BE','待修复','2027-10-28 / -'),(21,22,'BD-019','B14','S4.4','大模型建议被当作结论使用','一线直接按大模型建议操作，绕过规则引擎判定','严重','P1','现场','OPS','责任边界不清','建议区与判定区物理隔离；界面明确标注\"仅供参考\"；采纳与否强制留痕','BE+FE','待修复','2027-11-10 / -'),(22,23,'BD-020','全周期','全部','口径不一致：看板与报表同一堆数值不同','两处各自拼装查询口径，同一堆在看板显示12000m³、在报表显示11800m³','严重','P0','现场','OPS','实现分散','所有页面统一改为读台账服务单一数据源，禁止页面自建查询口径','BE','待修复','2026-12-20 / -'),(23,24,'统计','致命 8 条 / 严重 9 条 / 一般 3 条','P0 15 条',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,'已关闭 0 条',NULL);
/*!40000 ALTER TABLE `plan_s15` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s16`
--

DROP TABLE IF EXISTS `plan_s16`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s16` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '需求编号',
  `c2` text COMMENT '需求描述',
  `c3` text COMMENT '需求来源',
  `c4` text COMMENT '所属阶段',
  `c5` text COMMENT '关联任务号',
  `c6` text COMMENT '关联功能点（10-WBS表）',
  `c7` text COMMENT '关联接口（7/9表）',
  `c8` text COMMENT '关联测试用例（13表）',
  `c9` text COMMENT '验收标准（可测量）',
  `c10` text COMMENT '优先级',
  `c11` text COMMENT '责任角色',
  `c12` text COMMENT '覆盖状态',
  `c13` text,
  `c14` text,
  `c15` text,
  `c16` text,
  `c17` text,
  `c18` text,
  `c19` text,
  `c20` text,
  `c21` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=48 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='15-需求跟踪矩阵';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s16`
--

LOCK TABLES `plan_s16` WRITE;
/*!40000 ALTER TABLE `plan_s16` DISABLE KEYS */;
INSERT INTO `plan_s16` VALUES (1,2,'【口径说明】本表是整个计划表的追溯主表：把业务需求（会议原始诉求与本次优化新增诉求）逐条落到\"3-开发任务计划表\"的任务号、\"10-WBS功能点明细\"的功能点编号、\"7-接口契约与协作约定\"/\"9-接口开发任务分解\"的接口号、\"13-测试用例设计表\"的用例号。编号体系统一：任务号 S1.1、功能点号 S1.2.1、接口号 A1、接口任务号 INT-A1-01、用例号 TC-B2-01。标记\"过程类需求\"的条目以评审记录/确认表验收，不写测试用例。状态为\"待细化\"的条目表示需求已识别但功能点尚需在对应批次启动前补全。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'需求编号','需求描述','需求来源','所属阶段','关联任务号','关联功能点（10-WBS表）','关联接口（7/9表）','关联测试用例（13表）','验收标准（可测量）','优先级','责任角色','覆盖状态',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,4,'REQ-001','标定完成后体积、吨位、边界参数能自动进入料堆台账','会议-唯一成功判据','一','S1.2、S1.3','S1.2.3、S1.2.2、S1.3.2','A1 / INT-A1-01~03','TC-B2-02、TC-B3-01','标定后3秒内可查calib_record；断网10次数据无差别且能自动补传','P0','BE+WP','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(4,5,'REQ-002','同一堆连续标定不得产生重复版本号','Sheet5 只增不改/服务端版本号原则','一','S1.2','S1.2.2','A1 / INT-A1-02','TC-B2-02','同堆连续标定10次生成10个不重复版本号；并发下无唯一键冲突','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(5,6,'REQ-003','历史标定记录永不被修改，保证当日与月度可对账','Sheet5 只增不改原则','一','S1.2','S1.2.3','A2 / INT-A2-02','TC-B2-03','代码走查无任何UPDATE calib_record路径','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(6,7,'REQ-004','台账查询结果必须携带版本号，报表据此追溯','Sheet5 报表必须携带calibVer','一','S1.2、S2.5','S1.2.4、S2.5.5','A2 / A12 / INT-A12-02','TC-B2-01、TC-B7-01','任一行数据可追溯到具体标定版本','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(7,8,'REQ-005','点云只存路径引用不存本体，避免数据库膨胀','Sheet4 三原则之三','一','S1.2','S1.2.6','—','TC-B2-04','库内无点云二进制','P1','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(8,9,'REQ-006','标定异常波动可拦截，大幅异常须经复核','Sheet5 异常波动拦截','一','S1.4','S1.4.2、S1.4.4','—','TC-B3-05、TC-B3-06','±10%不弹窗；+30%弹窗且拦截成功；复核记录可查谁在何时复核','P0','BE+OPS','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(9,10,'REQ-007','3D扫描库存与计量库存每日自动对比并定位到堆号','会议-双库对比','一','S1.5','S1.5.2、S1.5.3','A4 / INT-A4-02','TC-B4-01、TC-B4-02','偏差结果能定位到具体堆号；偏差率与人工核算一致','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(10,11,'REQ-008','偏差必须做归因，且归因字段与对比同时上线','会议-至少1条偏差完成完整归因','一','S1.5','S1.5.5、S1.5.6','A5 / INT-A5-02~03','TC-B4-03','至少1条偏差完成完整归因；\"待定\"被标记待办且不允许长期挂账','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(11,12,'REQ-009','物料不足须在工序开始前预警，并告知可支撑天数','会议-物料预警（被两次提及）','一','S1.6','S1.6.2、S1.6.3','A8 / INT-A8-02~03','TC-B4-05、TC-B4-06','工序开始前给出每个堆可支撑天数；库存改到阈值以下1分钟内触发','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(12,13,'REQ-010','预警须推送给正确的人（人员1、人员4）','会议-预警推送','一','S1.6','S1.6.5','A8 / INT-A8-03','TC-B4-05','推送对象为人员1与人员4且有推送记录','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(13,14,'REQ-011','余料超阈值须真正拦住操作，而非仅提示','会议-堵漏洞','二','S2.1、S2.2','S2.1.4、S2.2.2','A6 / INT-A6-02~03','TC-B5-02、TC-B6-01','有余料时切换按钮确实被拦住，且为前置置灰','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(14,15,'REQ-012','豁免须填原因并经上级确认，操作员不可自行放行','Sheet5 防混料强制','二','S2.2','S2.2.4、S2.2.5','A7 / INT-A7-02~03','TC-B6-02','操作员自批放行被拒绝；审批记录可查','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(15,16,'REQ-013','强制拦截阈值须来自真实余料分布，先只提示2周','Sheet5 先提示2周校准阈值','二','S2.1、S2.2','S2.1.6、S2.2.8','—','TC-B5-03','两周分布报告已产出并作为S2.2阈值依据','P0','BE+OPS','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(16,17,'REQ-014','交接班能一眼看完所有待办，无需翻记录','会议-协同看板','二','S2.3','S2.3.1、S2.3.2','A11 / INT-A11-02~03','TC-B6-04','交接班看板一屏看完待办；确认落库双方身份与时间可查','P0','FE+BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(17,18,'REQ-015','看板各块数据须标注来源与更新时间，缺失时标明是否自动','Sheet5 数据源缺失标注','二','S2.3、S2.4','S2.3.8、S2.4.5','—','TC-B6-05、TC-B6-06','每块数据标注来源与更新时间；人工补充项标明\"是否自动\"','P1','FE+BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(18,19,'REQ-016','日报80%以上自动生成，生成时间从1小时降到10分钟以内','会议-日报自动化','二','S2.5','S2.5.1、S2.5.8','A12 / INT-A12-02~03','TC-B7-01、TC-B7-02','80%以上内容自动生成；生成时间≤10分钟','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(19,20,'REQ-017','日报每一行可追溯到具体标定版本与关联指令','Sheet5 报表可追溯性','二','S2.5','S2.5.5','A12 / INT-A12-03','TC-B7-01','任一行数据可追溯到具体标定版本与关联指令','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(20,21,'REQ-018','作业参数可存为模板，一键调用仅改变化项','会议-减少操作动作','二','S2.6','S2.6.1、S2.6.2','—','TC-B7-03','同类作业参数录入时间下降50%以上；模板可由操作员自定义','P1','FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(21,22,'REQ-019','模板只存参数不下发指令，调用后仍须人工确认','Sheet5 参数模板负向清单','二','S2.6','S2.6.4、S2.6.5','—','TC-B7-03','模板调用不生成指令记录；无人工确认无法下发','P0','FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(22,23,'REQ-020','扩堆减堆由系统自动给建议，规则先书面化再开发','会议-APS协同','二','S2.7','S2.7.1、S2.7.2','—','TC-B8-01','规则有书面版本并经现场确认；自动建议采纳率>70%','P1','BE+OPS','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(23,24,'REQ-021','扩堆建议保留人工确认，作为APS内模块不做独立入口','Sheet5 APS协同负向清单','二','S2.7','S2.7.3、S2.7.4','—','TC-B8-01','在APS内可见可用；采纳前必须人工确认','P1','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(24,25,'REQ-022','WPF嵌入WinCC须先POC验证渲染/性能/交互再决定全量','Sheet5 WinCC嵌入','三','S3.1','S3.1.3、S3.1.4、S3.1.5','—','TC-B9-01、TC-B9-02、TC-B9-03','POC验证通过并给出是否全量推进的明确结论','P1','AR+WP','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(25,26,'REQ-023','指令下发后能自动反馈验证，形成L2闭环','会议-L2闭环','三','S3.2','S3.2.3、S3.2.4','A9/A10 / INT-A9-02~03、INT-A10-02','TC-B10-01','指令可自动关联到实测结果；actual_qty自动回填','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(26,27,'REQ-024','偏差率、响应时间、超调幅度三项指标可量化','会议-判断是否变好','三','S3.2','S3.2.5、S3.2.6、S3.2.7','—','TC-B10-02','三项指标均可查且口径与定义文档一致','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(27,28,'REQ-025','能区分控制精度问题与执行环境问题','Sheet5 L2闭环负向清单','三','S3.2','S3.2.8','—','TC-B10-03','四类偏差样本分类正确','P1','BE+OPS','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(28,29,'REQ-026','调参记录完整可查，同类场景历史可检索复用','会议-参数调优台账','三','S3.3','S3.3.1、S3.3.3','—','TC-B10-04','调参记录完整可查；同类场景历史调整可检索复用','P2','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(29,30,'REQ-027','单一工艺模型偏差率较原模型下降，且新旧对比可复核','会议-工艺模型优化','三','S3.4','S3.4.2、S3.4.4','—','TC-B11-01','目标环节偏差率较原模型下降；新旧对比数据完整','P2','BE+AR','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(30,31,'REQ-028','四岗位各看各的页面，但底层统一读同一份台账','会议-协作本质','三','S3.5','S3.5.2、S3.5.4、S3.5.6','A2 / INT-A2-03','TC-B12-01、TC-B12-02','四岗位各看到自己的岗位视图；越权被拦截；底层同源','P0','BE+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(31,32,'REQ-029','操作人身份贯通到标定/指令/豁免记录','Sheet5 统一门户','三','S3.5','S3.5.7','—','TC-B12-03','三类记录均可追溯到真实操作人','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(32,33,'REQ-030','堆料日常模式先优化步骤，快速模式限定考核通过账号','Sheet5 堆料双模式','三','S3.6','S3.6.2、S3.6.7','—','TC-B12-06','日常模式步骤缩短且安全逻辑不变；非考核账号无法进入快速模式','P2','WP+FE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(33,34,'REQ-031','快速模式不自动记忆，安全互锁在两模式同等生效','Sheet5 双模式负向清单','三','S3.6','S3.6.4、S3.6.5','—','TC-B12-04、TC-B12-05','重启后回到日常模式；限位/防倾覆/区域禁入在两模式均生效','P0','WP+SEC','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(34,35,'REQ-032','防碰撞走独立实时链路，不经数据库','Sheet4/S5 关键架构决策','四','S4.1','S4.1.2、S4.1.5','—','TC-B13-01','实时计算走边缘链路；时延满足亚秒级要求','P0','BE+AR','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(35,36,'REQ-033','防碰撞只报警不自动停车，且误报率需达标','会议-安全保底','四','S4.1、S4.2','S4.1.6、S4.2.1','—','TC-B13-02、TC-B15-01','画面报警触发且全程无自动停车；给出明确实施或不实施结论','P0','BE+AR+SEC','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(36,37,'REQ-034','防碰撞预警须运行满3个月并出误报率与提前量报告','会议-阶段四通过标志','四','S4.1','S4.1.8、S4.1.9','—','TC-B13-04','运行满3个月并产出可量化统计报告','P0','OPS+BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(37,38,'REQ-035','报表用规则引擎做硬校验，准确率100%','会议-报表校验；Sheet5 负向清单','四','S4.3','S4.3.2、S4.3.3、S4.3.4','—','TC-B14-01','三类规则全部实现；校验准确率100%','P1','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(38,39,'REQ-036','大模型四条启动条件全满足才启动，且只给建议不参与判定','会议-大模型降级为辅助','四','S4.4','S4.4.1、S4.4.3','—','TC-B14-03、TC-B14-04','四条条件未全满足则不启动；建议仅在参考栏；采纳与否有记录','P3','BE+AR','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(39,40,'REQ-037','AI责任边界书面约定：只给建议、执行仍由人','会议-责任边界','四','S4.4','S4.4.5','—','TC-B14-04','有书面责任边界约定并经评审','P3','SEC+AR','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(40,41,'REQ-038','全局模型集群仅作为架构蓝图记录，不排期实施','会议-架构蓝图','四','S4.5','S4.5.3、S4.5.4','—','—','蓝图文档完成并经评审；实施前置条件与所需资源已记录','P3','AR','已覆盖（无测试用例，蓝图类交付）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(41,42,'REQ-039','离线不阻断：上报失败绝不能中断现场标定作业','Sheet5 / 协作六条约定之三','一','S1.3','S1.3.3、S1.3.6','A1 / INT-A1-03','TC-B3-02、TC-B3-03','断网标定10次界面不报错不卡顿；数据与在线无差别','P0','WP','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(42,43,'REQ-040','接口契约先冻结再并行开发，字段变更走变更评审','Sheet7 协作六条约定之一','全周期','S1.1、S1.2','S1.1.1、S1.2.1','A1~A12 / INT-A1-01 等','—','12个接口契约经前后端签字；变更经评审并同步任务表','P0','PM+BE','已覆盖（过程类需求，以评审记录验收）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(43,44,'REQ-041','WPF单向写入台账，不从台账读，台账故障不影响现场作业','Sheet7 协作六条约定之二','一','S1.3','S1.3.3','A1 / INT-A1-03','TC-B3-02','台账服务不可达时WPF仍可正常标定并本地暂存','P0','WP+BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(44,45,'REQ-042','所有页面统一读台账服务，不允许各页面自建查询口径','本次优化新增（口径一致性）','全周期','S1.2、S3.5','S1.2.4、S3.5.6','A2 / INT-A2-03','TC-B12-02','同一堆在看板与报表数值完全相同','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(45,46,'REQ-043','前置条件P1~P10在开工前全部有书面结论','会议-S1.1阻塞项','一','S1.1','S1.1.1~S1.1.5','—','—','10项均有\"能取/不能取/在哪个系统/什么版本\"结论','P0','PM+AR','已覆盖（过程类需求，以确认表验收）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(46,47,'REQ-044','皮带计量按批次可靠分段，断电后强制批次重置','Sheet8 R11 / Sheet2 P5','二','S2.1','S2.1.2','—','TC-B5-01、TC-B5-03','中途断电或换批不导致累积量错乱；异常批次不参与统计','P0','BE','已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(47,48,'统计','共 44 条需求',NULL,NULL,NULL,NULL,NULL,NULL,NULL,'P0 30 / P1 8 / P2 3 / P3 3',NULL,'44 条已覆盖',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s16` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s17`
--

DROP TABLE IF EXISTS `plan_s17`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s17` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '变更编号',
  `c2` text COMMENT '提出日期',
  `c3` text COMMENT '提出方',
  `c4` text COMMENT '变更类型',
  `c5` text COMMENT '变更内容描述',
  `c6` text COMMENT '影响的任务号',
  `c7` text COMMENT '影响的接口/表',
  `c8` text COMMENT '影响的功能点/用例',
  `c9` text COMMENT '工作量影响(人天)',
  `c10` text COMMENT '进度影响(周)',
  `c11` text COMMENT '影响评估结论',
  `c12` text COMMENT '决策',
  `c13` text COMMENT '决策人',
  `c14` text COMMENT '状态',
  `c15` text,
  `c16` text,
  `c17` text,
  `c18` text,
  `c19` text,
  `c20` text,
  `c21` text,
  `c22` text,
  `c23` text,
  `c24` text,
  `c25` text,
  `c26` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=18 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='16-需求变更控制';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s17`
--

LOCK TABLES `plan_s17` WRITE;
/*!40000 ALTER TABLE `plan_s17` DISABLE KEYS */;
INSERT INTO `plan_s17` VALUES (1,2,'【口径说明】任何影响任务号、接口契约、功能点范围或工时的需求变化，必须先登记在本表并完成影响评估，再进入开发。流程：提出 → 影响评估（工作/进度/质量/风险四维）→ 决策（批准/驳回/待决策）→ 同步更新\"3-开发任务计划表\"\"7-接口契约\"\"9-接口开发任务分解\"\"10-WBS功能点明细\"\"13-测试用例设计表\" → 生效。已驳回的变更（CR-009）同样留档，用于防止反复提出。\"工作量影响\"列为本次变更带来的净工时增减，需在总工时口径内消化（不新增项目总工时233人天）。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'变更编号','提出日期','提出方','变更类型','变更内容描述','影响的任务号','影响的接口/表','影响的功能点/用例','工作量影响(人天)','进度影响(周)','影响评估结论','决策','决策人','状态',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,4,'CR-001','2026-10-20','业务侧','新增需求','在阶段一之外追加\"按料种分别预警\"维度（原预警仅按堆号）','S1.6','A8','S1.6.2 / 新增用例 TC-B4-07','+2.0','+0.5','小改：预警维度增加料种分组，不改计算公式，不影响M1判据','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(4,5,'CR-002','2026-10-21','WPF开发方','技术变更','原WPF标定页可提供边界点数据，但需改造才能输出面/分割点，boundary_json字段从部分可用变为完全可用','S1.3、S1.5','A1','S1.3.1、S1.5.7','+1.5','0','小改：需增加面/分割点提取适配层','批准','王文景','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(5,6,'CR-003','2026-10-22','现场工艺','范围变更','要求防碰撞预警同时输出\"距料堆边界距离\"与\"距大机尾部距离\"两个margin','S4.1','—','S4.1.5、TC-B13-01','+3.0','+1.0','中改：边缘侧增加一路几何计算，需重估实时性能余量','批准','许舟','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(6,7,'CR-004','2026-10-23','项目管理','排期变更','因B3断网测试暴露问题，S1.3需增加一周专项整改','S1.3','A1','S1.3.3、S1.3.6','0','+1.0','不改工作量但影响M1日期：M1由2026-12-25推迟至2027-01-01','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(7,8,'CR-005','2026-10-24','安全评审','范围变更','要求自动停车评估中增加\"既有安全逻辑充分性\"独立评估章节','S4.2','—','S4.2.3','+1.0','0','小改：增加安全逻辑梳理与结论章节','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(8,9,'CR-006','2026-10-25','报表使用方','新增需求','日报需支持按料种与班次两种维度导出','S2.5','A12','S2.5.1、S2.5.6','+1.5','0','小改：导出模板扩展，不改自动生成逻辑','批准','王文景','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(9,10,'CR-007','2026-10-26','测试','缺陷反馈','批次切换校验接口需补充\"当前批次号\"参数以防误切','S2.2','A6','S2.2.1、INT-A6-01','+0.5','0','小改：契约补字段，需同步更新WPF与BS两端','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(10,11,'CR-008','2026-10-27','项目管理','管理变更','阶段四S4.5全局模型集群不纳入实施排期，仅出架构蓝图文档','S4.5','—','S4.5.1~S4.5.4','0','0','不改工作量，仅明确不排期','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(11,12,'CR-009','2026-10-28','大模型组','新增需求','希望大模型模块提前到阶段三启动以支持工艺模型预判','S3.4、S4.4','—','S4.4.1','+6.0','+2.0','不改：S1.2未完成、S1.5未上线、无6个月可追溯数据，四条启动条件均不满足，违反REQ-036','驳回','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(12,13,'CR-010','2026-10-28','前端','新增需求','作业进度看板希望增加趋势图（近7日计划vs实际折线）','S2.4','—','S2.4.4','+1.0','0','小改：在既有数据源上加趋势图，不新增取数','批准','王文景','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(13,14,'CR-011','2026-10-28','WPF开发方','技术变更','离线队列存储由本地文件改为本地SQLite，需确认WPF客户端版本兼容','S1.3','A1','S1.3.3、TC-B3-02','+1.0','0','中改：需确认最低客户端版本，影响现场升级排期，评估后实施','待决策','—','待评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(14,15,'CR-012','2026-10-28','项目管理','流程变更','要求建立\"批次出口准则\"作为里程碑卡口，未达标不启动下一批次','全周期','—','—','0','0','不改工作量，仅新增流程卡口，已写入11-迭代批次与里程碑','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(15,16,'CR-013','2026-10-28','安全评审','范围变更','要求S4.1统计中增加\"提前量\"的分位数指标（P50/P90）','S4.1','—','S4.1.8、TC-B13-04','+0.5','0','小改：统计脚本扩展','批准','许舟','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(16,17,'CR-014','2026-10-28','业务侧','需求撤回','原\"月底库存体积统计\"需求由报表页统一承接，不再单列功能点','S2.5','A12','S2.5.1','-1.0','0','释放工时：S2.5内部调整，总工时不变','批准','吴勇','已评估',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(17,18,'统计','共 14 条变更','批准 12 / 驳回 1 / 待决策 1',NULL,NULL,NULL,'净工作量影响 17.0 人天（需在233人天总口径内消化）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s17` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s18`
--

DROP TABLE IF EXISTS `plan_s18`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s18` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '编号',
  `c2` text COMMENT '类别',
  `c3` text COMMENT '项目',
  `c4` text COMMENT '内容与要求',
  `c5` text COMMENT '环境/系统',
  `c6` text COMMENT '责任角色',
  `c7` text COMMENT '计划时间',
  `c8` text COMMENT '前置条件',
  `c9` text COMMENT '验证方式',
  `c10` text COMMENT '回滚方式',
  `c11` text COMMENT '状态',
  `c12` text,
  `c13` text,
  `c14` text,
  `c15` text,
  `c16` text,
  `c17` text,
  `c18` text,
  `c19` text,
  `c20` text,
  `c21` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=26 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='17-部署上线与回滚';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s18`
--

LOCK TABLES `plan_s18` WRITE;
/*!40000 ALTER TABLE `plan_s18` DISABLE KEYS */;
INSERT INTO `plan_s18` VALUES (1,2,'【口径说明】本表把\"1-总览与阶段计划\"的交付物落到可执行的部署动作上。核心原则：① 先试点再全量，五轮灰度逐轮放大，每轮设门禁指标（GRY-06）；② 每一次版本发布都保留可回退的安装包与数据库备份点；③ 回滚只回退代码与结构，不删除任何已入库标定记录（RBK-04），因为\"标定记录只增不改\"是数据可追溯的前提；④ 防碰撞走独立实时链路，其回滚不影响既有安全逻辑（RBK-07）；⑤ 回滚决策有明确时限与签署人，不做主观拖延。部署与灰度工作由各批次开发人员承担、工时已含在对应任务人天内，本表不新增工时。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'编号','类别','项目','内容与要求','环境/系统','责任角色','计划时间','前置条件','验证方式','回滚方式','状态',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,4,'DEP-01','部署计划','数据库初始化','在测试库执行建表DDL（stockpile/calib_record等7张表），初始化字典与枚举值，不导入历史标定数据','测试库→预发库→生产库','BE','B2内','DEP-02脚本评审通过','核对表结构与\"4-MySQL表结构\"逐字段一致','保留建表脚本备份；如需回退则清空新表并恢复备份','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(4,5,'DEP-02','部署计划','部署脚本与配置','编写一键部署脚本（含DB迁移、服务启动、配置文件模板），配置与代码分离','生产服务器','BE+AR','B2内','S1.2开发完成','在空环境完整跑通一遍部署脚本','保留上一版本安装包与配置快照','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(5,6,'DEP-03','部署计划','数据库迁移与版本','为后续表结构变更建立版本化迁移脚本机制，避免手工改库','生产数据库','BE','B2内','DEP-01完成','新增一次迁移并验证可重复执行','迁移脚本逐条留档，按版本回退','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(6,7,'DEP-04','部署计划','WPF客户端发布','发布带上报能力的WPF标定客户端版本，打包发布说明与最低系统版本要求','现场操作机','WP','B3内','S1.3完成','在试点操作机安装并完成一次标定上报','保留上一版本安装包；现场可回退安装旧版','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(7,8,'DEP-05','部署计划','服务端高可用','台账服务部署双实例或配置快速拉起，配合健康检查与自动重启','生产服务器','BE+AR','B2内','S1.2完成','主实例宕机后5分钟内恢复服务','保留单实例运行开关作为降级方案','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(8,9,'DEP-06','部署计划','监控与告警','配置台账服务健康、写入失败率、队列积压、接口延迟的监控与告警','运维监控','BE+OPS','B3内','服务已部署','人为制造一次写入失败，确认告警送达','告警规则可关闭，不影响主流程','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(9,10,'DEP-07','部署计划','备份策略','配置数据库每日全备+binlog增量，设定保留周期并验证一次恢复','生产数据库','BE+OPS','B2内','DEP-01完成','执行一次恢复演练，记录恢复时长','以最近一次成功备份为回滚点','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(10,11,'DEP-08','部署计划','文档与账号','准备部署手册、回滚手册、运维手册，并开通运维与业务账号','生产环境','PM+OPS','各批次收尾前','部署脚本定稿','手册按手册步骤由非开发人员独立跑通一次','—','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(11,12,'GRY-01','灰度方案','灰度范围','第1轮灰度：1个料场作业区 + 2名操作员（人员3）+ 调度岗，验证核心链路','试点区域','PM+OPS','B3完成后','核心判据M1已达成','连续3个工作日标定数据100%当天入库且被看到','关闭灰度开关，回到原有人工流程','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(12,13,'GRY-02','灰度方案','第2轮灰度','第2轮：全料场 + 4岗位全部启用（WPF客户端升级 + BS页面上线），此时仅启用\"只提示\"模式','全厂','PM+OPS','B5内','B4验收通过（M2）','余料提示覆盖全部批次，误提示率在可接受范围','降级回\"提示\"模式；已升级客户端可保留','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(13,14,'GRY-03','灰度方案','第3轮灰度','第3轮：开启防混料强制阻断模式（前置已积累两周余料分布数据）','全厂','PM+BE','B6内','S2.1报告已出且阈值已定','强制阻断首周豁免次数在阈值合理区间','切回\"提示\"模式（需二次审批，禁止操作员自行降级）','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(14,15,'GRY-04','灰度方案','第4轮灰度','第4轮：日报自动生成 + 看板 + 模板全量启用','全厂','PM+FE','B7内','B6内网验收通过','日报自动生成率>80%且现场认可可采信','关闭日报自动生成，退回人工汇总（保留模板功能）','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(15,16,'GRY-05','灰度方案','APS协同灰度','第5轮：扩堆建议在APS内灰度启用，先给建议不自动下发，观察采纳率','全厂','PM+OPS','B8内','B7完成','连续两周采纳率>70%方可正式启用','在APS内关闭扩堆建议模块','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(16,17,'GRY-06','灰度方案','灰度门禁','每一轮灰度设门禁指标：核心链路成功率、误报/误拦率、现场投诉数、用户活跃；任一不达标即停止扩大范围','—','PM+QA','每轮','门禁指标已评审','门禁指标逐项达标才进入下一轮','停止扩大范围并回到上一稳定状态','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(17,18,'GRY-07','灰度方案','现场沟通','每轮灰度前召开现场宣讲会，说明变更内容与上报问题的反馈渠道','—','PM+OPS','每轮开始前','变更内容已定稿','宣讲纪要留存，问题有闭环记录','—','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(18,19,'RBK-01','回滚方案','回滚触发条件','定义强制回滚触发条件：核心判据失效（标定数据当天未入库/未被看到）、误拦率超阈值、出现数据不一致、出现安全相关异常','—','PM+AR','—','—','每批次演练一次触发判断','满足任一条即执行回滚，不做主观判断','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(19,20,'RBK-02','回滚方案','代码与客户端回滚','保留上一版本安装包与镜像，回滚时停服务→换包→重启→验证','生产服务器+现场操作机','BE+WP','按需','每个版本发布时归档安装包','回滚演练：从新版本切回旧版本并验证可用','本方案即为回滚方式','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(20,21,'RBK-03','回滚方案','数据库回滚','涉及表结构变更时，先备份后变更；回滚时按迁移版本反向回退，已产生业务数据不得丢弃','生产数据库','BE','按需','DEP-03迁移机制已建','回滚演练：执行一次反向迁移','恢复至变更前备份点；标定记录只增不改，不得回退数据','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(21,22,'RBK-04','回滚方案','数据一致性保护','回滚不删除任何已入库的标定记录；仅回退代码与结构，标定流水保留以保证可追溯','生产数据库','BE+AR','按需','—','核对回滚前后calib_record条数一致','不适用（数据不回退）','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(22,23,'RBK-05','回滚方案','回滚时限与验证','回滚操作须在30分钟内完成，恢复后立即验证核心链路（标定→入库→可见）','—','BE+WP+PM','按需','回滚演练已完成','回滚后30分钟内核心链路验证通过','—','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(23,24,'RBK-06','回滚方案','回滚决策与通报','回滚由PM在15分钟内决策（AR与OPS共同签署），回滚后1个工作日内出书面回滚报告并通报相关方','—','PM+AR+OPS','按需','—','有回滚决策记录与报告','—','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(24,25,'RBK-07','回滚方案','防碰撞专项','S4.1防碰撞为独立实时链路，回滚仅关闭边缘节点告警输出，不改动既有安全逻辑与停车联锁','边缘节点','AR+BE+SEC','按需','安全评审通过','关闭告警后既有安全逻辑仍完整有效','重新启用边缘告警','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(25,26,'RBK-08','回滚方案','回滚演练','每个里程碑（M1/M2/M3/M4）前各做一次回滚演练并记录耗时与问题','—','BE+PM','各里程碑前','回滚手册已编写','有演练记录，含发现的问题清单','—','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s18` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s19`
--

DROP TABLE IF EXISTS `plan_s19`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s19` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '编号',
  `c2` text COMMENT '类别',
  `c3` text COMMENT '检查项',
  `c4` text COMMENT '检查方法',
  `c5` text COMMENT '通过标准',
  `c6` text COMMENT '责任角色',
  `c7` text COMMENT '计划完成时间',
  `c8` text COMMENT '检查结果',
  `c9` text COMMENT '不通过的处理',
  `c10` text COMMENT '关联批次/风险',
  `c11` text,
  `c12` text,
  `c13` text,
  `c14` text,
  `c15` text,
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=49 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='18-上线检查清单与运维交接';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s19`
--

LOCK TABLES `plan_s19` WRITE;
/*!40000 ALTER TABLE `plan_s19` DISABLE KEYS */;
INSERT INTO `plan_s19` VALUES (1,2,'【口径说明】本表是上线的最后一道门禁：32 项检查全部通过才允许上线，其中 CK-01（核心判据实测）、CK-02（只增不改）、CK-12（离线队列）、CK-18（权限与数据隔离）、CK-25/CK-26（回滚演练）为\"一票否决项\"，任一不通过即阻断上线。检查结果与\"14-缺陷跟踪表\"联动：检查中发现的问题必须登记为缺陷并闭环，不允许仅在本表标注\"不通过\"后放行。下方【运维交接】块规定开发向运维与现场的正式交接内容，交接完成是阶段验收的组成部分。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,3,'编号','类别','检查项','检查方法','通过标准','责任角色','计划完成时间','检查结果','不通过的处理','关联批次/风险',NULL,NULL,NULL,NULL,NULL),(3,4,'CK-01','数据与台账','核心判据实测：标定数据当天进台账且被他人看到','由现场人员3实际标定一次，4名不同岗位各自登录BS查该堆','4人全部在3秒内看到同一条标定记录，版本号一致','PM+BE+WP+OPS','上线前1周','未检查','不通过则不予上线，回到S1.2/S1.3定位断点','B3 / R1',NULL,NULL,NULL,NULL,NULL),(4,5,'CK-02','数据与台账','标定记录只增不改验证','代码走查+尝试修改历史记录接口','代码中无任何UPDATE calib_record路径，尝试修改被拒','BE','上线前1周','未检查','不通过则阻断上线，属数据可信底线','B2 / R3',NULL,NULL,NULL,NULL,NULL),(5,6,'CK-03','数据与台账','版本号唯一性与并发验证','同一堆并发10次标定','10个版本号互不重复，无唯一键冲突','QA','上线前3天','未检查','不通过则阻断上线','B2',NULL,NULL,NULL,NULL,NULL),(6,7,'CK-04','数据与台账','点云只存路径验证','查库与查文件服务器','库内无点云二进制，cloud_path指向文件存在','BE','上线前3天','未检查','不通过则整改后重新检查','B2 / R8',NULL,NULL,NULL,NULL,NULL),(7,8,'CK-05','数据与台账','历史标定数据导入范围与基线期标记','核对导入数据范围，确认基线期标记','早期无数据部分明确标记为基线建立期，不参与考核','OPS+BE','上线前1周','未检查','不通过则补标记后再上线','B4 / R10',NULL,NULL,NULL,NULL,NULL),(8,9,'CK-06','数据与台账','双库对比偏差率与人工核算一致','抽样10个堆人工核算偏差率','偏差率与人工核算一致（差值<0.1个百分点）','BE+OPS','上线前3天','未检查','不通过则先修对齐口径，不进入防混料','B4 / R12',NULL,NULL,NULL,NULL,NULL),(9,10,'CK-07','数据与台账','归因字段与对比同时上线且无长期待定','查归因录入可用性与待定占比','归因可录入，待定占比有周度跟踪且呈下降趋势','BE+PM','上线前3天','未检查','不通过则阶段一不予验收','B4 / R2',NULL,NULL,NULL,NULL,NULL),(10,11,'CK-08','接口与契约','12个接口契约版本一致','核对\"7-接口契约\"与\"9-接口开发任务分解\"','三处字段与错误码完全一致，无未评审变更','BE+FE+WP','上线前1周','未检查','不通过则冻结上线，先补评审','B2~B8',NULL,NULL,NULL,NULL,NULL),(11,12,'CK-09','接口与契约','接口错误码分级正确','构造400/500/503验证处理路径','可重试与不可重试分流正确，队列不无限增长','QA','上线前3天','未检查','不通过则阻断上线','B3',NULL,NULL,NULL,NULL,NULL),(12,13,'CK-10','接口与契约','联调窗口纪律执行情况','查联调记录','每周固定联调窗口，先跑通一条链路再并行下一条','PM','上线前1周','未检查','不通过则补齐回归','全周期',NULL,NULL,NULL,NULL,NULL),(13,14,'CK-11','客户端','WPF客户端安装包与版本兼容','在试点与全部操作机安装验证','全部操作机可安装可运行，版本号一致，无兼容报错','WP','上线前3天','未检查','不通过则不发布，先解决兼容','B3',NULL,NULL,NULL,NULL,NULL),(14,15,'CK-12','客户端','离线队列行为验证','断网标定10次再恢复','界面不报错不卡顿，队列FIFO累计10条，恢复后自动补传清空','QA+WP','上线前3天','未检查','不通过则阻断上线，属现场作业底线','B3 / R1',NULL,NULL,NULL,NULL,NULL),(15,16,'CK-13','客户端','状态区双状态文案','由现场操作员确认文案理解','操作员能无歧义分辨\"标定完成\"与\"入库完成\"','OPS+FE','上线前3天','未检查','不通过则改文案后重新确认','B3',NULL,NULL,NULL,NULL,NULL),(16,17,'CK-14','客户端','快速模式安全互锁（若已启用）','两模式分别测限位/防倾覆/区域禁入','两模式三类互锁均生效，无一模式被放宽','WP+SEC','上线前1周','未检查','不通过则关闭快速模式','B12',NULL,NULL,NULL,NULL,NULL),(17,18,'CK-15','性能与容量','日报生成时间','生成最近7天日报并计时','单日生成≤10分钟，7天批量在可接受范围','BE','上线前3天','未检查','不通过则优化后重新验证','B7',NULL,NULL,NULL,NULL,NULL),(18,19,'CK-16','性能与容量','接口响应与并发压测','核心接口压测','核心接口P95在可接受范围，100并发无错误','BE+QA','上线前3天','未检查','不通过则扩容或优化','全周期',NULL,NULL,NULL,NULL,NULL),(19,20,'CK-17','性能与容量','数据库增长与表体积','查表体积与增长速率','标定记录表增长符合预期，点云未入库','BE','上线前1周','未检查','不通过则补归档策略','B2 / R8',NULL,NULL,NULL,NULL,NULL),(20,21,'CK-18','安全与权限','四岗位权限与数据隔离','四人登录对照+越权尝试','各看各页，页面与接口双重拦截越权','QA+BE','上线前1周','未检查','不通过则阻断上线','B12',NULL,NULL,NULL,NULL,NULL),(21,22,'CK-19','安全与权限','单点登录与免登','模拟退出后访问各系统','一次登录多系统通行，退出后需重新认证','QA','上线前3天','未检查','不通过则修复后重测','B12',NULL,NULL,NULL,NULL,NULL),(22,23,'CK-20','安全与权限','防碰撞链路独立性（如已启用）','检查架构与运行链路','链路为扫描仪→边缘计算→边缘告警，不经台账服务','AR+SEC','上线前1周','未检查','不通过则立即停用该链路','B13',NULL,NULL,NULL,NULL,NULL),(23,24,'CK-21','安全与权限','安全评审结论有效性','核对评审意见与整改闭环','评审通过且整改项全部关闭','SEC+AR','上线前1周','未检查','不通过则不予上线','B15 / R4',NULL,NULL,NULL,NULL,NULL),(24,25,'CK-22','安全与权限','大模型责任边界文件','核对书面责任边界与开关','有书面约定；未满足四条条件则模块关闭','AR+SEC','上线前1周','未检查','不通过则关闭大模型模块','B14 / R7',NULL,NULL,NULL,NULL,NULL),(25,26,'CK-23','监控与运维','监控告警有效性','人为制造一次故障','告警按时送达且内容可定位','BE+OPS','上线前3天','未检查','不通过则补监控后重测','全周期',NULL,NULL,NULL,NULL,NULL),(26,27,'CK-24','监控与运维','备份与恢复演练','执行一次恢复','按手册可在约定时长内恢复','BE+OPS','上线前1周','未检查','不通过则不开放写权限','全周期',NULL,NULL,NULL,NULL,NULL),(27,28,'CK-25','监控与运维','回滚演练完成','执行一次完整回滚','30分钟内完成回滚并验证核心链路可用','BE+PM','上线前1周','未检查','不通过则不发布新版本','全周期',NULL,NULL,NULL,NULL,NULL),(28,29,'CK-26','监控与运维','回滚手册可执行','由非开发人员按手册独立执行','非开发人员可独立完成回滚','PM','上线前1周','未检查','不通过则补培训','全周期',NULL,NULL,NULL,NULL,NULL),(29,30,'CK-27','监控与运维','现场问题反馈通道','确认反馈渠道与责任人','渠道畅通，问题有登记与闭环记录','PM+OPS','上线前1周','未检查','不通过则补通道','全周期',NULL,NULL,NULL,NULL,NULL),(30,31,'CK-28','文档与培训','部署手册与回滚手册','逐章走查','步骤可执行，无缺页，与实际环境一致','BE+PM','上线前1周','未检查','不通过则补齐','DEP-08',NULL,NULL,NULL,NULL,NULL),(31,32,'CK-29','文档与培训','运维手册','走查监控、备份、故障处理、常见问题','运维人员可依手册独立处理常见故障','OPS+BE','上线前1周','未检查','不通过则补齐并培训','DEP-08',NULL,NULL,NULL,NULL,NULL),(32,33,'CK-30','文档与培训','现场操作培训与考核','四个岗位培训并通过考核','四岗位均通过操作考核，快速模式账号白名单正确','OPS+PM','上线前3天','未检查','不通过则补训','B12',NULL,NULL,NULL,NULL,NULL),(33,34,'CK-31','文档与培训','遗留问题清单与责任分工','核对遗留问题台账','每个遗留项有责任人与关闭计划，无\"待定\"责任','PM','上线前1周','未检查','不通过则不允许上线','全周期',NULL,NULL,NULL,NULL,NULL),(34,35,'CK-32','验收与交付','阶段通过标志逐条核对','按\"1-总览与阶段计划\"的阶段通过标志逐条打勾','该阶段全部通过标志达成并留证','PM+四方','每个里程碑前','未检查','不通过则不予进入下一阶段','M1~M5',NULL,NULL,NULL,NULL,NULL),(35,37,'【运维交接清单】（开发 → 运维/现场，阶段验收的组成部分）',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(36,38,'交接编号','交接内容','交付物','接收方','交接方式','完成标志','计划时间','状态',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(37,39,'HO-01','系统架构与部署结构说明','架构图+部署手册+配置清单','运维','现场讲解+文档交接','运维能说出每个服务与数据库的职责边界','每个里程碑前','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(38,40,'HO-02','账号与权限管理','账号清单+权限矩阵+申请审批流程','运维+IT','文档交接','运维能独立增删账号并配权限','B12前','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(39,41,'HO-03','监控与告警','监控项清单+告警规则+告警接收人','运维','现场讲解','告警到达并被正确响应','上线前1周','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(40,42,'HO-04','备份与恢复','备份策略文档+恢复演练记录+恢复脚本','运维','现场演练','运维按手册独立完成一次恢复','上线前1周','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(41,43,'HO-05','故障处理手册','常见故障处置手册（含断网/队列积压/服务不可达）','运维+BE','文档+演练','按手册可处理常见故障','上线前1周','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(42,44,'HO-06','数据库运维','表结构说明+迁移机制说明+容量增长趋势','运维+BE','文档交接','运维能独立做版本化迁移','B2前','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(43,45,'HO-07','接口与错误码速查','接口清单+错误码含义+重试策略速查表','运维+现场支持','文档交接','接到报错能判断是否可重试','上线前1周','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(44,46,'HO-08','版本发布与回滚','发布记录+安装包归档索引+回滚手册','运维','文档交接','任一版本可在30分钟内回滚','上线前1周','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(45,47,'HO-09','现场操作培训','四岗位操作手册+培训记录+考核结果','现场+OPS','现场培训+考核','四岗位全部通过操作考核','上线前3天','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(46,48,'HO-10','遗留问题与后续计划','遗留问题台账（责任人与关闭计划）+后续版本计划','PM+运维+业务','评审会','每项遗留问题有责任人与日期','每个里程碑前','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(47,49,'HO-11','数据口径说明','各数据含义、来源系统、统计时点、容差口径','业务+运维','文档交接+宣讲','业务方能解释日报与看板每个数字来源','B5前','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(48,50,'HO-12','阶段验收与结论','阶段验收报告+未达成项说明+下一阶段计划','管理层+业务','评审会','阶段通过标志逐条达成并留证','每个里程碑','未开始',NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s19` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_s20`
--

DROP TABLE IF EXISTS `plan_s20`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_s20` (
  `row_id` int NOT NULL AUTO_INCREMENT,
  `src_row` int NOT NULL COMMENT 'Excel 原始行号',
  `c1` text COMMENT '项',
  `c2` text COMMENT '内容',
  `c3` text COMMENT '产出物',
  `c4` text COMMENT '负责人',
  `c5` text COMMENT '工时 (人天)',
  `c6` text COMMENT '前置依赖',
  `c7` text COMMENT '执行方式',
  `c8` text COMMENT '验收标准',
  `c9` text COMMENT '风险与注意事项',
  PRIMARY KEY (`row_id`),
  KEY `idx_src_row` (`src_row`)
) ENGINE=InnoDB AUTO_INCREMENT=15 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='19-部署与数据库';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_s20`
--

LOCK TABLES `plan_s20` WRITE;
/*!40000 ALTER TABLE `plan_s20` DISABLE KEYS */;
INSERT INTO `plan_s20` VALUES (1,1,'数据库部署与上线准备',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(2,2,'核心原则：台账表禁止 auto-migrate。calib_record 是\"只增不改\"的审计证据，自动迁移会破坏该约束。生产库变更必须评审后手工执行 database/deploy.sql。',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL),(3,3,'项','内容','产出物','负责人','工时\n(人天)','前置依赖','执行方式','验收标准','风险与注意事项'),(4,4,'环境准备','确认 MySQL 8.0 实例、字符集 utf8mb4、账号权限；确认 .NET 8 与 Node 18 运行环境','环境检查清单','OPS','2','—','人工确认','库可连通、字符集正确、版本达标','现场开发机往往没有 MySQL——开发联调用 SQLite，勿在开发库上验证生产迁移脚本'),(5,5,'建库','CREATE DATABASE stockyard_ledger DEFAULT CHARACTER SET utf8mb4','建库语句','OPS','0.5','环境准备','手工执行','库存在且字符集为 utf8mb4','不要用 utf8mb3，4 字节字符（部分料种名称含生僻字）会存不进去'),(6,6,'执行迁移','按 database/deploy.sql 建 8 张表与全部索引','deploy.sql（14KB，幂等）','BE+DBA','1','建库','手工执行（mysql < deploy.sql）','8 张表全部创建；uk_ver / uk_work_order_no / uk_user_name 三个唯一索引存在','★ 禁止 EF Migrate() 或 auto-migrate——会改坏\"只增不改\"的 calib_record 表'),(7,7,'种子数据','开发环境写入 admin + u1001~u1004 五个账号与 4 条料堆样例；生产环境不写入','开发账号与样例数据','BE','1','执行迁移','AutoCreate=true 时自动执行','开发环境登录可用；生产环境确认无种子数据','★ 生产环境 Database:AutoCreate 必须为 false。初始密码上线前必须全部改掉'),(8,8,'配置核对','核对生产 appsettings.json：Database:Provider=MySql、AutoCreate=false、Jwt 密钥≥32位、OPC 地址、MixCheck 阈值','生产配置核对单','BE+OPS','1','执行迁移','人工核对','六项配置逐条签字确认；JWT 密钥为随机值非示例值','JWT 密钥若为示例值，服务会拒绝启动——这是有意设计，防止误上生产'),(9,9,'接口自检','启动服务后逐个调用 21 个接口，确认响应结构与前端契约一致','接口自检记录','QA','2','配置核对','python tools/check_api_contract.py','契约校验脚本输出\"全部匹配\"；Swagger 21 条路由可访问','★ 前后端契约必须由单一份源生成，不能各写各的——本项目曾出现 12 处路径断裂'),(10,10,'前端部署','npm run build 产出 dist，配置 Nginx 静态托管与 /api、/hubs 反向代理','dist 产物 + Nginx 配置','FE+OPS','2','接口自检','手工部署','页面可正常打开、数据可正常加载、无跨域报错','SignalR 需要 WebSocket 支持，Nginx 必须配 upgrade 头，否则预警不实时'),(11,11,'首次改密','生产账号强制首次改密；管理员分配正式账号与岗位角色','账号分配表','PM+OPS','1','前端部署','人工执行','所有生产账号已完成改密；岗位角色分配与实际人员一致','账号与岗位不对应会导致越权——人员3 能看到作业下发是权限设计缺陷'),(12,12,'现场联调','OPC UA 连通性验证、点云文件服务器路径核对、四个岗位各走一遍业务流程','联调记录','全员','3','首次改密','现场实测','四个岗位均能正常操作；标定数据当日入库并被其他岗位看到','★ 唯一成功判据：标定数据当天进台账且被他人看到'),(13,13,'运维交接','日志路径、备份策略、告警配置、常见问题处置手册','运维手册','AR+OPS','2','现场联调','编制并交接','运维方可独立完成日常巡检与故障处置','日志按天滚动保留 30 天；数据库每日全量 + binlog 增量'),(14,14,'合计',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `plan_s20` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `plan_sheet_meta`
--

DROP TABLE IF EXISTS `plan_sheet_meta`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plan_sheet_meta` (
  `sheet_idx` int NOT NULL,
  `sheet_name` varchar(128) NOT NULL,
  `table_name` varchar(64) NOT NULL,
  `src_rows` int NOT NULL,
  `src_cols` int NOT NULL,
  `header_row` int NOT NULL,
  `imported_rows` int NOT NULL,
  `header_json` longtext,
  PRIMARY KEY (`sheet_idx`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='计划表 Sheet 索引';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `plan_sheet_meta`
--

LOCK TABLES `plan_sheet_meta` WRITE;
/*!40000 ALTER TABLE `plan_sheet_meta` DISABLE KEYS */;
INSERT INTO `plan_sheet_meta` VALUES (1,'1-总览与阶段计划','plan_s01',35,8,3,32,'[\"阶段\", \"周期\", \"目标\", \"任务数\", \"总工时(人天)\", \"核心交付物\", \"阶段通过标志（不达标不进下一阶段）\", \"负责角色\"]'),(2,'2-前期准备清单','plan_s02',15,8,3,14,'[\"编号\", \"要确认什么\", \"为什么必须先查\", \"找谁确认\", \"负责人\", \"截止日期\", \"调查结果\", \"对后续任务的影响\"]'),(3,'3-开发任务计划表','plan_s03',58,15,3,33,'[\"任务号\", \"阶段\", \"功能模块\", \"任务名称\", \"具体工作内容（做什么）\", \"交付物\", \"前置依赖\", \"负责角色\", \"投入人天\", \"并行度\", \"优先级\", \"验收标准（可测量）\", \"注意事项 / 易错点\", \"\", \"\"]'),(4,'3b-排期示意表','plan_s04',27,16,3,26,'[\"任务号\", \"任务名称\", \"W1\", \"W2\", \"W3\", \"W4\", \"W5\", \"W6\", \"W7\", \"W8\", \"W9\", \"W10\", \"W11\", \"W12\", \"\", \"\"]'),(5,'4-MySQL表结构','plan_s05',164,10,3,157,'[\"表名\", \"用途\", \"字段名\", \"类型\", \"允许空\", \"默认值\", \"键\", \"字段释义\", \"取值/示例\", \"注意事项\"]'),(6,'5-功能模块注意事项','plan_s06',22,6,3,22,'[\"阶段\", \"功能模块\", \"必须做到（正向清单）\", \"绝对不要做（负向清单）\", \"最易犯的一个错\", \"关联任务\"]'),(7,'6-角色分工与工时汇总','plan_s07',44,12,3,42,'[\"角色\", \"职责范围\", \"阶段一\\n人天\", \"阶段二\\n人天\", \"阶段三\\n人天\", \"阶段四\\n人天\", \"合计\\n人天\", \"主要负责任务\", \"\", \"\", \"\", \"\"]'),(8,'7-接口契约与协作约定','plan_s08',24,9,3,23,'[\"编号\", \"接口/约定\", \"方法\", \"路径\", \"请求字段\", \"响应字段\", \"错误码\", \"调用方\", \"关键约束\"]'),(9,'8-风险登记表','plan_s09',15,9,3,15,'[\"编号\", \"风险\", \"等级\", \"所属阶段\", \"触发迹象\", \"影响\", \"应对措施\", \"责任人\", \"关联任务\"]'),(10,'9-接口开发任务分解','plan_s10',55,14,3,51,'[\"接口编号\", \"接口任务编号\", \"所属模块\", \"接口名\", \"开发内容要点\", \"请求要点\", \"响应要点\", \"异常与错误码处理\", \"单元测试要点\", \"前置依赖\", \"责任人角色\", \"工时(人天)\", \"所属任务号\", \"状态\"]'),(11,'10-WBS功能点明细','plan_s11',200,12,3,182,'[\"功能点编号\", \"功能点层级\", \"归属任务号\", \"任务名称\", \"阶段\", \"功能模块\", \"功能点名称\", \"功能点说明\", \"实现要点\", \"验收标准\", \"预估工时(人天)\", \"角色\"]'),(12,'11-迭代批次与里程碑','plan_s12',56,16,3,53,'[\"批次号\", \"批次名称\", \"所属阶段\", \"起止日期\", \"周数\", \"批次目标\", \"包含任务号\", \"批次交付物\", \"演示与验收方式\", \"批次出口准则\", \"批次工时(人天)\", \"里程碑\", \"里程碑日期\", \"主责角色\", \"批次关键风险\", \"状态\"]'),(13,'12-每日每周产出物','plan_s13',26,10,3,25,'[\"产出编号\", \"产出类别\", \"所属批次/阶段\", \"产出物名称\", \"具体内容与交付要求\", \"产出形式\", \"责任角色\", \"交付时点\", \"验收方式\", \"状态\"]'),(14,'13-测试用例设计表','plan_s14',61,12,3,60,'[\"用例编号\", \"所属批次\", \"关联任务号\", \"关联功能点/接口\", \"测试类型\", \"用例标题\", \"前置条件\", \"测试步骤\", \"预期结果\", \"优先级\", \"是否可自动化\", \"预估工时(人天)\"]'),(15,'14-缺陷跟踪表','plan_s15',24,14,3,23,'[\"缺陷编号\", \"关联批次\", \"关联任务号\", \"缺陷标题\", \"缺陷描述与复现步骤\", \"严重级别\", \"优先级\", \"发现阶段\", \"发现人角色\", \"根因分类\", \"修复方案\", \"责任人角色\", \"状态\", \"发现日期 / 关闭日期\"]'),(16,'15-需求跟踪矩阵','plan_s16',48,21,3,47,'[\"需求编号\", \"需求描述\", \"需求来源\", \"所属阶段\", \"关联任务号\", \"关联功能点（10-WBS表）\", \"关联接口（7/9表）\", \"关联测试用例（13表）\", \"验收标准（可测量）\", \"优先级\", \"责任角色\", \"覆盖状态\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\"]'),(17,'16-需求变更控制','plan_s17',18,26,3,17,'[\"变更编号\", \"提出日期\", \"提出方\", \"变更类型\", \"变更内容描述\", \"影响的任务号\", \"影响的接口/表\", \"影响的功能点/用例\", \"工作量影响(人天)\", \"进度影响(周)\", \"影响评估结论\", \"决策\", \"决策人\", \"状态\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\"]'),(18,'17-部署上线与回滚','plan_s18',26,21,3,25,'[\"编号\", \"类别\", \"项目\", \"内容与要求\", \"环境/系统\", \"责任角色\", \"计划时间\", \"前置条件\", \"验证方式\", \"回滚方式\", \"状态\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\", \"\"]'),(19,'18-上线检查清单与运维交接','plan_s19',50,15,3,48,'[\"编号\", \"类别\", \"检查项\", \"检查方法\", \"通过标准\", \"责任角色\", \"计划完成时间\", \"检查结果\", \"不通过的处理\", \"关联批次/风险\", \"\", \"\", \"\", \"\", \"\"]'),(20,'19-部署与数据库','plan_s20',14,9,3,14,'[\"项\", \"内容\", \"产出物\", \"负责人\", \"工时\\n(人天)\", \"前置依赖\", \"执行方式\", \"验收标准\", \"风险与注意事项\"]');
/*!40000 ALTER TABLE `plan_sheet_meta` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `scanner_calib_task`
--

DROP TABLE IF EXISTS `scanner_calib_task`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `scanner_calib_task` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `batch_no` varchar(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL,
  `trigger_at` datetime(3) NOT NULL,
  `fetch_at` datetime(3) NOT NULL,
  `trigger_status` int NOT NULL DEFAULT '0',
  `fetch_status` int NOT NULL DEFAULT '0',
  `write_status` int NOT NULL DEFAULT '0',
  `attempts` int NOT NULL DEFAULT '0',
  `payload_json` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci,
  `last_error` varchar(1024) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci DEFAULT NULL,
  `created_at` datetime(3) NOT NULL,
  `updated_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uk_scanner_task_batch` (`batch_no`),
  KEY `idx_scanner_task_fetch` (`fetch_status`,`fetch_at`),
  KEY `idx_scanner_task_retry` (`write_status`,`updated_at`)
) ENGINE=InnoDB AUTO_INCREMENT=38 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `scanner_calib_task`
--

LOCK TABLES `scanner_calib_task` WRITE;
/*!40000 ALTER TABLE `scanner_calib_task` DISABLE KEYS */;
INSERT INTO `scanner_calib_task` VALUES (1,'SCAN20261123160002','2026-11-23 08:00:02.566','2026-11-23 08:20:02.566',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-23 08:00:02.566','2026-12-14 06:51:32.575'),(2,'SCAN20261123170024','2026-11-23 09:00:24.587','2026-11-23 09:20:24.587',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-23 09:00:24.587','2026-12-14 06:46:56.071'),(3,'SCAN20261124110002','2026-11-24 03:00:02.630','2026-11-24 03:20:02.630',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-24 03:00:02.630','2026-12-14 06:45:31.890'),(4,'SCAN20261124140016','2026-11-24 06:00:16.480','2026-11-24 06:20:16.480',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-24 06:00:16.480','2026-12-14 06:53:35.991'),(5,'SCAN20261124150016','2026-11-24 07:00:16.473','2026-11-24 07:20:16.473',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-24 07:00:16.473','2026-12-14 06:46:13.982'),(6,'SCAN20261124160016','2026-11-24 08:00:16.481','2026-11-24 08:20:16.481',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-24 08:00:16.481','2026-12-14 06:46:35.039'),(7,'SCAN20261125090012','2026-11-25 01:00:12.072','2026-11-25 01:20:12.072',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 01:00:12.072','2026-12-14 06:53:57.066'),(8,'SCAN20261125160005','2026-11-25 08:00:05.684','2026-11-25 08:20:05.684',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 08:00:05.684','2026-12-14 06:53:02.750'),(9,'SCAN20261125170005','2026-11-25 09:00:05.693','2026-11-25 09:20:05.693',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 09:00:05.693','2026-12-14 06:43:04.574'),(10,'SCAN20261125180006','2026-11-25 10:00:06.994','2026-11-25 10:20:06.994',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 10:00:06.994','2026-12-14 06:54:18.428'),(11,'SCAN20261125190006','2026-11-25 11:00:06.994','2026-11-25 11:20:06.994',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 11:00:06.994','2026-12-14 06:49:02.401'),(12,'SCAN20261125200006','2026-11-25 12:00:06.990','2026-11-25 12:20:06.990',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 12:00:06.990','2026-12-14 06:47:38.196'),(13,'SCAN20261125210006','2026-11-25 13:00:06.999','2026-11-25 13:20:06.999',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 13:00:06.999','2026-12-14 06:45:52.944'),(14,'SCAN20261125220007','2026-11-25 14:00:07.000','2026-11-25 14:20:07.000',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 14:00:07.000','2026-12-14 06:44:28.760'),(15,'SCAN20261125230007','2026-11-25 15:00:07.006','2026-11-25 15:20:07.006',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 15:00:07.006','2026-12-14 06:45:10.834'),(16,'SCAN20261126000006','2026-11-25 16:00:06.999','2026-11-25 16:20:06.999',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 16:00:06.999','2026-12-14 06:43:46.662'),(17,'SCAN20261126010007','2026-11-25 17:00:07.001','2026-11-25 17:20:07.001',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 17:00:07.001','2026-12-14 06:53:32.810'),(18,'SCAN20261126020006','2026-11-25 18:00:07.000','2026-11-25 18:20:07.000',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 18:00:07.000','2026-12-14 06:52:53.907'),(19,'SCAN20261126030007','2026-11-25 19:00:07.033','2026-11-25 19:20:07.033',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 19:00:07.033','2026-12-14 06:51:50.775'),(20,'SCAN20261126040007','2026-11-25 20:00:07.005','2026-11-25 20:20:07.005',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 20:00:07.005','2026-12-14 06:49:44.489'),(21,'SCAN20261126050006','2026-11-25 21:00:06.990','2026-11-25 21:20:06.990',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 21:00:06.990','2026-12-14 06:48:20.294'),(22,'SCAN20261126060007','2026-11-25 22:00:07.000','2026-11-25 22:20:07.000',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 22:00:07.000','2026-12-14 06:44:49.800'),(23,'SCAN20261126070006','2026-11-25 23:00:06.996','2026-11-25 23:20:06.996',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-25 23:00:06.996','2026-12-14 06:44:07.715'),(24,'SCAN20261126080007','2026-11-26 00:00:07.002','2026-11-26 00:20:07.002',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 00:00:07.002','2026-12-14 06:54:39.478'),(25,'SCAN20261126090007','2026-11-26 01:00:07.056','2026-11-26 01:20:07.056',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 01:00:07.056','2026-12-14 06:51:08.660'),(26,'SCAN20261126100004','2026-11-26 02:00:04.177','2026-11-26 02:20:04.177',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 02:00:04.177','2026-12-14 06:53:22.790'),(27,'SCAN20261126110004','2026-11-26 03:00:04.277','2026-11-26 03:20:04.277',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 03:00:04.277','2026-12-14 06:53:14.951'),(28,'SCAN20261126120004','2026-11-26 04:00:04.131','2026-11-26 04:20:04.131',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 04:00:04.131','2026-12-14 06:50:47.608'),(29,'SCAN20261126130004','2026-11-26 05:00:04.127','2026-11-26 05:20:04.127',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 05:00:04.127','2026-12-14 06:48:41.353'),(30,'SCAN20261126140004','2026-11-26 06:00:04.137','2026-11-26 06:20:04.137',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 06:00:04.137','2026-12-14 06:47:59.241'),(31,'SCAN20261126150004','2026-11-26 07:00:04.173','2026-11-26 07:20:04.173',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 07:00:04.173','2026-12-14 06:43:25.616'),(32,'SCAN20261126160004','2026-11-26 08:00:04.225','2026-11-26 08:20:04.225',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 08:00:04.225','2026-12-14 06:52:11.816'),(33,'SCAN20261126170024','2026-11-26 09:00:24.910','2026-11-26 09:20:24.910',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-26 09:00:24.910','2026-12-14 06:47:17.133'),(34,'SCAN20261130120031','2026-11-30 04:00:31.038','2026-11-30 04:20:31.038',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-11-30 04:00:31.038','2026-12-14 06:49:23.445'),(35,'SCAN20261201110051','2026-12-01 03:00:51.876','2026-12-01 03:20:51.876',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-12-01 03:00:51.876','2026-12-14 06:50:05.529'),(36,'SCAN20261214090009','2026-12-14 01:00:09.047','2026-12-14 01:20:09.047',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-12-14 01:00:09.047','2026-12-14 06:50:26.569'),(37,'SCAN20261214140021','2026-12-14 06:00:21.970','2026-12-14 06:20:21.970',2,0,0,1,NULL,'未获取到第三方 Token，请检查 ScannerCalibration 的登录配置','2026-12-14 06:00:21.970','2026-12-14 06:53:12.768');
/*!40000 ALTER TABLE `scanner_calib_task` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `shift_handover`
--

DROP TABLE IF EXISTS `shift_handover`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `shift_handover` (
  `id` bigint NOT NULL,
  `shift_from` varchar(32) NOT NULL,
  `shift_to` varchar(32) NOT NULL,
  `handover_by` varchar(64) DEFAULT NULL,
  `receiver_by` varchar(64) DEFAULT NULL,
  `pending_items_json` longtext CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci,
  `notes` varchar(1024) DEFAULT NULL,
  `confirmed_at` datetime(3) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_handover_shift` (`shift_from`,`shift_to`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `shift_handover`
--

LOCK TABLES `shift_handover` WRITE;
/*!40000 ALTER TABLE `shift_handover` DISABLE KEYS */;
INSERT INTO `shift_handover` VALUES (1,'早班','中班','张三','李四','[{\"item\":\"A-01 标定数据待复核\",\"owner\":\"李四\"}]','设备运行正常，无异常。',NULL),(2,'早班','中班','张三','李四','[{\"item\":\"A-01 标定数据待复核\",\"owner\":\"李四\"}]','设备运行正常，无异常。',NULL),(3,'Day','Night',NULL,'王五','[\"1 2号机堆料A4未完成\",\"2 4号机余料需要等待完成。\",\"3 5号机今天检修，暂时不可用。预计明日3号机增加取料时间和吨数。\"]',NULL,NULL);
/*!40000 ALTER TABLE `shift_handover` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `stockpile`
--

DROP TABLE IF EXISTS `stockpile`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `stockpile` (
  `pile_no` varchar(64) NOT NULL,
  `pile_type` varchar(64) NOT NULL,
  `volume` decimal(18,3) NOT NULL,
  `tonnage` decimal(18,3) NOT NULL,
  `calib_ver` varchar(32) NOT NULL,
  `cloud_path` varchar(512) DEFAULT NULL,
  `updated_at` datetime(3) NOT NULL,
  PRIMARY KEY (`pile_no`),
  KEY `idx_stockpile_pile_type` (`pile_type`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `stockpile`
--

LOCK TABLES `stockpile` WRITE;
/*!40000 ALTER TABLE `stockpile` DISABLE KEYS */;
INSERT INTO `stockpile` VALUES ('A-01','铁矿粉',13000.500,19400.000,'V20261105-01',NULL,'2026-11-05 01:07:06.119'),('A-02','铁矿粉',8600.000,12800.000,'V20261105-01',NULL,'2026-11-05 01:07:06.316'),('B-01','球团矿',6700.000,9500.000,'V20261105-01',NULL,'2026-11-05 01:07:06.399'),('B-02','返矿',2100.000,2980.000,'V20261029-01',NULL,'2026-11-02 06:30:50.624');
/*!40000 ALTER TABLE `stockpile` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `sys_user`
--

DROP TABLE IF EXISTS `sys_user`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `sys_user` (
  `id` bigint NOT NULL,
  `user_name` varchar(64) NOT NULL,
  `real_name` varchar(64) NOT NULL,
  `password_hash` varchar(128) NOT NULL,
  `role` int NOT NULL,
  `shift` varchar(32) DEFAULT NULL,
  `is_enabled` tinyint(1) NOT NULL DEFAULT '1',
  `failed_login_count` int NOT NULL DEFAULT '0',
  `locked_until` datetime(3) DEFAULT NULL,
  `last_login_at` datetime(3) DEFAULT NULL,
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uk_user_name` (`user_name`),
  KEY `idx_user_role` (`role`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `sys_user`
--

LOCK TABLES `sys_user` WRITE;
/*!40000 ALTER TABLE `sys_user` DISABLE KEYS */;
INSERT INTO `sys_user` VALUES (1,'admin','系统管理员','$2a$11$UTzCaG27iEEEAQ0yhZl4V.AaODzvnql6snkOeKnDacxd14aN6Z/Bq',9,NULL,1,0,NULL,'2026-12-14 06:11:40.514','2026-11-02 06:30:49.552'),(2,'u1001','调度员张三','$2a$11$ht5/64lMNApH50xBDEY4UeBqMEAd0tWkRJFfUhFMVupp4iXYjXxwu',1,NULL,1,0,NULL,'2026-11-30 03:48:18.596','2026-11-02 06:30:49.754'),(3,'u1002','库存员李四','$2a$11$UkoQ.Zi2V.Fa7eSQXiPuq.Xq0PkaWz9ltVsgWKLF1z418gFEjcqKW',2,NULL,1,0,NULL,'2026-11-30 03:48:21.769','2026-11-02 06:30:49.954'),(4,'u1003','标定员王五','$2a$11$CVxlolRMlNDHhNu44EvWTOhq.0QcRkYRSo6AiG3o3imYPBCuKr7QC',3,NULL,1,0,NULL,'2026-12-14 06:54:14.139','2026-11-02 06:30:50.161'),(5,'u1004','报表员赵六','$2a$11$.yhWdZ9dA3vVmLNErVt/Q.Gevn3vySbrQdzf9/ckeEtujxC8rK2qy',4,NULL,1,0,NULL,'2026-11-30 03:48:27.865','2026-11-02 06:30:50.392'),(6,'api_partner','第三方系统接口账号','$2a$11$RQXTLIiA1/5rEQtwVPc9muD6ToA0yPY1LrxHi5i4JKJWvfdmSjfqa',11,NULL,1,0,NULL,'2026-12-14 06:00:24.842','2026-11-12 16:06:14.691');
/*!40000 ALTER TABLE `sys_user` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `tuning_record`
--

DROP TABLE IF EXISTS `tuning_record`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `tuning_record` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `scene` varchar(128) NOT NULL COMMENT '工艺场景：切入/取放料/堆料等',
  `pile_no` varchar(64) DEFAULT NULL COMMENT '关联堆号',
  `order_type` int DEFAULT NULL COMMENT '0堆料 1取料 2扩堆 3减堆',
  `old_params_json` text NOT NULL COMMENT '调整前参数',
  `new_params_json` text NOT NULL COMMENT '调整后参数',
  `reason` varchar(512) NOT NULL COMMENT '调整依据',
  `adjusted_by` varchar(64) NOT NULL COMMENT '调整人',
  `actual_effect_json` text COMMENT '实际效果（如偏差率前后对比）',
  `conclusion` varchar(512) DEFAULT NULL COMMENT '结论：有效/无效/待观察',
  `related_order_no` varchar(64) DEFAULT NULL COMMENT '关联指令号（S3.2 闭环）',
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_tuning_scene` (`scene`,`created_at`),
  KEY `idx_tuning_pile` (`pile_no`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='S3.3 参数调优台账（调参记录完整可查、同类场景可检索）';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `tuning_record`
--

LOCK TABLES `tuning_record` WRITE;
/*!40000 ALTER TABLE `tuning_record` DISABLE KEYS */;
INSERT INTO `tuning_record` VALUES (1,'切入','A-01',1,'{\"speed\":1.0,\"feeder\":0.80}','{\"speed\":1.2,\"feeder\":0.85}','单次偏差率 4.1%，链速偏低导致切入不足','u1001','{\"beforeRate\":4.1,\"afterRate\":1.6}','有效','WO20261103001','2026-11-03 10:12:00.000'),(2,'取放料','A-02',1,'{\"speed\":1.1,\"arm\":28}','{\"speed\":1.1,\"arm\":30}','取料尾料残留偏多','u1002','{\"beforeRate\":3.2,\"afterRate\":2.9}','待观察','WO20261104002','2026-11-04 14:30:00.000'),(3,'堆料','B-01',0,'{\"speed\":0.9,\"load\":700}','{\"speed\":1.0,\"load\":760}','堆形偏高，需提高给料均匀性','u1003',NULL,'待观察',NULL,'2026-11-05 09:05:00.000');
/*!40000 ALTER TABLE `tuning_record` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `work_order`
--

DROP TABLE IF EXISTS `work_order`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `work_order` (
  `id` bigint NOT NULL,
  `order_no` varchar(64) NOT NULL,
  `machine_no` varchar(64) DEFAULT NULL,
  `pile_no` varchar(64) DEFAULT NULL,
  `order_type` int NOT NULL,
  `plan_qty` decimal(18,3) NOT NULL,
  `actual_qty` decimal(18,3) NOT NULL,
  `status` int NOT NULL,
  `issued_by` varchar(64) DEFAULT NULL,
  `issued_at` datetime(3) NOT NULL,
  `finished_at` datetime(3) DEFAULT NULL,
  `deviation_rate` decimal(9,3) DEFAULT NULL COMMENT '鍋忓樊鐜?锛堟爣瀹氬?閲忛厤瀵瑰悗鍥炲～锛',
  `response_minutes` int DEFAULT NULL COMMENT '鍝嶅簲鏃堕棿鍒嗛挓锛堝畬鎴愭椂闂?涓嬪彂鏃堕棿锛',
  `supershoot_ratio` decimal(9,5) DEFAULT NULL COMMENT '瓒呰皟骞呭害锛堟?鍊艰秴璋冭礋鍊兼瑺閲忥級',
  `deviation_cause` int DEFAULT NULL COMMENT '鍋忓樊鍘熷洜锛?鍙傛暟閿?1浼犳劅鍣ㄦ姈鍔?2鎻愬墠绂诲満 3褰㈡?寮傚父 4寰呭畾',
  `paired_calib_ver` varchar(64) DEFAULT NULL COMMENT '閰嶅?鍒扮殑鏍囧畾鐗堟湰鍙凤紙鐢ㄤ簬杩芥函瀹為檯閲忔潵婧愶級',
  `paired_calib_at` datetime(3) DEFAULT NULL COMMENT '閰嶅?鍒扮殑鏍囧畾鏃堕棿',
  PRIMARY KEY (`id`),
  UNIQUE KEY `uk_work_order_no` (`order_no`),
  KEY `idx_work_order_machine_status` (`machine_no`,`status`),
  KEY `idx_work_order_pile` (`pile_no`),
  KEY `idx_work_order_pairing` (`pile_no`,`status`,`issued_at`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `work_order`
--

LOCK TABLES `work_order` WRITE;
/*!40000 ALTER TABLE `work_order` DISABLE KEYS */;
INSERT INTO `work_order` VALUES (1,'WO20261102476890','EX-01','A-01',1,50.000,45.000,2,'u1001','2026-11-02 06:31:31.084','2026-11-02 06:31:31.272',NULL,NULL,NULL,NULL,NULL,NULL),(2,'WO20261103286867','M-101','A-01',1,1500.000,1480.000,2,'admin','2026-11-03 01:45:48.838','2026-11-03 01:45:48.905',NULL,NULL,NULL,NULL,NULL,NULL),(3,'WO20261103387071','M-102','B-01',0,800.000,760.000,2,'admin','2026-11-03 01:45:48.891','2026-11-03 01:45:48.922',NULL,NULL,NULL,NULL,NULL,NULL),(4,'WO20261103969964','M-103','A-02',2,500.000,0.000,0,'admin','2026-11-03 01:45:48.898',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(5,'WO20261105797376','M-101','A-01',1,1500.000,1480.000,2,'admin','2026-11-05 01:07:06.437','2026-11-05 01:07:06.503',NULL,NULL,NULL,NULL,NULL,NULL),(6,'WO20261105432041','M-102','B-01',0,800.000,760.000,2,'admin','2026-11-05 01:07:06.478','2026-11-05 01:07:06.524',NULL,NULL,NULL,NULL,NULL,NULL),(7,'WO20261105519365','M-103','A-02',2,500.000,0.000,0,'admin','2026-11-05 01:07:06.486',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(8,'WO20261124001','EX-01','A-01',1,1200.000,1164.000,2,'u1001','2026-11-24 08:05:00.000','2026-11-24 10:02:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(9,'WO20261124002','TR-01','A-02',0,800.000,812.000,2,'u1001','2026-11-24 08:10:00.000','2026-11-24 09:55:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(10,'WO20261124003','EXC-01','B-01',0,600.000,582.000,2,'u1001','2026-11-24 08:20:00.000','2026-11-24 11:10:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(11,'WO20261124004','M-101','A-01',1,1500.000,1480.000,2,'u1001','2026-11-24 08:30:00.000','2026-11-24 11:35:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(12,'WO20261125001','EX-01','A-01',1,1350.000,1323.000,2,'u1001','2026-11-25 08:05:00.000','2026-11-25 10:15:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(13,'WO20261125002','TR-01','A-02',0,820.000,803.000,2,'u1001','2026-11-25 08:10:00.000','2026-11-25 10:00:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(14,'WO20261125003','EXC-01','B-01',0,620.000,610.000,2,'u1001','2026-11-25 08:20:00.000','2026-11-25 11:05:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(15,'WO20261125004','M-101','A-01',1,1500.000,1492.000,2,'u1001','2026-11-25 08:30:00.000','2026-11-25 11:40:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(16,'WO20261126001','EX-02','A-02',1,1100.000,1067.000,2,'admin','2026-11-26 08:05:00.000','2026-11-26 10:20:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(17,'WO20261126002','TR-02','B-01',0,900.000,885.000,2,'admin','2026-11-26 08:10:00.000','2026-11-26 10:05:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(18,'WO20261126003','EXC-02','B-02',0,580.000,570.000,2,'admin','2026-11-26 08:20:00.000','2026-11-26 11:00:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(19,'WO20261126004','M-102','B-01',0,800.000,795.000,2,'admin','2026-11-26 08:30:00.000','2026-11-26 11:20:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(20,'WO20261127001','EX-02','A-02',1,1250.000,1210.000,2,'admin','2026-11-27 08:05:00.000','2026-11-27 10:25:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(21,'WO20261127002','TR-02','B-01',0,880.000,870.000,2,'admin','2026-11-27 08:10:00.000','2026-11-27 10:10:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(22,'WO20261127003','EXC-02','B-02',0,640.000,628.000,2,'admin','2026-11-27 08:20:00.000','2026-11-27 11:15:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(23,'WO20261127004','M-102','B-01',0,800.000,806.000,2,'admin','2026-11-27 08:30:00.000','2026-11-27 11:30:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(24,'WO20261128001','EX-01','B-01',1,1400.000,1372.000,2,'u1001','2026-11-28 08:05:00.000','2026-11-28 10:30:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(25,'WO20261128002','TR-01','A-01',0,760.000,752.000,2,'u1001','2026-11-28 08:10:00.000','2026-11-28 10:00:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(26,'WO20261128003','EXC-01','A-02',0,700.000,690.000,2,'u1001','2026-11-28 08:20:00.000','2026-11-28 11:10:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(27,'WO20261128004','M-103','A-02',2,500.000,492.000,2,'u1001','2026-11-28 08:30:00.000','2026-11-28 11:25:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(28,'WO20261129001','EX-01','B-01',1,1300.000,1274.000,2,'u1001','2026-11-29 08:05:00.000','2026-11-29 10:20:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(29,'WO20261129002','TR-01','A-01',0,810.000,801.000,2,'u1001','2026-11-29 08:10:00.000','2026-11-29 10:05:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(30,'WO20261129003','EXC-01','A-02',0,660.000,650.000,2,'u1001','2026-11-29 08:20:00.000','2026-11-29 11:00:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(31,'WO20261129004','M-103','A-02',2,500.000,496.000,2,'u1001','2026-11-29 08:30:00.000','2026-11-29 11:20:00.000',NULL,NULL,NULL,NULL,NULL,NULL),(32,'WO20261130001','EX-01','A-01',1,1500.000,860.000,1,'u1001','2026-11-30 08:05:00.000',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(33,'WO20261130002','TR-02','B-02',0,850.000,410.000,1,'u1001','2026-11-30 08:10:00.000',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(34,'WO20261130003','EXC-02','B-01',0,720.000,300.000,1,'u1001','2026-11-30 08:20:00.000',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(35,'WO20261130004','M-101','A-01',1,1500.000,930.000,1,'u1001','2026-11-30 08:30:00.000',NULL,NULL,NULL,NULL,NULL,NULL,NULL),(36,'WO20261130005','M-102','B-01',0,800.000,0.000,0,'u1001','2026-11-30 09:00:00.000',NULL,NULL,NULL,NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `work_order` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `work_plan`
--

DROP TABLE IF EXISTS `work_plan`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `work_plan` (
  `id` bigint NOT NULL AUTO_INCREMENT,
  `plan_date` date NOT NULL COMMENT '计划日期',
  `task_type` int NOT NULL COMMENT '0翻车机来料 1汽车矿任务 2挖机任务量 3大机作业计划',
  `pile_no` varchar(64) DEFAULT NULL COMMENT '关联堆号',
  `machine_no` varchar(64) DEFAULT NULL COMMENT '关联设备编号',
  `plan_qty` decimal(18,3) NOT NULL COMMENT '计划作业量 t',
  `source_kind` int NOT NULL DEFAULT '0' COMMENT '0自动(APS/源头系统) 1人工(纸面台账补录)',
  `source_name` varchar(128) NOT NULL COMMENT '来源系统/台账名称',
  `source_updated_at` datetime(3) NOT NULL COMMENT '来源侧更新时间',
  `entered_by` varchar(64) DEFAULT NULL COMMENT '人工补录人；自动来源为 NULL',
  `remark` varchar(512) DEFAULT NULL COMMENT '备注',
  `created_at` datetime(3) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `idx_work_plan_date_type` (`plan_date`,`task_type`),
  KEY `idx_work_plan_machine` (`machine_no`)
) ENGINE=InnoDB AUTO_INCREMENT=29 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci COMMENT='S2.4 作业进度看板-计划侧（只存计划，实际量由 work_order 自动配对）';
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `work_plan`
--

LOCK TABLES `work_plan` WRITE;
/*!40000 ALTER TABLE `work_plan` DISABLE KEYS */;
INSERT INTO `work_plan` VALUES (1,'2026-11-24',0,'A-01','EX-01',1200.000,0,'APS生产排程','2026-11-23 22:10:00.000',NULL,'翻车机来料按排程自动生成','2026-11-23 22:10:05.000'),(2,'2026-11-25',0,'A-01','EX-01',1350.000,0,'APS生产排程','2026-11-24 22:08:00.000',NULL,'翻车机来料按排程自动生成','2026-11-24 22:08:04.000'),(3,'2026-11-26',0,'A-02','EX-02',1100.000,0,'APS生产排程','2026-11-25 22:12:00.000',NULL,'翻车机来料按排程自动生成','2026-11-25 22:12:03.000'),(4,'2026-11-27',0,'A-02','EX-02',1250.000,0,'APS生产排程','2026-11-26 22:05:00.000',NULL,'翻车机来料按排程自动生成','2026-11-26 22:05:06.000'),(5,'2026-11-28',0,'B-01','EX-01',1400.000,0,'APS生产排程','2026-11-27 22:15:00.000',NULL,'周末保供计划上浮','2026-11-27 22:15:02.000'),(6,'2026-11-29',0,'B-01','EX-01',1300.000,0,'APS生产排程','2026-11-28 22:07:00.000',NULL,'翻车机来料按排程自动生成','2026-11-28 22:07:05.000'),(7,'2026-11-30',0,'A-01','EX-01',1500.000,0,'APS生产排程','2026-11-29 22:09:00.000',NULL,'今日计划','2026-11-29 22:09:03.000'),(8,'2026-11-24',1,'A-02','TR-01',800.000,0,'APS生产排程','2026-11-23 21:50:00.000',NULL,'汽车矿任务自动下发','2026-11-23 21:50:04.000'),(9,'2026-11-25',1,'A-02','TR-01',820.000,0,'APS生产排程','2026-11-24 21:55:00.000',NULL,'汽车矿任务自动下发','2026-11-24 21:55:02.000'),(10,'2026-11-26',1,'B-01','TR-02',900.000,1,'调度纸面台账','2026-11-25 20:40:00.000','u1001','APS接口未通，按纸质计划补录','2026-11-25 20:40:08.000'),(11,'2026-11-27',1,'B-01','TR-02',880.000,1,'调度纸面台账','2026-11-26 20:35:00.000','u1001','APS接口未通，按纸质计划补录','2026-11-26 20:35:06.000'),(12,'2026-11-28',1,'A-01','TR-01',760.000,0,'APS生产排程','2026-11-27 21:48:00.000',NULL,'汽车矿任务自动下发','2026-11-27 21:48:03.000'),(13,'2026-11-29',1,'A-01','TR-01',810.000,0,'APS生产排程','2026-11-28 21:52:00.000',NULL,'汽车矿任务自动下发','2026-11-28 21:52:05.000'),(14,'2026-11-30',1,'B-02','TR-02',850.000,0,'APS生产排程','2026-11-29 21:45:00.000',NULL,'今日计划','2026-11-29 21:45:02.000'),(15,'2026-11-24',2,'B-01','EXC-01',600.000,1,'作业区纸面台账','2026-11-23 19:20:00.000','u1001','挖机任务按纸质单补录','2026-11-23 19:20:05.000'),(16,'2026-11-25',2,'B-01','EXC-01',620.000,1,'作业区纸面台账','2026-11-24 19:25:00.000','u1001','挖机任务按纸质单补录','2026-11-24 19:25:03.000'),(17,'2026-11-26',2,'B-02','EXC-02',580.000,1,'作业区纸面台账','2026-11-25 19:18:00.000','u1001','挖机任务按纸质单补录','2026-11-25 19:18:06.000'),(18,'2026-11-27',2,'B-02','EXC-02',640.000,1,'作业区纸面台账','2026-11-26 19:22:00.000','u1001','挖机任务按纸质单补录','2026-11-26 19:22:04.000'),(19,'2026-11-28',2,'A-02','EXC-01',700.000,1,'作业区纸面台账','2026-11-27 19:30:00.000','u1001','周末清堆任务','2026-11-27 19:30:07.000'),(20,'2026-11-29',2,'A-02','EXC-01',660.000,1,'作业区纸面台账','2026-11-28 19:15:00.000','u1001','挖机任务按纸质单补录','2026-11-28 19:15:02.000'),(21,'2026-11-30',2,'B-01','EXC-02',720.000,1,'作业区纸面台账','2026-11-29 19:28:00.000','u1001','今日计划','2026-11-29 19:28:05.000'),(22,'2026-11-24',3,'A-01','M-101',1500.000,0,'APS生产排程','2026-11-23 22:30:00.000',NULL,'取料机作业计划','2026-11-23 22:30:02.000'),(23,'2026-11-25',3,'A-01','M-101',1500.000,0,'APS生产排程','2026-11-24 22:32:00.000',NULL,'取料机作业计划','2026-11-24 22:32:05.000'),(24,'2026-11-26',3,'B-01','M-102',800.000,0,'APS生产排程','2026-11-25 22:28:00.000',NULL,'堆料机作业计划','2026-11-25 22:28:03.000'),(25,'2026-11-27',3,'B-01','M-102',800.000,0,'APS生产排程','2026-11-26 22:34:00.000',NULL,'堆料机作业计划','2026-11-26 22:34:06.000'),(26,'2026-11-28',3,'A-02','M-103',500.000,0,'APS生产排程','2026-11-27 22:26:00.000',NULL,'扩堆作业计划','2026-11-27 22:26:04.000'),(27,'2026-11-29',3,'A-02','M-103',500.000,0,'APS生产排程','2026-11-28 22:31:00.000',NULL,'扩堆作业计划','2026-11-28 22:31:02.000'),(28,'2026-11-30',3,'A-01','M-101',1500.000,0,'APS生产排程','2026-11-29 22:29:00.000',NULL,'今日计划','2026-11-29 22:29:05.000');
/*!40000 ALTER TABLE `work_plan` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Dumping routines for database 'stockyard_ledger'
--
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-14 14:54:54
