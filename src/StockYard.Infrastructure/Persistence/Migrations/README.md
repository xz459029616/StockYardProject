# 台账表迁移（Migrations）目录说明

## 结论：本目录保持为空，禁止自动生成迁移

本目录**不允许**存放由 `dotnet ef migrations add` 生成的迁移文件，也不允许在应用启动时
自动执行 `Database.Migrate()` / `EnsureCreated()`。

## 原因

1. **台账表是核心审计资产。**
   `calib_record`（标定流水）与 `inventory_compare`（双库对比）属于只增不改的审计记录，
   一旦被自动迁移误改（例如误加索引导致表重建），历史数据可能丢失且难以追溯。

2. **生产环境不允许应用持有 DDL 权限。**
   应用运行账号应只有 DML 权限。DDL 变更必须走独立的 DBA 工单流程。

3. **自动迁移无法与线上其他系统的变更协同。**
   料场数据库通常同时被上位机、报表系统、第三方接口共享，
   自动迁移极易与 DBA 手工执行的脚本产生冲突。

## 变更流程（必须遵守）

1. 领域模型或映射配置（`Persistence/Configurations/*.cs`）发生变更；
2. 由 DBA 依据实体配置**手工编写** SQL 迁移脚本，放入版本库（版本号 + 变更说明 + 回滚脚本）；
3. 在预发环境执行并验证；
4. 择期在生产环境执行；
5. 必要时在 `StockYardDbContext` 中补充对应的 `HasColumnType` / 索引配置以保持模型与实际结构一致。

## 排查建议

若怀疑当前数据库结构与实体配置不一致，请执行：

```sql
-- 对比实体映射期望的结构与实际结构（MySQL 8.0+）
SHOW CREATE TABLE calib_record;
SHOW CREATE TABLE stockpile;
SHOW INDEX FROM calib_record;   -- 确认唯一键 uk_ver 存在
```

预期 `calib_record` 上应存在唯一键 `uk_ver (pile_no, version_no)`，
该索引是"标定流水只增不改"的数据库级最后防线，**严禁删除**。
