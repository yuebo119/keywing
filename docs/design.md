# Keywing — 本地 LLM 网关设计方案

- 版本：v3.8（Keywing 品牌统一版）
- 日期：2026-12-29（v3.8 修订：2027-01-01）
- 状态：待评审
- 产品名：**Keywing**
- 技术栈：.NET 11 · AwAUI 0.4.2（NativeAOT，无 WebView）· 双进程 + 单 AOT 文件（all-in-one，桌面文件内嵌压缩的 `keywing`）· 全栈 AOT 兼容基线见 2.6
- 定位：单文件、零依赖、亚 50MB 常驻的本地 LLM 网关，专注 API Key 供应商
- 参考分析：`_ref/magpie/`（yetone/magpie，main @ `aa200a7d`）；v3.1 对照最新 main @ `f1a4c837`（2026-12-29）
- 实测探针：`_ref/probe-dotnet-gateway/`、`/tmp/awaui-probe/`（AwAUI 0.4.2 NativeAOT 探针，2027-01-01）

**v1 → v2 变更：** 增加客户端兼容性（Claude Code 模型发现、Codex Responses/WebSocket、`count_tokens`、`previous_response_id`）、协议字段级映射与能力矩阵、失败语义与防重复计费、上下文窗口适配、威胁模型、配置 schema 与迁移、用量与成本模型、背压与内存上限、完整测试矩阵、发布与版本策略、反方观点与回应。

**v2 → v3 变更（查漏补缺）：** 依据 magpie 源码补上 6 个真实协议边界——gzip 请求体（OpenCode 会压缩）、`?beta=true` 查询（Claude Code 所发）、`/responses` 别名（Codex 后台路径）、Gemini 路径内模型名与 `:countTokens`、`/v1beta/models`、Anthropic `ping` 事件；新增跨协议流式事件映射（5.16）、请求头/鉴权/baseUrl 规则（5.17）、入站路由表与解码边界（5.18）、转换顺序约束（5.19）、错误码映射表（5.11）、吞吐实测（17,085 req/s @16 并发 / 28,346 @64）、浏览器 `Origin` 防护、桌面分发形态（含 keywing 二进制）、配置扩展（headers/extraBody/clientKeys）、测试与发布清单补充。

**v3.0 → v3.1 变更（对照 main @ f1a4c837）：** 修正 3 条过时结论（zstd 请求体、Gemini 参数增量、Chat 文件块）；补齐 `/v1/responses/compact`、裸别名路由、自定义（freeform）工具、Claude Code `[1m]`/effort 模型后缀、`/v1/models` 元数据、Anthropic 流式 usage 放置与 null 归一、请求体 UTF-8/重复键归一、413 与上下文超限/Responses 错误码、空回复与截断流规则、401 Key 退避阶梯与 `retryCount`/`retryCodes`/`passCodes`/`X-Should-Retry`、上游协议自适应、Gemini `serviceTier`/并行调用顺序、内存累计上限与 60s 读空闲；同步配置、安全、测试、里程碑、风险与附录。

**v3.1 → v3.2 变更：** 修正 baseUrl 约定（不再统一要求 `/v1`，按协议区分前缀并覆盖 Anthropic 不带 `/v1`、GLM `/api/paas/v4` 等真实预设）；新增停止原因映射与字段支持边界（5.20）与协议选择顺序（5.4）；补 Agent 接入配置示例（附录 E）与 v1 内置供应商预设（附录 F）；补 ZstdSharp.Port AOT 探针实测（+0.51MB，无原生 `.so`）；状态/配置示例补 `protocolMemo`、`costUsd`、`allowBrowserOrigin`。

**v3.2 → v3.3 变更（架构与桌面栈）：** 确认双进程为默认架构，分发改为单 AOT 文件（all-in-one：桌面可执行文件内嵌压缩的 `keywing` 二进制，运行时释放并 spawn 独立网关进程，保留 `--embedded` 单进程可选）；桌面 UI 栈采用 AwAUI 0.4.2（纯 C# 自研渲染、`AwAUI.Controls` + `AwAUI.Themes.Fluent`、原生 Mica/MicaAlt/Acrylic 三材质、`Platform.Tray` 跨平台托盘、`UseSingleInstance`）；新增 2.5 完整技术栈明细；同步 2.2 验收指标、3.1/3.5/3.6/3.7 论证、第 4 章架构图、10.3 打包、11.5 依赖、14 项目结构、16 里程碑与 17 风险表。

**v3.3 → v3.4 变更（单一最优技术栈）：** 桌面端统一为 AwAUI 0.4.2 单一技术栈，清理历史桌面栈方案与旧探针基线数据，M0 三页探针改为质量门禁（未通过即阻塞修复，不进入 M1）；桌面验收与预算全部改用 AwAUI 实测与预估；技术栈逐层复核并升级为当前最优组合：CLI 改用 `System.CommandLine` 3.0.1，请求 ID 改用 BCL UUIDv7（`Guid.CreateVersion7()`），测试与基准采用源生成、AOT 友好组合，新增日志、并发队列、本地化、安全原语等层说明，明确 `InvariantGlobalization=true` 的取舍，补充已评估未采用的组件清单；同步 3.1/3.5/3.6/3.7/3.10–3.14、4.2/4.3、9.3、10.2/10.3、11.4/11.5、13、14、16.1、17、18 与附录 A/C/D。

**v3.4 → v3.5 变更（测试栈）：** 测试框架统一为 TUnit 1.96.0（编译期源生成发现、Microsoft.Testing.Platform 运行器、默认并行、原生 NativeAOT 兼容），全面替换原有测试框架体系；属性测试改为 TUnit 数据驱动 + 自研确定性生成器（固定种子、失败可复现、零反射），不再使用依赖反射与动态代码生成的 FsCheck（TUnit.FsCheck 官方注明不兼容 NativeAOT）；测试工程可 `PublishAot=true` 原生发布；同步 2.5、3.12、14、15.1、15.5、18 与附录 D。

**v3.5 → v3.6 变更（全栈 AOT 基线）：** 新增 2.6 全栈 AOT 兼容矩阵、禁用清单与 CI 门禁；构建加入 `EnableTrimAnalyzer` 与 `VerifyReferenceAotCompatibility`（IL3058），IL2xxx/IL3xxx/IL3058 视为错误；内嵌网关载荷由 `EmbeddedResource` 改为可执行文件尾部载荷（payload trailer），用 `Environment.ProcessPath` + `FileStream` 读取，规避 NativeAOT 下不可靠的 `Assembly.GetManifestResourceStream`/`ResourceManager`；本地化资源表改为源生成 JSON + 静态访问器；`System.CommandLine` 仅用核心解析与显式 `SetAction`（禁用反射绑定扩展）；BenchmarkDotNet 以 `--runtimes nativeaot` 运行 NativeAOT 基准；同步 2.2/2.5/2.6、3.1/3.5/3.7/3.12/3.14、4.3、10.3、12.1、14、15.5/15.6、16.1/16.2/16.3、17、18 与附录 D。

**v3.6 → v3.7 变更（一致性校对）：** 统一 M0 与 M4 的验收时点（M0 只验收未内嵌网关的三页探针；完整 7 页界面、all-in-one 载荷、`--embedded` 同进程、托盘与首次释放耗时归 M4 验收）；修正 14 章发布命令顺序为「网关发布 → 桌面 AOT 发布 → 追加载荷 → 签名公证」；3.14 的 all-in-one 门限移出 M0 门禁清单并注明 M4 验收；2.2/16.1/16.3 的 AOT 警告口径统一为 IL2xxx/IL3xxx/IL3058；10.3 定义「内嵌网关」即尾部载荷中的 `keywing` 二进制，2.5/3.5 的载荷实现细节改为引用 10.3 与 2.6；14 章新增 `benchmarks/Keywing.Benchmarks/` 目录。

**v3.7 → v3.8 变更（Keywing 品牌统一）：** 项目定名 **Keywing**；二进制与命令统一为 `keywing`/`keywing-desktop`（原 `gateway`/`gateway-desktop`）；配置目录、缓存目录、日志与锁文件统一为 `keywing`（`~/.config/keywing`、`keywing.log`、`keywing.lock`）；客户端 Key 前缀改为 `kw-`；请求头改为 `X-Keywing-Request-Id`；User-Agent 改为 `keywing/<version>`；载荷 magic 改为 `KYWG`；解决方案与项目名统一为 `Keywing.*`；Agent 接入示例的 provider 名与环境变量改为 `keywing`/`KEYWING_API_KEY`；同步 `docs/tasks.md`、`AGENTS.md`、`.gitignore` 与 `docs/ui-prototype.html`；`magpie` 源码引用与 `CLAUDE_CODE_ENABLE_GATEWAY_MODEL_DISCOVERY` 保留。

---

## 0. 摘要

本方案用**两个进程、一个代码库、单 AOT 分发文件**实现目标：

1. **`keywing`**：无头网关 + CLI，单个 NativeAOT 可执行文件。原型实测 14.18MB、冷启动 24ms、空闲 22.1MB RSS。它是"单文件、零依赖、亚 50MB 常驻"的主体。
2. **`keywing-desktop`**：AwAUI 0.4.2 控制台（纯 C# 自研渲染、`AwAUI.Controls` + `AwAUI.Themes.Fluent`），按需启动、关窗退出。最小空壳 AOT 探针实测 11.92MB 单文件、Xvfb 软件渲染空闲 RSS 26.4MB（PSS 21.5MB）；完整 7 页界面体积与内存由 M0 探针门禁复测。
3. **单 AOT 文件分发（all-in-one）**：`keywing-desktop` 单文件内嵌 Brotli 压缩的目标 RID `keywing` 二进制；首次运行或版本升级时校验 SHA-256 并释放到用户缓存目录，再由桌面壳 spawn 为独立进程（双进程隔离不变）。另保留独立 `keywing` 单文件发布物供无头部署与 CLI 使用，以及 `--embedded` 同进程可选模式。

核心设计取自 magpie 的经验但去掉其重量：统一 IR + 同协议直通快路径、hold-until-first-content 流式故障转移、数据驱动的故障分类表、顶层扫描 JSON 解析。明确不做订阅复用、Agent 配置改写、插件宿主和 WebView。

关键取舍均有实测支撑：单进程把 UI 生命周期与网关绑在一起，且合并后的常驻内存随页面复杂度波动（AwAUI 空壳 26.4MB，加 Kestrel 后预估 48–57MB，逼近 50MB 预算），所以拆两个进程；AwAUI 0.4.2 纯 C# 渲染不依赖 SkiaSharp/HarfBuzzSharp 原生 `.so`（`ldd` 仅 `libc`/`libm`），空壳 AOT 11.92MB、空闲 RSS 26.4MB，因此桌面端为真单文件并内嵌网关；SQLite 在 AOT 下带出 `libe_sqlite3.so`，所以用 JSONL；Linux 上默认软件渲染（AwAUI `--software`/`.UseSoftwareRenderer()`），可按需切 GPU。

---

## 1. 背景与问题

### 1.1 要解决的问题

编程 Agent 各自只讲一种协议：

- Claude Code：Anthropic Messages（`/v1/messages`，另有 `count_tokens` 与模型发现）
- Codex：OpenAI Responses（`/v1/responses`，HTTP 与可选 WebSocket）
- Gemini CLI：Google Gemini（`/v1beta/models/{model}:generateContent` / `:streamGenerateContent`）
- 其余多数工具：OpenAI Chat Completions（`/v1/chat/completions`）

用户同时持有多个 API Key 供应商（DeepSeek、Kimi、GLM、Qwen、OpenRouter、Anthropic、OpenAI、Gemini 等），希望：

- 一个本地端点，所有 Agent 都能用任意供应商的模型；
- 同一模型背后挂多个 Key，限流或余额不足时自动切换，Agent 无感知；
- 用量、token、成本可见；
- 程序小、启动快、内存低、无运行时依赖。

### 1.2 现有产品分析

#### magpie（参考实现）

| 维度 | 数据 |
|---|---|
| 仓库规模 | 13,383 文件 / 204MB |
| 非测试 Go 代码 | 2,575 文件 / 28MB |
| 测试代码 | 6,082 文件 / 39.6MB（产品代码的 1.4 倍） |
| 子系统设计文档 | 19 份 / 3.8MB（仅路由文档 1.1MB） |
| 网关包 | 476 个非测试文件 / 6.7MB |
| 二进制 | 97.5MB |
| 常驻内存（实测本机） | 网关 246MB + Bun 插件宿主 91MB = 约 337MB |
| `/v1/models` 延迟 | 平均 2.4ms |

架构：Agent 接线层 → 网关数据面（IR + 协议转换 + 路由/故障转移）→ 供应商抽象 → 插件宿主（Bun 子进程）。GUI 是 Wails v3 + 系统 WebView + 16MB 手写 JS/CSS。

值得借鉴的部分：

- 统一 IR（`internal/gateway/ir.go`），四种协议都先解析成 `Request`/`Part`/`Event`，绝不做两两直转；
- `holdWriter`（`internal/gateway/fallback.go:3241`）：首内容之前缓冲、可切换候选；提交后错误透传；思考事件也持有，以便"思考后拒绝"仍可切换；
- 故障分类表：针对几十家供应商的数百种故障模式，每条都有"是否换候选、休息多久、休息范围"；
- `decodeJSON`（`internal/gateway/fastjson.go:45`）：先校验一次 JSON，记录顶层成员位置，之后按需解码单个字段；
- 上游传输分层（`upstream_transport.go`）：stallGuard → freshAfterRegion → replayable → codexSocket；
- 会话粘性头：`x-claude-code-session-id`、`x-codex-parent-thread-id`、`session_id`、`prompt_cache_key`、`metadata.user_id` 等；
- Responses 状态处理：`previous_response_id` 历史保存（内存 6 小时 / LRU 256MB）、`previous_response_not_found`、WebSocket 逐帧服务；
- Claude Code 模型发现：`GET /v1/models?limit=1000` 按 `/(claude|anthropic)/i` 过滤，非匹配 id 以 `anthropic/magpie-<n>` 别名列出；
- `count_tokens`：上游支持则转发，否则估算。

不照搬的部分：订阅复用（驱动本机 `claude` 二进制，AGENTS.md 明确写着十几个订阅"Reaching them can break their vendors' terms"）、Bun 插件宿主、70+ Agent 配置改写（`internal/agent` 7.5MB）、Library/MCP 路由/Memory/会话聚合、WebView GUI。

#### Astra-Gate

已存在的 .NET 11 实现（239573049/Astra-Gate，v0.15.4）：ASP.NET Core NativeAOT 服务端 + 跨平台 .NET 桌面端（替代 Electron）+ SQLite + 多账号 + 隐私护栏 + 兼容 magpie 插件（vendored `host.js` 跑在 Bun 上）。技术路线验证了本方案的可行性，但它走大而全路线（插件 SDK、企业 connect、Electron 迁移期双壳），与"最小、最轻"的定位不同。

#### 其他竞品

| 产品 | 语言/壳 | 定位 | 参考价值 |
|---|---|---|---|
| CLIProxyAPI | Go，无官方 GUI | 订阅 OAuth 代理 | 多账号 OAuth 是核心卖点 |
| CC Switch | Rust + Tauri 2 | 配置切换器 | 桌面体验；路由模式为可选 |
| Claude Code Router | TypeScript + Electron | 本地网关 | Transformer 路由规则 |
| LiteLLM | Python（Rust 核心迁移中） | 企业网关 | 供应商覆盖最广；Python 代理峰值约 359MB |
| Bifrost | Go | 企业高性能网关 | 官方称 5K RPS 下 11µs 开销 |
| new-api | Go | 多租户计费分发 | AGPL-3.0，不可复用代码 |
| cliproxy-rs | Rust | CLIProxyAPI 的 Rust 重写 | 小体积单二进制 |

### 1.3 空白与机会

- magpie 常驻 337MB、二进制 97.5MB，重在 Bun 插件宿主与 WebView；
- Astra-Gate 功能面大，且桌面端仍在从 Electron 迁移；
- 通用网关（LiteLLM/Bifrost/new-api）面向服务端多租户，不是本机单用户工具；
- 现有产品没有一个同时满足：**单文件、零运行时依赖、常驻 <50MB、无 WebView、.NET 11 + AwAUI 原生**。

---

## 2. 目标与边界

### 2.1 产品目标

1. 本机一个端点，支持 OpenAI Chat Completions、OpenAI Responses、Anthropic Messages、Google Gemini 四种协议，支持任意两种之间双向转换。
2. 同一模型背后挂多个供应商/Key，支持顺序、轮询、最少使用、加权；首内容前自动故障转移；会话粘性保住 prompt cache。
3. 兼容主流 Agent 的实际请求形态：Claude Code 的模型发现与 `count_tokens`、Codex 的 Responses 全量输入与可选 WebSocket、Gemini CLI 的流式路径。
4. 用量（输入/输出/缓存/推理 token）、成本、延迟、失败次数可见。
5. 无头单文件可部署在服务器/容器；桌面端提供 AwAUI 控制台（单 AOT 文件内嵌网关）。
6. 全程 NativeAOT，无反射、无动态代码生成、无 WebView、无 Node/Bun。

### 2.2 验收指标（可测量）

| 指标 | 目标 | 实测依据（原型） |
|---|---|---|
| `keywing` 单文件 | ≤ 25MB | 14.18MB（仅 Kestrel 热路径） |
| `keywing` 冷启动 | ≤ 50ms | 中位数 23.8ms（21.6–25.0ms） |
| `keywing` 空闲 RSS | ≤ 30MB | 22.1MB（匿名 9.0MB） |
| 网关附加延迟 p50 | ≤ 0.5ms | 0.10–0.19ms（共享 CPU，量级参考） |
| 小请求吞吐（本机回环） | ≥ 5,000 req/s（M2 实测） | 探针最小中继：17,085 req/s @16 并发，28,346 @64 并发 |
| `keywing-desktop` 单 AOT 文件（all-in-one，内嵌压缩 `keywing`） | ≤ 45MB | AwAUI 空壳 AOT 11.92MB（不含网关）；含载荷体积待 M4 实测（预估 18–22MB） |
| 桌面 UI RSS（软件渲染） | ≤ 50MB | AwAUI 空壳探针 26.4MB（PSS 21.5MB，匿名 8.6MB）；M0 三页探针复测，完整 7 页 M4 复测 |
| 双进程同时运行总 RSS | ≤ 80MB | 22.1MB 网关 + 26–35MB UI（AwAUI）≈ 48–57MB，M4 实测 |
| UI + 网关同进程（`--embedded` 可选） | ≤ 70MB | 预估 48–57MB（AwAUI，M4 实测） |
| AOT 警告 | 0 | IL2xxx/IL3xxx/IL3058 为 0：`EnableAotAnalyzer` + `EnableTrimAnalyzer` + `VerifyReferenceAotCompatibility` + 警告即错误（2.6）；AwAUI 0.4.2 探针发布 0 警告 |
| 协议 | 4 种双向 + 同协议直通 | 探针验证 SSE 解析、故障转移 |
| 故障转移 | 首内容前切换，客户端只见获胜者 | 探针 PASS（流内错误 → 429 → 成功） |
| 客户端兼容 | Claude Code / Codex / Gemini CLI / OpenCode 冒烟通过 | 待 M1/M4 实测 |

> 以上为 Xvfb/共享 CPU 环境下的测量值，交付前需在目标硬件复测。AwAUI 11.92MB / 26.4MB 为 2027-01-01 本机最小空壳探针（Linux x64、.NET SDK 11.0.101、软件渲染、`SizeOptimized`）；三页探针（含 DataGrid、Charts）在 M0 质量门禁复测，完整 7 页界面与 Windows/macOS 真机数据在 M4 复测。

### 2.3 非目标（明确不做）

- **不做订阅复用**（Claude Pro/Max、ChatGPT Plus/Pro、Copilot 的 OAuth）：封号风险、上游随时封堵、架构会从 HTTP 代理变成进程编排器。
- **不做 Agent 配置自动改写**：第一版只提供"复制 base URL / 环境变量"指引。magpie 为此写了 7.5MB 代码，且每个 Agent 的配置文件都在变。
- **不做插件宿主**（Bun/Node）、**不做 WebView**。
- **不做** Library、MCP 路由、Memory、会话聚合、多租户计费、图片/视频生成、语音、Realtime、短时网关 Key/OIDC 换取。
- **不做** 多用户与远程协作（v1 仅本机单用户；LAN 模式 v1.1）。

### 2.4 约束与假设

- 技术栈固定：.NET 11（本机 SDK 11.0.101）、AwAUI 0.4.2（桌面端唯一 UI 栈）、NativeAOT、无 WebView。
- 分发形态：双进程 + 单 AOT 文件（all-in-one：`keywing-desktop` 内嵌压缩的 `keywing`，运行时释放并 spawn）；独立 `keywing` 单文件仍作为无头与 CLI 发布物。
- 平台：Linux x64/arm64、Windows x64、macOS arm64/x64。
- 单用户、默认只监听 `127.0.0.1`（默认端口 8787，避开 magpie 的 3425 和 CCR 的 3456）。
- 开源许可 MIT，无遥测。

### 2.5 完整技术栈与版本清单（v3.4）

| 层 | 选型与版本 | 说明 |
|---|---|---|
| 运行时与语言 | .NET 11（SDK 11.0.101，`net11.0`），C# 14，NativeAOT；`InvariantGlobalization=true` | 全链 AOT，无反射、无 `dynamic`、无运行时代码生成；不引入 ICU，日期/数字/复数格式由显式模式与资源固定，zh-CN/en 由测试锁定 |
| 网关 HTTP 接入 | ASP.NET Core Kestrel（`Microsoft.AspNetCore.App` 共享框架，`CreateSlimBuilder`） | HTTP/1.1、HTTP/2、流式 flush；AOT 探针通过 |
| 上游 HTTP 客户端 | BCL `SocketsHttpHandler` + `HttpClient`（每供应商一池，`ResponseHeadersRead`） | HTTP/2 多路复用、连接池、超时分层（7.1） |
| 协议与流式 | 自研 IR 与四个 codec（Chat、Responses、Anthropic、Gemini）；BCL `System.Net.ServerSentEvents.SseParser` | 同协议直通 + 顶层 JSON 扫描（`Utf8JsonReader`）；SSE 解析与合成 |
| JSON | `System.Text.Json` + 源生成 `JsonSerializerContext`（按程序集注册） | 配置、用量、控制 API DTO；AOT 友好 |
| 请求体压缩 | BCL `GZipStream`（gzip/x-gzip）；`ZstdSharp.Port` 0.9.1（MIT，纯托管，AOT 探针 +0.51MB、无 `.so`） | 解压后上限 `maxBodyBytes` 防解压炸弹；`dcz` 等 415 |
| 存储 | JSON / JSONL：`config.json`、`state.json`、`usage.jsonl`（轮转 5×50MB）、`runtime.json`、`control.token`、`keywing.log` | 不引入 SQLite（AOT 会带出 `libe_sqlite3.so`）；内存索引聚合 |
| 网关 CLI | `System.CommandLine` 3.0.1（MIT，Microsoft 官方，无传递依赖，`net10.0` 目标，核心包带 trim/AOT 标注） | 子命令 `serve`、`status`、`provider`、`route`、`usage`、`models`、`reload`、`ui`、`version`、`doctor`；自动 `--help`、参数校验与 shell 补全；业务退出码 0–4 由处理器返回；只用核心 `Command`/`Option<T>` + 显式 `SetAction`，不使用 NamingConventionBinder / DragonFruit / Rendering 等反射绑定扩展 |
| 日志 | `Microsoft.Extensions.Logging`（Kestrel 共享框架内）+ `LoggerMessage` 源生成 + 自研 JSON Lines 文件 sink | 零额外包；热路径零装箱；字段白名单见 11.4 |
| 并发与队列 | BCL `SemaphoreSlim`、`System.Threading.Channels`（有界队列）、`CancellationTokenSource` 超时组合 | 全局/每 Key 并发、10s 排队等待、背压与优雅关闭 |
| 安全原语 | BCL `RandomNumberGenerator`、`SHA256`、`CryptographicOperations.FixedTimeEquals` | 控制 token、客户端 Key 哈希与常时比较；不引入第三方加密库 |
| 请求 ID | BCL `Guid.CreateVersion7()`（UUIDv7，时间有序） | 日志、用量与响应头共用；无需自研 ID 生成代码，天然按时间排序 |
| 桌面 UI 框架 | AwAUI 0.4.2：`AwAUI.Desktop.App` + `AwAUI.Markup`（Fluent 栈：`AwAUI.Controls` + `AwAUI.Themes.Fluent`）；按需 `AwAUI.Controls.DataGrid` 0.4.2、`AwAUI.Charts` 0.4.2；测试 `AwAUI.Headless` 0.4.2；`AwAUI.DevTools` 仅 Debug 条件引用 | 纯 C# 自研渲染（D3D11/Metal/GLES/Vulkan + 纯 C# 软件回退）；`.awaui` 编译期 Roslyn 源生成；不引用 `AwAUI.WebView`；唯一 UI 栈 |
| 桌面材质与窗口 | `WindowBackdrop.Mica` / `MicaAlt` / `Acrylic`（Win11 DWM 原生映射）；`Window.Theme` 同步原生标题栏；`WindowDecorations.ExtendClientArea` + `data-window-region` 保留 Snap Layouts | Linux 模糊依赖合成器并通过 `WindowCapabilities.SystemBackdrop` 探测降级为不透明背景 |
| 桌面状态管理 | AwAUI `State<T>` / `Computed<T>` / `[Motion]` 响应式模型；`.awaui` 强类型内联表达式 | 不用字符串路径反射绑定；集合用不可变更新；长列表用 `ItemsRepeater` 虚拟化 |
| 桌面平台服务 | `Platform.Tray`、`Platform.Files`、`Platform.Dialogs`、`Platform.Launcher`、`Platform.Clipboard`、`Platform.Notifications`、`Platform.Preferences`、`Platform.HotKeys`（均带 `IsSupported` 判断） | 托盘、导入导出文件、打开配置目录、剪贴板、全局快捷键、偏好 |
| 图标与图表 | 原型内嵌的 Fluent UI System Icons SVG 封装为组件（`<Svg Document>`）；`AwAUI.Charts`（Line/Bar 等 6 种矢量图）+ `DrawingSurface` 自绘热力图与悬停提示 | 不依赖 Lucide 图标风格，保持 Windows 11 视觉统一 |
| 本地化与格式化 | 自研轻量资源表（`Strings.zh-CN.json` / `Strings.en.json`，源生成 JSON 反序列化 + 静态访问器）；显式日期/数字模式 | 运行期切换 zh-CN/en；在 `InvariantGlobalization=true` 下不依赖 ICU；不使用 `ResourceManager` 反射查找 |
| 桌面包与分发 | 单 AOT 文件（`keywing-desktop`）内嵌网关载荷（payload trailer，Brotli 压缩的 `keywing` + SHA-256 清单）；`SizeOptimized` 发布预设 | 载荷布局、释放路径与校验规则统一见 10.3，AOT 依据见 2.6；macOS 为 `.app` bundle（内含单个 AOT 可执行文件） |
| 构建工具 | .NET SDK 11.0.101、MSBuild、Central Package Management（`Directory.Packages.props` 精确锁版本 + `RestorePackagesWithLockFile`）、`Directory.Build.props`、`EnableAotAnalyzer`、`EnableTrimAnalyzer`、`IsAotCompatible`、`VerifyReferenceAotCompatibility`、`TreatWarningsAsErrors`、`Deterministic`、`ContinuousIntegrationBuild` | 每个 OS 在对应 CI runner 上原生发布；`dotnet list package --vulnerable` 门禁；IL2xxx/IL3xxx/IL3058 视为错误（2.6） |
| 测试 | TUnit 1.96.0（编译期源生成测试发现、Microsoft.Testing.Platform 运行器、默认并行、原生 NativeAOT 兼容）；按需 `TUnit.Mocks` 1.96.0（源生成 AOT 兼容 mock）；BenchmarkDotNet 0.15.8（`--runtimes nativeaot` 生成并运行 NativeAOT 基准进程，0.13.2 起支持）；`AwAUI.Headless` 0.4.2 交互与布局测试 | 测试工程 `PublishAot=true` 原生发布；集成测试直接启动 Kestrel 端点 + `HttpClient`；属性测试用 TUnit 数据驱动 + 自研确定性生成器（固定种子、零反射）；golden 协议对快照、混沌注入、CI 100 次启动浸泡与内存采样；AOT 警告为 0 纳入门禁 |
| 质量与安全 | `dotnet format` / `.editorconfig`、AOT analyzer、GitHub Actions 三平台矩阵、`SHA256SUMS`、可选代码签名与 macOS 公证、MIT 许可 | 发布物附 `THIRD_PARTY_NOTICES`；无遥测 |

已评估但不采用：YARP 与 Microsoft.Extensions.AI（3.9）、Polly / Microsoft.Extensions.Http.Resilience（故障分类与休息状态是数据驱动的自研规则表，通用重试管道表达不了）、Microsoft.Data.Sqlite（AOT 带出 `libe_sqlite3.so`）、Tomlyn（配置全 JSON）、CommunityToolkit.Mvvm（AwAUI `State<T>` 已覆盖）、SkiaSharp/HarfBuzzSharp（AwAUI 不依赖原生图形库）、FsCheck / TUnit.FsCheck（依赖反射与动态代码生成，官方注明不兼容 NativeAOT，属性测试改用 TUnit 数据驱动 + 确定性生成器）、OpenTelemetry（本地单机，v1.1 再提供 `/metrics`）、WinUI/WPF/MAUI/WebView 类桌面壳（平台覆盖或体积与"无 WebView"约束冲突，见 3.14）。

发布流程与命令见 14 章；内嵌网关的释放路径、哈希校验与缓存规则见 10.3（单一实现规范，不在本节重复）。

**桌面端唯一 UI 栈：** AwAUI 0.4.2，M0 质量门禁与风险控制见 3.14。

### 2.6 全栈 AOT 兼容基线（v3.6）

**硬规则（对所有发布物、库工程与测试工程生效）：**

- 只使用带 AOT 元数据（`IsAotCompatible`）的组件；可执行工程开启 `VerifyReferenceAotCompatibility=true`，缺少该元数据的引用按 IL3058 报错；
- 发布与测试工程构建输出 0 条 IL2xxx / IL3xxx / IL3058 警告，警告视为错误；
- 禁用：运行时反射发现（`Type.GetType`、`Activator.CreateInstance`、程序集扫描）、`dynamic`、`Reflection.Emit`、无法静态推断的 `MakeGenericType`、`Assembly.LoadFile/LoadFrom`、`BinaryFormatter`、`ResourceManager`/`Assembly.GetManifestResourceStream`（内嵌载荷改用尾部 trailer，见 10.3）、`Newtonsoft.Json` 反射序列化、热路径上的 `System.Linq.Expressions` 编译、任何以反射/动态代码生成为前提的第三方库；
- 序列化一律 `System.Text.Json` 源生成（最小 API 的 `ConfigureHttpJsonOptions` 挂载源生成 `JsonSerializerContext`，不依赖运行时反射绑定）；日志用 `LoggerMessage` 源生成；最小 API 用编译期请求委托（`RequestDelegateGenerator`）；TUnit 测试用源生成发现；AwAUI 视图用 `.awaui` 编译期源生成；本地化用源生成 JSON 反序列化 + 静态访问器；
- 新增依赖前必须通过 AOT 探针（`PublishAot=true` 0 警告、体积与 RSS 记录、`ldd` 无新增原生库），否则不引入；发布物三平台均执行 AOT 冒烟（启动、`/healthz`、`/api/status`、控制台首页渲染、内嵌网关 trailer 读取与释放）。

**组件 AOT 兼容矩阵：**

| 组件 | AOT 机制 | 证据 / 门禁 |
|---|---|---|
| .NET 11 BCL + NativeAOT | 发布期静态编译，无 JIT | SDK 11.0.101；网关与 AwAUI 探针均以 AOT 运行 |
| ASP.NET Core Kestrel + 最小 API | 共享框架 AOT 支持；请求委托源生成；JSON 源生成 | 网关探针 0 警告，单文件 14.18MB、冷启动 23.8ms |
| `System.Text.Json` 源生成 | 编译期生成元数据与读写器，无反射 | 全部 DTO 走 `JsonSerializerContext`；CI 0 IL 警告 |
| `System.Net.ServerSentEvents.SseParser` | BCL 实现，无反射 | 探针验证事件、注释、`[DONE]` |
| `GZipStream` / `BrotliStream` | BCL 实现 | 请求解压与内嵌载荷解压纳入测试 |
| `ZstdSharp.Port` 0.9.1 | 纯托管，无原生 `.so` | AOT 探针 +0.51MB、往返一致（附录 A） |
| `System.CommandLine` 3.0.1 | 核心包带 AOT/trim 标注；显式 `Option<T>` + `SetAction` 委托 | 禁用反射绑定扩展；CLI AOT 冒烟入 CI |
| `Microsoft.Extensions.Logging` + `LoggerMessage` | 源生成日志方法，无反射 | 热路径零装箱；三平台冒烟 |
| `SemaphoreSlim` / `Channels` / `RandomNumberGenerator` / `SHA256` / `Guid.CreateVersion7` | BCL | 无反射调用 |
| AwAUI 0.4.2（含 `DataGrid`、`Charts`、`Headless`） | 纯 C# 渲染，`.awaui` 编译期源生成，无反射绑定 | 空壳 AOT 11.92MB、0 警告；M0 三页探针（软件/GPU）纳入门禁；`AwAUI.DevTools` 仅 Debug，不进发布物 |
| `Platform.*` 平台服务 | AwAUI 封装 + `IsSupported` 探测 | M0/M4 目标系统真机验证 |
| Fluent SVG 图标 | 内嵌 SVG 解析为矢量绘制，无反射 | 控制台首页渲染冒烟 |
| 本地化资源表 | 源生成 JSON 反序列化 + 静态访问器 | zh-CN/en 切换测试；不用 `ResourceManager` |
| 内嵌网关载荷 | 可执行文件尾部载荷（payload trailer），`Environment.ProcessPath` + `FileStream` 读取 | M4 all-in-one 释放、SHA-256 校验与三平台冒烟 |
| 桌面 ↔ 网关控制 API | 本机 HTTP + STJ 源生成 DTO | 集成测试 + AOT 冒烟 |
| TUnit 1.96.0（+ `TUnit.Mocks`） | 编译期源生成测试发现；可 `PublishAot=true`；集成测试直接启动 Kestrel + `HttpClient` | 15.5 以 NativeAOT 发布测试二进制并运行核心套件 |
| BenchmarkDotNet 0.15.8 | `--runtimes nativeaot` 生成并运行 NativeAOT 基准进程（0.13.2 起支持） | 基准作业指定 NativeAOT 运行时；不支持的基准用 `AotFilter` 排除并记录 |
| 构建工具链 | `EnableAotAnalyzer` + `EnableTrimAnalyzer` + `VerifyReferenceAotCompatibility` + 警告即错误 | CI `dotnet publish` 0 条 IL2xxx/IL3xxx/IL3058 |

---

## 3. 关键决策论证

### 3.1 决策 1：进程模型 —— 双进程 + 单 AOT 文件分发

**备选：**

- A. 单进程：AwAUI 窗口 + Kestrel 网关同进程
- B. 双进程 + 单 AOT 文件（all-in-one）：`keywing` 守护进程常驻，`keywing-desktop` 按需启动；桌面单文件内嵌压缩的 `keywing`，首次运行释放后 spawn
- C. 三进程：守护进程 + UI + 独立托盘进程

**实测（同一台机器，软件渲染）：**

| 形态 | 体积 | 空闲 RSS | 匿名内存 |
|---|---|---|---|
| 无头网关（原型） | 14.18MB | 22.1MB | 9.0MB |
| AwAUI 0.4.2 空壳（Linux x64） | 11.92MB 单文件（无 `.so`） | 26.4MB（PSS 21.5MB） | 8.6MB |
| UI + Kestrel 同进程（AwAUI，预估） | 待 M4 实测 | 48–57MB（22.1 + 26–35） | 待 M4 实测 |
| AwAUI GPU 路径（Linux 硬件 GPU） | — | 待 M0 实测 | 待 M0 实测 |

**论证：**

- 核心论据是生命周期与故障域隔离：Agent 请求长期在跑，用户关掉控制台后网关必须继续服务；UI 关闭释放整个桌面进程（AwAUI 空壳 26.4MB、完整界面预估 26–35MB），常驻回到约 22MB 的网关。UI 崩溃、GPU 驱动异常或桌面升级不会中断在途请求；网关异常也不会连带杀掉桌面。
- 内存论据：AwAUI 空壳 26.4MB，完整 7 页界面预估 26–35MB，合并 Kestrel 后同进程约 48–57MB（M4 实测），已逼近 50MB 预算上限，且常驻内存随页面复杂度波动；双进程的常驻只是一个约 22MB 的网关，余量留给在途流与 Responses 历史。
- 双进程额外成本是控制 API + token + 子进程生命周期管理（约 300 行）；换来的还有同一控制面可被 CLI、桌面、未来 TUI/Web/LAN 复用，网关可无头部署。
- 单 AOT 文件（all-in-one）解决双进程的体验成本：用户只下载一个 `keywing-desktop`，内嵌的压缩 `keywing` 在首次运行/升级时释放到缓存目录、校验 SHA-256 后 spawn 为独立进程；两个运行时进程在系统里保持隔离。独立 `keywing` 单文件仍作为无头与 CLI 发布物，同时作为构建输入。
- C 需要额外托盘进程与常驻内存；AwAUI `Platform.Tray` 已可在桌面进程内提供托盘，v1 不拆第三个进程。

**结论：B 为默认（双进程 + 单 AOT 文件内嵌网关分发）；A 保留为 `--embedded` 可选模式；C 推迟。**

### 3.2 决策 2：协议层 —— IR + 同协议直通

**备选：**

- A. 两两直转：4 种协议需要 12 个转换器，组合爆炸，不可维护
- B. 全部走 IR：magpie 的做法，正确但有 CPU 成本
- C. IR + 同协议直通快路径

**证据：**

- magpie `fastjson.go` 注释：一个 30 万 token 的请求，`encoding/json` 全量解码要 0.1–0.3 秒 CPU，且一个请求会被读十几次。
- 本机探针：0.94MB 请求体顶层扫描 0.08–0.55ms，完整 DOM 0.65–0.85ms。
- 探针踩坑：把 `messages`/`tools` 存成 `JsonElement?` 后，"部分读取"反而比完整 DOM 慢 1.8 倍——因为必须完整解析这三个大字段。正确做法是 `Utf8JsonReader` 顶层扫描 + 原始字节切片。
- 编程 Agent 的绝大多数请求是"客户端协议 == 上游协议"（Claude Code → Anthropic、Codex → OpenAI、DeepSeek 走 Chat），同协议直通覆盖主流量。
- 同协议直通还能保留未知字段（Claude Code 的 `anthropic-beta`、`context_management`、Codex 的 `include`、`prompt_cache_key`），跨协议才需要显式丢弃。

**结论：C。**

- 同协议直通：只扫描顶层 `model`、`stream`，必要时原地替换 `model` 字符串，原始字节直接转发；响应按 SSE 事件边界扫描用于故障转移，提交后原始字节直写。
- 跨协议才解码成 IR，再按目标协议编码。
- IR 中所有大字段用 `ReadOnlyMemory<byte>` 保留原始字节，不做 `JsonElement`。

### 3.3 决策 3：流式故障转移 —— hold-until-first-content

**备选：**

- A. 全量缓冲响应再决定：首 token 延迟高、内存大，不可接受
- B. 首内容前缓冲（magpie 的 `holdWriter`）：首内容前失败可切换，之后不可撤回
- C. 收到响应头即提交：只能在连接失败/非 2xx 时切换，流内错误无法处理

**证据：**

- magpie `holdWriter` 的语义：`committed` 之前缓冲头与体；流要等第一个"内容"事件；思考（thinking/reasoning）也算需要继续持有的内容（以便"思考后拒绝"仍可换候选）；框架事件（`content_block_start` 空块、`content_block_stop`、空 delta）只是 lead，不提交。
- 本机探针：三个上游依次注入"流内 error → 429 → 成功"，客户端只收到获胜者的 `message_start … hel … lo … [DONE]`，`PASS=True`；附加延迟 p50 0.10–0.19ms。
- 探针踩坑：用 `body.Contains("\"type\":\"error\"")` 判定错误是错的——对话内容出现该字样就会误判；必须按 SSE 事件边界解析（`System.Net.ServerSentEvents.SseParser` 已验证可用）。

**结论：B。**

状态机：

```
Buffering ──(首内容)──▶ Committed ──(Done/Stop)──▶ Finished
    │                        │
    ├─(error/429/402/拒绝)──▶ 丢弃缓冲，换下一个候选
    ├─(思考事件)───────────▶ 继续缓冲（允许思考后拒绝再切换）
    └─(所有候选失败)───────▶ 返回最后一个错误（按客户端协议格式化）
```

### 3.4 决策 4：存储 —— JSON/JSONL，不用 SQLite

**证据：**

- `Microsoft.Data.Sqlite` 在 NativeAOT 下输出 `sqlite-probe`（2.69MB）+ `libe_sqlite3.so`（1.40MB），不是单文件。
- 社区有 `StaticLink.e_sqlite3` 等第三方静态链接包，但非官方、需要额外构建步骤，违背"零依赖、可审计"。
- 本地单用户场景：每日请求量通常 < 10 万行，JSONL 追加 + 启动时内存聚合完全够用。
- 配置本身是 JSON，用同一套源生成序列化。
- JSONL 人类可读、易导出、无 schema 迁移。

**结论：**

- `config.json`：供应商、Key、路由组（原子写，0600）。
- `usage.jsonl`：每请求一行，50MB 轮转，启动时聚合。
- `state.json`：休息状态、轮询计数。
- 预留 `IUsageStore` 接口，后续可换 SQLite（不改变上层）。

### 3.5 决策 5：桌面打包 —— 双进程 + 单 AOT 文件（all-in-one 内嵌网关）

**证据：**

- AwAUI 0.4.2 为纯 C# 自研渲染管线，0.4.2 的 nuspec 依赖全为 AwAUI 自身托管包，不依赖 SkiaSharp/HarfBuzzSharp。本机 Linux x64 NativeAOT 空壳发布目录只有 1 个 `Probe` 文件（11,921,728 字节，11.92MB），`ldd` 仅 `libc.so.6` 与 `libm.so.6`，无需自解压原生库与 `SetDllImportResolver`。
- 网关本体是独立单文件（原型 14.18MB）；将其 Brotli 压缩后作为可执行文件尾部载荷（payload trailer）追加到桌面 AOT 单文件，运行时按尾部清单定位读取（机制与 AOT 依据见 10.3、2.6），预计 all-in-one 体积 18–22MB，低于 ≤45MB 目标（以 M4 构建实测为准）。

**运行时规则（实现细节统一见 10.3）：**

- 桌面优先使用同目录外部 `keywing`；否则按内嵌 SHA-256 清单释放到用户缓存目录并 spawn 独立 `keywing serve --detach`，双进程隔离照旧。
- `--embedded` 模式不走释放与 spawn，直接在桌面进程内运行网关服务。
- 独立 `keywing` 单 AOT 文件仍作为发布物提供，用于服务器/容器/CLI 场景，并作为构建 all-in-one 的输入。

**结论：**

- Linux / Windows：单个 all-in-one AOT 文件（`keywing-desktop` 内嵌压缩 `keywing`），运行时为两个进程。
- macOS：单个 AOT 可执行文件放在 `.app` bundle 的 `Contents/MacOS/keywing-desktop`（bundle 内仅此一个可执行文件），签名公证；内嵌网关解压到用户缓存并 spawn。
- 同时保留独立 `keywing` 单文件发布物；不提供额外原生库或伴随文件。

### 3.6 决策 6：渲染模式 —— Linux 默认软件渲染

**证据（Xvfb，无 GPU）：**

- AwAUI 0.4.2 空壳探针（Linux x64，`.UseSoftwareRenderer()` 与 `AWAUI_RENDERER=software`，`SizeOptimized`）：单文件 11.92MB，VmRSS 26,448 kB（约 26.4MB），PSS 21.5MB，匿名 8.6MB；Xvfb 下设置 `Backdrop = WindowBackdrop.Mica` 正常降级运行、无报错。
- AwAUI 默认 GPU 走 D3D11/Metal/GLES（Linux 可选 Vulkan），不可用时自动回退软件渲染；GPU 驱动在无硬件环境下的私有内存需在 M0 复测。

**结论：**

- Linux v1 默认软件渲染：启动参数加 `--software` 或环境变量 `AWAUI_RENDERER=software`（由配置 `renderMode=software` 决定），也可在构建期用 `-p:AwAUIGpuRenderer=false` 裁掉 GPU 后端（体积收益以实测为准）。
- Windows/macOS 默认 GPU（D3D11/Metal），驱动库为共享系统库。
- 设置页的渲染模式开关在 AwAUI 下写入本地偏好并在下次桌面启动时生效（GPU 生效需重启桌面端，与方案 10.1 的提示一致）。

### 3.7 决策 7：托盘 —— v1 跨平台接口，Linux 默认不常驻

**证据：**

- AwAUI 0.4.2 提供统一 `Platform.Tray`（`TrayIcon`，声明支持 Win32 / macOS / Linux，含 Flatpak / Snap 适配）与 `Platform.Notifications`；不支持时返回 `IsSupported == false` 的占位实现。仍有官方提醒需按发行版实测，不能只凭文档断言 Linux 全部可用。
- 如果让桌面端常驻托盘，常驻内存为网关 + 桌面进程之和：22 +（26–35）≈ 48–57MB（AwAUI，M4 实测），已接近 <50MB 常驻目标。

**结论：**

- v1：Windows/macOS 用 `Platform.Tray` 提供打开控制台、网关状态与退出菜单；Linux 默认不做托盘，用户通过 `keywing ui` 或桌面快捷方式打开控制台（与 3.7 原策略一致），Linux 托盘可用 `Platform.Tray` 做实验开关，经目标发行版验证后再在 v1.x 开启。
- 关闭窗口默认退出桌面端（释放桌面进程），网关继续运行；最小化到托盘为可选项，界面提示其常驻内存代价。
- v2：常驻托盘可下沉到守护进程或独立轻量进程，常驻仍为约 22MB。

### 3.8 决策 8：不做订阅复用、Agent 接线、插件

**证据：**

- magpie 的 AGENTS.md：十几个内置订阅"已退役"，因为"Reaching them can break their vendors' terms"，迁到社区 OpenCode 插件。
- magpie 的 Claude 订阅桥接不是调 OAuth API，而是驱动本机 `claude` 二进制（`claude-subscription-bridge.md`），是上游随时可能封堵的脆弱依赖。
- `internal/agent` 7.5MB 代码、883 个文件，只为改写各 Agent 配置；每个 Agent 版本更新都可能破坏。
- 插件宿主是 Bun 子进程（实测 91MB），是"轻量"的最大敌人。

**结论：** 只做 API Key 供应商；配置接入只给指引，不改写；不做插件系统。

### 3.9 决策 9：为什么不用 YARP / Microsoft.Extensions.AI

- **YARP**：通用反向代理，抽象在路由/集群/负载均衡层；本项目需要 SSE 事件级重写、首内容前故障转移、按客户端协议重新编码，YARP 的中间件模型不合适。直接用 Kestrel + `SocketsHttpHandler` 更贴近。
- **Microsoft.Extensions.AI**：`IChatClient` 抽象会丢掉 prompt cache 标记、reasoning 签名、`service_tier`、供应商特定 usage 等 Agent 场景的关键细节。IR 必须自己定义。
- **Kestrel**：AOT 支持（`CreateSlimBuilder`）、流式 flush、HTTP/2，探针已验证。

### 3.10 决策 10：为什么不是复刻 magpie 或直接用 Astra-Gate

| 维度 | magpie | Astra-Gate | 本方案 |
|---|---|---|---|
| 常驻内存 | 337MB（含 Bun） | 未实测（桌面进程 + 服务端） | 22MB 网关 + 26–35MB 按需 UI（AwAUI 空壳 26.4MB，完整界面待 M4） |
| 二进制 | 97.5MB | NativeAOT | 14–25MB 网关；桌面 all-in-one 单文件预计 18–22MB（AwAUI） |
| 范围 | 订阅、插件、70+ Agent、Library、MCP、Memory | 插件 SDK、企业 connect、Web/Electron | 4 协议 + API Key + 故障转移 + 用量 |
| 复杂度 | 28MB Go + 6,082 测试文件 | 多语言 workspace（.NET + pnpm） | 单一 .NET 方案 |

复刻 magpie 需要同时维护 Go 生态的经验库和全部外围功能，工期与体积都不可控；Astra-Gate 已经证明路线可行，但其范围与"最小"定位冲突。本方案只取 magpie 的架构精华，把"轻"做成可量化的差异。

### 3.11 反方观点与回应

| 反方观点 | 回应 |
|---|---|
| "为什么不直接一个进程，简单？" | 同进程会绑定生命周期：关窗即停网关、UI 崩溃带走网关流、桌面升级中断在途请求；AwAUI 同进程预估 48–57MB（22MB 网关 + 26–35MB UI，待 M4 实测）已逼近 50MB 预算，双进程常驻只有约 22MB 网关。双进程只多约 300 行控制 API/生命周期代码，保留 `--embedded` 给极简用户。 |
| "JSONL 会不会慢？" | 本地单用户每天 <10 万行；追加写 O(1)，启动聚合 O(n) 在 100 万行内 <1 秒；查询走内存索引。SQLite 的查询优势在本场景用不上。 |
| "单 AOT 文件释放内嵌网关会不会被杀软误报？" | AwAUI 路径无 `.so` 自解压，只释放内嵌的 `keywing` 二进制到用户缓存并校验 SHA-256；发布物做代码签名；同时提供独立 `keywing` + 桌面的分体模式与服务化安装作为替代。 |
| "AwAUI 软件渲染会不会卡？" | 仪表盘以列表、表单、图表为主；AwAUI 空壳在 Xvfb 软件渲染下 RSS 26.4MB、无 GPU 依赖；可切 GPU；M0 用真实三页与滚动列表实测帧率。 |
| "为什么不做 Linux 托盘？" | AwAUI 有 `Platform.Tray`（含 Flatpak/Snap 声明）但 Linux 发行版仍要实测；常驻托盘还要算上桌面进程，网关 + 桌面合计 48–57MB（AwAUI，待测）仍可能超过 <50MB 目标。Linux 默认不做托盘，保留实验开关；用户可用 `keywing ui` 或桌面快捷方式。 |
| "为什么不做订阅？" | 厂商条款风险 + 上游随时封堵 + 架构复杂度上升一个量级；本方案定位 API Key 供应商。 |
| "为什么不做 Agent 配置改写？" | 7.5MB 代码、每个 Agent 持续变化；第一版给配置片段即可，用户复制一次。 |
| "为什么不用 Microsoft.Extensions.AI？" | 会丢 prompt cache / reasoning 签名 / service_tier 等语义，无法做保真转换。 |
| "为什么不用 YARP？" | 需要 SSE 事件级重写与首内容前切换，通用反向代理抽象不匹配。 |
| "为什么不用 SQLite 静态链接？" | 依赖非官方第三方包；单文件目标下 JSONL 更简单可审计。 |
| "为什么不做 WebSocket Responses？" | v1 返回 426，Codex 自动回退 HTTP（magpie 在 #4058 之前也如此）；v1.1 再实现。 |
| "为什么 macOS 不放单文件？" | macOS 惯例是签名公证的 `.app` bundle；bundle 内仅一个 AOT 可执行文件（无外部 dylib），内嵌网关在运行时释放到缓存并 spawn。 |

### 3.12 决策矩阵汇总

| 决策点 | 选定 | 主要理由（实测/证据） | 主要代价 |
|---|---|---|---|
| 进程模型 | 双进程 + 单 AOT 文件分发 | 常驻 22MB、关窗释放 UI、故障域隔离；all-in-one 单文件内嵌网关 | 控制 API + 生命周期约 300 行；首次运行释放内嵌网关 |
| 桌面 UI 栈 | AwAUI 0.4.2（唯一栈） | 空壳 AOT 11.92MB、RSS 26.4MB、无 `.so`、原生三材质、Fluent 控件 | 0.x 迭代快，需锁版与 M0 质量门禁 |
| 协议层 | IR + 同协议直通 | 0.94MB 扫描 0.08–0.55ms；避免 0.1–0.3s CPU | 需要维护直通与 IR 两条路径 |
| 故障转移 | 首内容前缓冲 | 探针 PASS；p50 0.10–0.19ms | 首内容前延迟增加一个缓冲周期 |
| 存储 | JSON/JSONL | SQLite AOT 多一个 .so | 查询能力弱（内存聚合补足） |
| 网关 CLI | `System.CommandLine` 3.0.1 | 官方 MIT、无传递依赖、自动帮助与补全、AOT 友好 | 多一个极小依赖，计入体积门限 |
| 请求 ID | BCL UUIDv7（`Guid.CreateVersion7()`） | 时间有序、零自研代码 | 无 |
| 测试框架 | TUnit 1.96.0 | 编译期源生成、原生 AOT、默认并行、断言信息可读 | 生态较新，按 TUnit 约定编写测试 |
| 桌面打包 | 单 AOT 文件（内嵌压缩 keywing） | AwAUI 11.92MB 单文件、无 `.so`；ldd 仅 libc/libm | 首次运行释放内嵌网关；macOS 用 `.app` 单可执行文件 |
| 渲染 | Linux 默认软件渲染，可切 GPU | AwAUI 空壳 26.4MB（Xvfb 软件渲染） | GPU 路径与复杂动效待 M0 复测 |
| 托盘 | Windows/macOS 托盘，Linux 默认关闭 | AwAUI `Platform.Tray`（IsSupported 探测） | Linux 常驻内存仍可能超过目标 |
| 范围 | API Key only | 订阅有封号风险；Agent 接线 7.5MB | 少一部分用户想要的功能 |
| Responses 状态 | 内存历史 + 展开 | 兼容 `previous_response_id` | 内存上限 256MB |
| WebSocket | v1 返回 426 | Codex 自动回退 HTTP | 少一个优化路径 |

### 3.13 约束满足度核对

| 约束 | 方案如何满足 | 证据 |
|---|---|---|
| 单文件 | `keywing` 原生单 AOT 文件；`keywing-desktop` 单个 all-in-one AOT 文件（内嵌压缩 keywing） | 14.18MB；AwAUI 空壳 11.92MB（完整界面与内嵌后待 M4 实测） |
| 零依赖 | NativeAOT 自包含运行时；AwAUI 无第三方原生 `.so`（ldd 仅 libc/libm）；无 Node/Bun | 网关与 AwAUI 探针可执行文件直接运行 |
| 亚 50MB 常驻 | 常驻网关 22.1MB；桌面按需（AwAUI 空壳 26.4MB，完整界面待复测） | 实测 / 待 M4 |
| .NET 11 | SDK 11.0.101，net11.0 | 网关与 AwAUI 0.4.2 探针均已编译运行 |
| 桌面 UI 栈 | AwAUI 0.4.2（唯一栈，锁版本） | 0.4.2 探针 0 警告，Xvfb 软件渲染运行正常 |
| 无 WebView | AwAUI 纯 C# 自研渲染 | 网关与 AwAUI 探针均无 WebView 依赖 |
| 高性能 | 同协议直通 + 顶层扫描 + 零反射 | p50 0.10–0.19ms |
| 轻量 | 14–25MB 网关；桌面单文件 11.92MB（AwAUI 空壳） | 实测（完整界面待 M4） |

### 3.14 决策 11：桌面 UI 栈 —— AwAUI 0.4.2（唯一技术栈）

**结论：** 桌面端唯一 UI 栈为 AwAUI 0.4.2（中央包管理精确锁定，禁止浮动版本），以 `.awaui` + `AwAUI.Controls`/`AwAUI.Themes.Fluent` 为唯一组件栈（不混用 Shadcn，不引用 `AwAUI.WebView`）。

**选择依据（本项目实测与官方能力核对）：**

| 维度 | AwAUI 0.4.2 | 对本项目的意义 |
|---|---|---|
| 渲染与依赖 | 纯 C# 自研（D3D11 / Metal / GLES / Vulkan + 纯 C# 软件回退），无 SkiaSharp/HarfBuzzSharp 等原生图形库 | 单文件、零依赖（`ldd` 仅 libc/libm） |
| 本机 AOT 空壳实测 | 单文件 11.92MB；Xvfb 软件渲染 RSS 26.4MB（PSS 21.5MB，匿名 8.6MB）；发布 0 警告 | 满足桌面单文件 ≤45MB 与 UI RSS ≤50MB 目标的前提 |
| 控件与主题 | `AwAUI.Controls` + `AwAUI.Themes.Fluent`（Fluent 默认主题、高对比度、紧凑密度）；`AwAUI.Controls.DataGrid`、`AwAUI.Charts` | 7 页控制台全部控件与图表来自同一 Fluent 体系 |
| 窗口材质 | `WindowBackdrop.Mica`、`MicaAlt`、`Acrylic` 原生枚举与运行时切换；`Window.Theme` 同步原生标题栏 | 原型三材质与浅/深色直接落地 |
| 托盘与系统服务 | `Platform.Tray`（Win/macOS/Linux 声明，含 Flatpak/Snap）、`Platform.Files`、`Platform.Dialogs`、`Platform.Launcher`、`Platform.Clipboard`、`Platform.Notifications`、`Platform.Preferences`、`Platform.HotKeys`（均带 `IsSupported`） | 跨平台系统能力统一入口，不手写平台互操作 |
| 标记与状态 | `.awaui`（编译期 Roslyn 源生成）+ `State<T>`/`Computed<T>`/`[Motion]`；纯 C# `Component.Build()` | 无反射绑定、AOT 安全 |
| 测试与调试 | `AwAUI.Headless` 无窗口键鼠测试；Debug 内建 DevTools（元素树、CSS、布局、帧慢放） | 界面交互与布局进 CI，问题可本地复现 |
| 许可与节奏 | MIT；0.4.2 为 2026-12-31 版本 | 可商用与审计；0.x 迭代通过锁版与门禁管理 |

**评估过的其他路线（按类别不采用）：**

- WebView/Electron 类：与"无 WebView、无 Node/Bun、亚 50MB"目标冲突；
- WinUI/WPF/MAUI：平台覆盖不全（WinUI/WPF 仅 Windows，MAUI 以移动端为主且需要原生依赖与更大体积）；
- 基于 Skia 的 XAML 桌面框架：体积更大且需随附原生图形库，与单文件零依赖目标冲突。

**M0 质量门禁（全部通过才进入 M1；任一未通过则阻塞并在 AwAUI 层修复）：**

- 三页探针（模型目录页、用量图表页、调试台页，直连真实控制 API）：软件渲染与 GPU 两种路径下三页探针构建（尚未内嵌网关）单文件 ≤ 30MB、空闲 RSS ≤ 50MB；
- Windows 11 三材质（Mica / Mica Alt / 亚克力）切换与 Snap Layouts 正常；
- 中文输入法输入与中英混排显示正常，Narrator/Orca 可读；
- 100 次启动浸泡无崩溃；AOT 0 警告（IL2xxx/IL3xxx/IL3058）；`AwAUI.Headless` 核心交互测试通过。

all-in-one（含内嵌网关载荷）的 ≤45MB 体积门限与 `--embedded` 实测在 M4 验收（2.2）；M0 三页探针为未内嵌网关的构建。

**0.x 版本风险控制：** 精确锁定 0.4.2 并提交 lock 文件；升级走独立分支并跑全量门禁；仅在修复已复现缺陷或需要新能力时升级，必要时以本地补丁分支维护；平台能力统一经 `Platform.*` 封装，页面层不散落直接调用内部实现，降低升级时的改动面。

---

## 4. 总体架构

### 4.1 进程与数据流

```
Claude Code / Codex / Gemini CLI / OpenCode / curl
   │  OpenAI Chat · OpenAI Responses · Anthropic Messages · Gemini
   ▼
┌─────────────────────────────────────────────────────────────┐
│ keywing（单 AOT 文件，Kestrel，常驻 ~22MB）                  │
│                                                             │
│  接入层   /v1/chat/completions  /v1/responses               │
│           /v1/messages          /v1/messages/count_tokens   │
│           /v1beta/models/{m}:*  /v1/models                  │
│           /api/*（控制面）                                   │
│                                                             │
│  协议层   ┌─ 同协议直通（原始字节 + 顶层扫描）               │
│           └─ 跨协议：解码 → IR → 目标编码器                  │
│                                                             │
│  路由层   候选池 → 策略（顺序/轮询/最少使用/加权）            │
│           → 会话粘性 → 休息过滤 → holdWriter 故障转移        │
│                                                             │
│  状态     Responses 历史 · 休息状态 · 用量聚合               │
│                                                             │
│  上游层   SocketsHttpHandler（HTTP/2，每供应商一池）         │
│                                                             │
│  存储     config.json · usage.jsonl · state.json             │
└─────────────────────────────────────────────────────────────┘
        ▲ 控制 API（127.0.0.1 + token）
        │
┌─────────────────────────────────────────────────────────────┐
│ keywing-desktop（AwAUI 0.4.2，按需启动，空壳 RSS 26.4MB）    │
│   Providers · Routing · Models · Usage · Quickstart · Lab   │
│   Settings · Platform.Tray(Windows/macOS) · --embedded 可选  │
│   单 AOT 文件内嵌 Brotli 压缩 keywing，释放后 spawn 独立进程 │
└─────────────────────────────────────────────────────────────┘
```

### 4.2 模块职责与依赖规则

| 模块 | 职责 | 依赖 |
|---|---|---|
| `Keywing.Core` | IR、四个 codec、SSE、路由、故障分类、上游客户端、用量、Responses 历史 | 无 ASP.NET、无 UI 框架 |
| `Keywing.Contracts` | 控制 API DTO、`JsonSerializerContext` | 无 |
| `Keywing.Server` | Kestrel 接入、控制 API、CLI、配置加载 | Core + Contracts |
| `Keywing.Desktop` | AwAUI 视图（`.awaui`）、内嵌网关释放、进程生命周期、`Platform.*` 系统服务 | Contracts（HTTP 客户端） |
| `Keywing.Desktop.Core` | 控制 API 客户端、状态与偏好模型 | Contracts |

规则：

- Core 不引用 ASP.NET 与任何 UI 框架（AwAUI），保证无头单文件体积；
- Desktop 不引用 ASP.NET，避免把服务端依赖打进 UI；
- 所有 JSON 走源生成，按程序集分别注册 `JsonSerializerContext`；
- 所有跨进程调用走本地 HTTP + token，UI 不直接读写 `config.json`；
- 桌面端运行时只通过 `Platform.*` 调用系统能力，不直接写平台原生 API，便于无头测试与平台差异隔离。

### 4.3 部署形态

| 形态 | 进程 | 适用场景 |
|---|---|---|
| 单文件桌面（默认） | `keywing-desktop`（内嵌并释放 `keywing`）+ `keywing serve` | 本机日常使用；用户只下载一个文件，运行时保持双进程隔离 |
| 无头 | `keywing serve` 独立单文件 | 服务器、容器、后台常驻、CLI |
| 一体（可选） | `keywing-desktop --embedded` 同进程 | 接受关窗即停网关的极简用户（预估 48–57MB，M4 实测） |
| 分体（开发/高级） | `keywing-desktop` + 同目录独立 `keywing` | 开发调试、网关独立升级、系统服务托管 |

### 4.4 请求生命周期（以 Claude Code → DeepSeek 为例）

1. 客户端 `POST /v1/messages`，带 `x-api-key`、`anthropic-version`、`anthropic-beta`。
2. 接入层读取协议类型；解析模型名（别名/组）；读顶层字段（`model`、`stream`）。
3. 解析候选：`group/coding` → `deepseek/deepseek-chat`（Chat 协议）或 `kimi/kimi-k2`（Chat 协议）。
4. 会话键提取（`x-claude-code-session-id` 等）→ 粘性候选。
5. 休息过滤 → 选第一个可用候选；无可用则 429/503 按客户端协议返回。
6. 协议不同 → 解码 Anthropic 请求为 IR → 编码为 Chat 请求；模型名替换为 `deepseek-chat`。
7. 上游请求（`SocketsHttpHandler`，`ResponseHeadersRead`），进入 hold 阶段。
8. 读 SSE：分类事件；首内容前错误 → 换下一个候选；首内容 → 提交响应头，缓冲字节写出，后续原始字节直写 + usage 嗅探。
9. 结束时记 `usage.jsonl`（请求别名、上游模型、token、成本、延迟、失败转移次数）。
10. 客户端收到完整的 Anthropic 格式流（事件名、`message_start`、`content_block_delta`、`message_delta`、`message_stop`）。

### 4.5 与 magpie 的差异

| 维度 | magpie | 本方案 |
|---|---|---|
| 语言/运行时 | Go + Bun 插件宿主 | .NET 11 NativeAOT |
| 常驻 | 337MB | 22MB 网关 + 26–35MB 按需 UI（AwAUI 空壳 26.4MB，完整界面待 M4） |
| 订阅 | 支持（部分迁移） | 不支持 |
| Agent 接线 | 70+ 自动改写 | 只给配置片段 |
| 插件 | Bun 子进程 | 无 |
| GUI | Wails + WebView + 16MB JS | AwAUI 0.4.2 原生自绘（`.awaui` + CSS，无 WebView） |
| 协议 | 4 种 + 图片/视频/音频/Realtime | 4 种（文本/工具/思考/图片） |
| 路由 | 10+ 策略、配额感知、意图路由 | 4 策略 + 粘性 |
| 故障规则 | 数百条经验 | v1 规则表（20+ 条），数据驱动迭代 |
| 测试 | 6,082 文件 | 按本方案第 15 节 |
| 状态 | Responses 历史、WebSocket | v1 历史；WebSocket v1.1 |

---

## 5. 协议层详细设计

### 5.1 IR 定义

```csharp
namespace Keywing.Core.Protocol;

public enum ProtocolKind { Chat, Responses, Anthropic, Gemini }

public enum PartKind { Text, Image, File, ToolCall, ToolResult, Thinking, Search }

public sealed class Part
{
    public required PartKind Kind { get; init; }
    public string? Text { get; init; }
    public string? MediaType { get; init; }
    public ReadOnlyMemory<byte> Data { get; init; }
    public string? Url { get; init; }
    public string? Id { get; init; }
    public string? Name { get; init; }
    public string? CallId { get; init; }
    public ReadOnlyMemory<byte> Args { get; init; }   // tool_call 参数的 JSON 原始字节
    public bool IsError { get; init; }
    public string? Signature { get; init; }           // thinking 签名（Anthropic / Gemini）
    public string? SignedBy { get; init; }
    public bool Freeform { get; init; }               // custom/freeform 工具调用（input 为字符串）
}

public sealed class Message
{
    public required string Role { get; init; }        // system | user | assistant | tool
    public List<Part> Parts { get; init; } = [];
}

public sealed class Tool
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public ReadOnlyMemory<byte> Schema { get; init; } // JSON Schema 原文
    public bool Freeform { get; init; }               // Responses/Chat custom（freeform）工具
    public string? Format { get; init; }              // grammar 等原始 format JSON
}

public sealed class Request
{
    public required ProtocolKind Source { get; init; }
    public required string Model { get; init; }
    public List<Message> Messages { get; init; } = [];
    public string? System { get; init; }
    public List<Tool> Tools { get; init; } = [];
    public string? ToolChoice { get; init; }
    public bool Stream { get; init; }
    public int? MaxTokens { get; init; }
    public double? Temperature { get; init; }
    public string? Effort { get; init; }
    public string? ServiceTier { get; init; }
    public ReadOnlyMemory<byte> RawBody { get; init; } // 同协议直通时用
}

public enum EventKind
{
    Start, TextDelta, ThinkingDelta, ToolStart, ToolArgsDelta,
    Stop, Usage, Error, Done
}

public readonly record struct Usage(
    int Input, int Output, int CacheRead, int CacheWrite, int Reasoning);

public readonly record struct Event(
    EventKind Kind,
    string? Text = null,
    string? Id = null,
    string? Name = null,
    string? Stop = null,
    Usage Usage = default,
    int? Status = null,
    string? Code = null,
    TimeSpan? RetryAfter = null);
```

### 5.2 四种协议线格式速查

| 项 | OpenAI Chat | OpenAI Responses | Anthropic Messages | Gemini |
|---|---|---|---|---|
| 入口 | `POST /v1/chat/completions` | `POST /v1/responses` | `POST /v1/messages` | `POST /v1beta/models/{m}:generateContent` / `:streamGenerateContent?alt=sse` |
| 系统 | `messages[role=system]` | `instructions` + `input[role=developer]` | `system` | `systemInstruction` |
| 输入 | `messages[]` | `input[]`（message/function_call/function_call_output/reasoning） | `messages[]`（content blocks） | `contents[]`（parts） |
| 输出文本 | `choices[].delta.content` | `response.output_text.delta` | `content_block_delta` / `text_delta` | `candidates[].content.parts[].text` |
| 思考 | `reasoning_content`（供应商扩展） | `reasoning` items + `encrypted_content` | `thinking` block + `signature` | `parts[].thought=true` + `thoughtSignature` |
| 工具调用 | `tool_calls`（`delta.tool_calls`） | `function_call` + `response.function_call_arguments.delta` | `tool_use` + `input_json_delta` | `functionCall` |
| 工具结果 | `role=tool` | `function_call_output` | `tool_result` block | `functionResponse` |
| 自定义工具 | `tools[].type=custom`（嵌套或 flat）；调用走 `tool_calls[].function` | `type=custom`；`custom_tool_call` / `custom_tool_call_output` | 无原生，映射为 `tool_use`（参数 `{"input":...}`） | 无原生，映射为 `functionDeclaration` |
| 托管工具 | 无 | `web_search`/`file_search`/`code_interpreter`/`image_generation`/`mcp` | `web_search_20250305`/`web_fetch_*`/`code_execution_*` | `googleSearch`/`codeExecution`/`urlContext` |
| 结束 | `finish_reason` + `[DONE]` | `response.completed` / `response.incomplete` / `response.failed` | `message_delta.stop_reason` + `message_stop` | `finishReason` |
| 用量 | `usage`（`prompt_tokens`/`completion_tokens`） | `response.usage` | `message_start`（输入/缓存）+ `message_delta`（输出） | `usageMetadata` |
| 缓存 | `prompt_tokens_details.cached_tokens` | `input_tokens_details.cached_tokens` | `cache_read_input_tokens` / `cache_creation_input_tokens` | `cachedContentTokenCount` |
| 错误 | `{"error":{...}}` | `response.failed` / `error` 事件 | `{"type":"error","error":{...}}` | `{"error":{...}}` |
| 鉴权 | `Authorization: Bearer` | `Authorization: Bearer` | `x-api-key` + `anthropic-version` | `x-goog-api-key` 或 `?key=` |
| 流式用法 | `stream:true`，可选 `stream_options.include_usage` | `stream:true` | `stream:true` | 路径 `:streamGenerateContent?alt=sse` |

### 5.3 字段级映射与能力矩阵

v1 支持集（`M`=映射，`P`=同协议透传，`D`=跨协议丢弃并记录 debug，`N`=v1 不支持）：

| 能力 | Chat | Responses | Anthropic | Gemini | 规则 |
|---|---|---|---|---|---|
| system | `messages[system]` | `instructions` / `developer` | `system` | `systemInstruction` | M |
| max output | `max_completion_tokens`（兼容 `max_tokens`） | `max_output_tokens` | `max_tokens`（必填） | `generationConfig.maxOutputTokens` | M；Anthropic 缺省填 8192（可配） |
| temperature / top_p | 同名 | 同名 | 同名 | `generationConfig` | M；越界按目标范围 clamp |
| stop | `stop` | 无 | `stop_sequences` | `generationConfig.stopSequences` | M；无对应则 D |
| tool choice | `tool_choice` | `tool_choice` | `tool_choice`（auto/any/tool/none） | `toolConfig.functionCallingConfig` | M（表见 5.8） |
| parallel tools | `parallel_tool_calls` | `parallel_tool_calls` | 隐式 | 隐式 | P/M；不支持则 D |
| 结构化输出 | `response_format` | `text.format` | 无原生 | `responseMimeType` / `responseSchema` | M；Anthropic 目标 D |
| reasoning effort | `reasoning_effort` | `reasoning.effort` | `thinking.budget_tokens` / `output_config.effort` | `thinkingConfig.thinkingBudget` | M（表见 5.7） |
| stream | `stream` | `stream` | `stream` | 路径 `:streamGenerateContent?alt=sse` | P/M |
| 用量包含 | `stream_options.include_usage` | 流内自动 | 流内自动 | 流内自动 | 见 5.6 |
| 状态 | `store` | `store` / `previous_response_id` | 无 | 无 | 见 5.12 |
| prompt cache | `prompt_cache_key`（上游支持时） | `prompt_cache_key` | `cache_control` 标记 | `cachedContent` | P/M；Gemini 缓存 N |
| 元数据/用户 | `metadata` / `user` | `metadata` / `user` | `metadata.user_id` | 无 | P/M；D 兜底 |
| service tier | `service_tier` | `service_tier` | `service_tier` | `serviceTier` | P/M |
| 图像 | `image_url`（data URL/URL） | `input_image` | `image` block（base64/URL） | `inlineData` / `fileData` | M（见 5.9） |
| 文件/PDF | `{"type":"file","file":{file_data,filename}}`（内联 PDF） | `input_file` | `document` | `inlineData` / `fileData` | M；Chat 保留内联 PDF；跨供应商的 `file_id` 丢弃并记 warn |
| 思考签名 | 无 | `encrypted_content` | `signature` | `thoughtSignature` | 仅同协议 P；跨协议 D（禁止伪造） |
| 工具结果 | `role=tool` | `function_call_output` | `tool_result` | `functionResponse` | M |
| 自定义工具 | `tools[].type=custom`（嵌套或 flat）；调用走 `tool_calls[].function` | `type=custom`；`custom_tool_call` / `custom_tool_call_output` | 映射为 `tool_use`（参数 `{"input":...}`） | 映射为 `functionDeclaration` | M；见 5.8 |
| 托管/服务器工具 | 无 | `web_search`/`file_search`/`code_interpreter`/`image_generation`/`mcp` | `web_search_20250305`/`web_fetch_*`/`code_execution_*` | `googleSearch`/`codeExecution`/`urlContext` | 同协议 P；跨协议 D 并记 warn |

**转换原则：**

1. 同协议保真：未知字段、beta 字段、供应商扩展一律透传；
2. 跨协议有损但显式：只映射已知字段，未映射的字段记 debug 日志（不静默）；
3. 不伪造签名/加密字段/思考块；
4. 供应商特定扩展（如 `reasoning_content`）在跨协议时按 5.7 处理；
5. 任何转换都不修改工具调用 ID 的配对关系；跨协议重映射见 5.8；
6. 自定义（freeform）工具跨协议时映射为函数工具（参数 `{"input":"<原始字符串>"}`），回程还原为 custom 工具调用，不丢输入文本。

### 5.4 同协议直通

触发条件（全部满足）：

1. 客户端协议 == 上游协议；
2. 模型解析到单一上游模型名（或无需改名）；
3. 未开启跨协议特性（如请求体脱敏）；
4. 不需要 IR 级统计（用量从 SSE 的 usage 字段轻量嗅探）。

协议选择顺序（跨协议时）：供应商原生支持客户端协议 → 同协议直通；否则按模型目录声明的首选协议（OpenAI/DeepSeek/xAI 等 Supports Responses 的模型优先 Responses，其余默认 Chat）；再否则任一已配置协议。运行时经 6.4 #5/#9 学到的 `protocolMemo` 覆盖上述顺序。

实现：

- 用 `Utf8JsonReader` 只读顶层 `model`、`stream`，跳过其余值；
- 需要改模型名时，在原始字节上替换顶层 `"model"` 的值（按 JSON 字符串转义规范）；不碰嵌套的同名字段；
- 请求体只保留一份 `ReadOnlyMemory<byte>`，所有重试共享；
- 响应读取：`SseParser` 逐事件解析，只检查 `type`/错误字段；提交后原始字节直写客户端，同时用轻量嗅探器提取 `usage`；
- 响应中的 `model` 字段保留上游真实模型名；用量日志同时记录请求别名与上游模型；
- 头处理：透传协议相关头（`anthropic-version`、`anthropic-beta`、`OpenAI-Beta`），保留客户端原始 `Accept`（同协议直通与 `count_tokens`；值为空或 `*/*` 时用网关默认），删除客户端鉴权头（`Authorization`、`x-api-key`、`x-goog-api-key`），替换为供应商 Key；不转发 `Cookie`、`Origin`、`Accept-Encoding`；
- 所有路径（含直通）在读体后、解析前做 5.18 的 UTF-8 与重复顶层键归一；
- 直通同样适用于 `/v1/messages/count_tokens`（同协议时）与 `/v1/responses/compact`（同协议 Responses 上游时）。

### 5.5 模型名解析与别名

解析顺序：

1. 预处理：去首尾空白；剥离 `[1m]`/`[2m]` 后缀（记为 1M 上下文意图，不参与 base 匹配）；解析尾部 `:<effort>`（如 `:high`、`:off`→`none`）；点号版本的 Claude id 归一为短横线（`claude-opus-4.6` → `claude-opus-4-6`）；`provider~model` 可还原为 `provider/model`；
2. `group/<id>` → 路由组；
3. `provider/model` → 直接模型（`model` 可含 `/`，按第一个 `/` 分割）；
4. 配置中的 `aliases`（不区分大小写匹配，映射到 `provider/model` 或 `group/<id>`）；`anthropic/<id>` 在直配未命中时去掉前缀重试；
5. 无匹配 → 404（`not_found_error`），错误附最多 3 个最接近的模型 id；错误消息列出可用模型但不超过 20 个。

`/v1/models` 的两种形态（`context_window` 等元数据仅在已知时返回；共享/LAN 调用方可关闭）：

- 请求带 `anthropic-version` 头或 `x-api-key`，或 UA 为 `claude-code/*` → Anthropic 形态：
  `{"data":[{"type":"model","id":"...","display_name":"...","created_at":"...","context_window":200000,"max_input_tokens":200000,"max_output_tokens":8192,"reasoning":true,"reasoning_levels":["low","medium","high"]}],"has_more":false,"first_id":"...","last_id":"..."}`
- 其他 → OpenAI 形态：
  `{"object":"list","data":[{"id":"...","object":"model","type":"model","created":0,"owned_by":"keywing","display_name":"...","context_window":200000,"max_input_tokens":200000,"max_output_tokens":8192,"reasoning":true,"reasoning_levels":["low","medium","high"],"modalities":{"input":["text","image"],"output":["text"]}}]}`
- `/v1/models/{id...}` 支持多段 id（`vendor/model`、`group/...`）与别名；未知 → 404；
- `?kind=` 接受 `chat`；v1 只提供 chat 模型，其他 kind 返回空列表。`?format=` 与 Codex 专用目录（`?client_version`、`/v1/codex/models`）列入 v1.1。

**Claude Code 模型发现**（兼容 magpie 的行为）：

- Claude Code 设置 `CLAUDE_CODE_ENABLE_GATEWAY_MODEL_DISCOVERY` 后请求 `GET /v1/models?limit=1000`（UA `claude-code/<version>`，`anthropic-version: 2023-06-01`），只保留匹配 `/(claude|anthropic)/i` 的 id；
- 对这类请求，不匹配的模型以别名 `anthropic/magpie-<n>` 列出（`display_name` 用配置的显示名），并在后续请求中把该别名映射回真实模型；
- 匹配的 id 原样列出；Claude Code 选择 1M 上下文时会请求 `<id>[1m]`，按上文剥离后缀并记录 1M 意图；
- 其他客户端看到的 id 不变。

**模型目录**：内置 `catalog.json`（上下文窗口、价格、能力），用户可在 `config.json` 覆盖。未知模型不做上下文检查、不算成本（显示 `—`）。

### 5.6 SSE 与流式

- 上游解析：`System.Net.ServerSentEvents.SseParser`（.NET 11 内置，已验证）；容错兜底：部分供应商直接输出裸 JSON 行（无 `data:` 前缀）时按行解析；
- 写出：`Content-Type: text/event-stream; charset=utf-8`、`Cache-Control: no-cache`、`X-Accel-Buffering: no`；每个事件后 `FlushAsync`；
- keepalive：上游 15 秒无事件时向客户端写 `: keepalive\n`（不带空行，避免 openai-go v2 把空行当事件而报错——magpie `sse.go:116` 的经验）；
- `[DONE]` 只在 OpenAI Chat 协议输出；跨协议转换时不透传；
- 多行 `data:` 按 SSE 规范用 `\n` 连接；
- 单事件上限 64MB（防内存滥用）；超限按上游错误处理；
- 流完整性：上游流在终止事件前关闭按截断处理——首内容前换候选，提交后写协议对应 error 事件；禁止补发正常终止事件（`[DONE]`/`message_stop`/`response.completed`）；`response.incomplete` 仅在 `incomplete_details.reason=max_output_tokens` 时算正常终止；
- 累计上限（跨协议转换，按单个回复全部尝试累计）：文本/思考/工具参数 ≤ 64MB，含图片/检索 ≤ 256MB，原始直通流 ≤ 1GB；超限写 error 事件并结束，不再重试；
- UTF-8：非法序列替换为 U+FFFD，不中断流；
- **Anthropic 流式用量**：`message_start.message.usage` 只放输入与缓存（`input_tokens`、`cache_*`），`message_delta.usage` 放输出；上游输入为 0 时不要用本地估算补齐（Claude Code 会相加两处，估算会让它在半上下文就压缩）；上游返回的 `null` 计数归一为 0；
- **Chat 用量**：客户端未设 `stream_options.include_usage` 时，向上游注入 `include_usage: true`，在转发时扣留并解析"仅含 usage 的空 choices 块"，若客户端未要求则不转发该块；客户端要求则原样转发。非流式响应直接解析 body 中的 usage。

### 5.7 思考/推理与签名

| 协议 | 表示 | 签名/不透明字段 | 跨协议规则 |
|---|---|---|---|
| Anthropic | `thinking` block + `thinking_delta` | `signature`（`signature_delta`） | 同协议原样回传；跨协议丢弃 thinking 块 |
| Responses | `reasoning` item + summary | `encrypted_content`（`include` 要求时） | 同协议原样回传；跨协议只保留 summary 文本 |
| Gemini | `thought` part | `thoughtSignature` | 同协议原样回传；跨协议丢弃 |
| Chat | 供应商扩展 `reasoning_content` | 无标准签名 | 同协议透传；跨协议按普通文本或丢弃（配置） |

规则：

- 不透明字段只能回到签发它的供应商；跨供应商时丢弃并记 debug；
- 不伪造思考块或签名；
- 未签名思考：Anthropic 兼容中继（如 OpenRouter 的 Messages API）要求 `thinking` 块必须带 `signature` 时，对无签名块输出 `""`；仅目标明确要求时启用，有签名仍原样回传；
- `redacted_thinking` 块与 `signature_delta` 同协议透传，跨协议丢弃并记 warn；
- reasoning effort 映射：Chat `reasoning_effort` ↔ Responses `reasoning.effort` ↔ Anthropic `output_config.effort` / `thinking.budget_tokens` ↔ Gemini `thinkingConfig.thinkingBudget`；无法映射时用目标默认值，并记录；
- 思考预算被目标拒绝（400/422 提到 budget/thinking）时，降级为无预算或最低档重试一次并记录；
- 推理耗尽输出预算：`finish_reason=length`/`max_tokens` 且只有思考、无文本与工具调用时，同候选放宽一次上限（到模型 `max_output_tokens`，不超过窗口余量；至少比原值多 25%）；同请求同模型只放宽一次，成功经验记忆 1 小时；不记为故障、不休息 Key（见 6.4 #20）。

### 5.8 工具调用

- **ID**：同协议保留原 ID；跨协议生成 `call_` + 请求内序号/hash，字符集 `[A-Za-z0-9_-]{1,64}`，同一会话内不得与历史 ID 冲突（翻译回复加轮次盐）；维护 `客户端 ID ↔ 上游 ID` 映射，工具结果按映射回填；
- **并行调用**：支持同一轮多个 tool call，保持顺序；Gemini 并行 `functionCall` 按到达顺序输出，不重排；
- **流式参数**：Chat `delta.tool_calls[].function.arguments`、Responses `response.function_call_arguments.delta`、Anthropic `input_json_delta`、Gemini `functionCall.args`（默认一次性）；若请求显式开启 `toolConfig.functionCallingConfig.streamFunctionCallArguments`（Vertex/Gemini 3+，排除 3.1 Flash-Lite）才处理 `partialArgs` + `willContinue` 分片，不支持的目标剥离该开关；自定义工具输入增量是 Responses `response.custom_tool_call_input.delta/.done`，跨协议映射到同一工具参数流；
- **自定义（freeform）工具**：Responses `{type:"custom", name, description, format}` 的调用项是 `custom_tool_call{input:string}`，结果为 `custom_tool_call_output`；Chat 形状是 `tools[].type="custom"`（OpenAI 嵌套 `custom:{...}`，Cursor flat `{name,format}`）；跨协议时作为函数工具发出，参数 `{"input":"<原始字符串>"}`，工具描述附 grammar 说明，回程还原为 custom 调用/事件；历史中的 custom 调用与结果同样配对转换；
- **schema 翻译**：

| 协议 | 工具定义形状 |
|---|---|
| Chat | 函数 `tools[].function{name, description, parameters}`；自定义 `type:"custom"`（嵌套或 flat） |
| Responses | 函数 `type:"function"`；自定义 `type:"custom"`；托管工具 `web_search`/`file_search`/`code_interpreter`/`image_generation`/`mcp` |
| Anthropic | 函数 `{name, description, input_schema}`；服务端工具 `{type:"web_search_20250305",...}` |
| Gemini | `functionDeclarations[]{name, description, parameters}`；内置工具 `googleSearch`/`codeExecution` |

- **schema 上限**：展开 `$ref` 时要同时限制深度与展开后的总量（magpie：提供给模型的形态 ≤ 4MB，展开中间体 ≤ 16MB，总量 ≤ 64MB）；遇环或超限 → 400，不做指数展开；
- **托管/服务器工具**：同协议透传；跨协议不翻译，丢弃并记 warn（可配置为 400），避免静默丢失搜索/代码执行结果；
- **tool_choice 映射**：

| IR | Chat | Responses | Anthropic | Gemini |
|---|---|---|---|---|
| auto | `"auto"` | `"auto"` | `{"type":"auto"}` | `AUTO` |
| none | `"none"` | `"none"` | `{"type":"none"}` | `NONE` |
| required | `"required"` | `"required"` | `{"type":"any"}` | `ANY` |
| 指定工具 | `{"type":"function","function":{"name":x}}` | `{"type":"function","name":x}` | `{"type":"tool","name":x}` | `{"mode":"ANY","allowedFunctionNames":[x]}` |

- `strict`：目标支持则传，不支持则丢弃并记录；
- 循环保护：同一会话连续重复相同工具调用且结果相同达到阈值时先注入一次提醒，再次重复则停止该轮并返回明确错误（可配置关闭；最多跟踪 64 个并行调用，避免费用失控）；
- Claude Code 的 `tool_reference`/延迟工具：同协议透传，跨协议丢弃。

### 5.9 图像与文件

- 图像：base64 或 URL。Chat `image_url`（data URL 或 http URL）、Responses `input_image`、Anthropic `image`（base64 或 URL）、Gemini `inlineData`（base64）或 `fileData`（已上传 URI）；
- 跨协议时：base64 直接转；URL 仅在目标支持 URL 时透传；目标只支持 base64 且客户端给 URL 时**不主动下载**（避免 SSRF），返回明确错误或丢弃并记录（可配置允许下载 + 域名白名单）；
- 文件/PDF：Responses `input_file`（`file_data` data URL 或 `file_id`）、Anthropic `document`（base64/URL/纯文本）、Gemini `inlineData`/`fileData`、Chat `{"type":"file","file":{"file_data":...,"filename":...}}`（内联 PDF 保留）；
- 跨协议：内联 base64/文本直接转换；`file_id`/已上传 URI 仅同供应商可用，跨供应商丢弃并记 warn（或 400）；URL 文档仅在目标支持 URL 时透传；
- 限制：单请求体上限见 5.18（默认 64MB，可配）；单图 ≤ 20MB；超过返回 413 `request_too_large`。

### 5.10 提示缓存

- Anthropic：`cache_control` 标记同协议透传；跨协议转到 Anthropic 时，在 system 最后一个 block 与最后一条 user 消息上补 `{"type":"ephemeral"}`（可配置开关，默认开）；
- Responses/Chat：`prompt_cache_key` 同协议透传；跨协议转到支持 `prompt_cache_key` 的 Chat 时带上；
- Gemini `cachedContent`：v1 不支持（丢弃并记录）；
- 会话粘性（6.3）是缓存命中的前提：同一会话尽量固定同一供应商/Key。

### 5.11 错误模型

- 首内容前失败：按客户端协议返回错误 JSON，HTTP 状态取最后一个候选的状态（无法确定时 502/503）；
  - Anthropic：`{"type":"error","error":{"type":"...","message":"..."}}`
  - OpenAI：`{"error":{"type":"...","message":"...","code":"..."}}`
  - Gemini：`{"error":{"code":...,"message":"...","status":"..."}}`
- 提交后失败：以 SSE error 事件写入流（Anthropic `event: error`、Responses `response.failed`、Chat `data: {"error":...}`），然后关闭流；
- `Retry-After` 透传；
- 上游错误体原样透传前做脱敏（移除可能回显的 Key）；
- 错误中带 `provider` 与 `requestId`（调试友好）。

**状态与错误码映射（网关生成）：**

| 条件 | HTTP | Anthropic `error.type` | OpenAI `error.type` / `code` | Gemini `status` |
|---|---|---|---|---|
| 模型不存在 | 404 | `not_found_error` | `not_found_error` / `model_not_found` | `NOT_FOUND` |
| 请求非法 | 400 | `invalid_request_error` | `invalid_request_error` | `INVALID_ARGUMENT` |
| 上下文超限（归一） | 400 | `invalid_request_error`（message 前缀 `prompt is too long:`） | `invalid_request_error` / `context_length_exceeded` | `INVALID_ARGUMENT` |
| 鉴权失败 | 401 | `authentication_error` | `authentication_error` / `invalid_api_key` | `UNAUTHENTICATED` |
| 无权限 | 403 | `permission_error` | `permission_error` / `permission_denied` | `PERMISSION_DENIED` |
| 限流 / 全部 Key 休息中 | 429 | `rate_limit_error` | `rate_limit_error` / `rate_limit_exceeded` | `RESOURCE_EXHAUSTED` |
| 过载 | 529 | `overloaded_error` | `overloaded_error` / `server_error` | `UNAVAILABLE` |
| 上游错误 | 502 | `api_error` | `api_error` | `INTERNAL` |
| 超时 | 504 | `api_error` | `api_error` / `timeout` | `DEADLINE_EXCEEDED` |
| 请求体过大 | 413 | `request_too_large` | `request_too_large` | `INVALID_ARGUMENT` |

- 413 文案说明这是请求体字节上限（与模型上下文无关），建议 `/compact` 压缩会话或减少图片；所有协议形状都用 `request_too_large`（Pi 等客户端据此自动压缩重试）；
- 上下文超限识别（各供应商的 prompt too long / context_length_exceeded / input too long 等文案）统一归一为 400 `context_length_exceeded`；Anthropic 形态 message 加 `prompt is too long:` 前缀；
- Responses 的 `response.failed`/`error` 事件 `code`：400 非溢出为 `invalid_prompt`，402/额度为 `insufficient_quota`，429 为 `rate_limit_exceeded`，溢出为 `context_length_exceeded`，其余 `server_error`（Codex 据此决定重试或停止）；
- 429/529 带 `Retry-After`（取所有候选剩余休息时间的最小值）；
- 错误中带 `provider` 与 `requestId`（调试友好）；生产响应头与消息不回显供应商内部 URL。

### 5.12 Responses 状态与 WebSocket

**`previous_response_id`：**

- 仅对成功的 Responses 回复（200，非 failed/cancelled）保存：`responseId → {input items, output items, provider/key, createdAt}`；
- `store: false` 的请求不保存；
- 作用域：调用方（客户端 Key 或 loopback 地址）；其他调用方拿不到；
- 上限：内存 256MB（LRU）、TTL 6 小时；重启丢失（丢失后返回 `previous_response_not_found`）；
- 收到带 `previous_response_id` 的请求：查表 → 把保存的 input+output 拼到新 `input` 前 → 移除 `previous_response_id` → 正常路由/转换；查不到 → 400 `previous_response_not_found`；
- v1 一律展开为全量对话再发上游（正确优先；不依赖上游的存储状态）；v1.1 可在"同供应商同 Key 且上游支持存储"时发送增量。

**`/v1/responses/compact`（v1 支持）：**

- `POST /v1/responses/compact` 与 `/responses/compact`：请求体同 Responses、非流式；响应是 `response.compaction` 对象，`output` 含保留的用户消息与压缩项（`compaction` item，带 `encrypted_content`）；
- 仅同协议转发到上游 Responses 的 `/responses/compact`（OpenAI 及兼容中继）；上游 404/405 或候选不是 Responses → 400，提示客户端在 `/responses` 末尾加 `{"type":"compaction_trigger"}` 走流式压缩或在本地压缩（Codex/Pi 均支持）；
- 压缩项的 `encrypted_content` 只能回传给生成它的供应商/Key，按内容哈希记录来源；后续带该压缩项的 `/responses` 优先路由到同一来源，缺失时返回 400 让客户端重新压缩。

**WebSocket：**

- v1：对 `/v1/responses` 的 WebSocket Upgrade 返回 `426 Upgrade Required`；普通 GET 返回 405 并带 `Allow: POST`。Codex 会自动回退到 HTTP（magpie 在 #4058 之前也是 426）；
- v1.1：支持 Codex 的 WebSocket 协议（`OpenAI-Beta: responses_websockets=...`）：
  - 每个 `response.create` 文本帧当作一次 `POST /v1/responses`（`stream:true`），去掉 `type`、`generate`，保留 `previous_response_id`；
  - 每个 socket 自己保存最近两轮对话，按 `previous_response_id` 展开；未命中返回 `previous_response_not_found`（Codex 会重开 socket 发全量）；
  - `generate: false`（预热）本地应答 `response.created` + `response.completed`；
  - `response.interrupt` 取消在途请求并回 `response.interrupt.accepted` + `response.incomplete`；
  - 回复事件逐帧文本；错误以 `error` 帧返回；关闭码 1001/1003/1011 按语义；
  - 二进制帧关闭 1003。

### 5.13 count_tokens

- `POST /v1/messages/count_tokens`；
- 计数对象与真实转发一致：先做 5.5 的模型后缀/别名归一、图像格式规整与工具配对修正；同协议转发时只替换模型名；
- 若候选上游是 Anthropic 且支持该端点：转发（同协议直通）；同协议下保留 `?beta=true` 与原始 `Accept`；
- 否则估算：`input_tokens = ceil(UTF8 字节数 / 4) + CJK 字符数调整 + tools schema 字节数 / 4`，返回 `{"input_tokens": N}`；
- 不因估算失败而报错；估算结果标注 `estimated: true`（日志）。

### 5.14 Claude Code 模型发现

见 5.5。补充：

- 触发条件：`GET /v1/models` 且（`anthropic-version` 头存在 或 UA 以 `claude-code/` 开头）；
- 只对该请求做别名改写，其他客户端不受影响；
- `/v1/models/{id...}` 同样支持（多段 id）；
- 模型 id 的 `display_name` 来自配置（默认同 id）；`<id>[1m]` 的 1M 上下文请求映射回同一模型。

### 5.15 客户端兼容性矩阵

| 客户端 | 协议 | 必须支持 | v1 | v1.1 |
|---|---|---|---|---|
| Claude Code | Anthropic Messages | 流式 thinking+签名；`cache_control`；`anthropic-beta`；`count_tokens`；`/v1/models` 发现；`[1m]`/effort 模型后缀；原始 `Accept`；usage 放置；`x-claude-code-session-id` 粘性；`metadata.user_id` | 全部 | — |
| Codex | OpenAI Responses | zstd 请求体；`/v1/responses/compact`；custom 工具（apply_patch/exec）；`store:false` 全量 input；`include`；`prompt_cache_key`；`reasoning.effort`；`text.format`；SSE 事件与错误 code | 全部（HTTP） | WebSocket、`previous_response_id` 增量 |
| Gemini CLI | Google Gemini | `:generateContent`/`:streamGenerateContent?alt=sse`；`systemInstruction`；`functionDeclarations`；`thoughtSignature`；并行 functionCall 顺序；`serviceTier`；`usageMetadata` | 全部 | 分片参数（`streamFunctionCallArguments`） |
| OpenCode / 其他 Chat 客户端 | OpenAI Chat | `stream_options.include_usage`；gzip/zstd 请求体；工具；图像 | 全部 | Google Interactions API（OpenCode 的 `google` provider 对新模型可能调用） |
| Cursor Agent（可选） | OpenAI Chat/Responses | flat `type:"custom"` 工具识别与回传 | custom 工具与 flat 形状识别 | Responses 形状 body 发 `/v1/chat/completions` 时按 `input` 改写（`messages` 为空/`null`） |
| curl / 官方 SDK | 任意 | 标准请求/响应 | 全部 | — |

### 5.16 跨协议流式事件映射

IR 事件流：`Start → (TextDelta | ThinkingDelta | ToolStart → ToolArgsDelta*)* → Stop + Usage → Done`。跨协议时，编码器只能以 IR 事件为输入，按客户端协议合成合法事件序列；**禁止直接改写上游 JSON 字段**。

| IR 事件 | Anthropic（客户端） | OpenAI Chat（客户端） | OpenAI Responses（客户端） | Gemini（客户端） |
|---|---|---|---|---|
| Start | `message_start`（id/model/role/输入与缓存 usage，不塞本地估算） | 首个 chunk `choices[0].delta.role="assistant"` | `response.created` → `response.in_progress` | 首个 chunk `candidates[0].content.role="model"` |
| TextDelta | 首次 `content_block_start`(text) → `content_block_delta`(`text_delta`) | `delta.content` | `response.output_item.added`(message) → `response.content_part.added` → `response.output_text.delta` | `parts[].text` |
| ThinkingDelta | `content_block_start`(thinking) → `thinking_delta` → `signature_delta`（有签名时） | `delta.reasoning_content`（扩展字段，可配关闭） | `reasoning` item + `response.reasoning_summary_text.delta` | `parts[].thought=true` |
| ToolStart | `content_block_start`(tool_use, id, name) | `delta.tool_calls[{index,id,type,function:{name,arguments:""}}]` | `response.output_item.added`(function_call) | `parts[].functionCall`（含 `id`） |
| ToolArgsDelta | `content_block_delta`(`input_json_delta`) | `delta.tool_calls[{index,function:{arguments}}]` | `response.function_call_arguments.delta` | `functionCall.args` 一次性；显式开启 `streamFunctionCallArguments` 时为 `partialArgs`+`willContinue` 分片 |
| CustomToolArgs | 映射为 tool_use 的 `input_json_delta` | `delta.tool_calls[].function.arguments`（`{"input":...}`） | `response.custom_tool_call_input.delta` → `.done` | 映射为 `functionCall` |
| Stop + Usage | `content_block_stop` → `message_delta`(stop_reason + 输出 usage) → `message_stop`；`null` 归一 0 | `finish_reason` chunk → usage chunk（若 `include_usage`）→ `[DONE]` | `response.output_text.done` → … → `response.completed`（含 usage） | 末 chunk `finishReason` + `usageMetadata` |
| Error | `event: error` + Anthropic 错误 JSON | `data: {"error":...}` | `response.failed`（终结）或 `error` 事件（带 5.11 的 code） | `{"error":...}`；首 part 前错误按 HTTP 语义 |
| Keepalive | `event: ping` | `: keepalive` 注释 | `: keepalive` 注释 | `: keepalive` 注释 |

**顺序与补齐约束：**

- Anthropic：每个 block 必须 `start → delta* → stop`，index 从 0 递增；`message_delta` 只能出现一次且在 `message_stop` 前；`ping` 可随时插入；
- Chat：`tool_calls[].index` 在整条流内稳定；`id`/`name` 只在首个 chunk 给出；`[DONE]` 必须最后；
- Responses：每个 output item 必须 `added → delta* → done`；自定义工具是 `output_item.added → custom_tool_call_input.delta* → custom_tool_call_input.done → output_item.done`；终结事件（`completed`/`incomplete`/`failed`）必须最后且唯一；
- Responses 未结束项补全：上游以 `response.completed` 结束但省略了部分 `output_item.done`（参数是完整 JSON 的 function call 或已完成的 custom tool），在 `response.completed` 前补发对应 `output_item.done`（及 `function_call_arguments.done`/`custom_tool_call_input.done`）；中断、失败或截断的回复不补；
- 只在末尾给 output：上游只在 `response.completed` 里给出完整 output 时，按顺序补发 `output_item.added → delta → done` 再发 `response.completed`，`response.output` 保留原值；
- OpenResponses 变体：把 `response.reasoning.delta/.done`、`response.reasoning_summary.*` 归一为 OpenAI 的 `response.reasoning_text.delta/.done`、`response.reasoning_summary_text.delta/.done`；读取 reasoning 时兼容 `item.content[].type=reasoning_text` 与 `item.summary` 两种位置；
- Gemini：`parts` 可交错；`finishReason` 在末 chunk；`usageMetadata` 可能每 chunk 出现（取最后一次）；并行 functionCall 按声明顺序输出；无 `finishReason` 的流按截断处理；流首 part 之前的错误映射为对应 HTTP 状态；
- 同协议直通不走此表；跨协议转换后的事件序列必须通过各协议 golden 快照测试。

### 5.17 请求头、鉴权与基础 URL 规则

**入站鉴权（客户端 → 网关）：**

| 协议 | 客户端头 | 处理 |
|---|---|---|
| Anthropic | `x-api-key: <key>` 或 `Authorization: Bearer <key>` | 若启用客户端 Key，校验；否则忽略 |
| OpenAI | `Authorization: Bearer <key>` | 同上 |
| Gemini | `x-goog-api-key: <key>` 或 `?key=<key>` | 同上；`key` 查询参数不转发 |
| 网关客户端 Key | `Authorization: Bearer kw-...` 或 `x-api-key: kw-...` | 校验哈希；通过后剥离，不转发上游 |

**出站鉴权（网关 → 供应商）：**

| 上游协议 | 注入头 | 透传头 |
|---|---|---|
| Chat / Responses | `Authorization: Bearer <provider key>` | `OpenAI-Beta` |
| Anthropic | `x-api-key: <provider key>`；缺省 `anthropic-version: 2023-06-01` | `anthropic-version`、`anthropic-beta` |
| Gemini | `x-goog-api-key: <provider key>` | — |
| 自定义 | `provider.headers`（如 OpenRouter 的 `HTTP-Referer`、`X-Title`） | — |

禁止转发：客户端 `Authorization`、`x-api-key`、`x-goog-api-key`、`Cookie`、`Origin`、`Referer`、`Sec-Fetch-*`、`Content-Encoding`（解压后删除）、`Accept-Encoding`。`User-Agent` 设为 `keywing/<version>`（可配置为透传）。

请求头补充规则：

- `Accept`：同协议直通与 `count_tokens` 保留客户端原值；值为空或 `*/*` 时用网关默认；跨协议转换/整包改写时由网关设置为 `application/json` 或 `text/event-stream`（某些 Anthropic 中继按 `Accept` 识别官方 Claude Code，改写会被 403）；
- `Accept-Encoding` 永不透传；网关向上游请求未压缩响应，读侧仍对上游 gzip 做兜底解压；
- 响应头 `X-Should-Retry: false` 按 6.4 处理（对该候选禁用原地重试）；
- `x-reasoning-included`：上游带则透传；翻译生成的 Responses 流仅当用量已包含历史推理 token 时设置 `true`，避免 Codex 重复计入上下文；
- 所有 JSON/SSE 响应带 `X-Content-Type-Options: nosniff`；默认不输出 CORS 头（`allowBrowserOrigin` 除外）。

**baseUrl 规则（按协议约定，不统一要求 `/v1`）：**

- 通用校验：绝对 `http`/`https` URL、无 query/fragment（Azure 等需 query 的供应商 v1 不支持）；末尾斜杠归一；不得以 `/chat/completions`、`/responses`、`/v1/messages` 等端点结尾（配置时剥离并提示）；
- Chat/Responses：`baseUrl` 是版本前缀，如 `https://api.openai.com/v1`、`https://open.bigmodel.cn/api/paas/v4`；上游路径 = `baseUrl` + `/chat/completions`、`/responses`、`/responses/compact`；路径名不必是 `/v1`；
- Anthropic：`baseUrl` 是 `/v1/messages` 之前的根前缀，如 `https://api.anthropic.com`、`https://api.deepseek.com/anthropic`、`https://openrouter.ai/api`；若用户填了结尾 `/v1` 或 `/v1/messages`，配置归一为去掉它们（避免 `/v1/v1/messages`）；上游路径 = `baseUrl` + `/v1/messages`、`/v1/messages/count_tokens`；
- Gemini：`baseUrl` 按原样使用；仅当只有 scheme+host（无路径）时补 `/v1beta`；已有路径（如 `/v1beta`、中继的 `/gemini`）保持；剥离粘贴的 `/models` 后缀；上游路径 = `baseUrl` + `/models/{model}:generateContent|streamGenerateContent?alt=sse|countTokens`；
- 查询参数：Anthropic 保留 `?beta=true`（Claude Code 所发）；Gemini 保留 `?alt=sse`；删除 Gemini 的 `?key=`；
- 内置预设见附录 F；v1 不支持 Azure OpenAI（`api-key` + `api-version` + deployment 路径）与 Bedrock/Vertex 签名鉴权（v1.1）。

### 5.18 入站路由表与请求解码边界

| 方法 | 路径 | 协议 | 备注 |
|---|---|---|---|
| POST | `/v1/chat/completions`、`/chat/completions` | Chat | 主入口 + 裸别名 |
| POST | `/v1/responses`、`/responses` | Responses | 主入口 + 别名 |
| POST | `/v1/responses/compact`、`/responses/compact` | Responses | 远程压缩（见 5.12） |
| POST | `/v1/messages`、`/messages` | Anthropic | 主入口 + 别名；可带 `?beta=true`，查询透传 |
| POST | `/v1/messages/count_tokens` | Anthropic | 计数 |
| GET | `/v1/models`、`/models` | 双形态 | 按 `anthropic-version`/UA 判定；Claude Code 发现 |
| GET | `/v1/models/{id...}` | 双形态 | 多段 id（`vendor/model`、`group/...`） |
| POST | `/v1beta/models/{model}:generateContent` | Gemini | 非流式 |
| POST | `/v1beta/models/{model}:streamGenerateContent` | Gemini | `?alt=sse` → SSE |
| POST | `/v1beta/models/{model}:countTokens` | Gemini | 估算或转发 |
| GET | `/v1beta/models` | Gemini | `{"models":[{name, displayName, supportedGenerationMethods:[...]}]}` |
| GET | `/v1/responses` | Responses | 普通 GET → 405 + `Allow: POST`；WebSocket Upgrade → 426（v1） |
| GET | `/healthz` | — | 无鉴权，仅 `{"ok":true}` |
| GET/POST/PUT/DELETE | `/api/*` | 控制 | Bearer token；见第 9 节 |

v1 明确不实现的路径（统一 404 并列出支持的入口）：`/v1beta/interactions`、`/v1/embeddings`、`/v1/rerank`、`/v1/images/*`、`/v1/audio/*`、`/v1/videos`、`/v1/realtime`、`/v1/decisions`、`/v1/systemone`、Ollama `/api/*`、MCP `/mcp/*`。

**请求解码边界：**

- `Content-Encoding`：支持 `identity`、`gzip`/`x-gzip`（BCL `GZipStream`）、`zstd`（纯托管 `ZstdSharp.Port` 0.9.1，MIT，AOT 可用，链接进单文件）；解压后总量受 `maxBodyBytes` 限制（默认 64MiB，可配 32–512MiB，防解压炸弹），zstd 解码器内存上限同值并池化（单线程）；解压后删除 `Content-Encoding`，转发解压后的字节；`dcz` 与其余编码 → 415 并提示。OpenCode 2.4.3+ 会 gzip；Codex 对自定义供应商的 `/v1/responses` 与 ChatGPT 后端路径都会发 zstd（#1223）；
- 请求体上限 `maxBodyBytes`（默认 64MiB，解压后 32–512MiB 可配）；超限 413 `request_too_large`（文案提示 `/compact`，见 5.11）；
- 请求体读取：按分块空闲 60s 超时（每收到一块重置，不设总时长）；关闭/调低 Kestrel 的固定速率限制，允许慢但持续的 Codex 上传；超时 408；
- `Content-Type`：`application/json` 或 `application/*+json`（忽略 charset）；缺失时按 JSON 尝试，其他 → 415；
- UTF-8 归一并容错：JSON 字符串里的非法 UTF-8 字节与孤立代理项转义替换为 U+FFFD（每个坏字节一个），不因此 400（Agent 的 tool result 会带文件原始字节）；再交给 `Utf8JsonReader` 做合法性校验，仍非法才 400；
- 顶层重复键归一：大小写不敏感的重复顶层键（尤其 `model`）只保留最后一个并删除较早的，避免网关按一种解释、供应商按另一种解释；其余字节不变；
- 路径匹配：先 URL 解码；拒绝含 `..`、编码斜杠（`%2f`/`%5c`）或空字节的路径；忽略查询串；尾部斜杠规范化；
- `?beta=true` 在转发 Anthropic 上游时保留；
- Gemini 的模型名在路径中（`{model}:{method}`），需解析、替换、重写路径；
- 不支持的协议路径返回 404，并列出支持的入口（不泄露内部细节）。

### 5.19 跨协议转换的顺序与配对约束

- **Anthropic → Chat**：`system` 块用 `\n\n` 拼接为一条 system 消息；同一 assistant 消息里的 `text` + `tool_use` → 一条 `assistant` 消息（`content` + `tool_calls`）；user 消息里的连续 `tool_result` → 紧随 assistant 之后的多条 `role=tool` 消息；`thinking` 块丢弃（同协议才保留）；
- **Chat → Anthropic**：`role=tool` 消息合并为一个 user 消息的 `tool_result` blocks（必须紧跟在含 `tool_use` 的 assistant 消息后）；`assistant.tool_calls` → `tool_use` blocks；连续同角色消息合并（Anthropic 要求交替）；
- **tool 结果配对**：`tool_result.call_id` 必须匹配上一条 assistant 的 `tool_use.id`；不匹配时在请求内稳定重排并记 warn；无法配对 → 400；
- **并行工具调用**：保持顺序；ID 映射表在请求内有效（见 5.8）；
- **工具结果中的图像**：Anthropic `tool_result` 可含 image；目标支持多模态 tool 消息时映射为图像 part，否则转成文本说明并记 warn（不静默丢内容）；
- **自定义工具**：`custom_tool_call`/`custom_tool_call_output` 与函数调用同样配对；跨协议按 5.8 以 `{"input":...}` 函数调用转换，历史与流式事件一致；
- **托管/服务器工具项**：Anthropic `server_tool_use`/`web_search_tool_result` 与 Responses 的 `*_call` 托管项同协议透传；跨协议丢弃并记 warn，不伪装为普通工具结果；`redacted_thinking` 同理只同协议透传；
- **压缩项**：`compaction` 与 `compaction_trigger` 只同协议透传；跨协议返回 400，由客户端本地压缩或改用 `/responses/compact`；
- **截断参数**：无法解析为完整 JSON 的工具参数不跨协议重写，直接按客户端协议发错误事件终止；
- **角色序列**：连续同角色消息合并（Chat/Anthropic）；system 块顺序保留；tool 结果必须紧跟调用；
- **system 位置**：Chat 的 `developer`/`system` 消息按出现顺序合并；Anthropic 的 `system` 数组 → Chat 单条 system 消息；
- **空内容**：过滤空 text block，避免目标协议报错；
- 转换后的请求再做一次结构校验（必填字段、角色顺序），失败返回 400 并附原因。

### 5.20 停止原因、字段支持边界与拒绝策略

**停止原因映射（IR → 客户端协议）：**

| IR stop | Chat `finish_reason` | Responses `status` / `incomplete_details.reason` | Anthropic `stop_reason` | Gemini `finishReason` |
|---|---|---|---|---|
| `end_turn` | `stop` | `completed` | `end_turn` | `STOP` |
| `max_tokens` | `length` | `incomplete` / `max_output_tokens` | `max_tokens` | `MAX_TOKENS` |
| `tool_calls` | `tool_calls`（旧值 `function_call`） | `completed`（输出含 function_call/custom_tool_call） | `tool_use` | `STOP`（parts 含 functionCall） |
| `stop_sequence` | `stop`（无对应字段，仅同协议保留） | `completed` | `stop_sequence` | `STOP` |
| `refusal` | `content_filter` | `incomplete` / `content_filter` | `refusal` | `SAFETY` 及同族（`RECITATION`/`BLOCKLIST`/`PROHIBITED_CONTENT`/`SPII`/`IMAGE_SAFETY`） |
| `pause_turn` | — | — | `pause_turn`（同协议透传） | — |
| `other` | 保留原值（同协议）；跨协议 `stop` | `completed`（无法判断时） | `end_turn` | `OTHER` |

- 上游返回未知停止原因：同协议透传；跨协议归一为 `other` 并记 warn；`MALFORMED_FUNCTION_CALL`/`UNEXPECTED_TOOL_CALL` 视为工具参数错误，写协议错误事件而非正常结束；
- 只有思考且停止原因正常（`end_turn`/`completed`/`STOP`）→ 空回复（6.4 #20）；`max_tokens` 且只有思考 → 按 5.7 放宽一次。

**字段支持边界（v1）：**

| 字段/特性 | 同协议 | 跨协议 | 处理 |
|---|---|---|---|
| `n > 1` | 透传（上游支持时） | 400 | 仅支持单候选结果 |
| `logprobs`/`top_logprobs` | 透传 | 丢弃并 warn | — |
| `presence_penalty`/`frequency_penalty`/`seed` | 透传 | 目标有同名字段则映射，否则丢弃并 warn | — |
| 音频输出（`audio`/`modalities`） | 透传（上游支持时） | 400 | v1 只承诺文本/工具/图片/文件 |
| 后台/批处理（`background:true`） | — | 400 | 不支持 |
| `store`/`truncation`/`conversation` | 透传 | 丢弃；`previous_response_id` 先展开全量 | 见 5.12 |
| `user`/`metadata`/`safety_identifier` | 透传 | 映射到目标用户/元数据，无对应则丢弃 | — |
| `service_tier` | 透传 | 映射（Chat/Responses `service_tier`、Gemini `serviceTier`），否则丢弃 | — |
| `cache_control`（Anthropic） | 透传 | 跨协议丢弃；转到 Anthropic 时按 5.10 补 | — |
| `response_format`/`text.format` | 透传 | Chat/Responses/Gemini 之间互转；Anthropic 目标丢弃并 warn | — |
| `prompt_cache_key` | 透传 | 转到 Chat/Responses 时保留，其他丢弃 | — |
| `context_management`/`tool_reference`/beta 内容块 | 透传 | 丢弃并 warn | — |
| 托管工具（`web_search` 等） | 透传 | 丢弃并 warn（可配为 400） | 见 5.8 |
| 图片/视频/音频生成、embedding、rerank | — | 404/400 | 5.18 的未实现路径 |

**拒绝策略：**

- 跨协议遇到无法安全映射且会影响语义的字段（后台任务、`n>1`、音频输出）→ 400 `invalid_request_error`，消息点名不支持的字段；
- 其余未映射字段按 5.3 原则 2 记 debug/warn 后丢弃，不让请求失败；
- Anthropic 错误体没有 `param` 字段，相关参数名写进 message。

---

## 6. 路由与故障转移

### 6.1 候选模型

`Candidate = { providerId, keyId, model, protocol }`。

- 模型解析（5.5）后得到候选列表；
- 路由组展开：`group/<id>` → `candidates[]`（`provider/model`），v1 不支持嵌套组；
- 每个候选记录：权重、最大并发、上下文窗口、是否休息；
- 候选顺序：配置顺序 + 策略排序；
- 上游协议：默认同协议；可被模型目录（`native_endpoints`/`supported_endpoint_types`）或运行期学习结果（如模型在 Chat 拒绝工具+reasoning）覆盖为 Responses，记录到 `protocolMemo`（24h，重启保留可选）。

### 6.2 策略

| 策略 | 说明 | 状态 |
|---|---|---|
| `ordered` | 按配置顺序，第一个可用 | 无 |
| `round-robin` | 轮询；计数器持久化到 `state.json` | 有 |
| `least-used` | 最近 1 小时请求数最少优先 | 有 |
| `weighted` | 平滑加权轮询（nginx 算法），权重来自 Key/候选配置 | 有 |
| `sticky` | 叠加以上任意策略：同一会话优先上一次成功的候选 | 有 |

### 6.3 会话粘性

会话键提取顺序（取第一个非空）：

1. `x-claude-code-session-id`
2. `x-codex-parent-thread-id`
3. `x-session-id`、`x-session-affinity`、`session-id`、`session_id`
4. `x-conversation-id`、`x-opencode-session`、`x-grok-session-id`、`x-deepseek-harness-session-id`
5. Anthropic `metadata.user_id`
6. OpenAI `prompt_cache_key`
7. 无 → 不粘性

映射：`hash(sessionKey) → lastGoodCandidate`，TTL 24h，LRU 10,000，内存保存（重启丢失可接受）。候选休息时跳过粘性并更新映射；候选失败切换后更新映射。

### 6.4 故障分类表

数据驱动：`FaultRule(Name, Match, Action, Rest, Scope)`；`Action ∈ {Failover, FailoverAndRest, Return, ReturnAndRest, RetryOtherProtocol}`；`Scope ∈ {Key, Model, Provider}`。

| # | 规则 | 动作 | 休息 | 范围 |
|---|---|---|---|---|
| 1 | HTTP 429（解析 `Retry-After` 秒或 HTTP-date，及 `x-ratelimit-reset-*`） | FailoverAndRest | 头指定时间（超过 60s 则直接休息该 Key）或 60s | Key |
| 2 | HTTP 402 或 code 为 `insufficient_quota`/`insufficient_balance` | FailoverAndRest | 阶梯 30m→2h→8h→1d→3d→1w | Key |
| 3 | HTTP 401（无效/撤销的 API Key） | FailoverAndRest | Key 认证阶梯：1m→2m→4m→8m→16m…翻倍至 24h | Key |
| 4 | HTTP 403 | 安全/AUP/内容拒绝 → Return 不休息；账户未激活/权限 → FailoverAndRest；其他 → Return | 30m（仅账户类） | Key |
| 5 | HTTP 400/404/405 端点不匹配（`model_not_found` 除外） | 同模型换协议重试一次（Chat↔Responses）并记 `protocolMemo`；仍失败再换候选 | — | Model |
| 6 | HTTP 404 或 400 且 code 为 `model_not_found`/`invalid_model` | FailoverAndRest | 1h | Model |
| 7 | 上下文超限（各供应商 prompt too long 文案） | 归一为 400 `context_length_exceeded` 后 Return（不重试不休息） | — | — |
| 8 | 400 stream-required（"stream=false 不支持"等） | 原地升级为流式重试一次；整包请求（stream:false 客户端）→ 换组内下一候选 | — | — |
| 9 | 400 工具+reasoning 在 Chat 被拒（wrong endpoint） | 同模型改用 Responses 重试并记 `protocolMemo` | — | Model |
| 10 | HTTP 400 其他 | Return | — | — |
| 11 | HTTP 413 | Return（`request_too_large` + 字节上限提示；v1.1 可先丢最旧历史图片重试） | — | — |
| 12 | HTTP 451 | Return | — | — |
| 13 | HTTP 5xx（含 529） | FailoverAndRest | 30s | Key |
| 14 | 连接失败 / 连接超时（请求未发出） | FailoverAndRest | 30s | Key |
| 15 | 请求已发出后超时/断连（结果不确定） | FailoverAndRest（默认，见 6.7） | 30s | Key |
| 16 | 首内容前 SSE error：`rate_limit_error` | FailoverAndRest | 60s | Key |
| 17 | 首内容前 SSE error：`overloaded_error`/`server_error` | FailoverAndRest | 30s | Key |
| 18 | 首内容前 SSE error：其他 | Failover | — | — |
| 19 | 首内容前安全拒绝（`refusal`/`content_filter`/safeguards） | 不重试同供应商候选；混合组只允许非同厂候选 | — | Model |
| 20 | 首内容前空回复（含只有思考、无文本/工具且正常终止；`finish=length` 只有思考时先按 5.7 放宽 `max_tokens` 一次） | Failover（最多 2 次） | — | — |
| 21 | 已提交后的任何错误 | Return（透传/写 error 事件） | — | — |
| 22 | HTTP 408 | FailoverAndRest | 30s | Key |
| 23 | HTTP 200 但 body 为空 / 非 SSE（流式请求） | Failover | — | — |
| 24 | 客户端断开（`RequestAborted`） | 取消上游，不算上游故障；若在收到上游 error 事件后断开，记供应商失败而非取消 | — | — |

- 重试配置：`retryCount`（原地重试次数 0–5，全局/供应商级）、`retryCodes`（允许重试的状态码或区段）、`passCodes`（直接返回、不重试不转移，优先于其他规则）；上游响应头 `X-Should-Retry: false` 对该候选禁用原地重试，仍允许换候选；
- `Retry-After` 等待上限 60s，超过改休息该 Key 并换候选；成功一次重置该键的阶梯计数；
- 规则以代码常量表 + 单元测试覆盖；新增规则不改架构。

### 6.5 休息状态机

```
Active ──(规则命中)──▶ Resting(until) ──(到期)──▶ Active
   ▲                        │
   └──(成功请求/手动重置)────┘
```

- 键：`key:<keyId>` 或 `model:<providerId>/<model>`；
- 阶梯：同一键连续命中 402/429 时休息时长按 2 倍递增（上限 1 周）；401 走 Key 认证阶梯（1m→2m→4m→8m→16m…翻倍至 24h）；成功一次后重置；
- Key 被编辑（hash 变化）或手动重置时立即清除该 Key 的休息与认证阶梯；
- `protocolMemo`（模型级协议选择）与 `widenedMaxTokens`（1h）不属休息状态，存内存，可选持久化；
- 持久化：`state.json`（启动恢复）；时间用 UTC，单调时钟辅助；
- 手动重置：CLI `keywing provider reset <id>` 或 UI 按钮；
- 观察：`/api/status` 列出休息中的键与到期时间。

### 6.6 holdWriter 状态机与事件分类

事件分类（按协议）：

| 类别 | Anthropic | Responses | Chat | Gemini |
|---|---|---|---|---|
| Error | `event:error`、`type=error` | `response.failed`、`error` | `{"error":...}` | `{"error":...}` |
| Refusal | `message_delta.stop_reason=refusal` | `response.incomplete` 的过滤原因 | `finish_reason=content_filter` | `finishReason=SAFETY` |
| Thinking | `content_block_start`(thinking)、`thinking_delta`、`signature_delta` | `response.reasoning_summary_text.delta` 等 | `delta.reasoning_content` | `parts[].thought` |
| Lead | 空 `content_block_start`、`content_block_stop`、空 delta | `output_item.added` 空项、`content_part.added` 空项、空 delta | 空 delta | 空 parts |
| Content | 非空 `text_delta`、`input_json_delta`、`tool_use` | 非空 `output_text.delta`、`function_call_arguments.delta`、`output_item.added` 有内容 | 非空 `delta.content`、`delta.tool_calls` | 非空 `parts[].text`、`functionCall` |
| Terminal | `message_stop` | `response.completed` | `[DONE]` | 流结束 |

状态机：

```
Buffering ──(Content)──▶ Committed ──(Terminal)──▶ Finished
    │                        │
    ├─(Error/Refusal)───────▶ 丢弃缓冲，按 6.4 换候选或返回
    ├─(Thinking/Lead)──────▶ 继续缓冲（不提交）
    ├─(缓冲 > 8MB)─────────▶ 强制提交（放弃故障转移）
    └─(所有候选失败)────────▶ 按客户端协议返回最后错误
```

- 提交前不写响应头；
- 提交时复制上游状态码与响应头（过滤 hop-by-hop：`Connection`、`Keep-Alive`、`Transfer-Encoding`、`TE`、`Trailer`、`Upgrade`、`Proxy-*`）；
- 提交后原始字节直写 + usage 嗅探；
- 客户端断开（`RequestAborted`）立即取消上游请求并记部分用量。

### 6.7 重试与幂等性

**可安全切换：**

- 连接失败（TCP/TLS 未建立，请求未发出）；
- 上游在未处理请求前明确拒绝（429/402/401/403/5xx 响应）；
- 首内容前流内错误/安全拒绝（上游已返回错误事件）。

**结果不确定（可能已计费）：**

- 请求体已完整发出，但在响应头前超时/断连；
- 默认策略：仍然故障转移（保证 Agent 可用），在 `usage.jsonl` 记 `ambiguousRetry=true` 并在日志 warn；
- 配置 `retryOnAmbiguousTimeout`（默认 true）可按供应商关闭；
- 非流式请求同样适用。

**绝不重试：**

- 已提交（有内容到达客户端）；
- 400/413/422 等参数错误；
- 请求体不可重放（不应发生：我们始终缓冲）。

**重试配置（全局，可按供应商覆盖，见 8.2）：**

- `retryCount`：同一候选的原地重试次数，默认 `null`（按规则表决定，通常为 0 次）；显式设置时范围 0–5；只对 `retryCodes` 或规则允许的错误生效；
- `retryCodes`：允许重试的状态码/区段（如 `429,500-599`）；未设置时由故障规则表决定；
- `passCodes`：直接返回客户端的状态码/区段，不重试也不故障转移；
- 上游 `X-Should-Retry: false`：该候选本次不原地重试，可换下一候选；
- 端点不匹配的协议切换、stream-required 升级各最多一次，不计入候选数。

**预算：**

- 每个候选尝试 1 + `retryCount` 次；最多 8 个候选；
- 总尝试时间受请求上下文超时约束（默认 10 分钟）；
- 失败原因写入用量日志（`failovers` 次数、最后一个错误）。

### 6.8 上下文窗口适配

- 模型目录提供 `contextWindow`；
- 请求估算 prompt token（`UTF8 字节数/4 + CJK 调整 + tools schema`，或 Anthropic 上游的 `count_tokens`）；
- 估算 > 窗口 × 1.1 的候选跳过（记 trace 原因）；全部跳过 → 400（提示最大窗口）；
- 不截断用户内容（绝不静默截断）；
- 未知窗口的候选不检查（交给上游报错）；
- **能力过滤**：模型目录可带 `capabilities`（`tools`、`vision`、`reasoning`、`stream`、`pdf`）；请求含 tools 而候选不支持 → 跳过；含图片而候选不支持 vision → 跳过；含 PDF/文件而候选不支持 pdf → 跳过；无可用候选 → 400 并说明能力缺口。

### 6.9 并发与限流

| 限制 | 默认 | 说明 |
|---|---|---|
| 全局最大并发流 | 64 | 超出排队或 503 |
| 每 Key 最大在途 | 8 | 可配 |
| 每 Key RPM | 无 | 可选配置 |
| 队列等待 | 10s | 超时换候选/503 |
| 请求体上限 | 64MB（可配 32–512MB） | 解压后计；超出 413 |

饱和策略：粘性候选饱和 → 尝试下一个候选；全部饱和 → 排队等待 `queueWait`；仍无 → 按客户端协议返回 429（带 `Retry-After`）。

### 6.10 超时

| 项 | 默认 |
|---|---|
| 连接超时 | 10s |
| 响应头等待 | 600s（长思考模型） |
| 流空闲（无字节） | 90s（可配） |
| 非流式总超时 | 600s |
| 客户端请求体读取 | 分块空闲 60s（每收到一块重置，非总时长）；无总时长上限 |
| Retry-After 等待 | 60s 上限，超出则休息并换候选 |
| 优雅关闭等待 | 30s |

---

## 7. 上游客户端

### 7.1 SocketsHttpHandler 配置

每供应商一个实例：

```csharp
new SocketsHttpHandler
{
    PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    PooledConnectionIdleTimeout = TimeSpan.FromMinutes(1),
    EnableMultipleHttp2Connections = true,
    MaxConnectionsPerServer = 256,
    AutomaticDecompression = DecompressionMethods.None,
    ConnectTimeout = TimeSpan.FromSeconds(10),
    AllowAutoRedirect = false,
}
```

- 一律 `HttpCompletionOption.ResponseHeadersRead`；
- 不发送 `Accept-Encoding`（`AutomaticDecompression=None`），避免压缩破坏 SSE 流式性；上游仍返回 `Content-Encoding: gzip` 时在读侧兜底解压，其他编码按 502 处理；
- 代理：v1 读取系统环境变量；每供应商代理配置推迟；
- TLS：系统根证书；不做自定义证书（企业环境后续）；
- DNS：系统解析；不做连接池预热。

### 7.2 请求重放

- 请求体缓冲一份（`ReadOnlyMemory<byte>`），`HttpRequestMessage` 每次重建；
- 仅按 6.7 的规则重放；
- 重放时重建鉴权头（Key 可能已切换）。

### 7.3 流式背压与内存上限

- 上游读取用 `Stream` + `ArrayPool<byte>` 的 64KB 缓冲；
- 写客户端用 `HttpResponse.BodyWriter` + `FlushAsync`；客户端慢时 `FlushAsync` 挂起 → 停止读上游（TCP 背压）；
- hold 缓冲上限 8MB：超过则强制提交（放弃故障转移）；
- 请求体解码与缓冲：一次读入，默认 ≤ `maxBodyBytes`（64MB）；gzip/zstd 解码使用池化缓冲，解码总量受限；跨协议累计上限见 5.6；
- 并发流内存预算：每流约 64KB 缓冲 + 事件缓冲；100 并发流约 10–20MB。

### 7.4 容错

- 流空闲超时：提交前 → 换候选；提交后 → 写协议对应 error 事件并关闭；
- 上游断流（未收到 Terminal）：提交前 → 换候选；提交后 → 写 error 事件（`upstream disconnected`）；
- 上游返回非 SSE 的 200（如 JSON 错误体）：按错误处理；错误体最多读取 1MB 再丢弃；
- 裸 JSON 行（无 `data:`）：容错解析；
- BOM/空白：跳过；
- 未知事件类型：透传（同协议）或忽略（跨协议）。

---

## 8. 存储

### 8.1 目录与权限

- Linux：`$XDG_CONFIG_HOME/keywing`（默认 `~/.config/keywing`）
- macOS：`~/Library/Application Support/Keywing`
- Windows：`%APPDATA%\Keywing`
- 目录 0700，文件 0600。

| 文件 | 内容 |
|---|---|
| `config.json` | 供应商、Key、路由组、别名、设置 |
| `usage.jsonl` | 每请求一行用量 |
| `state.json` | 休息状态、轮询计数 |
| `control.token` | 控制 API token（32 字节随机） |
| `runtime.json` | 实际端口、PID、版本、启动时间 |
| `keywing.lock` | 单实例锁（PID + 启动时间） |
| `keywing.log` | JSON lines 日志（10MB×3 轮转） |

### 8.2 config schema 与校验/迁移

```json
{
  "version": 1,
  "listen": "127.0.0.1:8787",
  "providers": [
    {
      "id": "deepseek",
      "name": "DeepSeek",
      "preset": "deepseek",
      "protocols": {
        "chat": { "baseUrl": "https://api.deepseek.com/v1" }
      },
      "keys": [
        { "id": "k1", "value": "sk-...", "weight": 1, "maxInFlight": 8 }
      ],
      "models": ["deepseek-chat", "deepseek-reasoner"],
      "modelsUrl": "https://api.deepseek.com/v1/models",
      "headers": {},
      "extraBody": {},
      "timeoutSeconds": 600,
      "retryCount": 0,
      "retryCodes": "",
      "passCodes": "",
      "streamOff": false
    }
  ],
  "routes": [
    {
      "id": "coding",
      "models": ["claude-sonnet-4-5"],
      "candidates": ["deepseek/deepseek-chat", "kimi/kimi-k2"],
      "strategy": "ordered",
      "sticky": true
    }
  ],
  "aliases": {
    "claude-sonnet-4-5": "group/coding"
  },
  "catalog": {
    "deepseek/deepseek-chat": {
      "contextWindow": 131072,
      "maxOutputTokens": 8192,
      "capabilities": ["tools", "stream", "reasoning", "vision"],
      "pricing": { "input": 0.27, "output": 1.10, "cacheRead": 0.07 }
    }
  },
  "clientKeys": [],
  "settings": {
    "logLevel": "info",
    "usageLog": true,
    "requestLog": false,
    "maxBodyBytes": 67108864,
    "defaultMaxTokens": 8192,
    "retryOnAmbiguousTimeout": true,
    "retryCount": null,
    "retryCodes": "",
    "passCodes": "",
    "keepaliveSeconds": 15,
    "allowBrowserOrigin": false,
    "renderMode": "software"
  }
}
```

- `providers[].headers`：附加请求头（如 OpenRouter 的 `HTTP-Referer` 与标题头，按供应商文档取值）；
- `providers[].extraBody`：合并进请求体的默认字段（只补缺，不覆盖客户端字段）；
- `providers[].timeoutSeconds`：覆盖响应头等待/流空闲超时；
- `providers[].retryCount`/`retryCodes`/`passCodes`：覆盖全局重试配置（见 6.7）；字符串为逗号分隔的状态码或区段（如 `429,500-599`）；
- `providers[].streamOff`：向上游请求整包（`stream:false` 或 Gemini `:generateContent`）再在客户端侧转成流，用于 SSE 挂起的中继；默认 `false`；
- `settings.maxBodyBytes`：解压后的请求体上限，默认 67108864（64MiB），允许 32–512MiB；`settings.retryCount`/`retryCodes`/`passCodes` 为全局重试配置；`retryCount` 为 null 时按故障规则表决定，显式设置后覆盖规则中的原地重试次数（0–5）；
- `settings.allowBrowserOrigin`：默认 `false`；显式允许带 `Origin` 的请求访问 `/v1/*`（仅限可信浏览器客户端，不发 CORS 头）；
- `catalog` 支持 `maxOutputTokens` 与能力标记（`tools`/`vision`/`reasoning`/`stream`/`pdf`），用于能力过滤与 `/v1/models` 元数据；
- `clientKeys`：`[{id, name, hash, expires}]`；非空时 `/v1/*` 强制客户端 Key；
- 内置 `presets.json`（供应商预设：baseUrl/协议/默认模型）与 `catalog.json`（窗口/价格/能力）；用户 `config.json` 覆盖；

- 校验：启动时用源生成反序列化 + 手工规则校验（ID 唯一、URL 是 http/https、Key 非空、策略枚举合法、候选引用存在）；失败时拒绝启动并给出明确错误；
- 迁移：`version` 字段；未知版本拒绝启动；迁移函数按版本链式执行；
- 备份：写入前保留 `config.json.bak`；
- 热重载：v1 不自动重载（避免中途变更导致不一致）；`keywing reload` 或 UI 保存后重启网关；或监听文件变化并原子替换（v1.1）。

### 8.3 usage schema 与聚合

```json
{"ts":"2026-12-27T15:00:00Z","req":"01J...","protocol":"anthropic","model":"claude-sonnet-4-5","provider":"deepseek","upstreamModel":"deepseek-chat","status":200,"stop":"end_turn","input":1200,"output":340,"cacheRead":0,"cacheWrite":0,"reasoning":0,"costUsd":0.001234,"latencyMs":840,"ttftMs":210,"failovers":1,"ambiguousRetry":false,"session":"..."}
```

- 字段语义：
  - `input`：未缓存输入 token；
  - `output`：输出 token（含 reasoning，若上游如此报告）；
  - `cacheRead` / `cacheWrite`：缓存读/写 token；
  - `reasoning`：推理 token（作为 `output` 的子集，仅展示）；
  - `cost`：按 `catalog.pricing` 计算（未知模型为空）；金额用 `decimal`（不用 double），单位 USD / 1M tokens，写 `costUsd`（6 位小数）；
  - 价格字段：`input`、`output`、`cacheRead`、`cacheWrite`、`cacheWrite1h`（供应商区分时）；
  - 图片 base64 不计入 token 估算；
- 轮转：单文件 50MB，保留 5 个文件（`usage.jsonl.1`…`.5`）；
- 聚合：启动时扫描全部文件，内存维护 `byDay/byProvider/byModel/bySession` 计数；新请求增量更新；`groupBy=day` 按 UTC 日切分，UI 按本地时区显示；
- 崩溃容忍：读取时跳过最后一行不完整的 JSON；
- 保留：默认不删除；用户可配置保留天数（v1.1）；
- 导出：`/api/usage/export?format=csv|json`。

### 8.4 state.json

```json
{
  "version": 1,
  "rests": { "key:deepseek/k1": { "until": "2026-12-27T16:00:00Z", "count": 2, "reason": "429" } },
  "roundRobin": { "group:coding": 3 },
  "protocolMemo": { "openai/gpt-5.6": "responses" },
  "updatedAt": "2026-12-27T15:00:00Z"
}
```

### 8.5 崩溃安全与单实例

- 原子写：临时文件 → fsync → rename；
- 单实例：`keywing.lock` 写 PID + 启动时间；启动时检查 PID 是否存活，陈旧锁自动清理；
- 优雅关闭：SIGTERM/ctrl-c → 停止接受新连接 → 等待在途流（≤30s）→ 保存 state → 退出。

---

## 9. 控制 API 与 CLI

### 9.1 API

| 方法 | 路径 | 说明 |
|---|---|---|
| GET | `/api/status` | 版本、运行时间、监听地址、活跃请求、休息键、累计计数 |
| GET/POST | `/api/providers` | 列表 / 新增 |
| PUT/DELETE | `/api/providers/{id}` | 修改 / 删除 |
| POST | `/api/providers/{id}/test` | 发最小请求测试连接，返回延迟与模型列表 |
| POST | `/api/providers/{id}/reset` | 清除休息状态 |
| GET/PUT | `/api/routes` | 路由组 |
| GET | `/api/usage/summary?from=&to=&groupBy=provider\|model\|day` | 聚合 |
| GET | `/api/usage/requests?limit=&cursor=` | 明细（游标分页） |
| GET | `/api/usage/export?format=csv\|json` | 导出 |
| GET | `/api/models` | 合并模型列表（含别名、组） |
| POST | `/api/config/export` / `/api/config/import` | 导出/导入（默认脱敏 Key；含 Key 需 `?includeKeys=true` + 二次确认） |
| POST | `/api/token/rotate` | 轮换控制 token |
| GET | `/healthz` | 无鉴权健康检查（仅返回 ok） |

错误格式：`{"error":{"code":"...","message":"..."}}`。

### 9.2 鉴权与浏览器防护

- `/api/*` 必须带 `Authorization: Bearer <control.token>`；
- 拒绝带 `Origin` 头的 `/api/*` 请求（桌面端不发送 Origin；浏览器页面发起的请求会被拒绝，防 CSRF）；
- `/v1/*` 同样拒绝带 `Origin` 或 `Sec-Fetch-*` 的浏览器请求（默认关；`allowBrowserOrigin` 可显式放开）；不发 CORS 头，`OPTIONS` 预检返回 403；
- 校验 `Host` 为 loopback 或配置的监听地址（防 DNS rebinding）；
- `/v1/*` 默认无客户端鉴权（本地单用户模型，任何本机进程可用）；配置 `clientKeys` 后强制 `Authorization: Bearer kw-...` 或 `x-api-key: kw-...`；
- LAN 模式（v1.1）：显式 `--listen 0.0.0.0`，要求客户端 Key，打印警告，建议前置 TLS 反向代理。

### 9.3 CLI

```
keywing serve [--listen 127.0.0.1:8787] [--config path] [--detach]
keywing status
keywing provider add|list|remove|test|reset
keywing route list|set
keywing usage [--today|--7d]
keywing models
keywing reload
keywing ui
keywing version
keywing doctor          # 检查端口、权限、配置、模型连通性
```

`--detach` 表示后台分离启动（由桌面端在附着失败或首启时使用）；`keywing-desktop --embedded` 是桌面端启动参数（单进程合一模式），不属于 `keywing` 二进制子命令。

命令树、参数校验、`--help` 与 shell 补全由 `System.CommandLine` 3.0.1 提供；业务退出码：0 成功；1 一般错误（含命令解析错误）；2 配置错误；3 端口占用；4 鉴权失败。

v1.1 可选：`keywing daemon install|start|stop|status`（systemd --user / launchd 服务化，把 `keywing serve` 托管为常驻服务；v1 由桌面端 spawn 并附着）。

### 9.4 runtime.json 与进程发现

```json
{"pid":12345,"port":8787,"version":"0.1.0","startedAt":"2026-12-27T15:00:00Z"}
```

桌面端读取 `runtime.json` + `control.token`，健康检查 `/api/status`；端口默认固定 8787（保持 Agent 配置稳定），被占用时若健康检查通过则附着，否则报错并提示。

---

## 10. 桌面端

### 10.1 页面与交互

| 页面 | 内容 |
|---|---|
| Providers | 卡片列表（状态点、休息倒计时、Key 数、模型数）；添加/编辑对话框（预设：DeepSeek/Kimi/GLM/Qwen/OpenRouter/Anthropic/OpenAI/Gemini/自定义）；测试连接；重置休息 |
| Routing | 路由组列表；成员拖拽排序；策略下拉；粘性开关；模型别名；解析测试；故障规则弹窗 |
| Models | 统一模型目录（供应商模型 / 路由组 / 别名）；能力与供应商筛选；`/v1/models` 预览（OpenAI 与 Claude Code 形态） |
| Usage | 日期范围；汇总卡片（请求、token、成本）；柱状图与折线图；用量热力图；按供应商成本与按模型排行；最近请求（状态、失败转移徽标）；导出 CSV/JSON |
| Quickstart | 3 步接入引导；客户端环境变量与配置文件片段；测试请求 |
| Lab | 协议调试台：四协议请求构造、流式输出、SSE/请求 JSON/响应头视图、故障场景注入、Token 预估 |
| Settings | 监听地址；日志级别；渲染模式（Linux）；并发与重试；隐私与日志；开机启动；语言；主题与窗口材质（Mica / Mica Alt / 亚克力）；关于/版本 |

首次运行：引导页（添加第一个供应商 → 复制 base URL/环境变量 → 测试请求）。

状态与反馈：空状态、加载骨架、错误横幅、休息提示（"k1 限流中，剩余 2:31"）。

### 10.2 生命周期

- 启动：读 `runtime.json` → `GET /api/status` 健康检查 → 成功则附着；失败则定位网关：同目录外部 `keywing` 优先，否则校验并释放内嵌的压缩 `keywing` 到版本缓存目录，随后 spawn `keywing serve --detach` → 轮询等待（≤5s）→ 附着；
- 版本握手：`/api/status` 返回网关版本；桌面版本更高时提示"网关版本较旧"；
- 单实例：桌面用 AwAUI `UseSingleInstance()`（或锁文件）防多开；网关自身单实例锁由 `runtime.json` 与端口占用检测保证；
- 关窗：默认退出 UI 进程（释放整个桌面进程，AwAUI 空壳 26.4MB、完整界面预估 26–35MB 待 M4），网关继续运行；Windows/macOS 可选最小化到托盘；
- 退出菜单：停止网关（仅当由 UI 启动且用户确认）/ 打开配置目录（`Platform.Launcher.RevealAsync`）；
- 网关崩溃：UI 显示"网关已停止" + 重启按钮；
- 不直接读写 `config.json`（除导入导出）；所有修改走控制 API。

### 10.3 渲染与打包（AwAUI 0.4.2 + 单 AOT 文件）

本节所称「内嵌网关」即可执行文件尾部载荷（payload trailer）中的 `keywing` 二进制。

- 渲染：默认 GPU（Windows D3D11、macOS Metal、Linux GLES/Vulkan 可选）；Linux v1 默认软件渲染（启动参数 `--software` 或环境变量 `AWAUI_RENDERER=software`，按配置 `renderMode` 决定），GPU 不可用时自动软件回退；设置可切 GPU（重启桌面端生效）；
- 桌面单 AOT 文件（Linux/Windows）：`keywing-desktop` 为单个 NativeAOT 可执行文件；Brotli 压缩的目标 RID `keywing` 二进制与 SHA-256 清单作为载荷追加在可执行文件尾部（payload trailer），不依赖 `Assembly.GetManifestResourceStream`/`ResourceManager`：
  - trailer 布局：压缩载荷 + 256 字节清单（magic `KYWG`、清单格式版本、载荷偏移与长度、未压缩长度、keywing 版本、RID、SHA-256）；运行时用 `Environment.ProcessPath` 打开自身文件，先读尾部清单，校验 magic 与版本后按偏移读取载荷；
  - 启动优先使用同目录外部 `keywing`（开发/高级用户）；否则释放内嵌网关到 `$XDG_CACHE_HOME/keywing/bin/<keywingVersion>/<rid>/keywing`（Windows：`%LOCALAPPDATA%\Keywing\Cache\bin\<keywingVersion>\<rid>\keywing.exe`），0700 目录、tmp + rename、Linux/macOS 0755、SHA-256 校验、拒绝符号链接，旧版本目录在下次启动时清理；
  - 释放后 spawn `keywing serve --detach` 为独立进程，保持双进程隔离；桌面关闭后网关继续运行；
  - 缓存命中且哈希一致时不重复释放，冷启动不额外解压；
  - 追加载荷后再做代码签名与公证（macOS 签名覆盖最终可执行文件）；打包脚本断言 trailer magic、长度与 SHA-256，`keywing doctor` 可复验；
- macOS：`.app` bundle，`Contents/MacOS/keywing-desktop` 为单个 AOT 可执行文件（bundle 内不附带第二个可执行文件），签名并公证；内嵌网关同样释放到 `~/Library/Caches/Keywing/bin/<keywingVersion>/<rid>/keywing` 后 spawn；
- 独立 `keywing` 单 AOT 文件作为独立发布物（服务器/容器/CLI），并作为 all-in-one 构建的输入；
- `--embedded` 可选模式：不释放内嵌网关，直接在桌面进程内启动网关服务（接受关窗即停网关）。

### 10.4 托盘

- Windows/macOS：AwAUI `Platform.Tray`（`TrayIcon`；打开控制台 / 网关状态 / 退出），退出桌面端后托盘可保留或一并退出（按设置）；
- Linux：v1 默认不做常驻托盘（`Platform.Tray` 存在但需发行版实测；保留实验开关，经目标发行版验证后在 v1.x/v2 开启）；
- v2：常驻托盘可下沉守护进程或轻量进程，常驻保持约 22MB。

### 10.5 可访问性与本地化

- 键盘导航、焦点顺序、屏幕阅读器与 ARIA 契约（AwAUI 内建控件的 ARIA role / `aria-live` 实时区域与焦点恢复；`AwAUI.Headless` 覆盖键盘与焦点测试）；
- 高对比度/暗色/浅色主题（AwAUI `FluentThemeVariant.Light`、`Dark`、`HighContrast` 与 `forced-colors` 响应）；窗口材质 Mica / Mica Alt / Acrylic 独立三档；
- 语言：zh-CN、en（资源文件，运行时切换）；
- 字体：系统 UI 字体 + 系统 CJK 回退（AwAUI 系统字体文本引擎；不嵌入大字体文件），中文 IME 与混排在 M0 探针中实测。

---

## 11. 安全

### 11.1 威胁模型

| 威胁 | 场景 | 影响 | 对策 |
|---|---|---|---|
| 本地恶意进程读取密钥 | 同机其他用户/程序读 `~/.config/keywing` | Key 泄漏 | 目录 0700、文件 0600；v1.1 可选 OS 密钥链（DPAPI/Keychain/libsecret） |
| 浏览器页面攻击本地网关 | 网页向 `127.0.0.1:8787` 发请求（CSRF / DNS rebinding） | 修改配置 / 消耗额度 | `/api/*` 需 Bearer token + 拒绝带 `Origin` 的请求 + 校验 `Host` 为 loopback；`/v1/*` 同样拒绝 `Origin`/`Sec-Fetch-*`，不发 CORS，可启用客户端 Key |
| 浏览器页面滥用 `/v1/*` | 网页向本地 `/v1/chat/completions` 发 POST | 额度被盗用 | `/v1/*` 拒绝 `Origin`/`Sec-Fetch-*`；`OPTIONS` 预检 403；`clientKeys` 可选强制鉴权 |
| gzip/zstd 解压炸弹 | 小体积压缩体解压出巨量数据 | OOM | 解压后总量上限 `maxBodyBytes`（默认 64MB），zstd 解码器内存上限同值，超限 413 |
| JSON 重复键/大小写歧义 | 网关与上游对 `model` 等字段取值不同 | 绕过模型限制/错计费 | 顶层重复键归一（last wins，`model` 大小写不敏感），见 5.18 |
| 非法 UTF-8 / 孤立代理项 | tool result 含文件原始字节 | 供应商 400 或空回复，整轮失败 | 解析前替换 U+FFFD，不拒绝请求 |
| 上游无限流 | 供应商持续输出不结束 | 内存增长 | 单事件 64MB、累计 64MB/256MB/1GB 上限，超限写 error 并终止 |
| 控制 token 轮换后旧连接 | 桌面持有旧 token | 操作失败 | 桌面遇 401 重读 `control.token` 重试一次 |
| 局域网暴露 | 用户 `--listen 0.0.0.0` 后忘记鉴权 | 任意人用额度 | 默认只监听 loopback；LAN 必须显式开启 + 客户端 Key + 启动警告 |
| 日志泄漏密钥 | 错误日志/调试日志打印 `Authorization` | Key 泄漏 | 统一脱敏：`Authorization`、`x-api-key`、`x-goog-api-key`、`?key=`、Cookie；禁止记录请求体（默认） |
| 请求内容泄漏 | 用量日志记录 prompt | 隐私 | 默认只记元数据与 token；`requestLog` 显式开启且限大小 |
| 内嵌网关缓存篡改 | 其他程序替换缓存目录中的 `keywing` 可执行文件 | 代码执行 | 目录 0700；释放时校验 SHA-256 与大小；tmp + rename；拒绝符号链接；只执行本应用版本目录下的文件 |
| SSRF | 客户端给图片 URL，网关主动下载 | 访问内网 | 不主动下载 URL；目标不支持 URL 时报错/丢弃；可选白名单 |
| 资源耗尽 | 超大请求体、慢客户端、海量并发 | OOM/拒绝服务 | 64MB body 上限（可配）、8MB hold 上限、事件/累计流上限、并发上限、超时、背压 |
| 上游回显 Key | 错误消息含 Key | Key 泄漏 | 响应错误脱敏后再返回客户端 |
| 供应链 | 恶意 NuGet 包 / 依赖漏洞 | 代码执行 | 固定版本 + lock 文件；最小依赖；CI 审计 |
| 配置误改 | 用户手改坏 `config.json` | 启动失败 | 校验 + `.bak` + 清晰错误；不自动覆盖 |

### 11.2 密钥与文件

- 配置目录 0700，所有文件 0600（Windows 用用户 ACL）；
- 控制 token：32 字节随机（Base64URL），首次启动生成；`/api/token/rotate` 轮换；
- 客户端 Key（可选）：`kw-` 前缀 + 32 字节随机；只存哈希（SHA-256）在 `config.json`，明文只显示一次；
- 供应商 Key：v1 明文存 0600 文件；导出默认脱敏；v1.1 支持 OS 密钥链；
- 备份与导入：`config.json.bak`；导入前校验并保留旧文件。

### 11.3 网络暴露

- 默认 `127.0.0.1:8787`，只接受本机连接；
- `--listen 0.0.0.0` 打印显著警告；建议前置反向代理做 TLS；
- 不做内置 TLS 终止（v1）；LAN 模式强制要求客户端 Key；
- 上游连接只走 HTTPS（允许用户配置 http 用于本地模型，但记录警告）。

### 11.4 日志与隐私

- 日志为 JSON lines，写本地文件；
- 字段白名单：不记录请求体、响应体、鉴权头、Cookie；
- 请求 ID（UUIDv7，`Guid.CreateVersion7()`）贯穿日志与用量，天然按时间排序；
- 无遥测、无外联（除用户配置的供应商与可选的更新检查）。

### 11.5 供应链

- 依赖：`AwAUI` 0.4.2（`AwAUI.Desktop.App`、`AwAUI.Markup`，按需 `AwAUI.Controls.DataGrid`、`AwAUI.Charts`、`AwAUI.Headless`；`AwAUI.DevTools` 仅 Debug）、`System.CommandLine` 3.0.1（MIT，Microsoft 官方，无传递依赖）、`ZstdSharp.Port` 0.9.1（MIT，纯托管，无原生依赖）；其余全部来自 BCL 与 ASP.NET Core 共享框架（`System.Net.ServerSentEvents`、`System.Text.Json` 源生成、`SocketsHttpHandler`、`Microsoft.Extensions.Logging`）；不引入 CommunityToolkit.Mvvm（使用 AwAUI `State<T>`）、Microsoft.Data.Sqlite、Tomlyn、SkiaSharp/HarfBuzzSharp、Polly、YARP、Microsoft.Extensions.AI、OpenTelemetry；
- 所有包固定版本（Central Package Management），提交 lock 文件；
- CI 运行 `dotnet list package --vulnerable`；
- 发布物提供 SHA-256 校验和（可选签名）。

---

## 12. 性能设计

### 12.1 预算

| 项 | 目标 |
|---|---|
| 同协议直通：每请求额外分配（不含请求体） | < 100KB |
| 请求体缓冲/解码 | 只保留一份（解码同时持有原文与解压结果时最多两份，默认上限 64MB；可配 32–512MB） |
| 跨协议：IR 解码/编码 | O(n)，无 O(n²) 拼接；累计上限 64MB/256MB/1GB（5.6） |
| 附加延迟 p50 / p99 | < 0.5ms / < 2ms |
| 100 并发流 | RSS < 80MB（待实测） |
| 启动 | 网关 < 50ms；桌面 < 1s（单文件首次释放内嵌网关并 spawn 额外约 0.2–0.5s，M4 实测） |
| 空闲 RSS | 网关 < 30MB；UI < 50MB |
| 小请求吞吐（探针最小中继） | 17,085 req/s @16 并发；28,346 @64（真实网关 M2 复测） |

### 12.2 背压与内存上限

- 上游 → 客户端：64KB 读缓冲，`FlushAsync` 等待客户端消费；客户端慢时自然停止读上游；
- 客户端 → 上游：请求体一次性读入（默认 ≤64MB，可配 32–512MB），不做流式转发（便于重试）；解压后总量受同一上限约束；
- hold 缓冲 8MB 上限，超出强制提交；
- 并发上限 64（`SemaphoreSlim`），超出进入有界 `Channel` 排队，等待超过 10s 或队列已满则拒绝；
- 事件解析缓冲区复用（`ArrayPool`），不按事件分配大对象。

### 12.3 分配策略

- 请求体：一次读入 `byte[]`，`ReadOnlyMemory<byte>` 切片共享；
- 顶层扫描：`Utf8JsonReader` 直接读 `ReadOnlySpan<byte>`，不建 DOM；
- SSE：`SseParser` 解析出 `string` 仅用于判定与跨协议转换；同协议提交后原始字节直写；
- 跨协议：`ArrayBufferWriter<byte>` + `Utf8JsonWriter` 增量编码；文本累积用 `StringBuilder`/`ArrayBufferWriter`，结束时一次写回（避免 O(n²)）；
- 日志：`LoggerMessage` 源生成，避免装箱；
- 避免 `async` 状态机热路径上的多余分配（`ValueTask` 在必要处）。

### 12.4 基准方法

- BenchmarkDotNet（`--runtimes nativeaot`；不支持的基准用 `AotFilter` 排除）：IR 解析/编码、SSE 解析、JSON 顶层扫描（1MB / 5MB 请求体）；
- 回环延迟脚本：与探针相同方法（直连 vs 经网关，2000 次，p50/p95/p99）；
- 吞吐脚本：N 并发（16/64）持续 5 秒，统计 req/s 与延迟分位；探针基线 17,085 / 28,346 req/s，真实网关目标 ≥ 5,000 req/s；
- 分配计数：`GC.GetAllocatedBytesForCurrentThread()` 对比预算；
- CI 阈值：相对基线回归 > 20% 失败；绝对阈值按 12.1；
- 测量环境注明（共享 CPU / Xvfb 有波动）。

---

## 13. 可观测性

- `keywing.log`：JSON lines（ts、level、msg、req、provider、model、durationMs、err）；
- `usage.jsonl`：每请求一行（8.3）；
- `/api/status`：版本、uptime、listen、active、rests、requestsTotal、failoversTotal、errorsTotal；
- `/healthz`：`{"ok":true}`；
- 请求 ID：UUIDv7（`Guid.CreateVersion7()`），响应头 `X-Keywing-Request-Id`（可选返回）；
- 可选 `/metrics`（Prometheus 文本格式，v1.1）；
- 不做分布式追踪（本地单机，桌面与网关两进程同机；后续可接 OpenTelemetry）。

---

## 14. 项目结构

```
Keywing.slnx
Directory.Build.props            # 统一 TFM、AOT、警告即错误
Directory.Packages.props         # 中央包管理
src/
  Keywing.Core/
    Protocol/
      Ir.cs
      ChatCodec.cs
      ResponsesCodec.cs
      AnthropicCodec.cs
      GeminiCodec.cs
      Sse.cs
      JsonScan.cs                # Utf8JsonReader 顶层扫描 + 模型名替换
      UsageSniffer.cs
      ModelNames.cs              # provider/model、group/、别名、[1m]/effort 后缀
      RequestNormalize.cs        # 非法 UTF-8 替换、顶层重复键归一
      StopReasons.cs             # 停止原因映射与字段支持边界（5.20）
      CustomTools.cs             # 自定义/托管工具映射
    Routing/
      Router.cs
      FaultClassifier.cs
      RestState.cs
      Affinity.cs
      HoldWriter.cs
      ContextFit.cs
      ConcurrencyLimiter.cs
    Upstream/
      UpstreamClient.cs
    State/
      ResponseHistory.cs         # previous_response_id
      UsageLog.cs
    Config/
      ConfigStore.cs
      ConfigValidator.cs
      Catalog.cs
    Control/
      ControlHandlers.cs
  Keywing.Contracts/
    ApiDtos.cs
    ContractsJsonContext.cs
  Keywing.Server/
    Program.cs                   # System.CommandLine 根命令与 serve/status/provider/route/usage/models/reload/ui/version/doctor 子命令
    Endpoints/
      OpenAiEndpoints.cs
      AnthropicEndpoints.cs
      GeminiEndpoints.cs
      ModelsEndpoints.cs         # /v1/models 两种形态 + Claude Code 发现 + Gemini 列表
      CountTokensEndpoint.cs     # Anthropic count_tokens + Gemini :countTokens
      ResponsesCompactEndpoint.cs # /v1/responses/compact（同协议转发）
      ControlEndpoints.cs
    RouteTable.cs                # 5.18 路由表（别名、查询、路径模型、尾部斜杠）
    RequestDecoding.cs           # gzip/zstd 解压、Content-Type、大小与读空闲限制
  Keywing.Desktop/
    Program.cs                   # AwAppBuilder + WindowOptions + 渲染/主题
    Shell.awaui                  # 标题栏、侧导航、状态栏、命令面板
    Pages/
      ProvidersPage.awaui
      RoutingPage.awaui
      ModelsPage.awaui
      UsagePage.awaui
      QuickstartPage.awaui
      LabPage.awaui
      SettingsPage.awaui
    Dialogs/                     # 供应商/目录/路由/别名/日志/诊断/同步等对话框
    Icons/FluentIcons.cs         # 官方 Fluent UI System Icons SVG 组件封装
    EmbeddedGateway.cs           # 读取可执行文件尾部载荷（payload trailer）、释放、SHA-256 校验、路径定位
    GatewayProcess.cs            # 双进程生命周期：runtime.json、健康检查、spawn/attach、--embedded
  Keywing.Desktop.Core/
    ControlClient/               # 控制 API 客户端（token、healthz、providers/routes/usage/config）
    Models/                      # 与 Contracts 对应的展示模型
    Preferences/                 # 主题、材质、渲染模式、语言、导航折叠等本地偏好
tests/
  Keywing.Core.Tests/
    Golden/
    Failover/
    Protocol/
  Keywing.Server.Tests/
  Keywing.Desktop.Core.Tests/
  Keywing.Desktop.Tests/         # TUnit + AwAUI.Headless：键盘/焦点/列表虚拟化/表单/状态切换
benchmarks/
  Keywing.Benchmarks/            # BenchmarkDotNet（--runtimes nativeaot）：IR 解析/编码、SSE、JSON 顶层扫描
```

关键 csproj 设置：

```xml
<TargetFramework>net11.0</TargetFramework>
<PublishAot>true</PublishAot>
<IsAotCompatible>true</IsAotCompatible>
<EnableAotAnalyzer>true</EnableAotAnalyzer>
<EnableTrimAnalyzer>true</EnableTrimAnalyzer>
<VerifyReferenceAotCompatibility>true</VerifyReferenceAotCompatibility>
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<InvariantGlobalization>true</InvariantGlobalization>          <!-- 不依赖 ICU；日期/数字/文本格式用显式模式与资源，zh-CN/en 由测试锁定 -->
<ServerGarbageCollection>false</ServerGarbageCollection>
<StripSymbols>true</StripSymbols>
<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>
<Deterministic>true</Deterministic>
<ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
```

`Keywing.Server.csproj` 引用 `System.CommandLine` 3.0.1（其余网关依赖来自共享框架与 BCL）。测试工程统一引用 `TUnit` 1.96.0（Microsoft.Testing.Platform 可执行测试工程，支持 `PublishAot=true` 原生发布，断言用 `TUnit.Assertions`）；`Keywing.Desktop.Tests` 另引 `AwAUI.Headless` 0.4.2。`Keywing.Desktop.csproj` 引用（版本在 `Directory.Packages.props` 精确锁定）：

```xml
<PackageReference Include="AwAUI.Desktop.App" Version="0.4.2" />
<PackageReference Include="AwAUI.Markup" Version="0.4.2" />
<PackageReference Include="AwAUI.Controls.DataGrid" Version="0.4.2" />
<PackageReference Include="AwAUI.Charts" Version="0.4.2" />
<!-- 仅 Debug 引用；Release AOT 自动裁剪 DevTools -->
<PackageReference Include="AwAUI.DevTools" Version="0.4.2" Condition="'$(Configuration)' == 'Debug'" />
```

发布命令（三阶段；all-in-one 单 AOT 文件）：

```bash
# 1) 无头网关（单 AOT 文件，同时作为内嵌输入与独立无头发布物）
dotnet publish src/Keywing.Server -c Release -r linux-x64 -o artifacts/keywing \
  -p:PublishAot=true -p:StripSymbols=true

# 2) 桌面端 AOT 单文件（此时尚不含网关载荷；Linux v1 默认软件渲染，GPU 路径去掉 -p:AwAUIGpuRenderer=false）
dotnet publish src/Keywing.Desktop -c Release -r linux-x64 -o dist \
  -p:PublishAot=true -p:SizeOptimized=true -p:AwAUIGpuRenderer=false

# 3) 追加载荷：压缩网关并生成 SHA-256 清单，作为可执行文件尾部载荷（payload trailer）追加到 dist/keywing-desktop
#    由 build/pack 脚本或 AfterTargets="Publish" 的 MSBuild target 完成，随后断言 trailer magic、长度与 SHA-256
#    产出 keywing.linux-x64.bin.br 与尾部 256 字节清单

# macOS：放入 .app 的 Contents/MacOS/keywing-desktop 并追加载荷后，再签名与公证
```

---

## 15. 测试与验证

### 15.1 单元与属性测试

- codec 往返：TUnit 数据驱动属性测试（自研确定性生成器 + 固定种子，失败可复现；随机生成文本/工具/思考/图片）；
- SSE 解析：分块边界（事件跨 chunk、`\r\n`、多行 data、注释、裸 JSON 行、超长事件）；
- JSON 顶层扫描：转义、重复键（含大小写变体）、嵌套同名字段、非法 JSON；
- 请求归一：非法 UTF-8/孤立代理项 → U+FFFD；顶层重复 `model` last-wins；归一后仍可正确路由；
- 故障分类表：每条规则的正反例（含 401 阶梯、端点切换、stream-required、空回复、截断流）；
- 休息状态：阶梯、到期、重启恢复、编辑 Key 清零；
- 模型名解析：`provider/model`、`group/`、别名、Claude Code 别名、`[1m]`/`:effort` 后缀、虚线/点号 Claude id、`anthropic/` 前缀回退；
- 停止原因映射：四协议互转、未知值归一与 `MALFORMED_FUNCTION_CALL` 错误化；
- baseUrl 归一：Anthropic 去尾 `/v1`、GLM `/api/paas/v4` 保留、Gemini 无路径补 `/v1beta`、端点后缀剥离；
- 字段边界：`n>1`/`background` 跨协议 400，`logprobs` 丢弃并 warn；
- 用量归一化：四种协议 → 统一 Usage；Anthropic `message_start`/`message_delta` 放置；`null`→0；
- 压缩：gzip/x-gzip/zstd 正常解压；超限（`maxBodyBytes`）、损坏、未知编码（含 `dcz`）415；zstd 解码内存上限；
- 路由：裸别名 `/chat/completions`、`/messages`、`/models`、`/responses/compact`、`?beta=true`、Gemini `{model}:{method}`、多段 `/v1/models/{id...}`、尾部斜杠、`..`/编码斜杠拒绝；
- `/v1beta/models` 列表与 `:countTokens`；
- Anthropic `ping` 事件透传/合成；
- 错误映射：未知模型 404 + 近似建议；413 全形态 `request_too_large`；prompt too long 归一 400 `context_length_exceeded`；Responses code 映射；
- 自定义工具：Responses/Chat 形状、`custom_tool_call(_output)` 历史、`custom_tool_call_input.delta/.done`、跨协议 `{"input":...}`；
- 空回复/截断：只有思考的 stop、`max_tokens` 放宽一次、无终止事件的流写 error；
- 浏览器来源：带 `Origin`/`Sec-Fetch-*` 的 `/v1` 与 `/api` 拒绝；`Host` 非 loopback 拒绝；客户端 Key 哈希校验。

### 15.2 golden 与协议对矩阵

协议对（12 个有向对）：Chat↔Responses、Chat↔Anthropic、Chat↔Gemini、Responses↔Anthropic、Responses↔Gemini、Anthropic↔Gemini。

每个协议对的场景：

- 非流式文本；
- 流式文本（含空 delta、keepalive、`[DONE]`）；
- 工具调用（单个、并行、流式参数增量、工具结果）；
- 思考（有/无签名）；
- 图片（base64、URL）；
- usage（含缓存/推理 token）；
- 错误（首内容前、提交后、非 2xx）；
- gzip/zstd 请求体、`?beta=true`、裸别名、`/responses/compact`、Gemini 路径模型与分片 functionCall、`ping` 事件、自定义工具、未结束项补全、completed-only 输出、`null` usage、`[1m]` 模型名；
- 停止原因（5.20 全表）与跨协议字段边界。

通过标准：语义快照一致（忽略空白与事件顺序无关字段）；不丢工具调用配对；不伪造签名。

### 15.3 混沌注入点

假上游可在以下位置注入故障：

| 注入点 | 期望行为 |
|---|---|
| TCP 拒绝 / 连接超时 | 换候选，休息 30s |
| 429（带/不带 Retry-After） | 换候选，休息到指定时间 |
| 402 / insufficient_quota | 换候选，阶梯休息 |
| 401 / 403 | 401 换 Key 并按认证阶梯休息（最长 24h）；403 区分策略拒绝（不休息）与账户权限（休息 30m） |
| 400 stream-required / 404 端点不匹配 | 升级流式或切协议重试一次，不休息 |
| 首内容前 SSE error | 换候选，按错误码休息 |
| 首内容前安全拒绝 | 同供应商候选跳过，混合组只走非同厂候选，不休息 |
| 首内容前空回复（含只有思考） | 换候选（最多 2 次）；`finish=length` 只有思考先放宽一次 `max_tokens` |
| 413 / prompt too long | 413 返回 `request_too_large`；prompt too long 归一 400 `context_length_exceeded`，不重试 |
| `X-Should-Retry: false` | 该候选不原地重试，可换候选 |
| 首内容后断流 | 客户端收到 error 事件后关闭，不补正常终止 |
| 响应流无终止事件 | 提交前换候选；提交后写 error 事件 |
| 慢首字节（超过空闲超时） | 换候选 |
| 响应体中途连接重置 | 提交前换候选；提交后 error 事件 |
| 全部候选失败 | 按客户端协议返回最后错误 |

断言：客户端只看到获胜者内容；`usage.jsonl` 记录 failovers 与最终状态；休息状态正确；无重复内容。

### 15.4 客户端兼容性冒烟

在 CI（可选、需真实 Key）或本地脚本中：

- **Claude Code**：`ANTHROPIC_BASE_URL=http://127.0.0.1:8787`，`ANTHROPIC_AUTH_TOKEN=...`；验证流式、工具调用、`/v1/models` 发现（`CLAUDE_CODE_ENABLE_GATEWAY_MODEL_DISCOVERY=1`）、`count_tokens`、`[1m]` 模型后缀、usage 不翻倍（不提前压缩）；
- **Codex**：`~/.codex/config.toml` 配置 `model_providers.keywing`（`base_url = "http://127.0.0.1:8787/v1"`，`wire_api = "responses"`）；验证 zstd 请求体、流式、工具与 custom 工具（apply_patch）、`store:false`、`include`、`/v1/responses/compact`；
- **Gemini CLI**：`GOOGLE_GEMINI_BASE_URL=http://127.0.0.1:8787`；验证 `:streamGenerateContent?alt=sse`、函数调用与并行顺序、`thoughtSignature`、stream 首错映射；
- **OpenCode**：Chat 提供商配置；验证流式、工具与 gzip 请求体；
- **Cursor（可选，v1.1 目标）**：验证 Responses 形状 body 发到 `/v1/chat/completions` 的改写与 flat custom 工具；
- **curl**：四个端点各一条非流式 + 流式；
- **录放夹具**：把真实 Agent 的请求/响应（脱敏后）录成 golden，防止上游字段漂移（如 `?beta=true`、`include`、新的 beta 头、zstd 请求体）。

通过标准：Agent 无报错完成一轮含工具调用的任务；抓包确认协议字段正确。

### 15.5 AOT 与跨平台

- CI 在 Ubuntu 22.04（glibc 2.35）、Windows Server 2022、macOS 14 上构建；
- 测试工程以 TUnit 源生成模式发布 NativeAOT 测试二进制并运行核心套件，验证测试框架、断言与数据源在 AOT 下可用；
- 发布输出 0 条 IL2xxx/IL3xxx/IL3058（`EnableAotAnalyzer` + `EnableTrimAnalyzer` + `VerifyReferenceAotCompatibility`，`TreatWarningsAsErrors=true`）；
- 冒烟：`keywing --version`、启动、`curl /v1/models`、桌面在 Xvfb 下启动并写 ready；
- 内嵌载荷 trailer：读取 magic/长度/SHA-256、释放并 spawn、`--embedded` 同进程三条路径均在 AOT 发布物上冒烟；
- 检查发布物文件数（独立 keywing 1 个；桌面 all-in-one 1 个；macOS `.app` 内 1 个 AOT 可执行文件）；
- 检查二进制大小阈值（网关 ≤ 25MB；桌面 all-in-one ≤ 45MB），并核对内嵌网关 SHA-256 清单；
- 检查 all-in-one 首启释放路径：缓存缺失/哈希不符时正确释放并可 spawn，缓存命中时不重复解压。

### 15.6 性能与内存

- BenchmarkDotNet 基准以 `--runtimes nativeaot` 运行（不支持的基准用 `AotFilter` 排除并登记，见 12.4）；
- 回环延迟脚本（p50/p95/p99）；
- 吞吐脚本：16/64 并发、5 秒，门槛 ≥ 5,000 req/s（探针最小中继基线 17,085/28,346）；
- RSS 采样：网关空闲/100 并发流；桌面 CPU 渲染；
- 分配预算：每请求 < 100KB（不含请求体）；
- 回归门限：相对基线 > 20% 失败。

### 15.7 稳定性

- Xvfb 下桌面 100 次启动/停止浸泡，0 崩溃；
- 网关 1000 次顺序请求 + 24 小时空闲 RSS 检查（无泄漏）；
- 客户端断开（流中断开）→ 上游请求被取消；
- 慢客户端（每秒 1 字节消费）→ 背压生效、内存不增长；
- 慢上传（每块间隔 30s 持续发送）→ 60s 分块空闲超时不误伤；
- 无限流/超长流 → 64MB/256MB/1GB 上限触发并写 error；
- 重复键/坏 UTF-8 请求 → 正常转发不 400；
- 401 阶梯 → 第 5 次后休息时长增至 16m 以上，最长 24h；编辑 Key 立即解除；
- 控制 token 轮换后桌面自动重读并重试一次；
- 优雅关闭：有在途流时 SIGTERM，30s 内完成并保存状态；
- 配置文件损坏/缺失/权限错误、端口被占用时的错误路径。

---

## 16. 里程碑与发布

### 16.1 里程碑

| 阶段 | 内容 | 验收 | 预估 |
|---|---|---|---|
| **M0** | 骨架、IR、Anthropic + Chat codec、同协议直通、单供应商、`System.CommandLine` 子命令骨架、`keywing serve`、config.json、`/v1/models`（OpenAI 形态）、路由表（裸别名、`/responses/compact` 占位）、gzip+zstd 请求体、baseUrl 归一（5.17）、`[1m]`/effort 模型名归一；**AwAUI 0.4.2 三页探针质量门禁（模型页、用量页、调试台）** | Claude Code → 网关 → Anthropic 兼容上游；Codex → OpenAI 兼容上游；OpenCode（gzip）跑通；网关 AOT 单文件发布；桌面三页探针 AOT 构建（未内嵌网关）达到 3.14 的体积、RSS、三材质、中文 IME、100 次启动门禁；AOT 发布 0 警告（IL2xxx/IL3xxx/IL3058） | 2–3 周 |
| **M1** | Responses + Gemini codec、跨协议转换、工具调用与自定义工具、thinking、图片/PDF、SSE；停止原因与字段边界（5.20）；`/v1/responses/compact`；Anthropic 形态 `/v1/models` 与元数据 + Claude Code 发现；`count_tokens`；`previous_response_id` 历史；Gemini 路径模型、`:countTokens`、`/v1beta/models`、并行顺序；Anthropic `ping`；请求归一与错误码归一 | 12 个协议对 golden 测试；真实供应商回归；Claude Code 发现与 `[1m]` 可用；Codex compact/custom 工具可用 | 2–3 周 |
| **M2** | 多 Key 候选池、holdWriter、24 条故障规则与 401 阶梯、重试配置、休息状态、会话粘性、上下文窗口、能力过滤、协议自适应、并发限制、流累计上限 | 混沌测试通过；重启恢复；附加延迟达标；吞吐 ≥ 5,000 req/s | 2 周 |
| **M3** | 用量 JSONL、聚合、控制 API、CLI、token 鉴权 | 每请求可查；重启恢复；日志无密钥 | 1 周 |
| **M4** | AwAUI 0.4.2 桌面端（Providers / Routing / Models / Usage / Quickstart / Lab / Settings 七页与弹窗）、进程生命周期、内嵌压缩 `keywing` 的单 AOT 文件释放/校验/spawn、托盘（Win/macOS）、Mica/MicaAlt/Acrylic 三材质 | all-in-one 单文件 ≤ 45MB；UI RSS ≤ 50MB；无 WebView；AOT 0 警告（IL2xxx/IL3xxx/IL3058）；M0 三页探针质量门禁通过 | 2 周 |
| **M5** | 打磨：导入导出、脱敏、LAN 模式、原生托盘、WebSocket Responses、自动更新、Docker 镜像 | — | 持续 |

总计约 9–11 周（一名有经验的开发者 + AI 辅助）。M0/M1 是技术风险集中区，先用真实 Key 跑通 Claude Code 与 Codex 再继续。

### 16.2 版本策略

- SemVer：`0.x` 迭代，`1.0` 以"四协议 + 故障转移 + 桌面端 + 配置稳定"为界；
- `config.json` 带 `version`，破坏性变更走迁移；
- CHANGELOG 按 Keep a Changelog；
- 发布物：桌面主产物 `keywing-desktop-<version>-<os>-<arch>.<ext>`（all-in-one 单 AOT 文件，含该 RID 的压缩 `keywing` 尾部载荷；macOS 为 `.app`，内含单个 AOT 可执行文件）、可选独立 `keywing-<version>-<os>-<arch>` 单文件（无头/容器/CLI）、`SHA256SUMS`、`THIRD_PARTY_NOTICES`；
- 可选交付：Docker 镜像（`scratch` + `keywing` 单文件，配置挂载 `/config`）、systemd user unit 示例、launchd plist 示例、`.desktop` 文件与图标。

### 16.3 发布检查单

- [ ] 三平台 AOT 构建通过，IL2xxx/IL3xxx/IL3058 为 0（含测试工程 AOT 发布）
- [ ] 全栈 AOT 兼容矩阵（2.6）复核通过：无禁用 API、无反射序列化、无 `ResourceManager`/`GetManifestResourceStream` 依赖，载荷 trailer 与本地化资源在 AOT 发布物上验证
- [ ] 单文件体积达标（独立网关 ≤ 25MB，桌面 all-in-one ≤ 45MB；内嵌网关 SHA-256 清单一致）
- [ ] M0 AwAUI 三页探针质量门禁通过（未内嵌网关的探针构建 AOT 单文件 ≤ 30MB、RSS ≤ 50MB、Win11 三材质与 Snap Layouts、中文 IME、100 次启动浸泡、0 AOT 警告（IL2xxx/IL3xxx/IL3058）、Headless 测试）
- [ ] 四协议 golden 全绿
- [ ] 路由别名 / gzip+zstd / `?beta=true` / `/responses/compact` / 自定义工具 / `[1m]` 模型后缀 / Gemini 路径模型与 `:countTokens` 测试全绿
- [ ] 模型列表元数据、请求归一（UTF-8/重复键）、错误归一（413/`context_length_exceeded`/Responses code）、baseUrl 归一、停止原因与字段边界（5.20）测试全绿
- [ ] 浏览器 Origin/Host 防护测试全绿
- [ ] 吞吐 ≥ 5,000 req/s、延迟 p50 < 0.5ms
- [ ] 混沌测试全绿
- [ ] 真实供应商冒烟（DeepSeek/Kimi/GLM/Anthropic/OpenAI/Gemini 至少各一）
- [ ] Claude Code / Codex / Gemini CLI 冒烟
- [ ] 内存采样达标（网关 <30MB，UI <50MB）
- [ ] 100 次桌面启动浸泡
- [ ] 配置迁移测试
- [ ] 安全自查（日志脱敏、文件权限、控制 API 鉴权）
- [ ] 文档更新（README、配置示例、Agent 接入指引）

---

## 17. 风险与对策

| 风险 | 可能性 | 影响 | 对策 |
|---|---|---|---|
| AwAUI 0.4.x 处于 0.x 快速迭代（仓库 2026-11 创建；0.3 → 0.4 短期多次发布，文档与示例偶有滞后） | 高 | 中 | 中央包管理锁定 0.4.2 并提交 lock 文件；M0 三页探针质量门禁；升级走独立分支并跑全量门禁；仅在修复已复现缺陷或需要新能力时升级 |
| AwAUI 中文文本整形、IME、读屏软件在目标系统实测缺口 | 中 | 中 | M0 真机核对中文混排、输入法、Narrator/Orca；官方 `platforms.md` 明确要求真机验证；未通过则阻塞 M1，在 AwAUI 层修复或走本地补丁分支 |
| Linux 窗口材质依赖桌面合成器（无模糊环境会失去 Mica/Acrylic 效果） | 中 | 低 | `WindowCapabilities.SystemBackdrop` 探测；不支持时降级为不透明 CSS 背景，界面文字对比度优先 |
| Linux 托盘兼容性与常驻内存 | 高 | 低 | v1 默认不做 Linux 托盘；`Platform.Tray` 预留发行版验证开关；v2 托盘下沉守护进程 |
| macOS `.app` 签名公证与单可执行文件布局 | 中 | 中 | bundle 内仅一个 AOT 可执行文件，无需外部 dylib；签名与 notarization 在 M4 发布检查单中完成 |
| 协议边角（thinking 签名、cache_control、并行工具调用、流式错误） | 高 | 中 | golden 夹具 + 真实供应商回归；v1 明确支持范围 |
| 供应商故障经验不足（v1 只有 24 条规则） | 高 | 中 | 数据驱动规则表，按真实故障迭代 |
| AOT 反射回归 | 中 | 高 | `EnableAotAnalyzer` + `EnableTrimAnalyzer` + `VerifyReferenceAotCompatibility` + 警告即错误；禁止反射/dynamic；JSON 源生成；依赖准入前必须过 AOT 探针（2.6） |
| 第三方组件缺少 AOT 元数据或隐式使用反射 | 中 | 高 | IL3058 作为构建错误；新增依赖先做 AOT 探针（0 警告、体积、RSS、`ldd`）；不满足即拒绝（2.6 禁用清单） |
| NativeAOT 下资源 API 不可靠（`GetManifestResourceStream`/`ResourceManager`） | 中 | 高 | 内嵌网关改为可执行文件尾部载荷（10.3）；本地化改用源生成 JSON + 静态访问器；三平台 AOT 发布物冒烟覆盖 |
| glibc 兼容性（AOT 二进制只能在 ≥ 构建机的 glibc 上运行） | 中 | 中 | 在 Ubuntu 22.04 上构建；文档写明支持范围 |
| 范围蔓延（订阅复用、Agent 接线、插件） | 中 | 高 | 明确非目标；评审时拒绝 |
| 上游 API 变化（Responses/Gemini 版本演进） | 中 | 中 | 版本化 codec；集成测试 |
| 内嵌网关缓存被篡改 | 低 | 中 | 0700 目录、SHA-256 与大小校验、tmp + rename、拒绝符号链接 |
| `previous_response_id` 历史占用内存 | 中 | 中 | 256MB LRU + 6h TTL；超限淘汰 |
| 模糊超时重试导致重复计费 | 中 | 中 | 记录 `ambiguousRetry`；可配置关闭；默认可用优先 |
| 模型上下文窗口不匹配导致失败 | 中 | 低 | 目录窗口检查 + 跳过过小候选 |
| Claude Code 发现过滤导致模型不可见 | 低 | 低 | `anthropic/magpie-<n>` 别名 + `display_name` |
| 客户端压缩差异（OpenCode gzip / Codex zstd） | 中 | 中 | v1 支持 gzip + zstd（ZstdSharp.Port）；`dcz`/未知编码 415；测试夹具覆盖 |
| 客户端模型名后缀/别名（`[1m]`、`:effort`、点号版本） | 中 | 中 | 5.5 归一表 + Claude Code 夹具 |
| 空回复/截断流被当成成功 | 中 | 中 | 只有思考算空回复、无终止事件写 error、不补正常终止；golden 覆盖 |
| JSON 重复键/坏 UTF-8 导致路由或上游不一致 | 中 | 中 | 统一归一（last-wins、U+FFFD），见 5.18 |
| 上游无限输出/超长会话 | 低 | 中 | 单事件 64MB、累计 64MB/256MB/1GB 上限 |
| ZstdSharp.Port 在 AOT 下的兼容性/体积 | 低 | 中 | 纯托管 MIT；AOT 探针通过（+0.51MiB、无原生 `.so`，附录 A）；流式解压基准与 ≤25MB 发布门限入 CI |
| 浏览器类客户端被 Origin 防护拒绝 | 低 | 低 | 默认拒绝；`allowBrowserOrigin` 显式放开并写文档 |
| 内嵌网关释放失败（缓存目录不可写、杀软拦截） | 低 | 中 | 优先使用同目录外部 `keywing`；失败时提示可改用 `--embedded` 同进程模式或手动放置 `keywing`；`keywing doctor` 诊断缓存与 SHA-256 |
| 跨协议事件顺序错误（block/item/终止事件） | 中 | 高 | 5.16 顺序约束 + golden 快照 + 真实 Agent 冒烟 |
| 上游新增字段/查询（如 `?beta=true`、新 beta 头） | 中 | 中 | 同协议透传保真 + 录放真实流量回归 |
| baseUrl 约定差异（Anthropic 不带 `/v1`、GLM `/api/paas/v4` 等） | 中 | 中 | 按协议前缀约定（5.17）+ 附录 F 预设 + 归一测试 |
| 跨协议字段语义丢失（`n>1`、`logprobs`、后台任务） | 中 | 低 | 5.20 字段边界：语义字段 400，其余丢弃并 warn |

---

## 18. 假设与已决事项

**已定假设：**

- 单用户、本机使用；默认只监听 127.0.0.1。
- 只做 API Key 供应商，不做订阅复用。
- 第一版不改写 Agent 配置，只提供配置片段。
- 默认端口 8787；固定端口（避免 Agent 配置失效），端口占用时若已有健康网关则附着，否则报错。
- 开源许可 MIT，无遥测。
- 目标平台：Linux x64/arm64、Windows x64、macOS arm64/x64。
- WebSocket Responses 在 v1 返回 426（Codex 回退 HTTP），v1.1 实现。
- `previous_response_id` 在 v1 用内存历史 + 全量展开。
- 密钥 v1 存 0600 文件；OS 密钥链 v1.1。
- 自动更新 v1.1；v1 手动下载。
- 价格表内置随包发布，用户可覆盖。

**已决事项（原 v2.0 开放问题与 v3.1 补充决定）：**

| 问题 | 决定 | 理由 |
|---|---|---|
| LAN 模式鉴权形态（Bearer vs mTLS） | 只做 Bearer `clientKeys`；TLS 由前置反向代理终止；不做 mTLS | 自签证书与证书轮换对本机工具过重；`listen` 非回环地址时若无 `clientKey` 拒绝启动，避免裸奔 |
| 是否内置请求体脱敏 | v1 不做；v1.1 提供可选出站脱敏（正则表 + 响应还原），默认关闭 | 脱敏会改变请求语义并可能破坏工具调用 id；先保证协议保真 |
| 是否提供 Docker 镜像 | 提供：`scratch` + 静态 `keywing` 单文件 + 挂载 `/config`；不提供桌面镜像 | 成本低（约 5 行 Dockerfile），服务端/CI 场景常用 |
| 价格表数据来源与更新频率 | 内置静态 `catalog.json` 随包发布，用户可在 `config.json` 覆盖单价；不联网拉取 | 无遥测、无外部依赖；发布节奏跟随版本 |
| 托盘（v3.3 修订） | Windows/macOS 用 AwAUI `Platform.Tray`；Linux 默认不做常驻托盘，保留发行版验证开关；v2 托盘下沉守护进程 | `Platform.Tray` 统一封装托盘能力，无需手写平台互操作；Linux 需实测且托盘常驻会抬高常驻内存 |
| （v3.3）进程模型与分发形态 | 双进程为默认，分发改为单 AOT 文件（all-in-one 内嵌 Brotli 压缩的 `keywing`，释放后 spawn 为独立进程）；独立 `keywing` 单文件保留给无头/CLI/容器；`--embedded` 可选同进程 | 常驻 22MB、关窗释放 UI、故障域隔离；all-in-one 让用户只需下载一个文件，释放内嵌网关不破坏双进程边界 |
| （v3.4）桌面 UI 栈 | AwAUI 0.4.2 为唯一桌面栈；中央包管理精确锁版 + lock 文件 + M0 三页探针质量门禁 | 空壳 AOT 11.92MB、空闲 RSS 26.4MB、无第三方原生 `.so`、原生 Mica/MicaAlt/Acrylic 与 Fluent 控件、`Platform.Tray`、`AwAUI.Headless`；0.x 迭代风险用锁版、lock 文件与门禁控制（3.14） |
| （v3.4）CLI 参数解析 | `System.CommandLine` 3.0.1（MIT，Microsoft 官方，无传递依赖） | 自动 `--help`、参数校验与 shell 补全，AOT 友好；业务退出码 0–4 由处理器返回；取代自研解析器 |
| （v3.4）请求 ID | BCL UUIDv7（`Guid.CreateVersion7()`） | 时间有序、零自研代码，日志与用量天然按时间排序 |
| （v3.4）全球化与本地化 | `InvariantGlobalization=true`；资源表显式格式化 | 不依赖 ICU，保体积与零依赖；日期/数字/复数用显式模式与 zh-CN/en 资源，测试锁定输出 |
| （v3.5）测试框架 | TUnit 1.96.0（源生成、Microsoft.Testing.Platform、原生 AOT）；属性测试用 TUnit 数据驱动 + 自研确定性生成器 | 替代原有测试框架体系；测试工程可 `PublishAot=true` 原生发布，编译期发现无运行时反射；FsCheck 依赖反射与动态代码生成，TUnit.FsCheck 官方注明不兼容 NativeAOT，故不引入 |
| （v3.6）全栈 AOT 基线 | 所有发布物、库与测试工程按 2.6 矩阵执行：AOT/trim 分析器 + 引用 AOT 元数据校验 + 0 条 IL2xxx/IL3xxx/IL3058；禁用反射、动态代码生成、`ResourceManager`/`GetManifestResourceStream`；内嵌网关用尾部载荷 trailer；BenchmarkDotNet 用 `--runtimes nativeaot` | 整个技术栈在 NativeAOT 下可构建、可运行、可测试；资源 API 在 AOT 下不可靠，尾部载荷只依赖 BCL 文件 IO；CI 门禁把 AOT 回归变成构建失败 |
| （v3.1）zstd 请求体如何支持 | 引入纯托管 `ZstdSharp.Port` 0.9.1（MIT）链接进 AOT 单文件；`dcz` 不接收 | 满足 Codex 对自定义供应商的 zstd；AOT 探针 +0.51MiB、无原生 `.so`（附录 A）；体积入 CI 门限 |
| （v3.1）请求体上限默认值 | 64MiB，可配 32–512MiB，解压后计 | 兼顾 Codex 长会话含图片与常驻内存目标（大请求只抬高短时峰值） |
| （v3.1）协议扩展的 v1 边界 | v1 支持自定义工具、`/responses/compact`（同协议）、`[1m]` 后缀与模型元数据；OpenCode 的 Google Interactions API、Cursor Responses-on-Chat 改写、WebSocket、`/v1/codex/models` 列 v1.1 | 覆盖目标客户端主流量，边缘 API 不进 v1 |
| （v3.1）空回复与截断流语义 | 只有思考算空回复；`max_tokens` 耗尽放宽一次；无终止事件写 error 不补正常终止 | 与 Claude Code/Codex 行为一致，避免 Agent 卡住或误判成功 |
| （v3.2）baseUrl 约定 | Chat/Responses 为版本前缀（不要求 `/v1`）；Anthropic 为 `/v1/messages` 之前的前缀（归一去掉尾部 `/v1`）；Gemini 原样，仅纯 host 补 `/v1beta` | 覆盖 GLM `/api/paas/v4`、DeepSeek/Moonshot 的 `/anthropic` 等真实预设，避免重复 `/v1` |
| （v3.2）跨协议字段边界 | 5.20 表：影响语义的字段（`n>1`、`background`、音频输出）400；其余丢弃并 warn | 明确支持范围，避免静默语义偏差 |

**默认约定（不阻塞实现，必要时可配）：**

- `allowBrowserOrigin` 默认 `false`；需要浏览器直连时显式打开。
- `providers[].extraBody` 只补缺不覆盖客户端字段（见 8.3）。
- `clientKeys` 为空时仅允许回环监听；非回环监听必须至少配置一个 key。

---

## 附录 A：实测数据

测量环境：Ubuntu 26.10，.NET SDK 11.0.101，共享 CPU，Xvfb（1280x800）。网关探针为最小中继；AwAUI 探针使用 0.4.2（2027-01-01 本机最小空壳，`PublishAot=true` + `SizeOptimized=true` + `.UseSoftwareRenderer()`，`ldd` 仅 libc/libm）。延迟数据有 2–6 倍波动，只作量级参考。

| 实验 | 结果 |
|---|---|
| 网关探针（Kestrel，AOT）二进制 | 14.18MB |
| 网关探针冷启动（5 次中位数） | 23.8ms（21.6–25.0ms） |
| 网关探针空闲 RSS / 匿名 / 线程 | 22.1MB / 9.0MB / 11 |
| 网关附加延迟 p50 / p99 | 0.10–0.19ms / 0.51–0.71ms |
| 0.94MB 请求体顶层扫描 | 0.084–0.546ms |
| 0.94MB 完整 DOM 解析 | 0.655–0.847ms |
| 故障转移（流内错误 → 429 → 成功） | PASS，客户端只见获胜者 |
| AwAUI 0.4.2 空壳 AOT 单文件 | 11,921,728 字节（11.92MB），输出目录仅 1 个文件，`ldd` 仅 libc/libm，发布 0 警告 |
| AwAUI 0.4.2 空壳空闲 RSS / PSS / 匿名（Xvfb 软件渲染） | 26,448 kB / 21,470 kB / 8,592 kB（约 26.4MB / 21.5MB / 8.6MB） |
| Microsoft.Data.Sqlite AOT 输出 | 2.69MB + libe_sqlite3.so 1.40MB |
| `SseParser` | 可用（事件、注释、`[DONE]`） |
| 吞吐：最小中继 SSE ~500B，16 并发 | 17,085 req/s；p50 0.82ms / p95 1.77ms / p99 2.69ms |
| 吞吐：最小中继 SSE ~500B，64 并发 | 28,346 req/s；p50 2.10ms / p95 3.92ms / p99 4.96ms |
| 网关探针 serve 模式启动 RSS | 22.4MB |
| AOT 基线探针（空控制台，net11.0 linux-x64，StripSymbols） | 1,193,032 字节 |
| ZstdSharp.Port 0.9.1 AOT 探针 | 1,727,000 字节（+533,968 字节 / +0.51MiB）；输出目录无原生 `.so`；1.36MB JSON 经 zstd 往返（压缩后 202 字节）解压一致 |

> 说明：网关探针的 JSON 源生成测试项因把大字段写成 `JsonElement?`，数值（0.51–0.98ms）不能作为"源生成更慢"的证据；只说明大字段不能用 `JsonElement` 存。
>
> 吞吐测试用网关探针的 `/relay/ok` 裸中继端点（加载器为文件式 C# 脚本，客户端与服务端同机共享 CPU），不含路由匹配、顶层 JSON 扫描、故障转移与日志落盘，是上限基线；真实网关的吞吐会更低，M2 以同一脚本对完整中继路径复测，验收门槛仍为 ≥5,000 req/s。
>
> ZstdSharp 探针验证 AOT 链接与单次解压往返；流式解压吞吐、内存上限与 64MB 请求体解码在 M0 基准验证。

## 附录 B：magpie 源码分析摘要

> 行号说明：未特别标注的引用来自 12-09 快照 `aa200a7d`；"最新/v3.1 对照"条目来自 12-29 快照 `f1a4c837`。

- 入口：`main.go` → `internal/cli`；版本通过 ldflags 注入。
- 网关：`internal/gateway`，12-09 快照 476 个非测试文件/6.7MB；12-29 快照 679 个非测试文件/9.1MB（全目录 3,066 个 `.go` 含测试）；核心是 `ir.go`、`fallback.go`、`fastjson.go`、`sse.go`、`upstream_transport.go`。
- IR：`Part`（text/image/file/tool_call/tool_result/thinking/web_search/advisor）、`Message`、`Request`、`Event`（start/text/think/sig/tool/stop/usage/error/search/image/…）、`Usage`（input/output/cache_read/cache_write/reasoning/served/…）。
- 故障转移：`holdWriter`（`fallback.go:3241`）——首内容前缓冲、`committed` 后透传；思考事件继续持有；`newHoldWriter` 在 `fallback.go:3443`。
- 路由文档：`docs/subsystems/gateway-routing.md`（12-09 快照 1.1MB，12-29 快照 1.56MB），记录了 429/402/400/5xx/流内错误/安全拒绝/地区拒绝等数百种处理规则；策略包括 Smart/Ordered/Rotate/LeastUsed/Weighted/Drain/PaceDrain/FreeFirst/FreeExpiring/fit。
- 上游传输：`stallGuard → freshAfterRegion → replayable → codexSocket` 四层包装。
- Responses 状态：`prev_response.go`（内存 6h / 256MB、`previous_response_not_found`）、`responses_ws.go`（WebSocket 逐帧、每 socket 保留最近两轮、`generate:false` 本地应答、`response.interrupt`）。
- Claude Code 发现：`claude_discovery.go`（`GET /v1/models?limit=1000`、UA `claude-code/*`、过滤 `/(claude|anthropic)/i`、别名 `anthropic/magpie-<n>`、`display_name`）。
- count_tokens：`gateway.go:2755`（上游支持则转发，否则估算）。
- 请求体压缩：`request_bounds.go:155-190` 接受 `identity`/`gzip`/`x-gzip`/`zstd`/`dcz`，解压后 `Header.Del("Content-Encoding")`；最新 main（`f1a4c837`）明确 Codex 对自定义供应商的 `/v1/responses` 也发 zstd（#1223）；解码后默认上限 512MB；`gateway.go:8425` 注明 OpenCode 2.4.3+ 会对网关发 gzip 请求体。
- 入站路由别名：`gateway.go:1398-1400` 同时注册 `POST /v1/responses` 与 `POST /responses`；`GET /v1/models`（1299）、`GET /v1/models/{id...}`（1301）；`POST /v1/messages`、`POST /v1/messages/count_tokens`；`GET /v1beta/models`（1479）、`POST /v1beta/models/{call...}`（1480）；Gemini 模型路径支持 `:generateContent`、`:streamGenerateContent?alt=sse`、`:countTokens`（`gemini.go:16-18`）。
- 最新路由补充（v3.1 对照）：裸别名 `POST /chat/completions`、`/responses`、`/messages`、`/models`；`POST /v1/responses/compact`（`responses_compact.go`，同协议转发，返回 `response.compaction`）；`GET /v1/responses` 普通请求 405、WebSocket 升级 426；`/v1/models/{id...}` 多段匹配。
- 请求归一：`body_names.go` 顶层重复键 last-wins（`model` 大小写不敏感）；`body_text.go` 非法 UTF-8 与孤立代理项替换为 U+FFFD；`request_bounds.go:33` 默认 body 上限 512MB、60s 分块空闲读超时。
- 模型列表：`gateway.go:2085-2130` 的 `modelObject` 返回 `context_window`/`max_output_tokens`/`reasoning_levels`/`modalities`/`native_endpoints` 等；`models()` 支持 `?kind=`、`?format=`（opencode/antigravity）。
- 模型名归一：`gateway.go:3142-3195` 处理 `[1m]` 后缀、`:<effort>`、点号 Claude id、`anthropic/` 别名回退。
- 自定义工具：`custom_tool.go`（Codex 的 `apply_patch`/`exec`）、`chat_custom_tool.go`（Cursor flat 形状）、`chat_responses_body.go`（Cursor 把 Responses body 发到 `/v1/chat/completions`）；事件含 `response.custom_tool_call_input.delta/.done`。
- 错误映射：`errorTypeFor`（`gateway.go:16748-16772`）：401 `authentication_error`、403 `permission_error`、413 `request_too_large`（所有形态）、529 `overloaded_error`；`responsesCodeFor`（400→`invalid_prompt`、402→`insufficient_quota`、429→`rate_limit_exceeded`、默认 `server_error`）；上下文超限归一为 400 `context_length_exceeded`；413 文案说明字节上限。
- 重试：`retry_rules.go`（全局/供应商级 `RetryCount`/`RetryCodes`/`PassCodes`）；401 认证阶梯 1/2/4/8 分钟→最高 24h（#10949）；`X-Should-Retry: false`（#10269）；stream-only 400 升级/换成员（#10957）；Chat 工具+reasoning 拒绝转 Responses（#2670）；中继 `supported_endpoint_types` 协议感知（#2822）。
- 流式边界：`unended.go`（`response.completed` 前补 `output_item.done`）；OpenResponses `response.reasoning.delta/.done` 归一（#10779）；只在 `completed` 给 output 时补发事件（#11235）；Gemini `partialArgs`/`willContinue`（#9072）；并行 functionCall 顺序（#11799）；单事件 64MB、累计 64MB/256MB/1GB（#b61e46fd、#900925d4）。
- 空回复与预算：只有思考的 stop 算空回复并转移（`4d31219a`）；推理耗尽 `max_tokens` 时放宽一次（`void_more.go`）；Anthropic 流式 usage 放置避免 Claude Code 半上下文压缩（#9429/#9530）；`null_usage.go` 归一 `null` 计数。
- 查询透传：`gateway.go:9020` 对 Anthropic 上游保留 `?beta=true`（Claude Code 会带）。
- 流式事件：Anthropic 发 `event: ping`（`anthropic.go:2377`）；事件名 `message_start`/`message_delta`/`message_stop`/`content_block_start|delta|stop`/`text_delta`/`input_json_delta`/`thinking_delta`/`signature_delta`。Responses 事件 `response.created`/`in_progress`/`output_item.added`/`content_part.added`/`output_text.delta`/`function_call_arguments.delta`/`reasoning_summary_text.delta`/`completed`/`incomplete`/`failed`/`error`。
- Gemini 工具与思考签名：`gemini.go:759-761` 的 functionCall part 带 `id` 与 `thoughtSignature`；`gemini.go:845` 用 `{text:"", thoughtSignature}` 回传签名。
- 供应商预设与 base 约定：`internal/provider/presets.go`（Chat 为版本前缀、Anthropic base 为 `/v1/messages` 之前前缀、Gemini 仅 host 时补 `/v1beta`）；`native_endpoints.go` 的 `endpointOf`；附录 F 摘录。
- 插件：Bun 子进程（`internal/plugin/host.go` 嵌入 `host.js`）；本机实测 Bun 宿主 91MB。
- 订阅：Claude 订阅通过驱动本机 `claude` 二进制（`claude-subscription-bridge.md`）；AGENTS.md 记录 12 个内置订阅因厂商条款风险迁移到社区插件。
- 测试：6,082 个测试文件，产品代码的 1.4 倍。

## 附录 C：竞品对比

| | magpie | Astra-Gate | CLIProxyAPI | CC Switch | claude-code-router | LiteLLM | Bifrost |
|---|---|---|---|---|---|---|---|
| 语言/壳 | Go + Wails | .NET 11 + 跨平台桌面 | Go | Rust + Tauri 2 | TS + Electron | Python/Rust | Go |
| 定位 | 本机 Agent 网关 | 本机 AI 网关 | 订阅 OAuth 代理 | 配置切换器 | 本地网关 | 企业网关 | 企业网关 |
| 协议 | 4 种双向 | 4 种 | 4 种 | 路由模式下 4 种 | Transformer | 多 | 多 |
| 订阅复用 | 有（部分迁移） | Claude 桥接 | 核心卖点 | 账户（Beta） | 无 | 无 | 无 |
| 常驻内存 | 337MB（实测） | 未实测 | 未实测 | 未实测 | 未实测 | 约 359MB（峰值） | 低 |
| 许可 | MIT | MIT | MIT | MIT | MIT | MIT（企业目录除外） | Apache-2.0 |

## 附录 D：参考资料

- yetone/magpie：https://github.com/yetone/magpie
  - `docs/subsystems/gateway-routing.md`、`gateway-middleware.md`、`claude-subscription-bridge.md`
  - `internal/gateway/ir.go`、`fallback.go`、`fastjson.go`、`sse.go`、`upstream_transport.go`、`prev_response.go`、`responses_ws.go`、`claude_discovery.go`、`responses_compact.go`、`custom_tool.go`、`retry_rules.go`、`request_bounds.go`
  - `internal/provider/presets.go`、`native_endpoints.go`
- 239573049/Astra-Gate：https://github.com/239573049/Astra-Gate
- AwAUI 官网与文档：https://awaui.com/ · https://awaui.com/docs/index.md（NativeAOT、窗口材质 `window-backdrop-and-chrome`、平台服务 `platform-services`、Fluent 控件 `fluent-controls`）；仓库 https://github.com/AwAUI/AwAUI （MIT，0.4.2）
- .NET Native AOT：https://learn.microsoft.com/dotnet/core/deploying/native-aot/（限制、`IsAotCompatible` 与 `VerifyReferenceAotCompatibility`）
- `System.CommandLine`：https://github.com/dotnet/command-line-api（核心包 Trim/AOT 标注，见 NuGet 包页 .NET 8+ 支持说明）
- BenchmarkDotNet NativeAOT 支持：https://benchmarkdotnet.org/changelog/v0.13.2.html
- TUnit：https://github.com/thomhurst/TUnit · https://tunit.dev/docs/getting-started/installation（NativeAOT 与引擎模式：https://tunit.dev/docs/execution/engine-modes；FsCheck 集成不兼容 NativeAOT 的说明：https://tunit.dev/docs/examples/fscheck）
- `System.Net.ServerSentEvents`：.NET 9+ 内置 SSE 解析器
- 探针源码：`_ref/probe-dotnet-gateway/`（网关热路径）、`/tmp/awaui-probe/`（AwAUI 0.4.2 空壳 NativeAOT 探针）

## 附录 E：Agent 接入配置示例

本机默认端口 `127.0.0.1:8787`；启用 `clientKeys` 时把占位值替换为 `kw-...`。v1 不自动改写 Agent 配置文件，需手工复制；可用模型 id 以 `/v1/models` 返回为准。

**Claude Code：**

```bash
export ANTHROPIC_BASE_URL=http://127.0.0.1:8787
export ANTHROPIC_AUTH_TOKEN=kw-...        # 未启用 clientKeys 时可填任意非空值
export CLAUDE_CODE_ENABLE_GATEWAY_MODEL_DISCOVERY=1   # 可选
```

**Codex（`~/.codex/config.toml`）：**

```toml
model = "claude-sonnet-4-5"   # 网关中的模型 id 或别名
model_provider = "keywing"

[model_providers.keywing]
name = "keywing"
base_url = "http://127.0.0.1:8787/v1"
wire_api = "responses"
env_key = "KEYWING_API_KEY"   # 未启用 clientKeys 时可填任意非空值
```

**Gemini CLI：**

```bash
export GOOGLE_GEMINI_BASE_URL=http://127.0.0.1:8787
export GEMINI_API_KEY=kw-...
```

**OpenCode（`opencode.json`）：**

```json
{
  "$schema": "https://opencode.ai/config.json",
  "provider": {
    "keywing": {
      "npm": "@ai-sdk/openai-compatible",
      "name": "keywing",
      "options": { "baseURL": "http://127.0.0.1:8787/v1", "apiKey": "kw-..." },
      "models": { "claude-sonnet-4-5": { "name": "claude-sonnet-4-5" } }
    }
  }
}
```

**curl（健康检查、模型列表、Chat、Messages）：**

```bash
curl -s http://127.0.0.1:8787/healthz
curl -s http://127.0.0.1:8787/v1/models
curl -s http://127.0.0.1:8787/v1/chat/completions -H 'Content-Type: application/json' \
  -d '{"model":"deepseek/deepseek-chat","messages":[{"role":"user","content":"hi"}]}'
curl -s http://127.0.0.1:8787/v1/messages -H 'Content-Type: application/json' \
  -H 'anthropic-version: 2023-06-01' \
  -d '{"model":"claude-sonnet-4-5","max_tokens":64,"messages":[{"role":"user","content":"hi"}]}'
```

## 附录 F：v1 内置供应商预设（API Key）

| 预设 | 协议与 baseUrl | 备注 |
|---|---|---|
| Anthropic | Anthropic `https://api.anthropic.com` | 网关追加 `/v1/messages` |
| OpenAI | Responses/Chat `https://api.openai.com/v1` | 推理模型优先 Responses（工具+reasoning 在 Chat 会被拒） |
| Google Gemini | Gemini `https://generativelanguage.googleapis.com/v1beta`；Chat `https://generativelanguage.googleapis.com/v1beta/openai` | 默认 native Gemini |
| DeepSeek | Chat/Responses `https://api.deepseek.com/v1`；Anthropic `https://api.deepseek.com/anthropic` | |
| xAI | Chat/Responses `https://api.x.ai/v1`；Anthropic `https://api.x.ai` | |
| Moonshot Kimi | Chat `https://api.moonshot.ai/v1`；Anthropic `https://api.moonshot.ai/anthropic` | 国内：Chat `https://api.moonshot.cn/v1`、Anthropic `https://api.moonshot.cn/anthropic` |
| Zhipu GLM | Chat `https://open.bigmodel.cn/api/paas/v4`；Anthropic `https://open.bigmodel.cn/api/anthropic` | baseUrl 不是 `/v1` 的典型 |
| MiniMax | Chat `https://api.minimax.io/v1`；Anthropic `https://api.minimax.io/anthropic` | 国内：Chat `https://api.minimaxi.com/v1`、Anthropic `https://api.minimaxi.com/anthropic` |
| OpenRouter | Chat `https://openrouter.ai/api/v1`；Anthropic `https://openrouter.ai/api` | 可选头 `HTTP-Referer` 与标题头 |
| Mistral | Chat `https://api.mistral.ai/v1` | |
| Ollama（本地） | Chat `http://127.0.0.1:11434/v1` | 本地 http 地址，启动时记 warn |

> 预设 baseUrl 取自 magpie `internal/provider/presets.go`（12-29 快照），实际地址以供应商文档为准；预设只提供 baseUrl 与协议，模型窗口/价格/能力由 `catalog.json` 和用户覆盖提供。v1 不支持 Azure OpenAI（`api-key` + `api-version` + deployment 路径）以及 Bedrock/Vertex 的签名鉴权，列入 v1.1。
