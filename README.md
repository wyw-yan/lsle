# lsle岛

一个放在 Windows 屏幕顶部中央的悬浮岛，黑色胶囊样式：

- 平时是一个小小的 **lsle岛** 胶囊，安静地停在屏幕顶部。
- 鼠标悬浮上去，胶囊会展开，显示当前正在运行的程序（和任务栏里的应用一致）。
- 点击任意应用图标，立刻把该应用切到前台；小岛随即收起。
- 多窗口应用（例如 Chrome）图标右上角会显示窗口数量。悬停图标后，在小岛下方出现各窗口预览，点击哪个就切换到哪个；右键图标仍可按标题选择。
- 应用超过 10 个时，在图标区域滚动鼠标滚轮可横向浏览。
- 启动后就停在屏幕顶部，登录自启也一样。
- 网易云音乐正在播放时，收起的小岛换成歌曲封面和歌名，并带上一首、暂停、下一首。鼠标停在封面、歌名或这三个按钮上不会展开，方便点按；点封面或歌名会打开网易云窗口。这两块以外的空白处仍然悬浮展开。回到默认的 lsle岛 样子后，这些位置恢复悬浮展开。桌面版如果没有向系统登记播放，歌名来自窗口标题，封面按歌名在线获取；没网时只换歌名。这三个按钮直接交给网易云，不需要开启全局快捷键。

![预览](shots/edge_button_menu.png)

## 安装

需要 Windows 10 / 11，系统自带 .NET Framework 4.8 即可，不需要管理员权限。

1. 双击 `install.cmd`（推荐）。
2. 或者右键「使用 PowerShell 运行」：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

安装脚本会：

- 把程序安装到 `%LOCALAPPDATA%\lsle`
- 在「启动」文件夹创建 `lsle岛.lnk`，登录时自动启动并显示
- 在开始菜单创建「lsle岛」快捷方式（手动启动）
- 立即启动 lsle岛

> 开机自启只会在**下次登录**后生效；本次安装完成后会自动启动一次。
> 如果 Windows SmartScreen 提示未知发布者，选择「更多信息 → 仍要运行」即可；程序是本地编译的，没有签名。

## 使用

| 操作 | 效果 |
| --- | --- |
| 鼠标移到顶部胶囊上 | 展开应用列表 |
| 鼠标移开 | 自动收起 |
| 左键单击应用图标 | 切换到该应用 |
| 悬停多窗口应用图标 | 在下方显示各窗口预览，点击切换 |
| 右键多窗口应用图标 | 按标题选择具体窗口 |
| 图标区滚轮 | 应用多于 10 个时横向滚动 |
| 按住岛身拖动 | 移动 lsle岛；展开后点顶栏右侧 ↺ 回到屏幕顶部居中 |
| 右键 lsle岛空白处 | 刷新应用列表 / 开启或关闭开机自启 / 退出 lsle岛 |
| 网易云音乐播放中 | 收起态显示歌曲封面和歌名；封面、歌名和右侧三个按钮上悬浮不展开，点封面或歌名打开网易云 |

## 卸载

双击 `uninstall.cmd`，或运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\uninstall.ps1
```

会停止进程、删除启动项、开始菜单快捷方式和安装目录。

## 目录结构

开发相关文件全部在本目录：

```text
lsle.exe     主程序（WPF，单文件，自包含）
lsle.ico     应用图标
lsle.cs      全部源码（UI + 逻辑）
app.manifest           DPI 感知配置
build.ps1              使用 .NET Framework csc 编译（$PSScriptRoot，可整目录搬走）
make_icon.py           生成图标
lsle.ini             动效/灵敏度配置（随安装复制）
install.ps1/.cmd       安装 / 更新
uninstall.ps1/.cmd     卸载
start-lsle.cmd       命令行里重启用；开始菜单快捷方式直接打开 lsle.exe，不会弹出黑窗口
项目文档.md           项目介绍、运行环境、接入应用版本、迭代须知
HANDOFF.md             交给其他 Agent / 开发者的交接说明
README.md              本说明
preview.png / shots/   截图
```

安装后的运行时文件在用户目录，不在源码目录：

```text
%LOCALAPPDATA%\lsle\lsle.exe  （自包含 exe 的副本）
%APPDATA%\...\Startup\lsle岛.lnk                   （登录自启）
%APPDATA%\...\Programs\lsle岛.lnk                   （开始菜单手动启动）
```

程序本身不需要任何外部资源，复制 `lsle.exe` 到任意位置都能直接运行；
安装目录只是为了给 Autostart 快捷方式一个稳定路径。没有注册表、服务或 DSH profile 修改。

## 实现说明

- 纯 WPF 无边框透明、置顶、分层窗口；岛外区域完全鼠标穿透，不挡桌面点击。
- 通过 `EnumWindows` 枚举可见的顶层窗口，按应用分组；图标优先取可执行文件图标，受限环境下回退到窗口/类图标。
- 点击时使用 `ShowWindow` + `SetForegroundWindow`（附带线程输入附加的兜底）切换到目标窗口。
- 单实例。启动后直接显示。

## 动效 / 灵敏度

鼠标移入立即展开；移出后的收起延迟和两段动画时长都可以在安装目录的 `lsle.ini` 里调（源码目录也有一份）：

```ini
# 单位：毫秒；改完重启小岛生效
collapse-delay-ms=150   # 鼠标移出后多久开始收起，越小越敏感
expand-ms=200           # 展开动画时长
collapse-ms=150         # 收起动画时长
```

默认值已经比初版更敏捷（原为 380 / 300 / 220 ms）。数值范围：延迟 0–1500，动画 80–1500 / 60–1500。

## 自定义

- 修改颜色/尺寸：搜索 `CollapsedW`、`ExpandedWidthFor`、`MakeIslandBrush()`、`MakeStrokeBrush()`。展开宽度按应用数量在 3 到 10 个之间变化。
- 重新编译：

  ```powershell
  powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
  ```

  依赖系统自带的 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`。

## 换 Agent / 二次开发

可以。它不依赖 DSH 的插件 API、profile 或注册表，就是一个独立的 C# WPF 程序；另一个 Agent 只要能读写本目录即可接手。

- 项目介绍、系统要求、已接入应用的版本、以及以后接新应用时怎么复用「悬浮不展开」，见 [项目文档.md](项目文档.md)。
- 先读 [HANDOFF.md](HANDOFF.md)：包含文件职责、代码地图、调试参数、构建/部署步骤和注意事项。
- 改功能主要编辑 `lsle.cs`，然后运行 `build.ps1`；更新已安装版本时运行 `install.cmd`（会先退出旧进程再复制）。
- 当前构建脚本已使用 `$PSScriptRoot`，整个 `island` 目录可以复制到别的机器/工作区后直接编译。
- 注意：旧的 `lsle.exe` 在运行时锁定安装目录里的 exe；更新前先退出它。
- 编译器是 .NET Framework 4.8 自带的 csc（C# 5 语法），新代码不要用字符串插值、`?.` 等较新语法，除非同时升级构建方式。
