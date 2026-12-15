# UniDesk 2.2.5 正式发布测试矩阵

本表只适用于 `v2.2.5`。项目所有者于 2026-12-15 审阅并测试本地未签名候选（含原生磨砂毛玻璃、模型雷达 v3 双榜与排版修订及全面审查修复），明确要求发布 GitHub 并更新说明；[签名政策](../CODE_SIGNING_POLICY.md)记录本版本独立 unsigned 授权。本地候选实测结果不等于随后从精确公开提交重建的正式安装包人工验收。

## 本地候选证据

- 全面审查后最终本地候选安装包：116,265,984 bytes（`110.88 MB`），SHA-256 `fa8a964cf3ecf891c026c38f148eba43f76f716043dcb5770147a0bf8058d19b`，`Authenticode: NotSigned`。
- 候选阶段完整自动测试：1,090 通过、0 失败、0 跳过（含 `> 20 KB` 大载荷 20 次串行 + 12 次并发硬件服务命名管道回归测试、和风天气辅助接口异常降级测试、Windows 11 DWM 毛玻璃往返测试与四语多 DPI 雷达布局测试）。该结果属于对应候选源码，正式包仍须基于干净提交重新通过全部门禁。
- Windows 11 Build `26300` 本机屏幕像素采样实测验证：`DWMWA_WINDOW_CORNER_PREFERENCE (DWMWCP_ROUND)` + `DWMWA_COLOR_NONE` + `ACCENT_ENABLE_BLURBEHIND (AccentFlags = 0, GradientColor = 0)` 保持逐像素半透明透光、高斯模糊与硬件圆角零泄漏，且托盘 `Hide() / Show()` 往返后持久生效。

## 正式制品身份与门禁

正式发布必须从精确、干净的公开 `main` 提交重建。最终提交、安装包大小及 SHA-256 以同一 GitHub Release 的 `release-manifest.json` 和 `SHA256SUMS.txt` 为准；本地候选哈希不能用作正式包哈希。

| ID | 要求 | 记录规则 |
| --- | --- | --- |
| AU-01 | SDK `10.0.303`（`rollForward: latestPatch`）、`win-x64` 锁定还原、版本一致性、依赖漏洞检查 | 发布前对最终公开提交执行，实际结果见同页 Release |
| AU-02 | 零警告／零错误 Release 构建；`dotnet test UniDesk.sln -c Release --no-build` | 发布前对最终公开提交执行，实际测试计数见同页 Release |
| AU-03 | 精确公开 `main` 提交的 GitHub CI 成功 | 发布前确认成功，提交与 CI 链接见同页 Release |
| RS-01 | 干净源码、schema 3 来源清单、载荷目录与全部文件哈希 | 发布前校验正式载荷，来源清单指纹见 `release-manifest.json` |
| RS-02 | `Test-UnsignedReleaseReadiness.ps1`：安装器及全部一方 PE 为 `NotSigned`；PawnIO 固定哈希与上游 `Valid` 签名 | 发布前对正式制品执行，签名状态与校验结果见同页 Release |
| RS-03 | Release 安装包、`release-manifest.json`、`SHA256SUMS.txt` 下载后大小与 SHA-256 一致 | 资产上传后复核，最终大小与哈希见同页 Release |

Windows 可能显示 SmartScreen 或企业策略提示；公开下载说明必须保留 `Authenticode: NotSigned` 声明。

## 最终安装包的手动场景

| ID | 场景 | 状态 |
| --- | --- | --- |
| U01 | 全新安装、从 v2.2.4 覆盖升级，设置及用户数据保留 | 未验证；本地候选测试不等于最终正式包人工验收 |
| U02 | 硬件服务覆盖升级与重启、大载荷管道持续采样无 WMI 降级告警 | 未验证；自动化 32 次大载荷并发测试不等于人工实机安装验收 |
| U03 | Windows 11 磨砂毛玻璃开关实时切换、透明度联动及 Windows 10 物理机优雅降级 | 未验证；本机仅验证 Win11 Build 26300，物理 Win10 未实测 |
| U04 | 模型雷达 v3 编程／执行双榜切换、ETag 304 刷新、离线缓存与四语展示 | 未验证；自动化测试与夹具不等于人工验收 |
| U05 | 托盘隐藏休眠与锁屏休眠唤醒、剪贴板监听开关、多屏／物理 DPI 切换 | 未验证 |
| U06 | 卸载与用户数据保留选项 | 未验证 |

发布记录应补充最终自动化证据，并保留所有未运行手动场景的真实状态，不将候选测试、CI 或夹具结果表述为最终正式包的人工验收。
