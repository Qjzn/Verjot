<div align="center">

<img src="Assets/brand-logo-square.png" width="120" alt="岛记 logo">

# 岛记 Verjot

### 屏幕顶部一条会变形的窄条

**通知 · 剪贴板 · 速记 · 会议录音 · 下载进度**，收进一条 200×36 的常驻条里，不用打开任何窗口。

**简体中文 · 基于开源项目 [Atoll](https://github.com/Fuwni/dynamic-island-windows)（MIT）**

</div>

---

## 它能做什么

| 能力 | 一句话 |
|---|---|
| **通知** | 系统通知 + 微信/企业微信的"任务栏闪烁"，全部汇到一条窄条上；显示**真实应用图标**；未读角标、按应用筛选、一键已读，点一条直达那个会话 |
| **剪贴板** | 文本 / 截图 / 链接 / 文件四类都收，最多 50 条；点一下自动写回剪贴板并 `Ctrl+V` 粘回光标处；密码管理器标记的内容不入库 |
| **速记** | 置顶无边框便签，Markdown、贴图自动缩放、多标签悬停展开、500ms 自动保存 + 版本冲突保护 |
| **会议录音** | 麦克风 + 电脑声音**双轨**录制，结束自动混成 192kbps MP3 归档，可打时间戳书签；列表显示**名称 + 时间 + 时长**，右键改名 |
| **下载 / 长任务** | 下载进度显示在岛上（Chrome/Edge/Firefox/Opera），解压转码等长任务按百分比跟踪，完成一键定位文件 |
| **外观** | 19 套内置主题（液态玻璃 / 半透明 / 磨砂 / 四季 / 霓虹…），主题可**一行文本分享**；38 个手绘角色住在胶囊里，眼睛跟着鼠标转 |
| **不打扰** | 全屏/游戏自动隐藏；鼠标快速掠过自动让位；打字时通知排队，停手才出现；空闲自动收成一条细线 |

## 安装

**方式一：安装包（推荐）** — 下载 [Releases](https://github.com/Qjzn/dynamic-island-windows/releases/latest) 里的 `Daoji-x.x.x-setup.exe`，双击安装。每用户安装、免管理员、可选开机自启（默认开启）。

**方式二：便携版** — 下载 `Verjot-x.x.x-portable.zip`，解压后双击 `Verjot.exe`。

两种方式都不需要单独安装 .NET 运行时（自带）。

> 首次运行 Windows 会弹蓝色的"已保护你的电脑"——因为没做代码签名，点「更多信息 → 仍要运行」。

## 装完之后

装完即用，默认值已按"顺手"调好（半透明深色主题、轻量图形、开机自启、快捷键只绑两个）。只有三处系统开关需要你自己确认：

1. **通知访问权限**：首次读取通知时 Windows 会弹窗，请点「允许」——拒绝就收不到系统通知（岛里会提示并给一键跳转）
2. **微信 / 企业微信的消息内容**：在各自设置里打开「通知显示消息详情」，否则只有"有新消息"没有正文
3. **会议录音**：设置 → 隐私 → 麦克风 → 允许桌面应用

## 快捷键

| 动作 | 默认 |
|---|---|
| 速记 | `Ctrl+Alt+J` |
| 会议录音（开始/结束） | `Ctrl+Alt+L` |

其余动作（打开/隐藏/切主题/书签）默认不绑定，避免与别的软件冲突——都可在 **设置 → 快捷键** 里用录制器自定义（带冲突检测）。

## 隐私

- 所有数据只在本机：设置在 `%APPDATA%\Verjot`，速记和会议录音在 `文档\Verjot`
- 无任何云端接口；通知内容、剪贴板、录音不出你的电脑
- 卸载时可选清除全部数据；速记与录音始终保留（那是你自己的文件）
- 详细清单见 [PRIVACY.md](PRIVACY.md)

## 从源码构建

```bash
dotnet publish DynamicIsland.csproj -c Release -r win-x64 --self-contained true -o publish/Verjot
# 安装包（需要 Inno Setup 6）
iscc installer/DynamicIsland.iss
```

需要 .NET 10 SDK 与 Windows 10 1809+。调试用运行开关（`--run states` 抓状态截图、`--run icons` 审计通知图标等）只在 Debug 构建里存在。

## 许可

MIT。包含 Atoll 的代码（Copyright (c) 2026 mykolaichechelnytskyi，MIT），上游英文文档见 [docs/README-atoll-upstream-en.md](docs/README-atoll-upstream-en.md)。
