# Keywing 实施任务清单

- 对应方案：`docs/design.md` v3.8
- 状态图例：`- [ ]` 未完成；`- [x]` 已完成（验收已通过）
- 完成定义：每个任务的「验收」必须在当前源码上真实通过，并保留命令输出或实测数据；缺数据、未执行、跳过项不算完成。
- 自动勾选（每完成一项立即标记）：完成任务后运行 `dotnet run scripts/TaskList.cs -- done <任务ID>`。脚本会把本条目的 `[ ]` 改为 `[x]`、写入 `（完成 YYYY-MM-DD）`，并刷新下方进度表；禁止只提交实现而不更新本清单。
- 撤销勾选：`dotnet run scripts/TaskList.cs -- undone <任务ID>`；收尾前运行 `dotnet run scripts/TaskList.cs -- verify`（校验编号唯一、格式正确、进度表与条目一致）。
- 手动兜底：直接编辑本文件把 `[ ]` 改为 `[x]` 并追加 `（完成 YYYY-MM-DD）`，再运行 `verify`。
- 阶段顺序：按 M0 → M1 → M2 → M3 → M4 → M5 推进；M0 与 M4 的质量门禁未通过不得进入下一阶段（见 `docs/design.md` 3.14、16.1）。

<!-- progress:start -->
进度：0/85（0%）

| 分组 | 已完成 | 总数 |
|---|---|---|
| M0 | 0 | 18 |
| M1 | 0 | 14 |
| M2 | 0 | 12 |
| M3 | 0 | 9 |
| M4 | 0 | 15 |
| M5 | 0 | 12 |
| X | 0 | 5 |
<!-- progress:end -->

## M0：基础骨架、最小网关与 AwAUI 三页探针门禁

- [ ] **M0-01** 仓库与解决方案骨架 — 交付：`Keywing.slnx`、`Directory.Build.props`、`Directory.Packages.props`、`src/Keywing.Core`、`src/Keywing.Contracts`、`src/Keywing.Server`、`src/Keywing.Desktop`、`src/Keywing.Desktop.Core`、`tests/*`、`benchmarks/Keywing.Benchmarks`（按 `docs/design.md` 第 14 章）；验收：`dotnet build -c Release` 通过，项目引用方向符合 4.2 依赖规则。
- [ ] **M0-02** 构建属性与依赖锁定 — 交付：`net11.0`、`PublishAot`、`IsAotCompatible`、`EnableAotAnalyzer`、`EnableTrimAnalyzer`、`VerifyReferenceAotCompatibility`、`TreatWarningsAsErrors`、`InvariantGlobalization=true`、`RestorePackagesWithLockFile`、`Deterministic`、`ContinuousIntegrationBuild` 落盘，精确锁定 AwAUI 0.4.2、`System.CommandLine` 3.0.1、`ZstdSharp.Port` 0.9.1、`TUnit` 1.96.0、`BenchmarkDotNet` 0.15.8；验收：`dotnet restore --locked-mode` 通过，生成 lock 文件。
- [ ] **M0-03** CI 最小流水线（Linux） — 交付：GitHub Actions workflow 执行 restore（locked）、build、TUnit 测试、`keywing` AOT 发布与 IL 警告门禁；验收：CI 全绿，发布日志中 IL2xxx/IL3xxx/IL3058 为 0。
- [ ] **M0-04** IR 定义（5.1） — 交付：`Keywing.Core/Protocol/Ir.cs`：`ProtocolKind`、`Request`、`Message`、`Part`、`Event`、`Usage`；大字段使用 `ReadOnlyMemory<byte>`，不使用 `JsonElement`；验收：IR 单元测试通过，无反射依赖。
- [ ] **M0-05** 顶层 JSON 扫描与模型名替换（3.2、5.4） — 交付：`JsonScan.cs`：`Utf8JsonReader` 顶层读取 `model`/`stream`、原地替换模型名、重复键 last-wins（`model` 大小写不敏感）；验收：转义、重复键、嵌套同名字段、1MB 请求体扫描基准通过。
- [ ] **M0-06** SSE 与流式事件基础（5.6） — 交付：`Sse.cs`：接入 `System.Net.ServerSentEvents.SseParser`，事件分类（start/text/think/tool/usage/error/stop）、分块边界、注释、`ping`、`[DONE]`；验收：分块与边界单元测试全绿。
- [ ] **M0-07** Anthropic codec（5.2、5.3） — 交付：`AnthropicCodec.cs`：`/v1/messages` 请求/响应与流式事件、usage 放置与 `null` 归一；验收：与 golden 夹具一致。
- [ ] **M0-08** Chat codec（5.2、5.3） — 交付：`ChatCodec.cs`：`/v1/chat/completions` 请求/响应、流式 `[DONE]`、工具调用；验收：与 golden 夹具一致。
- [ ] **M0-09** 同协议直通快路径（5.4） — 交付：原始字节直写、SSE 事件边界扫描用于提交判定；验收：同协议往返不丢未知字段，0.94MB 请求体顶层扫描耗时入基准报告。
- [ ] **M0-10** 模型名解析与别名（5.5） — 交付：`ModelNames.cs`：`provider/model`、`group/`、别名、`[1m]`、`:effort`、虚线/点号 Claude id、`anthropic/` 前缀；验收：解析表全部单元测试通过。
- [ ] **M0-11** 配置存储与校验（8.2 最小集） — 交付：`ConfigStore.cs`、`ConfigValidator.cs`：`config.json` 原子写（0600）、版本字段、供应商（协议/baseUrl/apiKey/模型）、路由组与别名最小结构、损坏文件报错与 `.bak`；验收：读写、权限、损坏恢复测试通过。
- [ ] **M0-12** Kestrel 接入与最小端点（5.18） — 交付：`Program.cs` 使用 `CreateSlimBuilder`；端点 `/v1/messages`、`/v1/chat/completions`、`/v1/models`（OpenAI 形态）、`/healthz`；STJ 源生成 `JsonSerializerContext` 挂载 `ConfigureHttpJsonOptions`；验收：AOT 发布后端点冒烟通过。
- [ ] **M0-13** 入站路由表与请求解码（5.18） — 交付：`RouteTable.cs`、`RequestDecoding.cs`：裸别名、`/responses/compact` 占位、尾部斜杠、`?beta=true`、`/v1/models/{id...}`、路径穿越拒绝；gzip/x-gzip/zstd 解压、`maxBodyBytes` 上限、Content-Type、60s 读空闲；验收：路由与编码测试全绿。
- [ ] **M0-14** 请求归一与 baseUrl 归一（5.17、5.18） — 交付：非法 UTF-8/孤立代理项替换 U+FFFD、顶层重复键归一；Anthropic 去尾部 `/v1`、Chat/Responses 版本前缀、GLM `/api/paas/v4` 保留、Gemini 纯 host 补 `/v1beta`、端点后缀剥离；验收：归一表与 baseUrl 测试通过。
- [ ] **M0-15** CLI 骨架（9.3） — 交付：`System.CommandLine` 3.0.1 根命令与 `serve`/`status`/`provider`/`route`/`usage`/`models`/`reload`/`ui`/`version`/`doctor` 子命令骨架（核心 `Option<T>` + 显式 `SetAction`）；业务退出码 0–4；`--detach`；验收：AOT 发布后 `--help` 与子命令冒烟通过。
- [ ] **M0-16** TUnit 测试基线与 golden 框架（15.1、15.2） — 交付：四个测试工程接入 TUnit 1.96.0，golden 夹具与对比器、自研确定性生成器（固定种子）；`PublishAot=true` 测试二进制可运行；验收：核心测试在 AOT 测试二进制下通过，IL 警告为 0。
- [ ] **M0-17** AwAUI 0.4.2 三页探针（3.14） — 交付：`Keywing.Desktop` 最小壳与模型目录、用量图表、调试台三页，直连真实控制 API；软件/GPU 两条路径、Mica/MicaAlt/Acrylic、Snap Layouts、zh-CN/en、中文 IME；`AwAUI.Headless` 测试；验收：三页探针未内嵌网关构建 AOT 单文件 ≤30MB、空闲 RSS ≤50MB、100 次启动无崩溃、AOT 0 警告（IL2xxx/IL3xxx/IL3058）、Windows 11 三材质与 Snap Layouts 正常、中文 IME 与 Narrator/Orca 核对通过。
- [ ] **M0-18** M0 验收与记录 — 交付：Claude Code → 网关 → Anthropic 兼容上游、Codex → OpenAI 兼容上游、OpenCode（gzip）三条冒烟脚本与结果；`keywing` AOT 单文件体积/冷启动/空闲 RSS 实测；探针门禁数据回填 `docs/design.md` 附录 A；验收：M0 里程碑验收项全部满足，未通过项留阻塞记录。

## M1：四协议完备与跨协议转换

- [ ] **M1-01** Responses codec（5.2、5.3） — 交付：`ResponsesCodec.cs`：`/v1/responses` 请求/响应、流式事件、`previous_response_id` 字段与 `store`/`include` 透传；验收：golden 夹具一致。
- [ ] **M1-02** Gemini codec（5.2、5.3） — 交付：`GeminiCodec.cs`：`/v1beta/models/{model}:generateContent` 与 `:streamGenerateContent?alt=sse`、函数调用、`thoughtSignature`；验收：golden 夹具一致。
- [ ] **M1-03** 跨协议转换与 12 协议对矩阵（5.3、5.16、5.19） — 交付：四协议经 IR 双向转换、跨协议流式事件映射、事件/block/item 配对顺序约束；验收：12 个有向协议对的文本、流式、工具、思考、图片、usage 场景 golden 全绿。
- [ ] **M1-04** 工具调用与自定义工具（5.8） — 交付：并行工具调用、流式参数增量、工具结果、Responses/Chat 自定义（freeform）工具及 `custom_tool_call(_output)` 历史与 `custom_tool_call_input.delta/.done`；验收：工具配对与跨协议工具 golden 通过。
- [ ] **M1-05** 思考/推理与签名（5.7） — 交付：thinking/reasoning part、签名回传、空回复判定（只有思考算空回复）与 `max_tokens` 放宽一次；验收：思考与拒绝场景 golden 通过。
- [ ] **M1-06** 图像与文件（5.9） — 交付：图片 base64/URL、PDF/文件 part、不支持时按 5.20 处理；验收：图片/文件 golden 通过。
- [ ] **M1-07** 停止原因与字段支持边界（5.20） — 交付：`StopReasons.cs` 全表映射、`n>1`/`background` 等语义字段 400、`logprobs` 丢弃并 warn；验收：停止原因与字段边界测试全绿。
- [ ] **M1-08** 错误模型与错误码映射（5.11） — 交付：四协议错误格式化、401/403/413/429/529 映射、Responses code 映射、`context_length_exceeded`、`request_too_large`、未知模型 404 + 近似建议；验收：错误 golden 全绿。
- [ ] **M1-09** Responses 状态与 WebSocket 行为（5.12） — 交付：`ResponseHistory.cs` 内存历史（6h TTL、256MB LRU）、`previous_response_id` 展开与 `previous_response_not_found`、`/v1/responses` 的 WebSocket 升级返回 426、GET 返回 405；验收：状态与 WebSocket 行为测试通过。
- [ ] **M1-10** 模型列表与 Claude Code 发现（5.13? 5.14） — 交付：Anthropic 形态 `/v1/models` 元数据（`context_window`/`max_output_tokens` 等）、Claude Code 发现过滤与 `anthropic/magpie-<n>` 别名、`/v1beta/models`、多段 `/v1/models/{id...}`；验收：模型列表两种形态 golden 通过。
- [ ] **M1-11** `count_tokens`（5.13） — 交付：`CountTokensEndpoint.cs`：Anthropic `/v1/messages/count_tokens`、Gemini `:countTokens`，上游支持则转发否则估算；验收：转发/估算测试通过。
- [ ] **M1-12** Gemini 路径模型与调用顺序（5.16） — 交付：路径内模型名解析、并行 functionCall 顺序、`partialArgs`/`willContinue`、`ping` 事件合成/透传；验收：Gemini 专项 golden 通过。
- [ ] **M1-13** 请求头、鉴权、baseUrl 与内置预设（5.17、附录 F） — 交付：`headers`、`extraBody`（只补缺不覆盖）、`clientKeys` 透传/替换规则、供应商预设表与 baseUrl 归一；验收：请求头与预设测试全绿。
- [ ] **M1-14** M1 验收：协议对全量与真实供应商回归（15.2、15.4） — 交付：12 协议对 golden 全量、DeepSeek/Kimi/GLM/Anthropic/OpenAI/Gemini 至少各一真实回归、Claude Code 发现与 `[1m]`、Codex compact/custom 工具冒烟；验收：全部通过并记录结果。

## M2：路由、故障转移与性能

- [ ] **M2-01** 上游客户端（7.1–7.4） — 交付：`UpstreamClient.cs`：每供应商 `SocketsHttpHandler`、`ResponseHeadersRead`、连接池/超时、不发送 `Accept-Encoding`、读侧 gzip 兜底解压；验收：上游客户端单测与真实请求冒烟通过。
- [ ] **M2-02** 候选模型与路由配置（6.1） — 交付：候选解析、权重、最大并发、上下文窗口、休息状态字段；验收：候选解析测试通过。
- [ ] **M2-03** 路由策略与会话粘性（6.2、6.3） — 交付：`ordered`/`round-robin`/`least-used`/`weighted` + `sticky`；会话键提取（`x-claude-code-session-id` 等）、TTL 24h、LRU 10,000；验收：策略与粘性测试通过。
- [ ] **M2-04** 故障分类表 v1（6.4） — 交付：`FaultClassifier.cs`：24 条故障规则（TCP/429/402/401 阶梯/403/400/404/5xx/流内错误/安全拒绝/空回复/413/上下文超限/`X-Should-Retry`/截断流等）；验收：每条规则正反例测试通过。
- [ ] **M2-05** 休息状态机与 401 阶梯（6.5） — 交付：`RestState.cs`：阶梯休息、到期恢复、重启恢复、编辑 Key 清零、401 认证阶梯至 24h；验收：休息状态测试与重启恢复测试通过。
- [ ] **M2-06** holdWriter 状态机（6.6） — 交付：`HoldWriter.cs`：首内容前缓冲、思考事件继续持有、提交后透传、首内容前错误换候选、8MB hold 上限强制提交；验收：状态机单测与注入测试通过。
- [ ] **M2-07** 重试与幂等（6.7） — 交付：`retryCount`/`retryCodes`/`passCodes`、`retry_after` 上限、协议自适应重试一次、`ambiguousRetry` 记录；验收：重试规则与幂等测试通过。
- [ ] **M2-08** 上下文窗口、能力过滤与协议自适应（6.8） — 交付：窗口检查跳过过小候选、模型能力过滤、Chat↔Responses 自适应与 `protocolMemo`；验收：窗口与能力过滤测试通过。
- [ ] **M2-09** 并发、排队、限流与超时（6.9、6.10） — 交付：全局 64 并发、每 Key 8 在途、查询 RPM、10s 有界队列等待、超时分层（连接 10s、响应头 600s、流空闲 90s 等）；验收：并发与超时测试通过。
- [ ] **M2-10** 流式背压与内存上限（7.3、12.2） — 交付：单事件 64MB、累计 64MB/256MB/1GB 上限、慢客户端背压、取消传播；验收：上限触发写 error 且不再增长内存。
- [ ] **M2-11** 混沌注入测试（15.3） — 交付：假上游注入 15.3 表全部故障场景；验收：客户端只见获胜者、`usage.jsonl` 记录 failovers、休息状态正确、无重复内容。
- [ ] **M2-12** 性能验证（12.1、12.4、15.6） — 交付：回环延迟、16/64 并发吞吐、100 并发流 RSS、分配预算；验收：吞吐 ≥5,000 req/s、附加延迟 p50 <0.5ms、空闲 RSS <30MB，相对基线回归 >20% 失败。

## M3：用量、控制 API 与 CLI

- [ ] **M3-01** `usage.jsonl` 写入与轮转（8.3、8.5） — 交付：每请求一行、字段完整（请求 ID、模型、供应商、token、成本、延迟、失败转移、状态）、5×50MB 轮转、崩溃安全追加；验收：重启恢复与轮转测试通过。
- [ ] **M3-02** 用量聚合与成本（8.3） — 交付：`UsageLog.cs` 内存索引聚合、按时间/供应商/模型查询与分页、`catalog.json` 单价与用户覆盖、`costUsd` 计算；验收：聚合与成本测试通过。
- [ ] **M3-03** 状态文件与单实例（8.4、8.5、9.4） — 交付：`state.json`、`runtime.json`、端口占用检测、单实例锁、原子写与权限；验收：崩溃恢复与重复启动测试通过。
- [ ] **M3-04** 控制 API（9.1） — 交付：`ControlEndpoints.cs`：`/api/status`、providers/routes/usage/config 的查询/修改、`/api/token/rotate`；验收：控制 API 集成测试通过。
- [ ] **M3-05** 控制面鉴权与浏览器防护（9.2、11.2） — 交付：`control.token` 32 字节随机（0600）、Bearer 校验、`X-Keywing-Request-Id`；拒绝带 `Origin`/`Sec-Fetch-*`、校验 `Host` 为 loopback；客户端 Key `kw-` 哈希（SHA-256）与常时比较；验收：安全测试全绿。
- [ ] **M3-06** CLI 完整子命令（9.3） — 交付：`provider add|list|remove|test|reset`、`route list|set`、`usage`、`models`、`reload`、`status`、`doctor` 全部实现与退出码；验收：CLI 冒烟与 AOT 发布验证通过。
- [ ] **M3-07** 日志与可观测性（11.4、13） — 交付：`keywing.log` JSON lines、`LoggerMessage` 源生成、字段白名单与脱敏（Authorization/x-api-key/`?key=`/Cookie）、请求 ID UUIDv7 贯穿；验收：日志无密钥、可查询、热路径零装箱。
- [ ] **M3-08** 存储与状态测试（8.5、15.7） — 交付：配置损坏/缺失/权限错误、`state.json` 崩溃恢复、`usage.jsonl` 损坏行跳过、端口占用路径；验收：错误路径测试全绿。
- [ ] **M3-09** M3 验收 — 交付：每请求可查、重启恢复、日志无密钥、控制 API 鉴权测试全绿；验收：里程碑验收项全部满足。

## M4：桌面端全量实现与 all-in-one 发布

- [ ] **M4-01** Desktop.Core 控制客户端与偏好 — 交付：`ControlClient`（token、healthz、providers/routes/usage/config、401 重读 token 重试一次）、展示模型、`Preferences`（主题/材质/渲染模式/语言/导航折叠）；验收：单元测试通过。
- [ ] **M4-02** 桌面壳层 — 交付：`Shell.awaui`：标题栏、侧导航（可折叠）、状态栏、命令面板、浅/深色、Mica/MicaAlt/Acrylic 三材质与 Snap Layouts；验收：Headless 交互测试与三材质切换通过。
- [ ] **M4-03** Providers 页面与对话框 — 交付：卡片列表（状态点、休息倒计时、Key 数、模型数）、添加/编辑（9 预设 + 自定义）、测试连接、重置休息、Key 删除与模型同步；验收：页面状态与对话框流程 Headless 测试通过。
- [ ] **M4-04** Routing 页面与对话框 — 交付：路由组列表、成员拖拽排序、策略下拉、粘性开关、模型别名、解析测试、故障规则弹窗、失效候选展示；验收：路由编辑与解析测试通过。
- [ ] **M4-05** Models 页面 — 交付：统一模型目录（供应商/路由组/别名）、能力与供应商筛选、`/v1/models` 两种形态预览；验收：筛选与预览测试通过。
- [ ] **M4-06** Usage 页面 — 交付：日期范围、汇总卡片、柱状图/折线图、用量热力图、按供应商成本与按模型排行、最近请求分页与详情、CSV/JSON 导出；验收：动态数据、导出与分页测试通过。
- [ ] **M4-07** Quickstart 与 Lab 页面 — 交付：3 步接入引导、环境变量/配置文件片段、测试请求；四协议请求构造、流式输出、SSE/请求 JSON/响应头视图、11 种故障场景注入、Token 预估、Responses `previous_response_id`/`store`；验收：交互测试通过。
- [ ] **M4-08** Settings 页面 — 交付：监听地址、日志级别、渲染模式（Linux）、并发与队列（maxStreams/queueWait/keyRpm/totalTimeout）、隐私与日志、开机启动、语言、主题与材质、导入导出、日志搜索、诊断、更新检查、CLI/API 参考、关于/版本；验收：设置持久化与生效测试通过。
- [ ] **M4-09** 双进程生命周期 — 交付：`GatewayProcess.cs`：`runtime.json`、`/api/status` 附着/健康检查、spawn `keywing serve --detach`、≤5s 轮询、版本握手、崩溃显示与重启按钮、退出菜单、`--embedded` 同进程、`UseSingleInstance`；验收：附着/首次启动/崩溃重启/`--embedded` 测试通过。
- [ ] **M4-10** 内嵌网关载荷（payload trailer，10.3） — 交付：`EmbeddedKeywing.cs` 与打包脚本：Brotli 压缩 `keywing`、256 字节尾部清单（magic `KYWG`、版本、偏移、长度、SHA-256）、`Environment.ProcessPath` + `FileStream` 读取、缓存目录（0700、tmp+rename、0755）、符号链接拒绝、旧版本清理、哈希命中不重复解压；验收：缺失/哈希不符/命中三种路径测试通过，无 `ManifestResource`/`ResourceManager` 依赖。
- [ ] **M4-11** 平台服务与托盘（10.4） — 交付：`Platform.*` 统一调用（Tray/Files/Dialogs/Launcher/Clipboard/Notifications/Preferences/HotKeys，全部 `IsSupported` 判断）；Windows/macOS 托盘（打开控制台/状态/退出），Linux 默认不做常驻托盘并保留实验开关；验收：三平台真机冒烟通过。
- [ ] **M4-12** 可访问性、本地化与 IME（10.5） — 交付：键盘导航与焦点顺序、ARIA role/`aria-live`/焦点恢复、`FluentThemeVariant` 浅/深/高对比度与 `forced-colors`；zh-CN/en 资源表（源生成 JSON + 静态访问器）与显式日期/数字模式；中文 IME 与混排；验收：`AwAUI.Headless` 键盘/焦点测试、Narrator/Orca 核对、语言切换测试通过。
- [ ] **M4-13** all-in-one 发布管线（14 章、16.2） — 交付：三阶段脚本（网关 AOT → 桌面 AOT → 追加载荷 → 签名/公证）；产物 `keywing-desktop-<version>-<os>-<arch>`、macOS `.app` 单可执行文件、`SHA256SUMS`、`THIRD_PARTY_NOTICES`；验收：三平台发布产物可运行，macOS 签名公证通过。
- [ ] **M4-14** 桌面测试与稳定性 — 交付：`Keywing.Desktop.Tests`（TUnit + `AwAUI.Headless`）覆盖键盘/焦点/列表虚拟化/表单/状态切换；Xvfb 100 次启动/停止浸泡；验收：测试全绿、0 崩溃。
- [ ] **M4-15** M4 验收与实测 — 交付：all-in-one 单文件 ≤45MB、UI RSS ≤50MB、双进程合计 ≤80MB、`--embedded` ≤70MB、桌面冷启动 <1s、首次释放与 spawn 0.2–0.5s；AOT 0 警告（IL2xxx/IL3xxx/IL3058）；无 WebView；数据回填 `docs/design.md` 附录 A；验收：全部达标并记录。

## M5：打磨与后续版本

- [ ] **M5-01** 导入导出与脱敏 — 交付：`config.json`/用量导出导入、导出默认脱敏、导入前校验并保留旧文件；验收：导入导出与脱敏测试通过。
- [ ] **M5-02** LAN 模式（11.3） — 交付：`--listen` 非回环地址强制 `clientKeys`、显著启动警告、拒绝裸奔、反向代理 TLS 文档；验收：LAN 鉴权与拒绝路径测试通过。
- [ ] **M5-03** Linux 托盘发行版验证 — 交付：`Platform.Tray` 在目标发行版的可用性报告与实验开关；验收：验证记录入文档。
- [ ] **M5-04** 守护进程服务化（v1.1） — 交付：`keywing daemon install|start|stop|status`（systemd --user / launchd）；验收：目标系统安装/启动/停止测试通过。
- [ ] **M5-05** WebSocket Responses（v1.1） — 交付：`/v1/responses` WebSocket 逐帧服务、`generate:false` 本地应答、`response.interrupt`；验收：Codex WebSocket 冒烟通过。
- [ ] **M5-06** OS 密钥链（v1.1） — 交付：DPAPI/Keychain/libsecret 存储供应商 Key，明文文件迁移；验收：三平台读写测试通过。
- [ ] **M5-07** 出站脱敏（v1.1） — 交付：可选正则脱敏 + 响应还原，默认关闭；验收：开关与语义保持测试通过。
- [ ] **M5-08** `/metrics`（v1.1） — 交付：Prometheus 文本格式指标端点；验收：指标字段与取值测试通过。
- [ ] **M5-09** 自动更新（v1.1） — 交付：更新检查与手动下载引导；验收：无遥测前提下的检查逻辑测试通过。
- [ ] **M5-10** 容器与部署样例 — 交付：`scratch` + `keywing` 单文件 Dockerfile、systemd user unit、launchd plist、`.desktop` 文件与图标；验收：镜像启动与样例可用。
- [ ] **M5-11** 客户端兼容扩展（v1.1） — 交付：Cursor Responses-on-Chat 改写、OpenCode Google Interactions API、`/v1/codex/models`；验收：对应客户端冒烟通过。
- [ ] **M5-12** 发布文档与检查单 — 交付：README、CHANGELOG（Keep a Changelog）、16.3 发布检查单逐项执行记录；验收：检查单无未勾项。

## X：贯穿工程与质量门禁

- [ ] **X-01** AOT 依赖准入流程（2.6） — 交付：新增依赖前的 AOT 探针脚本（`PublishAot=true`、0 警告、体积/RSS、`ldd` 无新原生库）与准入记录模板；验收：首个第三方依赖按流程留档。
- [ ] **X-02** 三平台 CI 流水线（15.5） — 交付：Ubuntu 22.04、Windows Server 2022、macOS 14 矩阵：locked restore、build、TUnit AOT 测试、AOT 发布、IL2xxx/IL3xxx/IL3058 为 0、体积/RSS 门限；验收：三平台全绿。
- [ ] **X-03** BenchmarkDotNet NativeAOT 基准与回归门禁（12.4、15.6） — 交付：`benchmarks/Keywing.Benchmarks` 以 `--runtimes nativeaot` 运行 IR/编码、SSE、JSON 扫描基准，不支持的基准 `AotFilter` 排除并登记；验收：基准结果与回归阈值入 CI。
- [ ] **X-04** 安全与依赖审计（11.5、15.5） — 交付：`dotnet list package --vulnerable` 门禁、`dotnet format --verify-no-changes`、日志脱敏与文件权限自查脚本；验收：CI 通过，无高危依赖。
- [ ] **X-05** 发布工程与文档同步 — 交付：版本注入、`SHA256SUMS`、`THIRD_PARTY_NOTICES`、签名/公证脚本；`docs/design.md` 与 `docs/tasks.md` 的状态同步约定；验收：一次干跑发布产物校验通过。
