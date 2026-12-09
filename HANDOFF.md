# lsle岛 — 开发者交接说明

## 这是什么

一个独立的 Windows WPF 桌面悬浮程序，不是 DSH / Cordis 插件：

- 屏幕顶部中央的黑色胶囊，鼠标悬浮展开，显示任务栏里的应用；托盘里的微信、QQ 等消息应用也会出现，点击效果与点托盘图标相同。
- 蓝牙耳机、鼠标等设备连上时，收起态滚入设备名，期间藏起右侧应用数量。用法见 README 和项目文档。
- 点击应用图标切到前台；多窗口应用悬停后在岛下方显示各窗口预览，点击预览切到该窗口（右键菜单仍可选择）；展开态右上角 `×` 退出。
- 启动后就显示在屏幕顶部。登录自启也直接显示。
- 没有注册表项、服务、DSH profile 或插件依赖。登录时由启动文件夹里的快捷方式拉起。
- 项目介绍、运行环境、网易云版本要求、接入新应用时的 QuietZone 用法，见 [项目文档.md](项目文档.md)。

## 文件位置

开发/源码目录：

```text
D:\Users\Lenovo\Documents\deepseek-harness\default-workspace\island
```

安装后的运行时（exe 的副本）：

```text
%LOCALAPPDATA%\lsle\lsle.exe
%LOCALAPPDATA%\lsle\lsle.log       运行时日志
```

快捷方式：

```text
%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\lsle岛.lnk   → 无参数，登录后直接显示
%APPDATA%\Microsoft\Windows\Start Menu\Programs\lsle岛.lnk            → lsle.exe
```

源码目录和安装目录是**两份独立副本**，不是软链接。改完源码后必须重新构建并部署，安装目录才会更新。

## 构建

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- `build.ps1` 用 `$PSScriptRoot` 定位本目录，整个目录可以复制到别处后直接构建。
- 编译器：`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（.NET Framework 4.8 自带）。
- 目标：`/target:winexe /platform:x64`。
- 输出：本目录的 `lsle.exe`。
- **C# 5 语法限制**：不要用字符串插值 `$"..."`、`?.`、表达式体成员、元组等较新语法，否则旧 csc 编译失败；要升级语法请同时换 Roslyn/dotnet 构建。
- 图标由 `/win32icon:lsle.ico` 嵌入；清单 `app.manifest` 设置 PerMonitorV2 DPI。
- `make_icon.py` 仅用于重新生成图标，需要 Pillow；不是构建必需。

## 部署 / 更新已安装版本

1. 退出正在运行的 `lsle.exe`（右键 lsle岛 `×`、右键菜单「退出 lsle岛」，或任务管理器）。
   运行中的进程会锁住安装目录的 exe，直接复制会失败。
2. 构建。
3. 双击 `install.cmd`，或运行：

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```

   它会停掉旧进程、复制 exe/README/启动脚本到 `%LOCALAPPDATA%\lsle`、重建两个快捷方式并启动。
4. 如果只测试，不安装：直接运行源码目录的 `lsle.exe` 即可（先确保没有另一个实例，单实例互斥锁会阻止）。

在 DSH 的受限会话中写 `%LOCALAPPDATA%`、启动文件夹或开始菜单可能被拒绝，需要用户批准或让用户自己双击 `install.cmd`；脚本本身已包含这些操作。

## 动效灵敏度

exe 同目录 `lsle.ini`（源码与安装目录各一份）：

```ini
collapse-delay-ms=150   # 鼠标移出后收起延迟；0 最敏感
expand-ms=200           # 展开时长
collapse-ms=150         # 收起时长
```

代码里对应 `_collapseDelayMs` / `_expandDurationMs` / `_collapseDurationMs`，由 `LoadTuning()` 读取并 clamp；修改后重启生效。默认值已经比初版（380/300/220）更敏捷，展开/收起缓动从 BackEase 改成了 QuarticEase EaseOut。

## 运行参数

| 参数 | 用途 |
| --- | --- |
| 无参数 | 启动后直接显示；登录自启和手动启动都用这个 |
| `--expanded` | 调试：启动后自动展开并固定（不随鼠标离开收起） |
| `--menu-test` | 调试：启动约 1.3 秒后自动打开主右键菜单，用于检查菜单模板 |
| `--expanded --menu-test` | 同时验证展开态、右上角 × 和右键菜单 |

正常发布不要带 `--expanded` / `--menu-test`。

## 代码地图（全部在 `lsle.cs`）

| 区域 | 作用 |
| --- | --- |
| `Program.Main` | 参数解析、单实例 Mutex、WPF Application 启动 |
| `Log` | 写 exe 同目录 `lsle.log`（>512KB 自动重建） |
| `NativeMethods` | user32/dwmapi/shell32/gdi32 P/Invoke；窗口枚举、前台切换、图标、鼠标注入辅助 |
| `WindowScanner` | `EnumWindows` 枚举可见窗口，过滤工具窗/隐藏窗/系统窗，按 exe 或标题分组为 `AppItem`；另按进程名补托盘中的消息应用 |
| `StartBluetoothWatch` | 监视经典蓝牙和低功耗蓝牙的连接变化；连上后滚入设备名，结束时反向滚回 |
| `IconLoader` | exe 图标（IShellItemImageFactory）、窗口/类图标兜底、字母图标兜底；带缓存 |
| `IslandWindow` | 主窗口 |
| `IslandWindow.BuildUi` | 窗口、岛 Border、`host`、右侧边缘 `×` 覆盖层 |
| `BuildCollapsed` / `BuildExpanded` | 收起态 / 展开态内容 |
| `BuildCloseButton` | 右上角边缘圆形 ×（深色、hover 红、点击退出） |
| `BuildMainMenu` / `StyleMenu` | 右键菜单；自绘深色 ContextMenu/MenuItem 模板。开机自启项按启动文件夹里的 `lsle岛.lnk` 切换文案 |
| `Expand` / `Collapse` / `AnimateSize` / `Fade` | 尺寸、圆角、透明度动画；× 显隐 |
| `LoadTuning` | 读取 exe 同目录 `lsle.ini` 的灵敏度/动画时长（`collapse-delay-ms` / `expand-ms` / `collapse-ms`） |
| `RefreshApps` / `RebuildTiles` / `CreateTile` | 定时刷新应用、构建图标 Tile、hover/角标/右键菜单 |
| `PreviewPopup` | 多窗口悬停预览；独立非分层窗口，用 DWM 缩略图显示各窗口，点击激活 |
| `OnIslandLeftUp` / `OnIslandRightUp` / `FindTile` | 窗口级点击路由（处理 tile 子元素点击） |
| `ActivateApp` / `ForceForeground` | 切换目标窗口（ShowWindow + AttachThreadInput + SetForegroundWindow） |
| `PollNowPlaying` | 约 1.2 秒读一次系统媒体会话；网易云在播放或暂停时，收起态换成封面和歌名 |
| `MakeIslandBrush` / `MakeStrokeBrush` | 胶囊背景/描边；收起尺寸见 `CollapsedW/H`，展开高度见 `ExpandedH`，展开宽度由 `ExpandedWidthFor` 按应用数计算 |

关键 UI 是纯代码构建，没有 XAML 页面；只有 `app.manifest` 和菜单模板字符串。

## 外观/行为注意点

- 窗口 `AllowsTransparency=true`、`WindowStyle=None`、`Topmost`；岛外透明像素点击穿透，只有岛和右上角 × 拦截。
- 岛内 `ClipToBounds=true`；× 是 `_island` 的兄弟元素（`host` 的子元素），所以能显示在圆角外侧，不受裁剪。
- × 位置：`host` 右上、宽高 20、`Margin=(0,-1,-1,0)`；圆心落在 30px 圆角弧线上，视觉上约一半在内/一半在外。要微调只改这个 Margin。
- 展开宽度随应用数量变化：每个应用占 `TileOuterW`（56 + 左右各 3），再加左右描边和内边距 `ExpandedChromeX`。槽位是 `clamp(应用数, 3, 10)`。多于 10 个时宽度停在 10 个，用滚轮看其余；少于 3 个时宽度停在 3 个，图标居中。
- 按住岛身（图标以外）拖动可改位置，限制在虚拟屏幕内。展开顶栏右侧 `↺` 把窗口放回主屏顶部居中。默认 `Top = 0`、水平居中。
- `WS_EX_TOOLWINDOW` 让它不出现在任务栏/Alt-Tab；没有 `WS_EX_NOACTIVATE`，点击会激活窗口再切换目标。
- 点击切换用窗口级 `PreviewMouseLeftButtonUp` + `VisualTreeHelper.HitTest`，避免子元素（Image/TextBlock）吞掉 tile 点击。
- 应用分组：进程元数据可用时按 exe 路径；受限权限下回退到窗口标题/类图标。Java 类应用在受限环境可能显示项目名而不是 IDE 名。
- 单实例 Mutex 名：`Local\lsle.SingleInstance`；不同 Windows 会话可各跑一个，这是 Windows 的 Local 命名空间行为。
- 默认只在主屏顶部居中（用 `SystemParameters.PrimaryScreenWidth`），未做多屏选择。

## 已知限制 / 调试

- 运行中的 exe 被锁：先退出再复制；`install.ps1` 已处理。
- 若旧实例在另一个用户/会话中，普通 Agent 可能无权结束它；请用户右键 ×/菜单退出，或任务管理器结束。
- `install.ps1` 带 UTF-8 BOM，供 Windows PowerShell 5.1 正确解析中文；编辑时请保留 BOM，或用 PowerShell 7 运行。
- 右键菜单模板在 `IslandWindow` 顶部的 `IslandMenuTemplate` / `IslandMenuItemTemplate` 字符串里；改样式直接改 XAML 字符串。
- 右上角 × 的 tooltip 是「退出 lsle岛」，点击直接 `Close()`。显示名是 lsle岛；收起态左侧默认是静态小岛标记，文字是 `lsle岛`。
- 网易云音乐处于播放或暂停时，收起态左侧换成歌曲封面，文字换成歌名，右侧出现上一首、暂停/播放、下一首。封面加歌名是一块 QuietZone，三个按钮是另一块：网易云正在显示时，指针停在这两块上不展开，点封面或歌名会打开网易云窗口。两块之外的空白，包括左端、歌名和按钮之间、右端，仍然悬浮展开。回到默认的 lsle岛 标记后，同一位置恢复悬浮展开。后面接别的应用时用 AddQuietZone 登记即可。展开后同一组按钮在顶栏右侧、↺ 左边。三个按钮走网易云 `orpheus://` 命令（previous / pause / resume / next），不依赖全局快捷键。点下后两侧按钮隐去，中间转圈并不可再点，直到歌名变了（上一首/下一首，最长约 4 秒）或暂停/播放命令落地（约 2 秒）。窗口若处于最小化，投递期间先把它和边框阴影从桌面合成里藏起来，命令落地后再收回最小化，避免窗口闪到前台。停止、会话消失或窗口标题回到「网易云音乐」后，封面、歌名和按钮一起恢复。优先读系统媒体会话。当前这台机器上的桌面版没有登记会话，于是用 `cloudmusic` 窗口标题当歌名，再按歌名向网易云公开接口要封面；离线时只换歌名。其它播放器的 AUMID 会记在 `lsle.log` 的 `media other:`。

## 验收清单

1. `build.ps1` 编译通过。
2. 运行 `lsle.exe --expanded --menu-test`：展开、右上角边缘 ×、自动弹出的深色右键菜单都正常，无白色图标列。
3. `×` 点击退出；右键菜单「刷新应用列表」「开启/关闭开机自启」「退出 lsle岛」正常。开机自启对应启动文件夹里的 `lsle岛.lnk`，不带参数。
4. 鼠标离开收起（不带 `--expanded` 时）；点击 tile 切换到对应应用。
5. 启动后岛直接出现。
6. 运行 `install.cmd` 后，登录快捷方式指向新 exe；重新登录验证自启。
