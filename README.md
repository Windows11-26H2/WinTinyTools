# Windows 小工具集

[中文](README.md) | [English](README_EN.md)

三个面向日常使用的 Windows 小工具，打包成一个桌面程序。用 C# WinForms 写成，编译产物是一个 exe 加一个 dll，运行依赖系统自带的 .NET Framework 4.8，不需要额外安装运行库，也不需要联网。

当前版本 **1.1.0**，界面支持简体中文与英文。

- **目录体检** —— 一个文件夹到底被什么占满了
- **素材信息卡** —— 批量列出视频、照片的时长、分辨率、帧率、码率
- **安全重命名** —— 按拍摄时间批量改名，先预览、可撤销

## 功能

### 目录体检

选一个文件夹，扫描后给出一份空间占用说明：文件总数、总大小、按扩展名归类的占用排行与百分比、按年份的分布、体积最大的若干文件。

扫描全程只读，不移动、不修改任何文件。可以把结果导出成一份 HTML 报告，方便发给别人或在手机上看。

### 素材信息卡

把一个装满视频和照片的文件夹丢进去，逐行列出每个文件的时长、分辨率、帧率、码率和拍摄时间。点表头可以按任意列排序。

元数据读取走 Windows 自身的属性系统（`System.Media.Duration`、`System.Video.FrameWidth` 等），不依赖 ffmpeg，所以拷到任何一台装有 .NET Framework 的机器上都能直接用。少数专业格式系统本身识别不了，对应格子会显示 `—`。

结果可以导出 CSV（丢进 Excel 继续处理）或 HTML。

### 安全重命名

按拍摄时间把文件统一改名为 `20260412_091200.jpg` 这种格式，让文件按时间自然排序。

设计上刻意分成两步：点「生成预览」先看清楚每个文件会变成什么名字，确认无误再点「执行重命名」。同一秒拍摄的多张照片会自动加 `_02`、`_03` 后缀，不会互相覆盖；已经符合格式的文件会被跳过。

改错了点「撤销上次」可以一次性全部还原。每次执行还会在目标文件夹里留一个 `撤销重命名_时间.bat`，即使关掉程序、隔天再想起来，双击它也能恢复。

## 多语言

支持简体中文与英文两种界面。

- 首次启动跟随系统语言：系统是中文就显示中文，其他语言显示英文。
- 程序窗口左下角有一行 `English` / `中文`，点一下即可切换，切换后程序自动重启生效。
- 选择会记在 `%LOCALAPPDATA%\WinTinyTools\settings.ini`，下次启动沿用；卸载时保留，重装后仍是上次的语言。
- 安装程序同样跟随系统语言，也可以在运行时指定：

```
WinTinyTools-Setup.exe /LANG en
WinTinyTools-Setup.exe /LANG zh
```

- 导出的 HTML 报告、CSV 表头，以及「安全重命名」生成的撤销脚本，都会跟着界面语言一起变。报告里的 `<html lang>` 也会相应写成 `zh-CN` 或 `en`。

## 安装

1. 从 [Releases](../../releases) 下载最新的 `WinTinyTools-Setup-*.exe`。
2. 双击运行，按向导完成安装。
3. 安装完成后，桌面与开始菜单会生成快捷方式。

安装程序默认把程序装到当前用户目录（`%LOCALAPPDATA%\Programs\WinTinyTools`），**不需要管理员权限**；也可以选择「为这台电脑上的所有用户安装」，此时会请求提权并装到 `Program Files`。安装位置可以自己指定。

静默安装：

```
WinTinyTools-Setup.exe /S
WinTinyTools-Setup.exe /S /D="D:\Tools\WinTinyTools"
WinTinyTools-Setup.exe /S /ALLUSERS
```

## 卸载

在「设置 → 应用 → 已安装的应用」里找到 **Windows 小工具集**，点卸载即可。卸载会删除程序文件、桌面与开始菜单快捷方式和注册表项。

程序不会删除你用它扫描或改名过的任何文件。唯一留在硬盘上的是语言设置 `%LOCALAPPDATA%\WinTinyTools\settings.ini`（几百字节），这样重装后还能记住你选的语言；不想要可以直接删掉该文件夹。

## 系统要求

- Windows 10 / Windows 11（64 位）
- .NET Framework 4.8（Win10 1903 之后与 Win11 均自带）

## 项目结构

```
├── src/
│   ├── Core.cs                   业务逻辑，编译成 WinTinyTools.Core.dll
│   ├── Lang.cs                   多语言字典（中文原文 → 英文），Core 与 Setup 共用
│   ├── App.cs                    界面层，编译成 WinTinyTools.exe
│   ├── Setup.cs                  安装 / 卸载程序，编译成 WinTinyTools-Setup.exe
│   ├── AssemblyInfo.App.cs       应用版本信息
│   └── AssemblyInfo.Setup.cs     安装程序版本信息
├── res/
│   ├── app.ico                   多尺寸图标（16–256 px）
│   ├── app.manifest              应用清单（DPI 感知）
│   └── setup.manifest            安装程序清单
└── build.bat                     一键编译全部产物
```

## 自行编译

不需要 Visual Studio，也不需要 .NET SDK。系统自带的 `csc.exe`（位于 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\`）就够了。

双击 `build.bat`，会依次编译：

1. `WinTinyTools.Core.dll` —— 业务逻辑
2. `WinTinyTools.exe` —— 界面
3. `WinTinyTools-Setup.exe` —— 把前两个文件打进安装包的一个可执行文件

产物在 `bin\` 目录。修改界面配色可以看 `App.cs` 里的 `Theme` 类。

手工调用编译器的方式：

```
csc /target:library /out:bin\WinTinyTools.Core.dll /r:System.dll /r:System.Core.dll ^
    src\Core.cs src\Lang.cs

csc /target:winexe /out:bin\WinTinyTools.exe /r:System.dll /r:System.Core.dll ^
    /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:bin\WinTinyTools.Core.dll ^
    /win32icon:res\app.ico /win32manifest:res\app.manifest ^
    src\App.cs src\AssemblyInfo.App.cs

csc /target:winexe /out:bin\WinTinyTools-Setup.exe /r:System.dll /r:System.Core.dll ^
    /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    /win32icon:res\app.ico /win32manifest:res\setup.manifest ^
    /resource:bin\WinTinyTools.exe,payload_app.exe ^
    /resource:bin\WinTinyTools.Core.dll,payload_core.dll ^
    src\Setup.cs src\Lang.cs src\AssemblyInfo.Setup.cs
```

## 命令行参数

程序本身也接受命令行参数，方便做快捷方式或脚本调用：

```
WinTinyTools.exe "D:\素材"                     打开并直接扫描这个文件夹
WinTinyTools.exe --page 2                      启动时停在第 2 页
WinTinyTools.exe --page 3 --scan "D:\素材"     停在第 3 页并自动生成预览
```

页面编号：1 目录体检，2 素材信息卡，3 安全重命名。

## 已知限制

- 仅支持 Windows。
- 扫描为单线程实现，几万个文件的大目录会慢一些，界面上的耗时统计显示真实用时。
- 重命名只处理当前文件夹这一层，不进入子文件夹。
- 素材信息卡依赖系统属性系统，极少数封装格式的元数据读不到，会显示 `—`。

## 许可证

MIT，见 [LICENSE](LICENSE)。