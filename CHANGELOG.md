# 版本变更记录

版本规则：`vMAJOR.MINOR.PATCH`。MAJOR = 不兼容变更；MINOR = 新增功能；PATCH = 修复、配置与文档同步。
每次改代码前先运行 `scripts/new-version.ps1 -Version <新版本> -Note "<说明>"`，脚本会把当前代码快照到 `snapshots/`，并登记回滚点。

## v1.0.0 — 2026-12-14

基线版本。包含以下已落地内容：

- 本机 IP 由 `192.168.16.67` 切换为 `192.168.16.200`；前端 `.env.production`、后端 `appsettings.json` CORS、IIS 发布包与部署说明全部同步。
- 前端 `npm run build`、后端 `dotnet publish` 均重新生成，产物可直接发布到 IIS。
- 接口文档 `formatted-智能料场功能与接口及数据库说明.html` 按后端源码全量补全：50 个 REST 接口 + 1 个 SignalR Hub，逐接口补齐请求/响应字段与枚举说明。
- `meter_stock.delta_qty` 历史数据备份并补齐；备份表 `meter_stock_bak_20261214` 保留。
- 新建版本机制：`VERSION.json`、`CHANGELOG.md`、`scripts/new-version.ps1`、`scripts/new-version.bat`。

回滚点：

- 前端旧产物：`web/StockYardWeb/dist_bak_20261214_0940`
- 后端旧产物：`publish_bak_20261214_0940`
- 接口文档旧版：`C:/Users/StevenXu/Desktop/涟钢升级任务可行性分析和工作任务/formatted-智能料场功能与接口及数据库说明_backup_20261214.html`

## v0.9.0 — 2026-11-24

- 测试机 IP 改为 `192.168.16.200/23`，前后端配置与发布包同步。
- 后端新增扫描仪定时标定、计量秤实时库存、自动双库对比、防混料与任务补全功能（按当时代码状态）。
- 前端新增/完善看板、标定、双库对比、防混料、作业、交接班、日报、参数模板、异常波动、调参台账、扩堆建议、作业进度等页面。

## v0.8.0 — 2026-11-23

- 形成 IIS 手动发布包（前端 80 + 后端 5100 双站点）。
- 固定 IP 配置项、数据库脚本、部署说明归档。
## v1.0.1 - 2026-12-14 10:26
- Note: Add version registry and snapshot script
- Previous version: v1.0.0
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.0.0-20261214_102633
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.
## v1.1.0 - 2026-12-14 10:43
- Note: M1 multi-scale aggregation and signed realtime_reduce
- Previous version: v1.0.1
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.0.1-20261214_104300
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.
## v1.2.0 - 2026-12-14 11:03
- Note: 智能洞察（M2 设备健康 / M3 补料预测 / 统一建议中心）+ V3 防混料闭环补强
- Previous version: v1.1.0
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.1.0-20261214_110259
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：
- V3 防混料闭环：豁免新增独立审批人校验（approved_by 必填且不得与操作人同一人，错误码 20007）；新增 `GET /api/mixcheck/records` 记录查询；新增 `mix_check.approved_by` 列（幂等脚本 `database/mix_check_approval.sql` + EF 迁移 `AddMixCheckApprovedBy`）。
- M2 设备健康度：`DeviceHealthRule` 扣分制评分（0~100，纯函数可复算）；`GET /api/intelligence/device-health`；经 SignalR `ReceiveSmartAdvices` 推送，只提示不改数。
- M3 物料需求预测：`DemandForecastRule` 保守外推（需求=日均消耗×班次小时÷24，计划来料最多抵消不放大，20% 安全裕度）；`GET /api/intelligence/material-forecast`；带置信度与依据，只建议不下发。
- 统一智能建议中心：`GET /api/intelligence/advices` 汇总设备健康 / 补料风险 / 计量秤异常质量，按级别与优先级排序；每条建议附 evidence / dataAt / ruleVersion / confidence，可追溯可复算。
- 前端：新增 `/intelligence` 智能建议中心页（建议中心 / 设备健康 / 补料预测三 Tab），看板首页展示前 3 条建议并可一键跳转；SignalR 实时推送 + 60 秒轮询兜底。
- 测试：新增领域规则测试与应用层审批校验测试；后端 Domain 92/92、Application 80/80，前端 29/29 全部通过。
- 文档：接口 HTML、优化报告、架构说明书、任务计划表 Excel、两份 Word 文档均已同步 v1.2.0。
## v1.3.0 - 2026-12-14 14:31
- Note: Calibration batch upload with scanNo dedup
- Previous version: v1.2.0
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.2.0-20261214_141902
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：

- 新增 `POST /api/calibration/batch`：一次提交多条标定记录，仍按单条 A1 路径逐条入库，保留服务端版本号生成、料堆台账更新、指令-反馈配对和异常波动检测，避免批量路径与单条路径口径分叉。
- 复用 `ScanNo` 作为扫描单号/批次号，不新增数据库列：同批次内 `pileNo + ScanNo` 去重，库中已存在同堆同扫描单号按幂等跳过（Duplicated），第三方重传不会产生重复流水。
- 单条校验失败、入库异常或查重异常只计入 Rejected 并写入 Errors，其余记录照常入库；整体返回 `code=0`，调用方必须检查 `submitted / accepted / duplicated / rejected` 计数。
- 新增 `CalibrationBatchResultDto` / `CalibrationBatchItemDto`：成功条目返回批次内序号、料堆、扫描单号、服务端版本号、流水主键、配对指令号和异常等级；单次上限 500 条。
- 修复批量边界：查重阶段的数据库异常也纳入单条异常捕获，避免一条查重失败中断整批。
- 前端：标定页新增“批量上传”弹窗，支持表格化增删多条记录、填写 ScanNo、提交后展示逐条服务端版本号和失败明细。
- 测试：新增 `CalibrationBatchUploadTests.cs` 共 6 个用例，覆盖正常批量、批内重复、库中幂等、失败跳过、500 条上限、空列表；后端 Application 86/86、Domain 92/92，前端 29/29 全部通过。
- 发布：前端 `dist` 与后端 `publish` 已重新生成，旧产物备份为 `dist_bak_v1.2.0_20261214` 与 `publish_bak_v1.2.0_20261214`；校验 `192.168.16.200` 未回退，无旧 IP 残留。
- 文档：接口 HTML 新增 4.3.59 批量上报字段明细与第三方入站契约（接口总数 55）；任务计划表新增 v1.3.0 版本行与 A13 接口契约；优化报告新增 6.4 落地复评；架构说明书新增批量上报能力说明；两份 Word 说明书新增 8.6 节并更新版本为 v1.3.0。
## v1.3.1 - 2026-12-14 14:41
- Note: 美化前端标定批量上传弹窗样式
- Previous version: v1.3.0
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.3.0-20261214_144137
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：
- 批量上传弹窗优化：弹窗标题增加副标题说明，头部/内容/底部区域增加分隔与浅灰背景层级，宽度调整为 1040px 并上移显示。
- 工具栏重构：新增“新增一行 / 重置”按钮组，右侧用蓝色计数胶囊显示当前条数与 500 条上限。
- 数据表格：增加斑马纹、表头底色、居中序号与操作列，输入框宽度和行高更整齐；结果表版本号改为绿色标签展示。
- 结果区重构：提交/成功/重复/失败改为四张统计卡，按颜色区分状态；错误明细拆成独立标题 + 滚动内容区，避免与正常结果混在一起。
- 交互补充：新增 `resetBatchRows()`，可一键恢复为当前单条表单内容并清空上次结果。
- 修复：`VERSION.json` 中 `baselineNote` 后缺失逗号导致版本脚本无法解析 JSON 的问题，已补齐。
- 验证：前端 type-check、生产构建、Vitest 29/29 全部通过；dist 无旧 IP 残留。
## v1.3.2 - 2026-12-14 14:52
- Note: 修复标定上报50001：EF重试策略与手动事务冲突；补齐work_order配对指标列
- Previous version: v1.3.1
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.3.1-20261214_145221
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：

**问题现象**：`POST /api/calibration` 与 `POST /api/calibration/batch` 带合法 token 调用时，HTTP 200 但业务码 `50001`，标定流水一条也没落库。前端若只看 HTTP 状态会误判成功。

**根因（现场库三层问题叠加）**：
1. `EnableRetryOnFailure` 启用了 `MySqlRetryingExecutionStrategy`，与 `IUnitOfWork.BeginTransactionAsync` 手动事务不兼容，`SaveChangesAsync` 直接抛 `does not support user-initiated transactions`（50001 直接原因）。
2. 现场库 7 张业务表的 `id` 主键没有 `AUTO_INCREMENT`，修复第 1 层后暴露 `Field 'id' doesn't have a default value`。
3. `work_order` 缺 `deviation_cause` 等 6 个配对指标列，后台台账任务和配对服务持续报 `Unknown column 'w.deviation_cause'`。

**代码修复**：
- `InfrastructureServiceCollectionExtensions.cs`：移除 `EnableRetryOnFailure`，保留手动事务；失败由异常中间件的 `X-Retryable=true` 契约交给前端/第三方重试。本机 MySQL 部署下重试策略收益有限。
- `CalibrationAppService.cs`：给 `TryPairAsync` 加异常隔离，失败只记日志并返回 `PairingResult.NotPaired`，杜绝“台账已提交却返回失败”导致现场重复上报。
- 未改接口契约、请求/响应 DTO 与数据库表语义，前端无需改动。

**数据库修复**：
- 新增幂等脚本 `database/v1.3.2_repair.sql`：补齐 12 张业务表 id 自增 + `work_order` 6 个指标列与 `idx_work_order_pairing` 索引。
- 改表前已备份：`database/backups/stockyard_ledger_before_v1.3.2_20261214.sql`。
- 现场库已执行，脚本重复执行验证通过。

**验证结果**：
- 单条：`code=0`，返回 `versionNo=V20261214-01`、`recordId=9`、`stockpileUpdated=true`。
- 批量：`code=0`，`submitted=2 / accepted=1 / duplicated=1 / rejected=0`，同批重复 ScanNo 按设计跳过。
- 数据库核对：标定流水、料堆台账、异常检测记录三表数据一致；联调测试数据已全部清理，calib_record 恢复原有 8 条。
- 后端全量测试 86/86 通过，publish 包已重新生成。
## v1.4.0 - 2026-12-14 15:18
- Note: 前端菜单按业务流程分组重构，16项平铺改为5个主分组
- Previous version: v1.3.2
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.3.2-20261214_151748
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：

**问题**：16 个菜单项完全平铺，操作工每次都要从头扫一遍找入口；未来扩到 26 个会更难用。

**分组（按业务流）**：
- 工作总览：看板、岗位工作台、智能建议中心、交接班
- 库存核对：料堆台账、标定、双库对比、扩堆减堆协同
- 作业执行：作业下发、作业进度看板、防混料、参数模板
- 异常与调优：异常波动拦截、参数调优台账、余料分布与阈值校准
- 统计报表：日报（预留月报等扩展位）

**关键设计**：
- 路由 path / name / meta.roles **一个字未改**，收藏链接、权限、接口文档都不失效；只重构 `DefaultLayout.vue` 的菜单呈现。
- 新增 `web/StockYardWeb/src/config/menu.ts` 作为唯一维护点：新页面只加到对应分组，不再往顶层平铺；单组超过 6 项时再拆子分组。
- 角色过滤后空组自动隐藏；组内只剩 1 个可见项时提升为顶级菜单，避免“展开只有一个”。
- 当前分组自动展开（`default-openeds` 兜底首屏 + watch 处理路由切换），面包屑补一级分组名。
- 新增 `src/__tests__/menu-groups.spec.ts` 6 个用例：校验分组数、16 项全覆盖无重复、单组上限、Operator/Reporter/ThirdParty 角色过滤与空组隐藏，未来加到 26 个页面时会自动拦截漏配。

**验证**：type-check 通过；Vitest 35/35（原 29 + 新增 6）通过；`npm run build` 成功，dist 无旧 IP，`web.config` 已从 publish 补回。前端 dist 已可发布。
## v1.4.1 - 2026-12-14 15:33
- Note: 生产环境移除performance压测页，精简samples样本216MB至6.2MB
- Previous version: v1.4.0
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.4.0-20261214_153330
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：

**背景**：`/performance` 是开发期点云压测工具，路由注释里本来就写了"生产部署时可移除"；它还在免登录白名单里，多了个无鉴权入口。`public/samples` 共 216MB 压测样本随生产包一起发布。

**删除边界**（重要，别误伤标定页）：
- 已删：路由 `/performance` 配置、`PUBLIC_PATHS` 里的 `/performance`、`views/performance/PointCloudPerformanceView.vue`。
- 保留：`src/three/PointCloudParser.ts` / `PointCloudViewer.ts`（标定页点云渲染与边界拾取共用）、`pointcloud-parser.spec.ts` 单测。
- 样本只保留标定页"载入样例点云（联调）"需要的 `pile_200k.pcd`（6.2MB），其余 15 个压测样本共约 210MB 已移到回滚点备份，源码与 dist 同步清理。

**验证**：残留引用检查通过（只剩注释说明）；type-check 通过；Vitest 35/35 通过；重新构建成功，入口 index-By9igj8b.js；dist 总大小 **225MB → 9.1MB**，samples 216MB → 6.2MB，无旧 IP，web.config 已补回。

**访问行为**：生产环境再访问 `/performance` 会走 404 页面，不再有免登录压测入口。需要压测时从回滚点恢复该页面与样本。
## v1.4.2 - 2026-12-14 15:40
- Note: 修复前端dist误用后端web.config导致IIS报500.31，恢复SPA回退配置
- Previous version: v1.4.1
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.4.1-20261214_153958
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：

**问题**：用户把前端 dist 部署到 IIS（192.168.16.200:80）后报 `HTTP Error 500.31 - Failed to load ASP.NET Core runtime`。

**根因**：v1.4.0 / v1.4.1 构建后补拷 `web.config` 时拷错了来源——从后端 `publish/` 拷了带 `AspNetCoreModuleV2` handler、指向 `StockYard.Api.dll` 的配置，放进前端 dist。前端站点没有这个 DLL，IIS 的 ANCM 尝试加载 ASP.NET Core 应用失败，于是报 500.31。本机已装 .NET 8 运行时（`dotnet --list-runtimes` 有 8.0.8 / 8.0.28），不是运行时缺失问题。

**修复**：从 `2026-11-23-08-40-32/deploy/StockYard-IIS-发布包/01-前端-复制到IIS站点目录/web.config` 恢复正确的前端 SPA 配置（index.html 默认文档、404 回退 index.html、.json MIME），确认 dist 里再无 `AspNetCoreModuleV2` / `StockYard.Api.dll` 残留。

**校验**：dist 9.1MB；API 地址 `http://192.168.16.200:5100/api`、SignalR `.../hubs/alert` 均在 bundle 中；无旧 IP。重新部署前端站点后 500.31 应消失。

**防复发**：前端 web.config 的唯一正确来源是 `deploy/StockYard-IIS-发布包/01-前端-复制到IIS站点目录/web.config`，**永远不要**从 `publish/` 拷到前端 dist。后端 publish 自带 web.config，无需补拷。

## v1.4.3 - 2026-12-14 16:37
- Note: 双库对比数据核实与修复（计量存量快照误累加、批次号时刻不可信、偏差率前端分级）
- Previous version: v1.4.2
- Rollback: 单文件备份 *.bak_20261214；前端旧产物 dist_bak_v1.4.3_*；后端旧产物 publish_bak_v1.4.3_*

核实结论：
- meter_stock 255 条/45+堆、calib_record 233 条/45 堆，第三方每小时写入正常；stockpile.tonnage 与 calib_record 完全同步（V20261214-05）。
- compare/insight 双源核对接口正常（45 堆、225 读数、270 标定），第一路扫描与第二路计量对齐无误。

修复内容：
- 【严重】MeterStockAppService.GetEffectiveNetQtyAsync：旧逻辑只要任一条带 delta 就做"基线+增量积分"，把第三方每 5 分钟/1 小时上报的"当前净库存快照"重复累加。实测 B-09 快照 14311→13257→13847 被算成 14437（多 590t），C2-13 少算 502t。改为按秤分组判断：net_qty 随时间变化=存量快照取最新值；net_qty 恒定且有 delta=纯增量才积分（兼容旧设备）；各秤求和。修复后 45 堆中 40 正常、4 严重偏差（A-01/C2-01/C2-05/C2-13，真实差异），误报消除。
- DualSourceInsightService.ParseScanAt：第三方实际批次号 Calibration_yyyyMMddHHmmss / PileStock_yyyyMMddHHmmss 不符合约定的 SCAN 格式，导致扫描时刻不可信、逐轮核对用回退时间。改为按下划线后 14 位解析，兼容两种格式。
- MeterController.cs：清理 compare/run 注释里的误输入垃圾字符（wwww...）。
- CompareView.vue：偏差率列原来只按正负号着色（-26% 和 -0.7% 同色），改为按后端 DiffGrader 口径分级（<2% 绿 / 2-5% 黄 / >5% 红加粗），三处偏差率列统一；偏差量列保持原逻辑。
- 新增回归测试：存量快照带 delta 时取最新净库存、不重复累加。

验证：后端 Application 87/87、Domain 92/92 通过；前端 type-check 通过、Vitest 35/35 通过；前端 npm run build、后端 dotnet publish 重新生成，无旧 IP，favicon/web.config 齐全；修复算法已用真实数据回归验证。

遗留（非代码缺陷，需现场处理）：health 提示"标定定时任务最近失败"来自 scanner_calib_task 中 11 月的历史失败记录（未获取到第三方 Token），当前标定数据写入正常；每日 00:30 定时任务对比"昨天"，第三方每小时写当天数据，若需当天即时台账请手动触发 /api/meter/compare/run 或调整调度策略。

## v1.4.4 - 2026-12-14 16:50
- Note: 双库对比时基对齐（第三方 meter 存 UTC、标定存本地时刻）
- Previous version: v1.4.3
- Rollback: DualSourceInsightService.cs.bak_20261214 / DualSourceInsightServiceTests.cs.bak_20261214；前端 dist、后端 publish 见 v1.4.3 时间戳备份

背景：用户指出 meter_stock / calib_record 真实数据自 2026-12-14 起由第三方写入，之前的均为 AI 生成假数据。据此重新核实，确认真实数据时基不一致。

核实发现（实测 12-14 数据）：
- calib_record 共 225 条 = 5 批 × 45 堆，scan_no = Calibration_yyyyMMddHHmmss，时刻 12:13/13:03/14:04/15:10/16:00 为北京时间（本地）。
- meter_stock 共 225 条，reading_at 04:13~08:00 为 UTC（04:13 UTC = 12:13 北京，与首批标定吻合）；created_at 同为 UTC。
- 历史假数据：calib 仅 11/2、11/3、11/5 共 8 条；meter 仅 10/21、11/24 共 30 条；inventory_compare 4 条均为 11 月。

修复（DualSourceInsightService）：
- GetAsync 查询 meter 的窗口改传 ToUtc(start)/ToUtc(end)，修复 hours=6 时读数=0、"无有效皮带秤读数"的误判（近窗口整段落空）。
- 皮带秤读数 ReadingAt（UTC）统一转本地后，再与标定 scan_no 的本地时刻做逐轮分段比较；points 中 meter 点时刻同步转本地。修复前每段 0/N 读数、readingGap 恒为 true，段增量无法归集。
- 验证：修复后 hours=6 读数 5、状态"已核对"；逐轮核对能匹配到读数，B-09 段增量 126 正确归到 12:13~13:03 段。
- 测试：DualSourceInsightServiceTests 的读数构造改为 UTC 语义以匹配现场约定；Application 87/87、Domain 92/92 全通过。

说明：逐轮核对仍显示 readingGap=true（每段 1~2 条 vs 预期 10~13 条），这是真实数据密度不足（第三方目前每小时 1 条，非约定的每 5 分钟 1 条），属正确的健康告警，非代码缺陷。需第三方按约定频率上报以消除该告警。

前端无需改动；后端已 dotnet publish 重新生成，数据库脚本已同步到 publish/database。

## v1.4.5 - 2026-12-14 17:05
- Note: 确认时间字段口径（北京时间）、回退 v1.4.4 错误的 UTC 转换
- Previous version: v1.4.4

背景：用户询问第三方 time 字段应传北京时间还是 UTC。经核实接口代码（BuildReading: readingAt = request.ReadingAt ?? UtcNow，原样入库不转换）与真实数据口径切换，确认结论。

确认的口径：
- reading_at / stat_date / batch_no / scan_no 一律为本地北京时间（24 小时制），第三方传 16:58 就传 16:58，不减 8 小时。
- created_at 由服务端 DateTime.UtcNow 写入 UTC，仅作入库审计；reading_at 比 created_at 大 8 小时属正常。
- 数据口径切换：12-14 早批 270 条 reading_at 误传 UTC（04:13~08:49）；17:00 起 90 条已改北京时间（17:00~17:01），口径正确。

代码变更（回退 v1.4.4）：
- DualSourceInsightService 撤销 GetByPeriodAsync 的 ToUtc(start/end)、deltas 的 ReadingAtLocal/ToLocal 转换，恢复三处时间同一本地时基直接对齐。v1.4.4 认为 reading_at 是 UTC 属误判，会导致正确数据被再加 8 小时而错位。
- DualSourceInsightServiceTests 读数构造恢复本地时间语义。
- 新增 docs/第三方时间字段约定.md。

验证：Application 87/87 通过；后端已重新 publish 到 publish 目录。前端无改动，dist 仍为 v1.4.3 版本（偏差率分级着色），可直接发布。

遗留：库内 270 条旧 UTC 口径记录无法精确归入逐轮核对时段，属过渡期脏数据，可由现场决定是否 +8 小时清洗，或以 17:00 起正确数据为准。

## v1.4.6 - 2026-12-15 09:05
- Note: 新增料堆料种补录功能，解决看板/报表物料列显示 UNKNOWN
- Previous version: v1.4.5

问题：看板"物料预警"卡片大量显示 "A-06 - UNKNOWN"。核实为第三方标定写入未传 pileType，代码以 UNKNOWN 建堆；45 堆中 41 个 pile_type=UNKNOWN。料堆台账页只读、后端无更新接口，现场无法修正。

新增功能（料种补录）：
- 领域：Pile.UpdatePileType（校验非空/非 UNKNOWN，去空格，不影响吨位/体积/标定版本）。
- 应用：PileTypeUpdateService，Result 规范返回。
- API：PUT /api/stockpile/{pileNo}/pile-type，权限 Administrator,Inventory；只改 pile_type。
- 仓储修复：StockpileRepository.UpdateAsync 的 tracked 分支原本只 ApplyCalibration、不同步 PileType，导致料种更新被吞；改为同时同步 PileType。
- 前端：料堆台账"操作"列新增"改料种"按钮与补录弹窗（料种下拉可输入新值，过滤掉 UNKNOWN）；保存后刷新列表。api/pile.ts 新增 updatePileType。

验证：领域测试新增 7 例（99/99）、应用 87/87、前端 35/35、type-check 通过；端到端实测 C2-04 从 UNKNOWN 改为铁矿粉成功并回查确认，测试后已恢复原状。前端 npm run build、后端 dotnet publish 已重生成到 dist/publish，可直接发布 IIS。

说明：料种正确值需现场按实际物料补录（如铁矿粉/球团矿/返矿等）；补录后看板、报表、双库对比的"物料"列同步显示。

## v1.4.7 - 2026-12-15 09:52
- Note: 全部系统生成时间字段统一为北京时间(UTC+8)，历史库同步转换
- Previous version: v1.4.6

问题：系统生成的审计/动作时间(CreatedAt/UpdatedAt/LastLoginAt 等)此前用 DateTime.UtcNow 落库，前端直接格式化，显示比北京时间早 8 小时（如本机 09:37，库内 01:36）。第三方传入的业务时间(reading_at 等)已是北京时间，两类混杂。

代码改动（UtcNow -> Now，去 ToUniversalTime）：
- 实体：SysUser.CreatedAt、Pile.UpdatedAt。
- 落库字段服务：CalibrationAppService、CalibrationAnomalyService、CompareAppService(HandledAt)、MeterStockAppService(CreatedAt)、MixCheckAppService、ParamTemplateAppService、PileAdviceService(DecidedAt)、TuningRecordService、ScannerCalibrationService(任务各时间)、WorkOrderAppService、仓储 CompareRepository/WorkOrderRepository 兜底。
- GeneratedAt(DB 响应)：CompareAnalytics/ReportTrend/ReportValidation。
- 查询窗口：DeviceHealth/MaterialAlert/MaterialForecast/SmartAdvice/Workbench/MixCheckReport/DualSourceInsight/ReportAppService/ReportTrend —— 由 UTC 窗口改为本地日窗口，去掉 ToUniversalTime 换算。
- 版本号：CalibrationVersion.Generate/EnsureAtLeast 去掉 ToUniversalTime，日期前缀按本地日。
- 保留 UTC（协议/安全，不改）：JWT expires/notBefore、OPC UA Timestamp、第三方 Token 过期计算、开发种子数据。

历史数据转换：
- 新增 database/20261215_localtime_convert.sql（幂等，_migration_log 标记）与 20261215_localtime_rollback.sql（回滚 -8h）。
- 转换前原值备份：database/backups/time_original_20261215.sql。
- 已执行：14 张表系统时间字段全部 +8h；第三方字段(reading_at/stat_date/source_updated_at/plan_date)未动；locked_until 未动(动态计算无意义)。验证 calib_record.created_at 01:36->09:36、last_login_at->09:48，与本机北京时间一致。

验证：后端 Domain 99/99、Application 87/87 全通过；端到端新代码登录写入 last_login_at 与本机北京时间一致(09:52)。前端无源码改动，dist(v1.4.6)有效。后端已重新 publish 到 publish 目录。

说明：这是应用级时间口径变更(服务器时区 UTC+8，DateTime.Now 即北京时间)。若现场服务器时区变更需重新评估。
## v1.4.8 - 2026-12-16 09:00
- Note: 修复CSV导出列错位、SignalR空预警不清空、路由角色守卫、时间口径文档同步
- Previous version: v1.4.7
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.4.7-20261216_090029
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容（对照开发文档《任务表剩余可实现功能补全说明》《时间字段口径说明》与源码逐项核对后）：

1. 【真实 Bug】日报导出 CSV 列错位：`DailyReportView.vue` 的 relatedOrderNos 由后端用 ", " 连接多个作业单号，
   原 exportCsv 直接 `.join(',')` 未转义，含多个单号时一列被拆成多列，Excel 对不上账。
   新增通用 `csvCell()`（RFC 4180：含逗号/引号/换行整体加引号、内部引号翻倍、空值空串），
   exportCsv 逐格转义。新增 2 个单测，前端 41/41 通过。
2. 【真实 Bug】SignalR 空预警不清空：`DashboardView.vue` 的实时回调要求 `list.length > 0` 才接收，
   后端推的是整份预警列表、全部消除时推空数组，导致最后一条预警清掉后红色卡片仍挂着，
   要等 60 秒轮询才刷新。改为 `Array.isArray(list)` 即接收（含空数组），实时通道恢复即时清空。
3. 【体验/一致性】路由级角色守卫：`router/index.ts` 的 beforeEach 此前只校验登录态，未校验 meta.roles，
   菜单隐藏的页面手输网址仍可进入，403 页成了死代码。抽出 `isRoleAllowed()` 供菜单与路由共用同一口径，
   角色不符跳 /403。用户角色为空时放行（容错，缓存未就绪不锁死；写权限仍由后端 [Authorize] 兜底）。
   新增 4 个单测覆盖判定口径，menu-groups.spec 10/10。
4. 【文档】`docs/第三方时间字段约定.md` 原写 created_at=DateTime.UtcNow、比 reading_at 小 8 小时属正常，
   与 v1.4.7（系统时间全面改北京时间 + 历史库 +8h）矛盾，会误导第三方排障。已改为北京时间口径，
   并保留"历史数据曾差 8 小时"的说明供读懂旧数据。
5. 【清理】测试文件一处重复 using 删除，后端 Release 编译 0 错误 0 警告。

改动范围：前端 5 个文件（format.ts、format.spec.ts、DailyReportView.vue、DashboardView.vue、router/index.ts、
config/menu.ts、menu-groups.spec.ts 共 7 个）、文档 1 个、测试 1 个；后端生产代码未改，DLL 与 v1.4.7 一致。

验证：后端 dotnet test 186/186（Domain 99 + Application 87）；前端 vue-tsc 通过、Vitest 41/41、
npm run build 成功。前端 dist 已恢复正确 SPA web.config（非后端版），接口 IP 192.168.16.200:5100 校验无旧 IP。
发布包：release/StockYard-IIS-v1.4.8-20261216（含前端、后端、database 脚本、部署说明）。
## v1.5.0 - 2026-12-23 10:40
- Note: 新增修改密码前端入口与创建账号前后端功能，角色限定1/2/3/4
- Previous version: v1.4.8
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.4.8-20261223_104017
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.
## v1.5.1 - 2026-12-23 10:46
- Note: 改密与创建账号统一限定role 1-4(操作员权限)，排除管理员与第三方
- Previous version: v1.5.0
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.0-20261223_104556
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：
1. 账号核实：当前库 u1001（调度员张三，role=1）与 u1004（报表员赵六，role=4）密码均为 `Stock@2026`，
   已用现场接口登录验证（种子初始密码，尚未改密）。
2. 默认「操作员」权限口径确认：仅岗位 1、2、3、4（Scheduler/Inventory/Operator/Reporter）拥有，
   修改本人密码与创建岗位账号两项都只对这些岗位开放；管理员（9）与第三方账号（10/11）不可用。
3. 后端：
   - `ApiRoles.OperatorPermission`（= "Scheduler,Inventory,Operator,Reporter"），`AccountManagement` 与之一致；
   - `/api/auth/change-password` 与 `/api/auth/create-account` 均加 `[Authorize(Roles = ApiRoles.OperatorPermission)]`；
   - `AuthAppService.ChangePasswordAsync` 增加服务层 `IsOperatorPermission` 兜底校验，非 1~4 返回 Forbidden(10006)；
   - `ReadOnlyAccountGuardMiddleware` 移除只读账号改密例外，口径统一；
   - 新增 7 个单元测试（岗位 1~4 放行、管理员/第三方拒绝）。
4. 前端：
   - `utils/auth.ts` 新增 `OPERATOR_PERMISSION_NAME`（操作员）、`OPERATOR_PERMISSION_ROLES` 与 `hasOperatorPermission()`；
   - `DefaultLayout.vue` 的用户下拉菜单按该权限同时控制「修改密码」「创建账号」入口，并展示「权限：操作员」，
     命令处理再加一道拦截；创建账号弹窗岗位下拉仍限定 1~4；
   - 新增 3 个单元测试覆盖权限名称、岗位范围与排除角色。

验证：后端 dotnet test 204/204（Domain 99 + Application 105），Release 编译 0 错误；
前端 vue-tsc 通过、Vitest 44/44、npm run build 成功。
临时端口端到端实测：u1001/u1004 通过角色校验并进入业务校验（原密码错误 / 岗位仅 1~4）；
admin 调改密与创建账号均返回 HTTP 403（10006）。未改动现场库任何密码。
发布包：release/StockYard-IIS-v1.5.1-20261223（前端 dist 已恢复 SPA web.config，后端 publish 完整）。
## v1.5.2 - 2026-12-23 10:52
- Note: 新增管理员强制重置其他用户密码功能，排除api_partner
- Previous version: v1.5.1
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.1-20261223_105205
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：
1. 需求：管理员可强制变更其他用户密码，排除 api_partner；与既有「操作员」权限（改密/创建账号，仅岗位 1~4）并存且互斥。
2. 后端：
   - 新增 `AdminResetPasswordRequestDto` 与 `ApiRoles.SystemAdmin`；
   - `GET /api/auth/manageable-users`（管理员专属）：返回可重置用户列表，排除 api_partner 及第三方角色(10/11)；
   - `POST /api/auth/admin-reset-password`（管理员专属）：无需原密码，拒绝 api_partner / 第三方账号 / 自己 / 非管理员，
     新密码 6~64 位，走 SysUser.ChangePassword 清失败计数与锁定，BCrypt 哈希落库，日志不记明文；
   - `AuthAppService.CanAdminResetPassword` / `GetManageableUsersAsync` / `AdminResetPasswordAsync`，新增 7 个单测。
   - 修复测试替身 InMemoryUserRepository.AddAsync 不分配主键的问题（此前所有用户 Id 均为 0，按 Id 比对会误判）。
3. 前端：
   - `api/auth.ts` 新增 `getManageableUsers`、`adminResetPassword`；
   - `utils/auth.ts` 新增 `isSystemAdmin`；
   - `DefaultLayout.vue` 用户菜单管理员新增「重置用户密码」，弹窗含可筛选用户下拉、新密码与确认密码，
     提示 api_partner 与第三方账号不可重置；命令处理二次校验。新增 1 个单测。

验证：后端 dotnet test 211/211（Domain 99 + Application 112），Release 编译 0 错误；
前端 vue-tsc 通过、Vitest 45/45、生产构建通过。
临时端口端到端实测：管理员可列出 5 个内部账号（不含 api_partner）；非管理员调两个新接口均 403；
管理员重置自己返回 400；对临时测试账号强制重置后新密码可登录、旧密码失效，测试账号已清理。
发布包：release/StockYard-IIS-v1.5.2-20261223。
## v1.5.3 - 2026-12-23 11:05
- Note: 管理员可改自己密码，统一账号密码管理弹窗(下拉选账号带出用户名)
- Previous version: v1.5.2
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.2-20261223_110532
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容：
1. 后端：`AuthAppService.AdminResetPasswordAsync` 移除"不能重置自己密码"的限制，管理员可通过同一接口
   修改自己或重置其他内部用户密码；api_partner 及第三方角色（10/11）仍禁止。
   更新 1 个单测为「管理员修改自己密码_新密码可登录旧密码失效」，保留过短/目标不存在拒绝用例。
2. 前端：`DefaultLayout.vue` 管理员菜单改为「账号密码管理」，弹窗改为统一表单：
   - 下拉框默认选中当前管理员账号，可切换到其他内部账号（不含 api_partner 与第三方账号）；
   - 只读「用户名」输入自动带出所选账号用户名，并显示姓名/岗位及「当前账号」标记；
   - 输入新密码 + 确认密码直接变更；若改的是自己，成功后自动退出并要求用新密码重新登录。
3. 岗位 1~4 的「操作员」权限（改自己密码需原密码、创建账号）保持不变。

验证：后端 dotnet test 212/212（Domain 99 + Application 113），Release 编译 0 错误；
前端 vue-tsc 通过、Vitest 45/45、生产构建通过。
临时端口端到端实测：管理员列表含 admin/u1001~u1004（不含 api_partner）；
管理员改自己密码后新密码可登录旧密码失效，并已恢复原密码；u1001 调两个新接口均 403。
发布包：release/StockYard-IIS-v1.5.3-20261223。
## v1.5.4 - 2026-12-23 11:12
- Note: 管理员变更其他用户密码前增加二次确认
- Previous version: v1.5.3
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.3-20261223_111238
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容（仅前端，后端业务代码未改）：
1. `DefaultLayout.vue` 的 `onAdminResetPassword` 在提交前增加 `ElMessageBox.confirm` 二次确认：
   - 改他人密码：标题「确认变更他人密码」，文案带出目标账号、姓名、岗位，并提示"无需原密码、旧密码立即失效、请确认已通知本人"；
   - 改自己密码：标题「确认修改本人密码」，文案提示变更后需重新登录；
   - 取消确认则保持弹窗和输入不变，方便核对账号后再提交。
2. `utils/auth.ts` 新增纯函数 `buildPasswordChangeConfirm`，新增 2 个单测覆盖两种文案。

验证：后端 dotnet test 212/212；前端 vue-tsc 通过、Vitest 47/47、生产构建通过。
发布包：release/StockYard-IIS-v1.5.4-20261223（后端 DLL 与 v1.5.3 一致）。
## v1.5.5 - 2026-12-23 11:18
- Note: 确认框统一增加撤回按钮，全用户改密端到端验证
- Previous version: v1.5.4
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.4-20261223_111826
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容（仅前端，后端业务代码未改）：
1. `utils/auth.ts` 新增 `PASSWORD_CHANGE_CONFIRM_BUTTONS`（确认变更 / 撤回）；
   `DefaultLayout.vue` 改自己密码与改他人密码的确认框统一提供「撤回」按钮，
   开启 `distinguishCancelAndClose`，点撤回或关闭确认框均不提交、保留弹窗输入，并提示「已撤回，密码未变更」。
2. 新增 1 个单测覆盖按钮文案。

全用户改密端到端实测（临时端口 + 真实 MySQL，测试后已按原哈希精确恢复全部 6 个账号）：
- u1001~u1004 各自「修改密码」：新旧密码校验、旧密码失效、改回后登录正常，全通过；
- admin 通过「账号密码管理」改自己密码：新密码可登录、旧密码失效、恢复后登录正常，通过；
- admin 逐个变更 u1001/u1002/u1003/u1004 密码：新密码可登录、旧密码失效、恢复后登录正常，全通过；
- 可管理用户列表为 admin/u1001~u1004，不含 api_partner；admin 重置 api_partner 返回 code=10006
  「api_partner 及第三方账号密码由第三方系统维护，不允许重置」，api_partner 哈希未变；
- u1001/u1004 调管理员两接口均 403；最终 6 个账号哈希与测试前完全一致，5 个内部账号均可用 Stock@2026 登录。

验证：后端 dotnet test 212/212；前端 vue-tsc 通过、Vitest 48/48、生产构建通过。
发布包：release/StockYard-IIS-v1.5.5-20261223。
## v1.5.6 - 2026-12-23 11:30
- Note: 创建账号改为仅管理员可用(排除api_partner)，岗位1-4仅可改本人密码
- Previous version: v1.5.5
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.5-20261223_113015
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.

落地内容（前后端均改）：
1. 权限口径调整：
   - 仅管理员（role=9）可创建账号，岗位 1~4 只能修改本人密码，不再有创建账号入口与权限；
   - 管理员可创建 1~4 岗位账号，禁止创建 api_partner 及管理员/第三方账号；
   - 管理员「账号密码管理」（改自己 + 改其他内部账号，排除 api_partner）保持不变。
2. 后端：
   - `ApiRoles.AccountManagement` 改为 `SystemAdmin`；`CreateAccount` 用 `[Authorize(Roles = ApiRoles.AccountManagement)]`；
   - `AuthAppService.CreateAccountAsync` 增加 `adminUserId` 参数与服务层管理员校验，禁止创建 `api_partner` 账号名；
   - 新增 7 个单测（管理员建 1~4 岗位、非岗位拒绝、非管理员拒绝、api_partner 拒绝等）。
3. 前端：
   - `DefaultLayout.vue`「创建账号」仅管理员可见，岗位 1~4 仅保留「修改密码」；
   - 命令处理增加管理员校验；更新权限注释与测试断言。

验证：后端 dotnet test 218/218（Domain 99 + Application 119），Release 编译 0 错误；
前端 vue-tsc 通过、Vitest 48/48、生产构建通过。
临时端口端到端实测：u1001~u1004 调 create-account 均 403；admin 创建 api_partner 被拒（10006）；
admin 创建 1~4 岗位账号成功且可登录、可再重置密码；岗位 1~4 改本人密码仍正常；测试账号已清理。
发布包：release/StockYard-IIS-v1.5.6-20261223。
## v1.5.7 - 2026-12-24 10:01
- Note: 移除扫描仪定时标定后台服务及第三方 Token 对接代码
- Previous version: v1.5.6
- Rollback snapshot: C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\snapshots\rollback-v1.5.6-20261224_100142
- Restore: copy files from the snapshot back to the project root, then rebuild front end and back end.
