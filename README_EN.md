# WinTinyTools

[中文](README.md) | English

Three small Windows utilities bundled into one desktop app, written in C# WinForms. The build output is a single exe plus one dll, and it only needs the .NET Framework 4.8 that ships with Windows — no extra runtime, no network access.

Version **1.1.0**. The interface is available in Simplified Chinese and English.

- **Folder Audit** — see what is really taking up space in a folder
- **Media Card** — duration, resolution, frame rate and bitrate for every video and photo
- **Safe Rename** — batch-rename by capture time, preview first, undo anytime

## Features

### Folder Audit

Point it at a folder and get a breakdown of the space: total files, total size, usage ranked by file extension with percentages, distribution by year, and the largest files. The scan is strictly read-only. Results can be exported as an HTML report.

### Media Card

Point it at a folder of videos and photos to get one row per file with duration, resolution, frame rate, bitrate and capture time. Click any column header to sort.

Metadata is read through Windows' own property system (`System.Media.Duration`, `System.Video.FrameWidth`, and so on), so ffmpeg is not required. A few specialist containers are not understood by Windows itself; those cells show `—`.

Results can be exported as CSV or HTML.

### Safe Rename

Renames files to the `20260412_091200.jpg` pattern based on capture time, so they sort naturally.

It is deliberately two-step: **Build preview** shows exactly what each file will become, then **Apply rename** does the work. Files captured in the same second get `_02`, `_03` suffixes instead of overwriting each other; files already matching the pattern are skipped.

**Undo last** restores everything in one click. Each run also leaves an undo `.bat` in the target folder, so you can still revert a day later.

## Languages

The UI ships in Simplified Chinese and English.

- On first run it follows the system language: Chinese systems get Chinese, everything else gets English.
- A small `English` / `中文` link at the bottom-left of the window switches the language; the app restarts to apply it.
- The choice is stored in `%LOCALAPPDATA%\WinTinyTools\settings.ini` and kept across uninstall/reinstall.
- The installer follows the system language too, and accepts an override:

```
WinTinyTools-Setup.exe /LANG en
WinTinyTools-Setup.exe /LANG zh
```

- Exported HTML reports, CSV headers and the generated undo script all follow the selected language, including the `<html lang>` attribute.

## Install

1. Download the latest `WinTinyTools-Setup-*.exe` from [Releases](../../releases).
2. Run it and follow the wizard.
3. Desktop and Start menu shortcuts are created.

By default the app installs per-user into `%LOCALAPPDATA%\Programs\WinTinyTools`, which **needs no administrator rights**. Choosing "install for all users" requests elevation and installs into `Program Files`. The location can be changed.

Silent install:

```
WinTinyTools-Setup.exe /S
WinTinyTools-Setup.exe /S /D="D:\Tools\WinTinyTools"
WinTinyTools-Setup.exe /S /ALLUSERS
```

## Uninstall

Find **Windows 小工具集** in Settings → Apps → Installed apps and uninstall. Program files, shortcuts and the registry entry are removed.

None of your own files are ever deleted. The only thing left behind is the few-hundred-byte language setting in `%LOCALAPPDATA%\WinTinyTools\settings.ini`, so a reinstall remembers your choice; delete that folder if you don't want it.

## Requirements

- Windows 10 / Windows 11 (64-bit)
- .NET Framework 4.8 (preinstalled on Windows 10 1903+ and Windows 11)

## Project layout

```
├── src/
│   ├── Core.cs                   business logic, built into WinTinyTools.Core.dll
│   ├── Lang.cs                   translation table (Chinese source → English), shared by Core and Setup
│   ├── App.cs                    UI layer, built into WinTinyTools.exe
│   ├── Setup.cs                  installer / uninstaller, built into WinTinyTools-Setup.exe
│   ├── AssemblyInfo.App.cs       app version info
│   └── AssemblyInfo.Setup.cs     installer version info
├── res/
│   ├── app.ico                   multi-size icon (16–256 px)
│   ├── app.manifest              app manifest (DPI aware)
│   └── setup.manifest            installer manifest
└── build.bat                     one-step build
```

## Building

No Visual Studio and no .NET SDK required — the `csc.exe` that ships with Windows is enough (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\`).

Run `build.bat`; it compiles, in order:

1. `WinTinyTools.Core.dll` — business logic
2. `WinTinyTools.exe` — UI
3. `WinTinyTools-Setup.exe` — a single-file installer containing the first two

Output lands in `bin\`. To change the colours, look at the `Theme` class in `App.cs`.

## Command line

```
WinTinyTools.exe "D:\media"                     open and scan that folder
WinTinyTools.exe --page 2                       start on page 2
WinTinyTools.exe --page 3 --scan "D:\media"     start on page 3 and build a preview
WinTinyTools.exe --lang en                      start in English
```

Pages: 1 Folder Audit, 2 Media Card, 3 Safe Rename.

## Known limitations

- Windows only.
- Scanning is single-threaded; a folder with tens of thousands of files takes a while. The timing shown is real elapsed time.
- Rename only touches the top level of the chosen folder, not subfolders.
- Media Card relies on the Windows property system, so a few container formats come back empty and show `—`.

## License

MIT, see [LICENSE](LICENSE).