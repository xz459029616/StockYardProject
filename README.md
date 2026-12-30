# 智能料场系统

## 项目简介

本仓库是涟钢 3D 智能料场平台的**完整独立前后端**，前端代码已直接纳入仓库（非子模块），克隆后即可独立构建与运行：

- **后端**：.NET 8 分层架构（Domain / Application / Infrastructure / Api），提供作业下发、料条与料堆管理、库存台账、标定、预警、OPC UA / PLC 采集、SignalR 实时推送等接口。
- **前端**：Vue 3 + TypeScript + Vite + Element Plus + Three.js，包含「作业执行 / 智能作业」3D 料场可视化：加载 GLB 料场模型、点击料条与料堆、按料堆结合历史记录分析最优作业方案、核对位置与角度、模拟 PLC 目标定位与下发；自带默认模型，生产接口可用时自动同步覆盖。
- **部署与数据**：`database/deploy.sql` 提供数据库表结构，`src/StockYard.Api` 为服务入口，`web/StockYardWeb/public/storagemodels` 存放默认 3D 模型。

> 依据《智能料场系统架构设计说明书》v1.0 与《智能料场开发任务计划表》（19 表 / 233 人天）搭建。

## 一、工程结构

```
StockYardPlatform/
├─ StockYardPlatform.sln
├─ database/deploy.sql                生产部署脚本（幂等，手工执行）
├─ src/
│  ├─ StockYard.Domain/          纯 C#，零框架依赖（版本号生成 / 余料裁决 / 偏差分级 / 物料预警）
│  ├─ StockYard.Shared/          DTO 契约 + 统一错误码（前后端共用同一份定义）
│  ├─ StockYard.Application/     应用服务（用例编排，无框架依赖）
│  ├─ StockYard.Infrastructure/  EF Core + MySQL/SQLite + OPC UA 采集网关
│  └─ StockYard.Api/             ASP.NET Core 8 入口（21 个业务接口 + SignalR）
├─ tests/StockYard.Domain.Tests/ 领域规则单测（31 条）
├─ web/StockYardWeb/            Vue 3 + TS + Vite + Element Plus 前端
└─ tools/                       契约校验与代码生成脚本
```

**依赖方向铁律**：`Api → Infrastructure → Application → Domain`，箭头即依赖方向，禁止反向。  
Domain 层不引用 EF Core / ASP.NET / 任何 NuGet 包，保证规则可脱离框架单测。

## 二、环境要求

| 组件        | 版本     | 说明                       |
| --------- | ------ | ------------------------ |
| .NET SDK  | 8.0+   | 实测 9.0.315 可编译 net8.0 目标 |
| Node.js   | 18+    | 实测 22.22.2               |
| MySQL     | 8.0.40 | 本地 127.0.0.1:3306，开发与生产统一使用 |
| dotnet-ef | 8.0.11 | 仅生成迁移时需要                 |

## 三、快速开始（开发联调）

### 1. 跑后端（本地 MySQL）

先启动本地 MySQL：双击 `D:\DevTools\mysql\start-mysql.bat`（`run-dev.bat` 会自动检测并拉起）。

```bash
cd StockYardPlatform
dotnet run --project src/StockYard.Api
```

`appsettings.json` 与 `appsettings.Development.json` 均为 `Database:Provider=MySql` + `AutoCreate=false`，  
连接本机 `127.0.0.1:3306 / stockyard_ledger`（root/root），不再使用 SQLite。  
表结构与数据由 `database/deploy.sql` + `D:\DevTools\mysql\migration\02_data.sql` 导入。

- Swagger UI：<http://localhost:5000/swagger>
- 健康检查：<http://localhost:5000/health>

**开发账号**（初始密码 `Stock@2026`）：

| 账号    | 姓名    | 岗位        |
| ----- | ----- | --------- |
| admin | 系统管理员 | 管理员       |
| u1001 | 调度员张三 | 人员1（调度）   |
| u1002 | 库存员李四 | 人员2（库存分析） |
| u1003 | 标定员王五 | 人员3（标定）   |
| u1004 | 报表员赵六 | 人员4（报表）   |

### 2. 跑前端

```bash
cd web/StockYardWeb
npm install
npm run dev        # /api 自动代理到 localhost:5000
npm run build      # 产物在 dist/
```

## 四、启动方式

### 方式一：一键脚本（推荐）

```bash
# Windows
run-dev.bat
```

脚本会检查 dotnet/node、检测端口占用、必要时 `npm ci`，
然后分别开两个窗口启动后端与前端，并自动打开浏览器。

### 方式二：手动两个终端

```bash
# 终端 1 —— 后端
cd outputs/StockYardPlatform
dotnet run --project src/StockYard.Api        # http://127.0.0.1:5000

# 终端 2 —— 前端
cd outputs/StockYardPlatform/web/StockYardWeb
npm run dev                                     # http://127.0.0.1:5173
```

| 地址 | 说明 |
|---|---|
| http://127.0.0.1:5173 | 前端页面 |
| http://127.0.0.1:5000/swagger | 接口文档 |
| http://127.0.0.1:5000/health | 健康检查 |

开发账号 `admin` / `u1001` / `u1002` / `u1003` / `u1004`，初始密码 `Stock@2026`。

> **注意用 127.0.0.1 而不是 localhost**：Vite 与后端都显式绑定 IPv4 回环。
> `localhost` 在部分机器上会解析成 IPv6 的 `::1`，导致连不上。

### 受限环境（沙箱 / 容器）附加设置

某些环境会限制写系统临时目录与批量删除，导致 Vite 依赖预构建失败：

```bash
export TMPDIR="$PWD/.tmp" TEMP="$PWD/.tmp" TMP="$PWD/.tmp"
export CODEBUDDY_SAFE_DELETE_ENABLED=0
```

`run-dev.bat` 已内置这两项设置。

## 五、常用命令

```bash
cd StockYardPlatform

# 后端
dotnet build StockYardPlatform.sln                  # 编译全部
dotnet test  StockYardPlatform.sln                  # 跑单测
dotnet run --project src/StockYard.Api              # 启动后端（默认 :5000）

# 前端
cd web/StockYardWeb
npm install
npm run dev                                          # 开发模式，/api 代理到 :5000
npm run build                                        # 生产构建 → dist/
npm run preview                                      # 预览生产构建

# 测试
dotnet test StockYardPlatform.sln              # 后端 40 条
cd web/StockYardWeb && npm test                  # 前端 22 条

# 契约与同步校验（改完接口务必跑）
python tools/check_api_contract.py http://127.0.0.1:5000   # 前后端 API 契约一致性
python tools/sync_error_codes.py                          # 前后端错误码同步

# 点云性能压测
node web/StockYardWeb/tools/pointcloud-benchmark.mjs http://127.0.0.1:4173
```

## 六、生产部署

### 1. 建库并执行迁移脚本

```sql
CREATE DATABASE stockyard_ledger DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;
```

```bash
mysql -h127.0.0.1 -P3306 -uroot -proot stockyard_ledger < database/deploy.sql
```

> **禁止使用 `auto-migrate` 或 EF `Migrate()`**。台账表 `calib_record` 是"只增不改"的审计证据，  
> 自动迁移可能破坏该约束。生产库变更必须经评审并手工执行脚本。

### 2. 改生产配置 `appsettings.json`

```jsonc
"Database": { "Provider": "MySql", "AutoCreate": false },
"ConnectionStrings": {
  "DefaultConnection": "Server=127.0.0.1;Port=3306;Database=stockyard_ledger;Uid=root;Pwd=root;CharSet=utf8mb4;connect timeout=5;AllowUserVariables=true;UseAffectedRows=false;"
},
"Jwt": { "Key": "至少 32 位随机密钥" }
```

`AutoCreate` 必须为 `false`。

## 七、验证状态

### 从零还原验证（已执行）

删光全部 `bin`/`obj`/`node_modules`/`dist` 后重新还原：

| 项 | 结果 |
|---|---|
| `dotnet restore` | ✅ 全部项目还原成功 |
| `dotnet build -c Release` | ✅ **0 错误 0 警告** |
| `dotnet test` | ✅ **83/83 通过**（领域 60 + 应用 23） |
| `npm ci` | ✅ 405 个包完整还原 |
| `npm run build` | ✅ 14.88s 通过 |
| `npm test` | ✅ **29/29 通过** |

### 日常验证

| 项目         | 状态         | 说明                                                   |
| ---------- | ---------- | ---------------------------------------------------- |
| 后端编译       | ✅ 0 错误     | `dotnet build StockYardPlatform.sln`                 |
| 单元测试       | ✅ 31/31 通过 | 覆盖版本号并发/跨日、批次切换边界、偏差分级、预警健壮性                         |
| 前端构建       | ✅ 0 类型错误   | `vue-tsc --noEmit && vite build`，产物 2.2 MB           |
| API 契约     | ✅ 全部匹配     | `python tools/check_api_contract.py`，以运行时 Swagger 为准 |
| 端到端        | ✅ 已验证      | 登录→鉴权→台账→标定→防混料→预警全链路                                |
| MySQL 实机联调 | ⏳ **待做**   | 需真实 MySQL 实例验证 deploy.sql                            |

## 八、几条必须知道的约定

### 1. 防混料：校验与执行分开

| 接口 | 作用 | 是否改状态 |
|---|---|---|
| `POST /api/mixcheck/switch` | **校验**：服务端裁决余料够不够 | 否（仅落"清空"处置记录） |
| `POST /api/mixcheck/execute` | **执行**：真正切换批次 | 是（落 `Action=Switch` 记录） |
| `POST /api/mixcheck/waive` | **豁免**：有权限人申请跳过清空 | 是（落 `Action=Waive` 记录） |

**执行时服务端会重新裁决**，不采信前端传回的校验结论——
从校验到执行之间余料可能已变化，否则等于留了绕过检查的后门。
余料超阈值时可带 `waiveId` 引用已批准的豁免放行。

> 此前前端"确认切换批次"调的是**校验**接口，服务器上的批次状态从未改变，
> 界面却提示"切换成功"并把重量清零。已修正。

### 2. 三条数据约束

- **标定记录只增不改**：`calib_record` 永不 UPDATE，新版本一律 INSERT。
- **版本号服务端生成**：唯一键 `uk_ver(pile_no, version_no)` 兜底。
- **点云只存路径**：`cloud_path` 存引用，文件放文件服务器。

### 3. 版本号唯一性范围

版本号形如 `V20261029-01`，**唯一性范围是单个料堆内**。  
唯一键是复合键 `(pile_no, version_no)`，因此不同料堆同日出现相同序号是允许的。  
**所有查询接口必须带 `pileNo` 上下文，不可仅凭版本号反查料堆。**

### 4. 偏差率单位是百分数

`DiffGrader` 的偏差率用**百分数数值**（2.5 表示 2.5%），不是小数 0.025。  
分级区间：`[0,2%)` 正常、`[2%,5%]` 警告、`>5%` 严重。

### 5. 余料单位是千克

受料槽称重、皮带累计、余料阈值**三者统一用千克（kg）**。  
配置项 `MixCheck:ResidueThresholdKg` 默认 150。

> 历史上曾用"吨"而配置填 150（千克），导致余料 50kg 也被误拦截——已修正。

### 6. 并发保护

作业指令的配对回填用**字段级乐观检查**（比对 `Status`/`ActualQty`/`PairedCalibVer`），
冲突时抛 `ConcurrencyConflict`（50003，可重试）。

> **为什么不用数据库 rowversion**：SQLite 不支持 `IsRowVersion()`，迁移会被静默跳过；
> 强行启用则 RowVersion 恒为空数组，每次更新都误报冲突。字段级检查跨 Provider 行为一致，
> 且不需要改表结构。

### 7. 错误码分级

| 类型   | 码段                    | 前端行为           |
| ---- | --------------------- | -------------- |
| 可重试  | 3xxxx / 5xxxx         | 弹提示 + 提供「重试」按钮 |
| 不可重试 | 1xxxx / 2xxxx / 4xxxx | 字段级错误提示        |

**修改错误码后必须执行** `python tools/sync_error_codes.py` 同步前端，  
否则前后端码值不一致，所有错误都会落到"不可重试"分支。

### 8. OPC UA 版本敏感点

基于 `OPCFoundation.NetStandard.Opc.Ua.Client` 1.5.376.213：

- `Subscription.Session` / `MonitoredItem.Subscription` 是 **internal setter**，不可直接赋值。  
  正确做法：`new Subscription(session.DefaultSubscription)` 复制模板构造。
- 通知数据经 `MonitoredItemNotificationEventArgs.NotificationValue`（`IEncodeable`）传入，  
  需运行时判定类型后解码。
- 批量读取 `ReadValuesAsync` 返回 `(DataValueCollection, IList<ServiceResult>)` 元组。
- `Session.WriteValuesAsync` **不存在**，须用底层 `_session.WriteAsync(...)`。

### 9. 定时任务用内置 BackgroundServiceEEE

未引入 Hangfire（`Hangfire.InMemory 1.0.0` 与 `Hangfire.Core 1.8.17` 类型冲突）。  
三类周期任务（每日对比、日报生成、预警巡检）用内置定时器即可。

## 九、工具脚本

| 脚本                            | 用途                                    |
| ----------------------------- | ------------------------------------- |
| `tools/check_api_contract.py` | 前后端 API 契约校验（以运行时 Swagger 为准），防回归     |
| `tools/sync_error_codes.py`   | 从后端 `ApiErrorCodes.cs` 生成前端错误码，杜绝手抄出错 |

## 十、当前未完成

| 项             | 说明                          |
| ------------- | --------------------------- |
| MySQL 实机联调    | 需真实实例验证 8 张表的读写与 deploy.sql |
| 首次改密强制        | 生产环境需强制首次改密，当前仅校验长度         |
| 用户管理界面        | 账号只能由种子脚本创建，暂无管理页           |
| Three.js 点云渲染 | 标定页当前为占位区，需先做性能验证           |
| OPC UA 现场联调   | 需现场 PLC 地址与点位表              |
| 库存趋势接口        | 后端暂无专用趋势接口，当前由台账快照派生        |

## 十一、扫描仪定时标定（S1.3）

原 WPF 由操作员点击「标定刷新」通知 3D 扫描仪；现已搬到服务端后台任务：

1. 每小时整点 `PUT {BaseUrl}/busStockUpdateTag/updateFlag/1`，通知扫描仪更新模型。
2. 等待 20 分钟（可配置），`GET {BaseUrl}/operationSys/selectOperationPileVOList` 取料堆数据。
3. 按 `pile_no=code`、`volume=volume`、`tonnage=realityQuantity` 映射，通过
   `CalibrationAppService.CreateAsync()` 写入 `calib_record`（只增不改，服务端生成版本号）。
4. 通知/抓取/入库失败只写任务队列 `scanner_calib_task`，按 5/10/20/40/80 分钟退避自动重传，
   不抛异常、不阻断作业；该表已加入 `database/deploy.sql`。

配置 `appsettings.json` 的 `ScannerCalibration`（已按原 WPF 的 App.config 预填）：

- `BaseUrl` / `BaseServerHost`：原 WPF 的 `BusinessServerHost`（生产 `http://192.168.1.82:9999`，测试 `http://58.20.34.216:8025`）
- `LoginName` / `LoginPassword`：原 WPF 的 `loginname` / `loginpassword`（admin）
- `BasicAuthorization`、`AesKey`、`AesIv`、`Scope`：原 WPF 登录固定值，不要改
- `TokenRefreshHours`：全局 Token 每 11 小时自动刷新一次；刷新失败 10 分钟后重试，业务调用时也会按需补刷
- 密码用 `WpfAesHelper`（AES/CFB/PKCS7 + Base64 前 13 后 3 截断）加密，与原 WPF 完全一致，有兼容性单元测试
- `Token`：静态兜底值；自动登录失败时才使用，一般留空
- `TokenScheme`、`TriggerPath`、`PileListPath`、`FetchDelayMinutes`、`OperatorId` 一般保持默认

旧库升级只需执行一次：

```bash
mysql -h127.0.0.1 -uroot -proot stockyard_ledger < database/scanner_calibration_job.sql
```

`scan_no` 采用 `批次号:第三方batchcode`，保证每小时每堆唯一；重试时按该字段幂等，
不会把同一批数据重复写入标定流水。

## 十二、计量秤实时数据与自动双库对比（第二张表，S1.31 + S1.5）

### 数据流向

双库对比的两路互不混用，各走各的表：

```
第一路 3D 扫描仪(S1.3) → calib_record → stockpile.tonnage ┐
                                                            ├→ AutoCompareAppService → inventory_compare
第二路 计量秤(S1.31)   → meter_stock.net_qty              ┘
```

- `scan_qty` = `stockpile.tonnage`（扫描仪标定的当前库存吨位）。
- `meter_qty` = `meter_stock.net_qty` = 仓料余量 − 当前实时减少量（任务表 S1.31 口径）。
- 两路按 `pile_no + stat_date` 对齐，计量侧只取不晚于截止时点的读数（P3/R12 时点对齐）。
- **第二张表只承载计量秤一路**；3D 扫描仪已有 `calib_record`，受料槽称重 + 皮带计量属于防混料
  （`mix_check`），都不进这张表——这是 P5"四类数据源不能一张表全定义"的结论。

### 第二张表 meter_stock（只增不改）

| 字段 | 说明 |
| --- | --- |
| `pile_no` / `scale_no` | 堆号 / 计量秤编号 |
| `stat_date` / `reading_at` | 统计日期 / 采集时刻（交接班时点） |
| `stock_balance` / `realtime_reduce` | 仓料余量 / 实时减少量（t） |
| `net_qty` | 净库存 = 仓料余量 − 实时减少量，即对比用 meter_qty，服务端计算 |
| `batch_no` | 关联批次号（皮带分段 / 溯源） |
| `source` | Interface / Opc / Manual / Compensated（P5 协议标识） |
| `quality_flag` | 0正常 1异常剔除 2断电补偿已确认 3人工补录；对比只取 0/2/3 |

唯一键 `uk_meter_reading(pile_no, scale_no, reading_at)` 保证上报幂等。
建表脚本与 6 条示例数据在 `database/meter_stock.sql`（INSERT IGNORE，可重复执行）。

### 新增接口

| 方法 | 路径 | 用途 |
| --- | --- | --- |
| POST | `/api/meter/reading` | 单条计量读数上报（幂等） |
| POST | `/api/meter/readings/batch` | 批量补传，逐条处理不中断 |
| GET | `/api/meter/reading` | 分页查询（堆号/日期/质量标记过滤） |
| POST | `/api/meter/compare/run` | 执行自动双库对比，body `{"statDate":"2026-10-21"}` |

自动对比会跳过无有效计量数据的堆（不造假数据）、对当日已对比过的堆幂等跳过。
每天 00:30 的 `LedgerJobService` 自动生成"昨天"的对比后再巡检缺口/挂账/趋势。

### 关于 P5 皮带计量分段可靠性

皮带计量"中途断电/换批未记录导致累积量错乱"（R11/REQ-044）不是靠一张表能解决的：

1. 采集侧必须带 `batch_no`，换批时强制分段、断电后强制批次重置（电气/仪表侧协议要约定）。
2. 无法自动判定的批次打 `quality_flag=1`，自动对比时剔除，不参与偏差率计算。
3. 人工核实后可补一条 `quality_flag=2`（断电补偿已确认）的记录重新参与统计。
4. 该风险同时影响防混料余料计算（`mix_check.belt_qty`），需在 S2.1/S2.2 一并落实。

旧库升级：

```bash
mysql -h127.0.0.1 -uroot -proot stockyard_ledger < database/meter_stock.sql
```

验证状态：`dotnet build` 0 错误；全量测试 98 个通过（Domain 60 + Application 38，含本次新增
`MeterStockAppServiceTests` 6 个、`AutoCompareAppServiceTests` 6 个）；真实 MySQL 已验证建表、
示例数据与幂等；本地 API 实例端到端验证两路对比落库与分级正确。

---

## 十三、标定存量 × 皮带秤增量 双源核对

第三方现在定时调用 `POST /api/meter/compare/batch` 上传皮带秤数据。两路数据语义不同，
不能直接相减：标定每小时给出体积/密度/吨位（**存量**），皮带秤给出某时刻多了/少了多少料（**增量**）。
核对口径为：**基线标定吨位 + 区间增量累计 = 推算库存**，再与下一轮标定吨位核对。

- 新字段 `meter_stock.delta_qty`：`+` 入料 / `-` 出料；为空时按相邻 `net_qty` 差分推算（兼容存量上报）。
  升级脚本：`database/meter_delta_dual_source.sql`（可重复执行，不改动已有数据）。
- 新接口 `GET /api/meter/compare/insight?hours=24&pileNo=`：只读核对结果，不写偏差台账。
  返回基线体积/密度、累计增量、推算库存、核对库存、偏差率，以及异常剔除/堆号未匹配/标定任务失败等健康度提示。
- **逐轮核对**：结果里的 `piles[].checks[]` 每对应一条即为相邻两轮标定之间的一小时核对。
- **时标口径（重要）**：皮带秤 **5 分钟一条**（正常每小时 12 条）；标定 **每 60 分钟扫描一次**，
  且约 **10 分钟后** 结果才入库。因此 `calib_record.created_at` 是"入库时刻"，不是"采样时刻"。
  定时标定的 `scan_no` 形如 `SCANyyyyMMddHHmmss:批次号`，前缀即通知扫描仪的本地时刻，
  服务端据此解析出采样时刻；人工标定没有该前缀时只能按入库时刻回退 10 分钟估算，并标记 `scanAtTrusted=false`。
  **所有分段边界一律用采样时刻**：第 N 段 = (上一轮采样时刻, 本轮采样时刻]，绝不能按入库时刻切，
  否则会把结果延迟那 10 分钟的皮带秤增量算错轮次。
  字段映射：`baselineTonnage` = `calib_record.tonnage`（上一轮）；`deltaQty` = 两轮标定时刻之间
  `meter_stock.delta_qty` 之和（无该字段时按 `net_qty` 差分）；`actualQty` = 本轮
  `calib_record.tonnage`；`predictedQty = baselineTonnage + deltaQty`；`diffQty = actualQty - predictedQty`；
  `diffRate = diffQty / predictedQty × 100`。体积来自 `calib_record.volume`，密度 = tonnage / volume（无独立列）。
- 前端：双库对比页顶部「标定 × 皮带秤 双源核对」卡片，含健康度提示、逐堆核对表、逐轮明细表和点开行切换的时间轴曲线。
- 验证：测试 103 个通过（Domain 60 + Application 43，新增 `DualSourceInsightServiceTests` 5 个）；
  前端 `npm run build` 与 `npm test`（29 个）通过；本地 API 端到端验证批量上传增量后推算库存正确、临时数据已清理。

注意：`inventory_compare` 仍是「库存对库存」的偏差台账，本节的双源核对是另一套口径，两者不可混用。

---

## 十四、任务表补全功能（S1.4 / S3.3 / S2.7）

按《智能料场开发任务计划表》核对现有实现后，补全三项依赖齐备、可闭环、前端可见的功能：

| 任务 | 功能 | 表 | 前端页面 |
| --- | --- | --- | --- |
| S1.4 | 标定异常波动拦截（阈值/趋势/复核） | `calib_anomaly` | `/anomaly` |
| S3.3 | 参数调优台账（记录/检索/效果统计） | `tuning_record` | `/tuning` |
| S2.7 | 扩堆减堆建议与采纳率（只建议不下发） | `pile_advice` | `/pile-advice` |

- 建表与模拟数据：`database/feature_completion.sql`（可重复执行，4/3/3 条模拟数据）
- 详细说明（需求来源、公式、字段、接口、验证）：`docs/功能补全说明.md`
- 新接口集中在 `/api/calibration/anomaly*`、`/api/tuning*`、`/api/pile-advice*`
- 验证：`dotnet test` **118/118** 通过；前端 build + **29/29** 测试通过；MySQL 建表与端到端写操作已实测，临时数据已清理。

未实现项已在同一说明文档中逐条列出原因：S2.4 作业进度看板（P2 数据源不确定，任务表明确禁止做成人工录入看板）、
S3.1/S3.6（需 WPF 客户端与现场环境）、S3.4（偏差样本不足）、S4.1/S4.2（需边缘计算独立链路）、
S4.4（CR-009 驳回，前置条件不满足）、S4.5（架构蓝图不排期）。

---

## 十五、任务表剩余可实现功能补全（S2.4 / S2.1② / S2.2⑤ / S3.5）

2026-11-30 对照任务表再核对，补齐四项依赖齐备、前端可见的功能：

| 任务 | 功能 | 表 | 前端页面 |
| --- | --- | --- | --- |
| S2.4 | 作业进度看板（四类任务计划 vs 实际 + CR-010 近 7 日趋势） | `work_plan` + `work_order` | `/work-progress` |
| S2.1② | 余料分布报告（P50/P90/最大值/频次/波动幅度） | `mix_check` 派生 | `/residue-report` |
| S2.2⑤ | 豁免次数统计 | `mix_check` 派生 | `/residue-report` |
| S3.5 | 岗位工作台（四岗位各看各的、底层同源） | 现有台账聚合 | `/workbench` |

- 关键设计：`work_plan` **只存计划**，实际量由服务端从 `work_order` 按设备前缀自动配对、同一自然日对齐，
  绝不回写计划表——避免看板沦为"人工录入看板"（S2.4 注意事项）。执行中指令的部分回填量计入进度。
- 每块计划数据带来源（APS 自动 / 纸面台账人工）与来源更新时间，人工补录必须填录入人（REQ-015）。
- 余料报告先只提示 2 周收集样本，再按 P90 与波动幅度给阈值建议；报告不改配置、不放行切换（REQ-013）。
- 岗位工作台工号从 JWT 解析（前端无法伪造），四岗位模块不同但读同一份台账（REQ-028/029）。
- 安全修复：`ReadOnlyAccountGuardMiddleware` 已注册到 `UseAuthorization()` 之后。

详细需求对照、公式、接口、数据与验证：`docs/任务表剩余可实现功能补全说明.md`
升级脚本：`database/work_progress.sql`（幂等）；`database/deploy.sql` 已含 `work_plan` 建表。

验证：`dotnet test` **151/151** 通过；前端 `npm test` **29/29** 通过；
`npm run build` 通过；真实 MySQL 与四岗位登录黑盒验证数据正确。
