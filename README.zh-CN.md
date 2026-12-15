# UniDesk

UniDesk 是一个轻量、个性化、清爽好用的 Windows 桌面侧边栏工具，把时间天气、硬件监视、模型雷达、快捷方式、待办事项、快速便签和快捷文本整合进一个顺手的桌面工作台。

<p align="center">
  <a href="README.md">简体中文</a> ·
  <a href="README.en-US.md">English</a> ·
  <a href="README.ja-JP.md">日本語</a> ·
  <a href="README.es-ES.md">Español</a>
</p>

![UniDesk 产品展示图](images/unidesk-hero.png)

## ✨ 主要特性

### 时间天气

- 显示当前时间、日期和农历信息。
- 显示天气、温度、空气质量、湿度和城市信息。
- 内置桌面日历，方便快速查看公历和农历日期。

### 硬件监视

- 实时查看 CPU、内存、GPU 使用率。
- 显示 CPU / GPU 温度。
- 显示整机网络上传 / 下载速度。
- GPU 温度会尽量从可用驱动和硬件监视来源读取；无法读取时会安全显示为 `--`。

### 快捷方式

- 支持添加常用应用、文件和文件夹。
- 支持从桌面或资源管理器拖拽添加。
- 支持快捷方式自由排序。
- 支持自定义主面板快捷方式显示数量。

### 待办事项

- 支持新增、编辑、完成和删除待办。
- 支持任务时间和优先级显示。
- 数据本地保存，适合日常事项记录。

### 快速便签

- 支持多条便签。
- 支持自动保存、置顶、复制和删除。
- 适合临时记录灵感、草稿、会议记录和备忘内容。

### 快捷文本

- 支持剪贴板历史。
- 支持常用短语。
- 支持一键复制。
- 支持敏感内容过滤，尽量避免保存验证码、密码、Token、Cookie 等敏感文本。

### 模型雷达

- 展示「综合最高」及综合、知识、后端、审美、前端、维护六类 Top 5。每类从完整数据中选出每模型最高分档位，再取前五；六个分类单行显示。
- 数据来自 [ModelDial Radar](https://modeldial.com/zh-CN/radar) 公开评测（[CC BY 4.0](https://modeldial.com/data-license)）；UniDesk 不重新计算评分或费用。v3 权重、选档与同分排名遵循发布方规则，并显示耗时、费用、评测来源、新测标记和官方详情／分类榜单链接。
- 模块默认关闭，关闭时不发起网络请求。UniDesk 运行且模块启用期间，优先读取本地缓存，每 6 小时最多自动检查一次，并只通过固定接口 `https://modeldial.com/data/overview.json` 刷新；也可随时手动刷新。
- 这是只读决策参考，不调用模型、不执行本地评测，也不修改模型工具配置。公开评测不代表合作或背书，实际表现可能因账号、路由和端点而异。

### 模块管理

- 支持模块显示 / 隐藏。
- 支持模块自由排序。
- 可以按自己的使用习惯组合桌面面板。

### 个性化设置

- 支持主题配色、窗口透明度、面板宽度、面板高度和字体大小调节。
- 支持自定义顶部显示名称。
- 支持置顶、锁定、收起、开机自启和快捷方式数量设置。
- 支持恢复默认布局和恢复默认设置。

### 数据备份与还原

- 支持本地数据备份。
- 支持待办事项、快速便签、剪贴板历史和常用短语还原。
- 方便重装系统或迁移电脑后恢复常用数据。

## 🖼️ 界面预览

### 收缩仪表盘

收缩后仍保留时间、天气、硬件状态和下一项待办，适合长时间常驻桌面。

![UniDesk 收缩仪表盘](images/unidesk-compact-dashboard.png)

### 核心功能

![UniDesk 核心功能概览](images/unidesk-features.png)

### 模型雷达

综合最高卡与六类 Top 5 保留模型、推理档位和得分。模块管理可分别选择展开／收起时显示的时间天气、硬件、模型雷达和待办，收起高度随可见内容调整。

![UniDesk 模型雷达展示](images/unidesk-model-radar.png)

展示图使用 2026 年 8 月 30 日公开批次；应用内结果会随 ModelDial Radar 数据更新。

### 个性化设置

![UniDesk 个性化设置展示](images/unidesk-customization.png)

## 🚀 适合谁使用

UniDesk 适合希望桌面保持清爽，但又想快速查看信息、打开常用工具、记录待办和便签的 Windows 用户。

适合场景：

- 日常办公
- 个人效率管理
- 桌面快捷启动
- 系统状态查看
- 轻量待办与便签记录
- 常用文本快速复制

## 📦 安装与使用

`v2.2.5` 正式安装包的官方分发入口是 [v2.2.5 GitHub Release](https://github.com/SuperDaddyV/UniDesk/releases/tag/v2.2.5)。该版本采用仅适用于此精确版本的未签名正式发布例外；安装包为 `Authenticode: NotSigned`，Windows 可能显示 SmartScreen 或企业策略提示。请从官方 Release 下载并核对 SHA-256。安装包文件名为：

```powershell
UniDesk_Setup_2.2.5.exe
```

建议安装或升级前先退出正在运行的 UniDesk。

请直接双击安装包并在 Windows 提示时确认 UAC；标准用户需要输入管理员凭据，无需右键选择「以管理员身份运行」。主程序可以安装到 D／E 等任意本地磁盘的安全目录，覆盖安装会默认沿用上次位置；硬件服务、修复工具和卸载组件仍固定安装到 Windows 的 `Common Program Files\UniDesk` 受保护目录。安装器不接受网络路径、磁盘根目录、重解析路径或无法确认属于 UniDesk 的非空目录。

安装器默认勾选桌面快捷方式和「完整硬件监控组件」，并明确说明它会安装共享的 PawnIO 驱动和以 `LocalSystem` 运行的只读 Windows 服务；`UniDesk.exe` 本身始终保持普通用户权限。安装完成页默认勾选启动 UniDesk，并以安装前的普通用户身份自动启动。没有既有硬件组件时，取消勾选会跳过安装；覆盖升级时仍保留并维护已确认归属 UniDesk 的硬件组件。组件不可用不会影响天气、便签、快捷方式等基础功能，但 CPU 温度等底层指标可能不可用，可稍后在设置中导出诊断并重试修复。

系统要求：

- 仍在 Microsoft 支持周期内的 Windows 11 x64
- Windows 10 Enterprise／IoT Enterprise LTSC 2021 或更新版本 x64

项目保留 Windows 10 1903 API 兼容基线；LTSC 2019 低于该基线，已停止支持的普通 Windows 10 版本也不属于正式支持范围。

## 🛠️ 本地构建

环境要求：

- .NET 10 SDK
- 受支持的 Windows 11 或 Windows 10 LTSC 开发环境
- Visual Studio 2022、JetBrains Rider，或其他支持 .NET / WPF 的开发环境
- Inno Setup 6，仅制作安装包时需要

构建并运行：

```powershell
git clone https://github.com/SuperDaddyV/UniDesk.git
cd UniDesk

dotnet restore UniDesk.sln
dotnet build UniDesk.sln -c Release
dotnet run --project UniDesk\UniDesk.csproj
```

从干净工作区构建本地未签名候选包：

```powershell
.\scripts\Build-Release.ps1 -Version 2.2.5
```

脚本会将主程序、硬件服务和修复工具发布到全新的版本目录，再从这些确定输入编译安装包。干净工作区生成的未签名 `v2.2.5` 制品必须通过 `Test-UnsignedReleaseReadiness.ps1`，完成适用人工矩阵并由项目所有者最终批准后才能公开；SignPath 签名工作流继续保留给未来签名版本，且不会自动创建 GitHub Release。

## 🧰 技术栈

| 技术 | 用途 |
| --- | --- |
| .NET 10 LTS | 应用运行框架 |
| WPF | Windows 桌面界面 |
| SQLite | 本地数据存储 |
| CommunityToolkit.Mvvm | 界面与数据绑定辅助 |
| LibreHardwareMonitorLib | 硬件信息读取 |
| Hardcodet.NotifyIcon.Wpf | 系统托盘 |
| Inno Setup | Windows 安装包 |

## 🔐 数据与隐私

UniDesk 优先使用本地存储，用户数据保存在本机。当前主要数据包括设置、快捷方式、待办事项、快速便签、快捷文本和图标缓存等。

剪贴板历史功能带有敏感内容过滤，用于尽量避免保存验证码、密码、Token、Cookie 等敏感文本。该过滤用于降低误存风险，但不应被视为绝对安全保证；如果处理高敏感内容，建议关闭剪贴板历史或及时清理记录。

## Code signing policy

公开发布包遵循[代码签名政策](CODE_SIGNING_POLICY.md)和[隐私政策](PRIVACY.md)。`v2.2.5` 采用单独批准、仅适用于该精确版本的未签名正式版例外：必须来自精确公开提交，通过人工、完整载荷和 SHA-256 校验，并清晰标注 `Authenticode: NotSigned` 及 Windows 可能显示的 SmartScreen／企业策略提示。

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

## 🆕 更新亮点

当前版本已补充以下能力：

- 底层轻量化与休眠减负：托盘隐藏与锁屏自动暂停轮询、硬件服务 15 秒空闲休眠及大载荷零截断管道、移除 32.3 MB 嵌入中文字体（安装包瘦身至约 111 MB）。
- 模型雷达升级 ModelDial v3 编程／执行双榜切换、`ETag / 304` 零下载刷新、紧凑本地缓存、新测徽标后置对齐与单行底栏。
- 新增 Windows 11 原生 DWM 圆角磨砂毛玻璃（可在外观设置实时开关）、对角光学高光描边、半透明细胶囊滚动条、等宽数字排版与硬件 `2px` 极细负载条。
- 全面升级高频交互：全局搜索方向键导航与精确高亮、待办回车速记与逾期警示、非模态快速便签、快捷文本悬停操作、快捷方式网址导入以及主面板边缘磁吸与侧边调宽。
- 本版最终安装包的手动安装／升级／卸载、多屏及提权场景未验证，详见[发布测试矩阵](docs/release-test-matrix-2.2.5.md)。
- 模块管理支持显示 / 隐藏和排序。
- 新增快捷方式拖拽添加与自由排序。
- 新增快速便签：支持多条便签、自动保存、置顶和复制。
- 新增快捷文本：支持剪贴板历史、常用短语和敏感内容过滤。
- 优化硬件监视布局，完整显示 CPU、内存、GPU、温度和 RX / TX 网速。
- 优化 GPU 温度读取，尽量兼容更多硬件与驱动环境。
- 优化个性化设置和主面板滚动体验。

## 📌 后续计划

- 更多主题预设。
- 更完善的硬件详情展示。
- 更灵活的模块扩展能力。
- 更好的安装与更新体验。

## 🙏 致谢

UniDesk 基于 [Happyeveryweek/LumiDesk](https://github.com/Happyeveryweek/LumiDesk) 开发。感谢原作者提供的创意、基础代码和桌面小工具体验。

## 📄 License

本项目遵循仓库中的 [MIT License](LICENSE)。自包含安装包实际分发的第三方依赖、许可文本和来源见 [Third-party notices](THIRD-PARTY-NOTICES.md)。
