# ViVe Manager（Beta）

[English](README.md) | 简体中文

使用 WinUI 3 管理本机 Windows Feature Store 的桌面工具，基于 [ViVe](https://github.com/thebookisclosed/ViVe)。可扫描本机 Runtime/Boot 配置，查询数字功能 ID，并记录启用、禁用、恢复默认及撤销操作；不提供远程 ID 字典。


## 第一次使用：先查询，不修改 Windows

1. 在受支持的 Windows 版本上使用对应 x64/ARM64 构建，并核对软件包来源及签名。源码构建按下文执行；未签名包不等于 Microsoft Store 正式版。
2. 打开功能管理页，保持基础模式，点击扫描。查看 Feature ID、Runtime/Boot 存储及配置状态；只按与本机 Windows 构建号匹配的已知 ID 搜索。未查到某个 ID 不等于该功能被禁用。
3. 通过历史记录查看已记录的操作。首次检查不要使用启用、禁用或重置，这些会写入设置。
4. 真正需要更改时，使用经过授权的测试虚拟机或已验证备份，逐项确认 ID、目标状态与优先级，并复查本机状态。Windows 可能需重启，本应用不会替你自动重启。

**排查：** 扫描失败或无结果可能来自权限、系统构建和本机存储差异，不代表 Windows 没有任何功能。不要随机使用网上流传的 Feature ID 做测试。

## 功能与适用范围

- Windows 10 2004（19041）及更新版本，仅 x64 / ARM64。
- 标题栏切换基础、高级模式：基础模式使用 User 优先级与零 variant/payload；高级模式可设置存储区、优先级、变量、批量操作。
- 正常权限运行 WinUI 应用，写入委托一次性提权 broker。变更可能造成系统不稳定或不能正常启动；请先备份或在虚拟机测试，程序不会自动重启。
- 内置英语与简体中文，可导入经过验证的 JSON 语言包。
- 无遥测、后端、自动更新或主动联网；历史和语言包存储于本机。
- 功能 ID 因 Windows build 而异，本地扫描不是全部 Windows 隐藏功能目录。

## 构建与验证

需要 Windows、.NET SDK 10.0.301 及包含 `makeappx.exe` 的 Windows SDK。

```powershell
dotnet restore ViVeManager.slnx
dotnet test ViVeManager.slnx
dotnet build src/ViVeManager.App -c Release -p:Platform=x64 -r win-x64
dotnet build src/ViVeManager.App -c Release -p:Platform=ARM64 -r win-arm64
pwsh -NoProfile -File eng/Build-Packages.ps1 -Unsigned
```

产物位于 `artifacts/direct/` 和 `artifacts/store/`，包括直接分发目录与未签名 MSIX/MSIXBundle。完整验证见 `eng/Verify.ps1`，可在提权 PowerShell 添加 `-RequireWack`，用 `-WackPackagePath` 指定最终签名包。微软商店发布仍需发行方完成 [提交清单](store/submission-checklist.md)，包括受限 `allowElevation` 能力批准、身份、隐私和认证；本地构建不代表商店已批准。

## 许可证

本仓库原始代码使用 AGPL-3.0-only；集成的 ViVe 保留 GPL-3.0-or-later。详见 [LICENSE](LICENSE) 和 [第三方声明](THIRD_PARTY_NOTICES.md)。完整英文说明见 [README.md](README.md)。
