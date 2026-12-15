# UniDesk Release Notes

## Code signing policy

Public packages follow the [UniDesk code signing policy](../CODE_SIGNING_POLICY.md) and [privacy policy](../PRIVACY.md). `v2.1.0`, `v2.2.0`, `v2.2.1`, `v2.2.2`, `v2.2.3`, `v2.2.4`, and `v2.2.5` each have a separately approved, version-specific unsigned-stable exception. Each must be rebuilt from its documented public source revision, pass the unsigned readiness gate, satisfy its recorded approval and manual-matrix boundary, and state `Authenticode: NotSigned` with a concise note that Windows may show a SmartScreen or enterprise-policy prompt. No later version inherits these exceptions. Unrun manual scenarios stay explicitly unverified.

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

## v2.2.5

This release delivers a major runtime footprint and resource-efficiency overhaul, ModelDial v3 dual-board Model Radar updates, native Windows 11 rounded frosted-glass aesthetics, and cross-module productivity improvements.

Distribution notice: the installer and UniDesk first-party binaries are `Authenticode: NotSigned` under a separate approval for this exact version. Windows may show a SmartScreen or enterprise-policy prompt. Verify the official Release's SHA-256. Unrun final-artifact manual scenarios remain explicitly unverified in the [release matrix](release-test-matrix-2.2.5.md).

### Changes

- **Runtime efficiency & idle sleep**: Replaced 1-byte named-pipe reads with `ArrayPool<byte>.Shared` 16 KB chunking, added single-buffer writes with EOF-drain synchronization before pipe reuse, cached serialized snapshots, and added 15-second idle sleep with race-free on-demand wake in `UniDeskHardwareService`. The main panel automatically suspends polling when hidden to the tray or locked (`SessionLock`) and unregisters the clipboard listener when locked or disabled. Replaced high-overhead CPU `PerformanceCounter` polling with Win32 `GetSystemTimes`, ensured deterministic disposal of ASUS/AMD/WMI hardware readers, aligned clock ticks to minute boundaries with daily lunar caching, moved startup sync off the UI startup thread, and parallelized QWeather requests with optional-endpoint fault isolation.
- **Smaller footprint**: Removed the embedded 32.3 MB `SourceHanSansSC` font in favor of hardware-accelerated `Microsoft YaHei UI` (keeping `Inter` and `JetBrains Mono` for Latin/numeric typography), trimmed `UniDesk.HardwareService` and `UniDesk.HardwareRepair` to `net10.0-windows`, restricted satellite resource languages to `en;zh-Hans;ja;es`, and added 64 px thumbnail decoding with caching for shortcut icons.
- **Model Radar v3 dual-board & polish**: Raised payload capacity to 8 MiB, upgraded local cache to compact v2 snapshots with `ETag` / `If-None-Match` (`HTTP 304`) refresh, supported the `mainline` five-axis autonomous delivery score (`mainline_closure_score`) and nullable `knowledge_score`, added the Coding / Execution (`autonomousExecution`) dual-board switch, moved the `New` badge cleanly after model names, eliminated double focus rings on segmented tabs, and condensed attribution into a clean single-line footer with Top 1–3 medal accents.
- **Frosted glass & visual refinement**: Added GPU-composited Windows 11 hardware-rounded frosted glass blur (`DWMWA_WINDOW_CORNER_PREFERENCE` + `ACCENT_ENABLE_BLURBEHIND`) with a live Appearance toggle, upgraded window and card borders to diagonal specular rim gradients, replaced classic scrollbars with translucent capsule scrollbars, enabled tabular numerals across clock/hardware/radar metrics, and added 2 px threshold-colored load bars beneath CPU/MEM/GPU readings.
- **Productivity across modules**: Added keyboard `Up`/`Down`/`Enter` navigation with reference-accurate highlighting in Global Search, inline Enter quick-add / overdue highlighting / clear-completed / context menu / compact one-click completion in Todos, click-outside dismiss & `Today` jump in Calendar, right-click weather refresh, modeless Quick Notes with hover copy, 15-item Quick Text list with hover actions, `http(s)://` URL shortcuts, and main-window edge snapping & side-edge width resizing.

### 中文说明

本版聚焦「更轻便、更省资源、更精致、更高效」，带来全链路性能与体积减负、ModelDial v3 双榜模型雷达重构、Windows 11 原生圆角磨砂毛玻璃视觉升级以及全模块高频效率增强。

分发说明：安装包与 UniDesk 一方二进制文件为 `Authenticode: NotSigned`，适用项目所有者仅对本精确版本批准的例外；Windows 可能显示 SmartScreen 或企业策略提示，请从官方 Release 下载并核对 `SHA256SUMS.txt`。正式重建安装包的未运行人工场景仍如实标为未验证，详见[本版测试矩阵](release-test-matrix-2.2.5.md)。

- **低资源占用与后台休眠**：命名管道改为 `ArrayPool` 16 KB 分块读取与单块写入加 EOF 读空同步复用，消除大载荷截断与逐字节系统调用风暴；硬件服务支持快照序列化缓存与 15 秒无请求自动休眠及零竞态按需唤醒；主面板隐藏到托盘或锁屏时自动暂停轮询并按需卸载剪贴板监听；CPU 兼容读取切换为零句柄 Win32 `GetSystemTimes`；补齐硬件读取器资源释放与时钟整分唤醒；和风天气支持地理编码缓存与三接口并发容错请求。
- **大幅瘦身**：移除 32.3 MB 嵌入中文字体（中文改用系统原生硬件加速的 `Microsoft YaHei UI`，西文与数字保留 `Inter`／`JetBrains Mono`）；收缩服务与修复工具目标框架及卫星语言资源（`en;zh-Hans;ja;es`）；快捷方式图标启用 64 px 缩略解码缓存。安装包体积较 v2.2.4 从 140.6 MB 降至约 110.9 MB。
- **模型雷达 v3 双榜与排版精修**：升级 8 MiB 载荷上限、v2 紧凑缓存与 `ETag / HTTP 304` 零下载刷新；适配五维自主交付评分与可空知识分，新增「编程／执行」双榜切换；将「新测」徽标移至模型名称正后方恢复严格左对齐，消除分段切换双层白框，精简为单行底栏并增加 Top 1–3 暖金／铂银／古铜序号微着色。
- **原生磨砂毛玻璃与视觉升级**：新增 Windows 11 DWM 硬件圆角真磨砂毛玻璃（`0%` 常驻 CPU，支持「设置 → 外观」实时开关，Win10 自动优雅降级）；窗体与卡片升级为左上迎光至右下收影的对角光学高光描边；替换经典滚动条为半透明细胶囊滚动条；时钟、硬件与雷达全面启用等宽数字排版，并在硬件监控三列下方加入 `2px` 极细圆角负载进度条。
- **全模块高频效率增强**：全局搜索支持方向键与回车直达且按对象引用精准单亮；待办支持行内回车速记、逾期红色提示、一键清理已完成、右键菜单及紧凑模式直接点击完成；日历支持点击外部自动收起与一键回今天，天气支持右键手动刷新；快速便签改为非模态独立窗并支持悬停一键复制；快捷文本扩容至 15 条并增加悬停快捷操作；快捷方式支持 `http(s)://` 网址拖放／剪贴板导入与右键打开位置；主窗体支持边缘磁吸与左右边缘拖动调宽。

## v2.2.4

This release preserves installed hardware monitoring across upgrades and updates Model Radar for the publisher's v3 data and ranking rules.

Distribution notice: the installer and UniDesk first-party binaries are `Authenticode: NotSigned` under a separate approval for this exact version. Windows may show a SmartScreen or enterprise-policy prompt. Verify the official Release's SHA-256. The owner accepted the local candidate, including an upgrade with the hardware task unchecked and the existing service retained; this does not certify the rebuilt public artifact. Unrun final-artifact scenarios remain unverified in the [release matrix](release-test-matrix-2.2.4.md).

### Changes

- Upgrading with complete hardware monitoring unchecked now retains and maintains an existing UniDesk-owned component. With no existing component, the unchecked task still skips installation. Preparation retries retain the stopped-service state for cancellation recovery, and legacy migration failures remain visible.
- Model Radar reads the publisher's v3 weights while recognizing and refreshing older v2 cache data. Model tier selection, tie handling, and competition ranks follow the publisher's rules; official aliases affect display only.
- Radar shows category-specific duration, cost and evaluation source, marks newly evaluated entries, and opens validated official model details or the currently selected category's leaderboard. Namespaced and tagged model identifiers are encoded in links.
- Preserved the v2.2.3 font-alignment correction and its four-language layout regression coverage.

### 中文说明

- 覆盖升级时，即使未勾选「完整硬件监控组件」，也会保留并维护已确认归属 UniDesk 的既有组件；没有既有组件时仍跳过安装。安装准备重试保留停服状态供取消恢复，旧布局迁移失败会明确记录。
- 模型雷达适配发布方 v3 权重，识别并刷新旧 v2 缓存；选档、同分处理和竞争排名与发布方规则一致，官方别名仅用于显示。
- 补充各分类耗时、费用、评测来源和新测标记；模型详情及分类榜单只打开校验后的官方链接，并正确编码带命名空间或标签的模型标识。
- 保留 v2.2.3 已发布的字体对齐修复及四语言布局回归。本地候选已获用户验收，正式重建安装包未运行的人工场景仍明确标为未验证。

## v2.2.3

This release consolidates the accepted compact-panel refinements, Model Radar data and layout updates, tray positioning correction, and shutdown / upgrade repair.

Distribution notice: the installer and UniDesk first-party binaries are `Authenticode: NotSigned` under a new approval for this exact version. Windows may show a SmartScreen or enterprise-policy prompt. Verify the official Release's SHA-256. Final-artifact manual installation, upgrade, uninstall, physical multi-monitor / DPI, tray overflow, and elevated hardware scenarios remain unverified; see the [release matrix](release-test-matrix-2.2.3.md).

### Changes

- Added separate expanded and compact module display preferences, with legacy settings preserved. Compact height follows the enabled modules while width retains the saved preference. Compact hardware shows three usage-only rows; expanded temperature readings remain available.
- Updated Model Radar to the publisher's overview JSON: five scoring dimensions and six Top 5 categories, retaining the best tier per model. Removed the value recommendation display. The expanded leader is one aligned `TOP.1 / model / reasoning / score` row; compact Radar keeps its four-field summary.
- Refined title position, hardware spacing, weather, todos, and Quick Text. Quick Text entries align left and center vertically while the History / Snippets tabs retain their existing alignment.
- Corrected the tray menu's 125% DPI position by capturing physical coordinates once per right-click, avoiding the dependency's repeated coordinate conversion and later refresh drift.
- Fixed synchronous shutdown waiting on a UI-bound settings continuation. Installer update preflight requests normal shutdown of the exact installed application; refusal or timeout stops before file replacement. It does not force-terminate the app.

### 中文说明

本版汇总已确认的收起界面调整、模型雷达数据与排版更新，以及托盘定位、退出保存和升级关闭修复。

- 展开与收起分别设置模块内容，兼容原设置；收起高度随模块组合调整，宽度沿用已保存偏好。收起硬件仅显示 CPU／GPU／MEM 使用率，展开温度功能保留。
- 雷达适配发布方 overview JSON，显示五维分数和综合／知识／后端／审美／前端／维护六类 Top 5，每模型保留最佳档位，移除性价比显示。展开首位合为一行，`TOP.1` 和综合分对齐下方两端文字；收起保留四项摘要。
- 调整标题位置、硬件间距、天气、待办和快捷文本排版。文本条目左对齐、上下居中，「历史／常用」页签保持原对齐。
- 托盘菜单在每次右键时只捕获一次物理坐标，修正 125% DPI 下的偏位，菜单打开期间的刷新不再推动位置漂移。
- 修复退出保存等待 UI 线程续体导致的死锁。升级预检只请求精确安装路径对应的应用正常关闭；拒绝或超时会在替换文件前终止，不强制结束程序。

分发说明：安装器及一方二进制为 `Authenticode: NotSigned`，Windows 可能显示 SmartScreen 或企业策略提示。真实安装／升级／卸载、多屏物理 DPI、托盘溢出区和硬件提权场景未验证；自动测试和 WPF 夹具不等于人工验收。详见[本版测试矩阵](release-test-matrix-2.2.3.md)。

### Installer integrity / 安装包校验

- `UniDesk_Setup_2.2.3.exe`
- SHA-256：以 GitHub Release 同页 `SHA256SUMS.txt` 为准
- Authenticode：`NotSigned`
- 精确源码、SDK、载荷清单和一方 PE 状态：以同页 `release-manifest.json` 为准

## v2.2.2

This release refines the existing Calm Glass interface and suppresses the WPF tray tooltip path that could leave a white box at the upper-left corner. It retains the existing Windows shell tray name, seven modules, saved appearance settings, and local data behavior.

Distribution notice: the installer and UniDesk first-party binaries are `Authenticode: NotSigned` under the project owner's version-specific approval. Windows may show a SmartScreen or enterprise-policy prompt. Download from the official Release and verify the published SHA-256.

### Changes

- Improved typography, spacing, hover and focus states across the main panel, seven modules, seven settings pages, and reachable dialogs while keeping the existing tinted-glass window and user-selected transparency.
- Tightened the clock and weather layout at narrow widths, made the QWeather label smaller than the city, and moved the complete AQI source into the weather detail tooltip. The project owner reports separate coordination with QWeather about this presentation; this statement does not assert that the public attribution terms alone permit it.
- Aligned todo titles and due dates on separate rows, retained the existing completion target, and reduced visual weight in Model Radar ranking rows. Ranking tags remain available in each row's detail tooltip.
- Reworked application tooltips for contrast against light backgrounds and kept tray menu, double-click, notifications, and shell tooltip text while suppressing the package's WPF tray tooltip opening path.

### 中文说明

本版精修既有 Calm Glass 界面，并阻断可能在桌面左上角留下白框的 WPF 托盘提示开启路径。七个模块、已保存外观设置、托盘菜单与双击操作及本地数据语义保持不变。

分发说明：安装包及 UniDesk 一方二进制文件为 `Authenticode: NotSigned`，适用项目所有者仅对本精确版本批准的例外。Windows 可能显示 SmartScreen 或企业策略提示；请从官方 Release 下载并核对同页 SHA-256。

- 统一主面板、七模块、七个设置页和可达弹窗的字体、间距、悬停与焦点状态，保留原有着色透明玻璃效果和用户透明度设置。
- 改善窄宽时钟和天气排版；「和风天气」字样小于地名；空气质量来源全文移入天气详情悬停提示。项目所有者表示已就这一呈现方式与和风天气单独沟通；此说明不等于宣称公开署名条款本身允许该方式。
- 待办标题和日期分行对齐，保留完成操作的命中区；模型雷达榜单行减弱底框，推荐标签仍可在行详情提示中查看。
- 提高应用内提示在浅色背景上的对比度；保留托盘菜单、双击、通知和 Shell 提示文字，同时阻断依赖包的 WPF 托盘提示开启路径。

### Installer integrity / 安装包校验

- `UniDesk_Setup_2.2.2.exe`
- SHA-256：以 GitHub Release 同页发布的 `SHA256SUMS.txt` 为准
- Authenticode：`NotSigned`
- 源码提交、载荷清单与一方 PE 状态：以同页 `release-manifest.json` 为准

## v2.2.1

This maintenance release combines the post-`v2.2.0` security and reliability repairs with the accepted compact-dashboard correction. The exact `v2.2.1` release has its own version-specific unsigned exception; publication still requires the final asset's source revision, CI, hashes, manifest, Authenticode state, and manual installation matrix to be verified independently.

Distribution notice: the installer and UniDesk first-party binaries are `Authenticode: NotSigned`. Windows may show a SmartScreen or enterprise-policy prompt; download only from the official Release and verify the published SHA-256.

### Changes

- Moved SQLite initialization and query work behind explicit background boundaries, hardened legacy database migration with validated online backup plus atomic publication, and rejected incomplete or unknown schema objects instead of inferring a safe version.
- Strengthened backup restore validation and transaction semantics so malformed module settings or partial persistence cannot be reported as success.
- Disabled QWeather redirects, bounded response bodies, prevented stale city requests from overwriting current state, and serialized cache writes and city changes.
- Removed secrets, coordinates, user content, paths, exception messages, and stack traces from normal-user, elevated-helper, `LocalSystem`, and IPC diagnostics.
- Revalidated service ownership around stop and delete operations, required confirmed service disappearance, and hardened installer／repair log paths against reparse-point, ACL, and hard-link attacks.
- Corrected the collapsed todo baseline and added an optional Model Radar summary above it. The compact dashboard uses a balanced two-column layout with unified typography, normalized display casing, full model／reasoning names, and a single subtle center divider. The summary shows the official overall leader and first official `value` recommendation from the existing enabled snapshot, labels stale／offline data honestly, and never enables Model Radar or starts network activity on its own.

### 中文说明

本维护版本将 `v2.2.0` 发布后的安全与稳定性修复，与已经验收的折叠仪表盘修订合并交付。`v2.2.1` 拥有独立、仅适用于该精确版本的未签名正式版例外；公开前仍须独立核验最终制品的源码提交、CI、哈希、清单、Authenticode 状态和人工安装矩阵。

分发说明：安装包和 UniDesk 一方二进制文件为 `Authenticode: NotSigned`。Windows 可能显示 SmartScreen 或企业策略提示；请仅从官方 Release 下载并核对 SHA-256。

- 将 SQLite 初始化和查询放入明确后台边界，以完成校验的在线备份和原子发布强化旧数据库迁移，并拒绝从不完整或未知 Schema 对象推断安全版本。
- 加强备份恢复的语义校验和事务边界，损坏的模块设置或部分持久化不得报告为成功。
- 禁止 QWeather 重定向并限制响应体，阻止旧城市请求覆盖当前状态，串行化城市切换和缓存写入。
- 从普通用户程序、提权修复工具、`LocalSystem` 服务和 IPC 诊断中清除密钥、坐标、用户内容、路径、异常消息和堆栈。
- 在停止和删除服务前后重新验证归属，必须确认服务真正消失，并防御安装器／修复日志路径中的重解析点、ACL 和硬链接攻击。
- 修正折叠待办的文字基线，并在其上方增加可选模型雷达摘要。收缩仪表盘采用均衡双列布局，统一字体和展示大小写，完整显示模型与推理强度，并仅保留一条低对比度中央竖线。摘要只消费已启用模块的现有快照，显示官方综合榜首和首个官方 `value` 推荐，诚实标注过期／离线数据，且不会自行启用模型雷达或发起网络活动。

### Installer integrity / 安装包校验

- `UniDesk_Setup_2.2.1.exe`
- SHA-256：以 GitHub Release 同页发布的 `SHA256SUMS.txt` 为准
- Authenticode：`NotSigned`
- 源码提交、载荷清单与一方 PE 状态：以同页 `release-manifest.json` 为准

## v2.2.0

This release introduces the Calm Glass adaptive visual system while preserving UniDesk's tinted transparent-glass identity, user-selected color schemes, and white information hierarchy.

Distribution notice: the `v2.2.0` installer and first-party binaries are unsigned under the separately approved version-specific exception. Verify the published SHA-256 before use; Windows SmartScreen or enterprise policy may warn or block installation.

### Changes

- Added the B typography scheme with bundled Inter for Latin text and Source Han Sans SC for Simplified Chinese, plus JetBrains Mono only where fixed-width data is required. The package includes the corresponding OFL license texts.
- Unified all main-panel module title sizes, weights, line heights, icon boxes, optical alignment, and spacing so Hardware Monitor, Shortcuts, Todos, Quick Notes, Quick Text, and Model Radar share one visual hierarchy.
- Preserved the original wallpaper-through tinted glass treatment and restored live color-scheme changes instead of replacing the main panel with opaque light cards.
- Added monitor-aware panel sizing: fresh installs receive a recommended size derived from the current work area, users retain their preferred width and height, and the live window is clamped safely when moved between monitors or DPI work areas. The configurable preference range is 320–520 DIP wide and 560–1040 DIP high.
- Refined the settings window and supporting dialogs with the same Calm Glass typography, controls, focus treatment, and translucent color family while keeping the settings layout distinct from the main panel.
- Rebuilt the Hardware Monitor network row as two centered, stable label/value groups using the shared typography and fixed refresh boxes, retaining alignment across supported panel widths and live RX／TX value changes.
- Aligned todo text and due dates to the visual center of the completion circle while preserving a larger transparent click target; unified body and date typography.
- Replaced the Shortcuts text edit action with a transparent thin-line pencil／check icon button, including localized tooltip and accessibility text.
- Simplified QWeather attribution to a small provider icon and name link, removed the duplicate location-line icon, and retained the full provider explanation in Settings.
- Added regression coverage for theme contracts, dialogs, module geometry, responsive panel sizing, system-theme selection, settings persistence, font packaging, and WPF interactions.

### 中文说明

本版本引入 Calm Glass 自适应视觉系统，同时保留 UniDesk 原有的着色透明毛玻璃、用户色盘切换和白色信息层级。

分发提示：`v2.2.0` 根据单独批准、仅适用于本版本的例外，以未签名正式版发布。安装包和一方二进制文件均为 `Authenticode: NotSigned`；使用前请核对公开 SHA-256，Windows SmartScreen 或企业策略可能警告或阻止安装。

- 采用 B 版字体方案：拉丁文字使用内嵌 Inter，简体中文使用内嵌 Source Han Sans SC，只有固定宽度数据使用 JetBrains Mono；安装包同时分发对应 OFL 许可证。
- 统一主面板全部模块的标题字号、字重、行高、图标容器、光学校准和图文间距，使硬件监视、快捷方式、待办事项、快速便签、快捷文本和模型雷达保持同一视觉层级。
- 保留原有壁纸透出的着色玻璃效果，并恢复色盘选择的即时变化，不再把主面板替换成不透明浅色卡片。
- 新增按显示器工作区自适应的面板尺寸：全新安装按当前分辨率生成推荐宽高，用户手动设置的偏好继续保留，跨显示器或 DPI 工作区移动时只对实际窗口做安全限制。可配置偏好范围为宽 320–520 DIP、高 560–1040 DIP。
- 设置窗口与辅助对话框统一使用 Calm Glass 字体、控件、焦点状态和同色系透明表面，同时保持设置页与主面板的层级区别。
- 将硬件监视网络行重做为两组居中的稳定标签／数值布局，使用统一数字字体和固定刷新区域，在支持的面板宽度及 RX／TX 实时变化下保持对齐。
- 将待办正文和到期时间校准到勾选圆圈的视觉中心，同时保留更大的透明点击热区，并统一正文与日期字号。
- 将快捷方式右上角文字编辑入口替换为透明细线铅笔／对勾图标，并保留本地化提示和无障碍名称。
- 将和风天气署名精简为小尺寸提供方图标与名称链接，移除位置行重复图标，完整服务说明保留在设置页。
- 补充主题契约、对话框、模块几何、自适应面板尺寸、系统主题选择、设置持久化、字体打包和 WPF 交互回归测试。

### Installer integrity / 安装包校验

- `UniDesk_Setup_2.2.0.exe`
- SHA-256：以 GitHub Release 同页发布的 `SHA256SUMS.txt` 为准
- Authenticode：`NotSigned`；公开发布说明必须披露 SmartScreen／企业策略风险

## v2.1.0

This release makes complete hardware monitoring installable without elevating the main app, closes weather and clipboard privacy gaps, and moves the supported runtime to .NET 10 LTS.

Distribution notice: the `v2.1.0` installer and first-party binaries are unsigned. Verify the published SHA-256 before use; Windows SmartScreen or enterprise policy may warn or block installation.

### Changes

- Added an opt-in Model Radar module backed only by ModelDial's fixed public `latest.json` endpoint. It presents the publisher's overall leader and first official `value` recommendation, stable Top 5 views for overall／backend／frontend／knowledge scores, explicit cache and offline states, bounded refresh, cancellation, and fixed attribution links without calling any model or changing model-tool configuration.
- Fresh installations now enable Time & Weather, Hardware Monitor, Todos, and Quick Notes while leaving Shortcuts, Quick Text, and Model Radar disabled. Upgrades preserve every saved module switch and ordering choice.
- Added a default-selected, fully disclosed hardware component that installs the pinned PawnIO driver and a narrowly scoped read-only Windows service while keeping `UniDesk.exe` at normal-user privilege.
- Added a dedicated administrator-only repair helper with argument-safe service registration, stable exit codes, local logs, and a versioned IPC health check. The main app waits for repair completion and then refreshes the component state.
- Added bounded service initialization retry, four parallel named-pipe accept loops, detailed service／driver／protocol diagnostics, and localized repair states.
- Isolated LibreHardwareMonitor's AMD GPU update path after it was observed terminating the hardware service with a native access violation. AMD usage and temperature continue through AMD ADL when supported, Windows GPU Engine remains the usage fallback, and unavailable values are shown as unavailable instead of crashing the service or reporting a false zero.
- Fixed global clipboard search to search DPAPI-decrypted content instead of encrypted database values; repeated searches now cancel older work and database search runs off the UI thread.
- Fresh installs now enable start-with-Windows and automatic weather location by default, while upgrades preserve existing choices. Coordinates are sent only to the configured QWeather HTTPS API for city lookup; manual city remains the fallback, legacy placeholder values are ignored, and Settings provides a direct Windows location-settings shortcut.
- Treats a missing or invalid automatic-location setting as disabled, preventing an implicit Windows location request after incomplete or legacy settings.
- Added a visible QWeather attribution link in both expanded and collapsed weather views, plus public code-signing and bilingual privacy policies for release transparency.
- Restricted user weather hosts to dedicated HTTPS `*.qweatherapi.com` domains, requires Host and Key as a pair, validates changed credentials before saving, and excludes both values from backup and restore.
- Migrated all projects and CI to .NET 10 LTS, upgraded Microsoft packages, pinned the patched SQLite native dependency, and added transitive vulnerability and version-consistency gates.
- Added four-language installer disclosure, a signed-artifact release-readiness script, and zero-warning Release builds.
- Restricted the installer to native Windows x64 so ARM64 emulation cannot accept an incompatible x64 kernel driver. Hardware-component failures now produce a non-fatal diagnostic warning while the base application remains installed, and setup auto-launches the app with the original normal-user token.
- Added a persistent single-selection highlight for the clipboard-history retention limit and redesigned the collapsed panel as a compact single-layer dashboard with focused actions and a dedicated todo status strip.
- Grouped CPU usage, memory usage, CPU temperature, and GPU temperature into a compact unframed central summary. Manual city and automatic location are now mutually exclusive, and the visible city-format hint directs users to enter a city or district rather than only a country name.
- Quoted the executable path stored for the `LocalSystem` hardware service, closing the unquoted-service-path risk in installation, upgrade, and repair flows.
- Added clean-worktree release payload generation and a manual two-stage SignPath workflow that signs first-party EXE and managed-code DLL files before building and signing the installer; every action in the secret-bearing signing workflow is pinned to an immutable commit SHA, and the workflow verifies source revision, versions, signatures, and SHA-256 values without publishing automatically.
- Restricted setup to Windows `10.0.18362` or newer, documented the fresh-install clipboard-history default directly in settings and the privacy policy, bounded backup import size, section counts, and field lengths, and aligned all four compact hardware rows to one label/value typography grid.
- Made the compact dashboard independent of expanded-module ordering and visibility, enabled `PerMonitorV2` DPI awareness, capped transparent windows to the logical Windows work area for `1366×768` at `150%` scaling, and localized QWeather failures without exposing internal Chinese messages in other interface languages.
- The installer now passes its selected language to a fresh first launch; a launch without an installer hint maps the current Windows UI language, while upgrades preserve the saved choice.
- Completed the self-contained distribution notices for .NET／WindowsDesktop Runtime, direct NuGet packages, LibreHardwareMonitor dependencies, QWeather Icons and the PawnIO GPL exception; the full texts are installed under `licenses`.

### 中文说明

分发提示：`v2.1.0` 安装包和一方二进制文件未签名。使用前请核对公开 SHA-256；Windows SmartScreen 或企业策略可能警告或阻止安装。

- 新增默认关闭的「模型雷达」模块，运行时仅访问 ModelDial 固定公开 `latest.json` 接口；展示发布方综合第一、首个官方 `value` 性价比推荐，以及综合／后端／前端／知识 Top 5，并提供明确的缓存、离线、刷新取消和固定署名链接。该模块不调用模型、不进行本地评测，也不修改模型工具配置。
- 全新安装默认启用时间天气、硬件监视、待办事项和快速便签，默认关闭快捷方式、快捷文本和模型雷达；覆盖安装与升级完整保留用户已保存的模块开关和顺序。
- 新增默认勾选且明确披露的完整硬件监控组件：安装固定版本的 PawnIO 驱动和边界收紧的只读 Windows 服务，`UniDesk.exe` 仍以普通用户权限运行。
- 新增独立的管理员权限修复助手，以参数数组安全注册服务，提供稳定退出码、本地日志和版本化 IPC 健康检查；主程序等待修复结束后刷新组件状态，且始终保持普通权限。
- 硬件服务增加有上限的初始化重试、四路并发命名管道接收，以及服务／驱动／协议的细分诊断和本地化修复状态。
- 隔离已在受影响设备上触发硬件服务原生访问冲突的 LibreHardwareMonitor AMD GPU 更新路径；支持的 AMD GPU 继续通过 AMD ADL 读取使用率和温度，并保留 Windows GPU Engine 使用率兜底。无法读取时明确显示不可用，不再让服务崩溃或报告错误的零值。
- 收紧最终稳定性边界：修复助手启动后等待真实终态而不误报取消；快捷方式图标先写临时文件、完整校验后原子发布，并按内容所有权安全清理；备份导入拒绝零次使用的剪贴板记录和空白文本片段分类。
- 未签名正式版门禁会独立核对当前 `HEAD`、包含未跟踪文件的干净工作区、严格布尔清单状态，以及安装包版本资源绑定的载荷清单 SHA-256；调用方不能仅靠伪造 `release-source.json` 获得发布就绪结论。
- 修复全局剪贴板搜索：先解密 DPAPI 内容再匹配；新搜索会取消旧任务，数据库检索不再阻塞 UI 线程。
- 全新安装默认开启开机自启和 Windows 自动定位，覆盖安装与升级保留既有选择；经纬度仅发送到已配置的和风天气 HTTPS API 查询城市，手动城市仍作为兜底，旧版占位值会被忽略，设置页可直接打开 Windows 位置设置。
- 自动定位设置缺失或无效时统一按关闭处理，避免旧数据缺项时隐式请求 Windows 位置权限。
- 展开态和收缩态天气区域均新增可见的和风天气来源链接，并补充公开代码签名政策和双语隐私政策。
- 用户天气 Host 仅允许 HTTPS 的 `*.qweatherapi.com` 专属域名；Host 与 Key 必须成对配置并在保存前验证，备份导出和恢复均排除两者。
- 全部项目和 CI 迁移到 .NET 10 LTS，升级 Microsoft 依赖、钉住已修复的 SQLite 原生包，并增加传递依赖漏洞和版本一致性门禁。
- 增加四语安装披露、签名制品发布就绪检查脚本和零警告 Release 构建。
- 安装器限制为原生 Windows x64，避免 ARM64 模拟环境接受不兼容的 x64 内核驱动；硬件组件失败改为带诊断信息的非致命警告，基础应用仍正常完成安装，并以安装前的原始普通用户令牌自动启动主程序。
- 剪贴板历史最大保存量增加持久单选高亮；收缩面板重做为单层玻璃迷你仪表盘，精简顶部操作，底部状态条专用于下一项待办。
- CPU 使用率、内存使用率、CPU 温度和 GPU 温度集中到紧凑且无独立背景框的中部摘要；手动城市与自动定位双向互斥，并直接显示城市／区县及国外具体城市名的填写提示。
- 安装、覆盖安装和修复流程写入 `LocalSystem` 硬件服务的可执行文件路径时统一保留双引号，消除未加引号服务路径风险。
- 新增干净工作区发布载荷构建和手动两阶段 SignPath 流程：先签全部一方 EXE 和实际承载托管代码的 DLL，再构建并签署安装包；含密钥的签名工作流全部 Action 固定到不可变 commit SHA，流程核验源码提交、版本、签名和 SHA-256，但不会自动公开发布。
- 安装器明确限制为 Windows `10.0.18362` 或更高版本；设置页与隐私政策直接披露全新安装默认开启剪贴板历史；备份导入增加文件大小、分区条数和字段长度上限；收缩态四行硬件指标统一为同一套标签／数值排版。
- 收缩态固定使用专用迷你仪表盘，不受展开态模块排序和启用状态影响；启用 `PerMonitorV2` DPI 感知，透明主窗口和设置窗口会按 Windows 逻辑工作区限制高度，覆盖 `1366×768`、`150%` 缩放；非中文界面不再直接显示和风天气客户端的内部中文错误。
- 安装器把用户选择的界面语言传给全新首次启动；没有安装器提示时按当前 Windows UI 语言映射，覆盖安装继续保留用户已保存语言。
- 补齐自包含分发所需的 .NET／WindowsDesktop Runtime、直接 NuGet 依赖、LibreHardwareMonitor 传递依赖、QWeather Icons 和 PawnIO GPL 例外许可文本，并统一安装到 `licenses` 目录。

### Installer integrity / 安装包校验

- `UniDesk_Setup_2.1.0.exe`
- SHA-256：以 GitHub Release 同页发布的 `SHA256SUMS.txt` 为准
- Authenticode：`NotSigned`；公开发布说明必须披露 SmartScreen／企业策略风险

## v2.0.0

This major release summarizes the net changes since v1.4.2: the Glass 2.0 interface, global search and theme controls, stronger hardware monitoring, safer local data, and a modularized architecture.

### Changes

- Redesigned the main panel and seven-page Settings center with the shared Glass 2.0 visual system.
- Added global search across Quick Notes, Todos, clipboard history, snippets, and shortcuts.
- Added follow-system light/dark mode with separate color-scheme choices for each system appearance.
- Added configurable global hotkeys that can be recorded, restored to default, or fully disabled, with conflict rollback that preserves the previous working shortcut.
- Strengthened Hardware Monitor compatibility with Windows GPU Engine fallback, device-scoped multi-GPU selection, shared LibreHardwareMonitor snapshots, invalid-value filtering, retry backoff, source and availability tooltips, and sanitized diagnostic export.
- Centered the Hardware Monitor RX and TX label-value groups for a more balanced network layout.
- Added privacy-safe v5 backups with semantic validation, import preview, and transactional restore behavior.
- Protected the weather API key and clipboard history with Windows DPAPI, including automatic migration of existing plaintext values.
- Removed the insecure IP-location fallback and retained only secure location providers.
- Improved runtime reliability with background system-metric sampling, single-instance activation, fatal-exception coordination, settings and database persistence safeguards, and seven-day log retention.
- Added confirmation before deleting Todos.
- Renamed the Quick Note editor's primary action from Close to Done.
- Modularized the six dashboard modules and hardware readers into focused services, view models, and WPF controls, backed by expanded automated tests and Windows CI.
- Excluded debug symbol files from the installer.

### 中文说明

- 将主面板和七页设置中心升级为统一的 Glass 2.0 毛玻璃视觉系统。
- 新增全局搜索，可统一检索便签、待办、剪贴板历史、快捷文本和快捷方式。
- 新增跟随 Windows 深浅色模式，并可分别设置浅色与深色主题配色。
- 全局热键支持自定义、恢复默认和完全禁用；发生热键冲突时保留原有可用设置。
- 强化硬件监视兼容性：新增 Windows GPU Engine 使用率兜底，改进 AMD、NVIDIA、Intel 及多显卡环境的数据选择，避免不同物理显卡的数据被错误组合，并增加异常值过滤、失败退避、数据来源提示和脱敏硬件诊断导出。
- 调整硬件监视网络区域布局，使接收 RX 与发送 TX 的标签和数值组分别居中显示。
- 新增隐私安全的 v5 备份、导入语义校验、导入预览和事务化恢复；导入失败时不会留下部分数据。
- 使用 Windows DPAPI 加密天气 API Key 和剪贴板历史，并自动迁移已有明文数据。
- 移除不安全的 IP 定位兜底，仅保留安全定位方式。
- 改进后台硬件采样、单实例启动、致命异常处理、设置与数据库持久化保护和 7 天日志管理。
- 待办删除操作新增确认提示。
- 便签编辑器主操作由「关闭」调整为「完成」。
- 将六个主界面模块和硬件读取器拆分为独立 Service、ViewModel 与 WPF 控件，并补充自动化测试与 Windows CI。
- 安装包不再包含调试符号文件。

### Installer integrity / 安装包校验

- `UniDesk_Setup_2.0.0.exe`
- SHA-256: `8CAC14F98705012FB50DF590B9CE829038BAAEA9D820C5C9042AC3E2C018A202`

## v1.4.2

This patch release improves clipboard copy reliability, hardware monitor compatibility, and panel height settings after v1.4.1.

### Changes

- Reworked Quick Text clipboard writes to use a Win32 clipboard writer with async retry, reducing false copy failures and UI stalls when the system clipboard is temporarily busy.
- Kept Quick Text copy success independent from history refresh and usage-count updates, so post-copy bookkeeping failures no longer report as copy failures.
- Expanded the panel height limit from `920px` to `1040px`.
- Refactored CPU temperature selection into multiple providers: LibreHardwareMonitor CPU sensors, LibreHardwareMonitor motherboard fallback sensors, and a low-priority Windows ACPI Thermal Zone fallback.
- Improved CPU temperature sensor matching for Intel `CPU IA / IA Cores` and AMD `Die` naming, while excluding non-CPU sources such as PCH, VRM, chipset, GPU, and memory temperatures.
- Added release-build hardware diagnostics for CPU temperature source selection, including CPU name, process privilege, sensor candidates, and final selected source.
- Updated application, installer, and README version references to `1.4.2`.

### 中文说明

- 重做快捷文本复制写入逻辑，改用 Win32 剪贴板写入与异步重试，降低系统剪贴板短暂占用时的复制失败和界面卡顿。
- 将快捷文本复制成功与历史刷新、使用次数更新解耦，复制后的附属更新失败不会再误报为复制失败。
- 将面板高度上限从 `920px` 调整为 `1040px`。
- 将 CPU 温度选择改为多来源：LibreHardwareMonitor CPU 传感器、LibreHardwareMonitor 主板兜底传感器、低优先级 Windows ACPI Thermal Zone 兜底。
- 增强 Intel `CPU IA / IA Cores` 和 AMD `Die` 等温度传感器命名匹配，并排除 PCH、VRM、芯片组、GPU、内存等非 CPU 温度来源。
- 新增 Release 构建下的 CPU 温度诊断日志，记录 CPU 名称、进程权限、候选传感器和最终选择来源。
- 将应用、安装包和 README 版本引用更新为 `1.4.2`。

## v1.4.1

This release adds multilingual UI support, update checking, and hardware monitor compatibility improvements after v1.3.7.

### Changes

- Added UI language switching for Simplified Chinese, English, Japanese, and Spanish, using direct language option buttons in Settings.
- Added GitHub release update checking with a browser redirect fallback when the GitHub API is unavailable or rate-limited.
- Improved CPU temperature fallback detection for AMD Ryzen systems, including Ryzen 9000 series sensor naming.
- Improved memory and GPU metric fallback handling when the primary hardware sensor source is unavailable.
- Updated application, installer, and README version references to `1.4.1`.

### 中文说明

- 新增界面语言切换，支持简体中文、English、日本語、Español，并在设置页改为直接点击语言选项。
- 新增 GitHub Release 检查更新，在 GitHub API 不可用或触发限流时使用网页跳转兜底。
- 改进 AMD Ryzen 平台 CPU 温度兜底识别，覆盖 Ryzen 9000 系列传感器命名。
- 改进内存和 GPU 指标兜底逻辑，降低主传感器源不可用时数据显示失败的概率。
- 将应用、安装包和 README 版本引用更新为 `1.4.1`。

## v1.3.7

This patch release fixes the remaining shortcut ordering interaction issues found after v1.3.6.

### Changes

- Renamed shortcut context menu actions from "Move up" and "Move down" to "Move forward" and "Move backward" to match the grid ordering behavior.
- Reworked shortcut edit-mode drag sorting to use direct pointer hit testing instead of WPF native drag-and-drop events, so icon reordering responds reliably.
- Fixed shortcut item hit testing so the edit-mode drag handlers receive mouse input from the whole shortcut tile.
- Updated application, installer, and README version references to `1.3.7`.

### 中文说明

- 将快捷方式右键菜单中的「上移」「下移」调整为「前移」「后移」，更符合三列网格中的实际排序行为。
- 重做快捷方式编辑模式拖拽排序，改为直接鼠标命中检测，不再依赖 WPF 原生拖放事件，提升拖动排序可靠性。
- 修复快捷方式格子的鼠标命中区域，让编辑模式拖拽处理器能接收到整个快捷方式格子的鼠标输入。
- 将应用、安装包和 README 版本引用更新为 `1.3.7`。

## v1.3.6

This patch release fixes shortcut ordering regressions found after v1.3.5.

### Changes

- Fixed the shortcut context menu ordering actions so right-click "Move up", "Move down", "Move to first", and "Move to last" work outside edit mode.
- Fixed shortcut edit mode dragging so icon reordering is not intercepted by the shortcut module scroll panning behavior.
- Updated application, installer, and README version references to `1.3.6`.

### 中文说明

- 修复快捷方式右键菜单排序操作，正常模式下「上移」「下移」「移到最前」「移到最后」可以生效。
- 修复快捷方式编辑模式拖拽排序，避免图标拖动被快捷方式模块滚动拖拽逻辑拦截。
- 将应用、安装包和 README 版本引用更新为 `1.3.6`。

## v1.3.5

This patch release improves hardware monitor compatibility across CPU, memory, GPU, and network metrics.

### Changes

- Improved CPU temperature reading with LibreHardwareMonitor fallback for Intel and AMD processors.
- Added Intel-friendly CPU temperature sensor selection for CPU Package, Package, Core Max, Core Average, CPU Core, and Core #n sensors.
- Added CPU usage fallback selection from LibreHardwareMonitor load sensors when Windows performance counters are unavailable.
- Improved GPU usage and temperature selection for NVIDIA, AMD, and Intel GPUs.
- Added safer filtering for invalid sensor values such as null, NaN, Infinity, invalid percentages, and abnormal temperatures.
- Improved memory metric validation and Debug-only diagnostic logs for hardware sensors.
- Updated application, installer, and README version references to `1.3.5`.

### 中文说明

- 改进 CPU 温度读取，增加 LibreHardwareMonitor 兜底，兼容 Intel 和 AMD 处理器。
- 增强 Intel CPU 温度传感器匹配，支持 CPU Package、Package、Core Max、Core Average、CPU Core 和 Core #n。
- 当 Windows 性能计数器不可用时，增加 CPU 使用率传感器兜底选择。
- 改进 NVIDIA、AMD、Intel GPU 的使用率和温度选择策略。
- 统一过滤 null、NaN、Infinity、异常百分比和异常温度。
- 改进内存指标校验，并增加 Debug 模式硬件传感器诊断日志。
- 将应用、安装包和 README 版本引用更新为 `1.3.5`。

## v1.3.4

This patch release focuses on visual polish for the main panel.

### Changes

- Further reduced the empty bottom area in the Hardware Monitor module.
- Kept hardware monitor content auto-sized while relying on the main panel scroll area when the overall panel is short.
- Updated application, installer, and README version references to `1.3.4`.

### 中文说明

- 进一步减少「硬件监视」模块底部留白。
- 保持硬件监视内容自适应高度，整体面板高度不足时继续由主面板滚动承接。
- 将应用、安装包和 README 版本引用更新为 `1.3.4`。

## v1.3.3

This release prepares the current main branch for a new public installer after the v1.3.2 release.

### Changes

- Expanded data backup and restore to include settings, module configuration, and shortcuts.
- Preserved compatibility with older todo-only backup files.
- Removed optional `secrets.json` packaging from the project and installer output.
- Improved settings persistence during app exit.
- Improved cleanup of network resources used by location lookup.
- Polished the hardware monitor layout by removing unnecessary empty space.
- Polished shortcut item alignment so icons and labels stay visually centered.
- Updated application, installer, and README version references to `1.3.3`.

### 中文说明

- 扩展数据备份与还原范围，新增设置、模块配置和快捷方式。
- 保持对旧版仅待办备份文件的兼容。
- 移除项目和安装包中可选打包 `secrets.json` 的规则。
- 改进应用退出时的设置保存可靠性。
- 改进定位服务使用的网络资源释放。
- 优化硬件监视模块布局，减少不必要留白。
- 优化快捷方式图标和名称对齐，让列表视觉更整齐。
- 将应用、安装包和 README 版本引用更新为 `1.3.3`。

## v1.3.2

This release updates UniDesk into a more complete desktop sidebar tool.

### Changes

- Added module management with show/hide controls and module ordering.
- Added shortcut drag-to-add support and shortcut ordering.
- Added Quick Notes with multiple notes, auto save, pinning, copy, delete, backup, and restore support.
- Added Quick Text with clipboard history, text snippets, one-click copy, sensitive content filtering, backup, and restore support.
- Improved the main panel layout so hardware monitoring and network speed remain readable as modules grow.
- Improved GPU temperature reading with AMD ADL, NVIDIA NVML, and LibreHardwareMonitor fallback support.
- Improved personalization settings including panel height, font size, and custom display title.
- Updated README screenshots and project description for the current public release.

### 中文说明

- 新增模块管理，支持模块显示 / 隐藏和排序。
- 新增快捷方式拖拽添加和快捷方式排序。
- 新增快速便签，支持多条便签、自动保存、置顶、复制、删除、备份和还原。
- 新增快捷文本，支持剪贴板历史、常用短语、一键复制、敏感内容过滤、备份和还原。
- 优化主面板布局，模块增多时硬件监视和网速仍能完整显示。
- 优化 GPU 温度读取，支持 AMD ADL、NVIDIA NVML 和 LibreHardwareMonitor 兜底读取。
- 优化个性化设置，支持面板高度、字体大小和自定义显示标题。
- 更新 README 宣传图和项目介绍，使其匹配当前正式版本。

## v1.1.1

This release focuses on presentation and polish for the public GitHub release.

### Changes

- Updated the README main screenshot to show the integrated network speed monitor.
- Fixed the left-side module title icons for Hardware Monitor, Quick Shortcuts, and Todo List.
- The module title icons now follow the current theme text color instead of reverting to the old blue image assets.
- Removed unused legacy blue module icon assets from the package.
- Updated installer and documentation references to `UniDesk_Setup_1.1.1.exe`.

### 中文说明

- 更新 GitHub 首页主界面截图，现在能看到实时网速监测。
- 修复「硬件监视」「快捷方式」「待办事项」左侧小图标颜色。
- 三个模块图标现在会跟随当前主题文字颜色，不再固定为旧的蓝色图标。
- 移除了不再使用的旧蓝色图标资源。
- 安装包和文档版本更新为 `1.1.1`。

## v1.1.0

### Highlights

- Renamed the desktop widget project to UniDesk.
- Integrated the hardware monitor into the main panel.
- Added CPU, memory, GPU, temperature, and network speed display.
- Kept the hardware monitor under the same theme, transparency, and panel width settings as other modules.
- Preserved local user data by migrating compatible legacy data into the UniDesk data directory.
