using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace WinTinyTools.Core
{
    /// <summary>界面语言。中文为源语言；英文查表，未命中则原样回退。</summary>
    public static class Lang
    {
        public static string Code = "zh";

        static readonly Dictionary<string, string> En = new Dictionary<string, string>();

        static Lang()
        {            En[" ｜ 目录体检 v1.1"] = "| Folder Audit v1.1";
            En[" ｜ 素材信息卡 v1.1</div>"] = " | Media Card v1.1</div>";
            En[" ｜ 有 "] = " | ";
            En[" 分钟"] = " min";
            En[" 个文件）..."] = " files)...";
            En[" 个文件夹因权限不足被跳过"] = " folders skipped (permission denied)";
            En[" 秒</div></div>"] = " s</div></div>";
            En[" 年</td><td class=\"num\">"] = "</td><td class=\"num\">";
            En[" 小时"] = " h";
            En[" 种</div></div>"] = " types</div></div>";
            En["：目标已存在，跳过"] = ": target already exists, skipped";
            En["(无扩展名)"] = "(no extension)";
            En["<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><title>目录体检报告</title>"] = "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Folder Audit Report</title>";
            En["<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><title>素材信息卡</title>"] = "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>Media Card</title>";
            En["<div class=\"card\"><div class=\"k\">读取耗时</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Read time</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">扫描耗时</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Scan time</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">视频 / 图片</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Videos / Photos</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">视频总时长</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Total video length</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">文件类型</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">File types</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">文件总数</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Total files</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">占用空间</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Space used</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">总大小</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Total size</div><div class=\"v\">";
            En["<div class=\"card\"><div class=\"k\">最高分辨率</div><div class=\"v\">"] = "<div class=\"card\"><div class=\"k\">Max resolution</div><div class=\"v\">";
            En["<div class=\"foot\">生成时间："] = "<div class=\"foot\">Generated: ";
            En["<div class=\"tip\">点表头可以按这一列排序。“—”表示 Windows 没读到这项信息，文件本身没问题。</div>"] = "<div class=\"tip\">Click a column header to sort by it. \"—\" means Windows could not read that field; the file itself is fine.</div>";
            En["<h1>目录体检报告</h1>"] = "<h1>Folder Audit Report</h1>";
            En["<h1>素材信息卡</h1>"] = "<h1>Media Card</h1>";
            En["<h2>按修改年份分布</h2>"] = "<h2>Modified by year</h2>";
            En["<h2>空间被谁占了（按文件类型）</h2>"] = "<h2>Where the space went (by file type)</h2>";
            En["<h2>最大的 20 个文件</h2>"] = "<h2>20 largest files</h2>";
            En["<span class=\"tag i-tag\">图片</span>"] = "<span class=\"tag i-tag\">Photo</span>";
            En["<span class=\"tag v-tag\">视频</span>"] = "<span class=\"tag v-tag\">Video</span>";
            En["<table><tr><th style=\"width:110px\">年份</th><th style=\"width:100px\">文件数</th><th style=\"width:120px\">占用</th><th style=\"width:80px\">份额</th></tr>"] = "<table><tr><th style=\"width:110px\">Year</th><th style=\"width:100px\">Files</th><th style=\"width:120px\">Used</th><th style=\"width:80px\">Share</th></tr>";
            En["<table><tr><th style=\"width:130px\">类型</th><th style=\"width:90px\">文件数</th><th style=\"width:110px\">占用</th><th>占比</th><th style=\"width:70px\">份额</th></tr>"] = "<table><tr><th style=\"width:130px\">Type</th><th style=\"width:90px\">Files</th><th style=\"width:110px\">Used</th><th>Portion</th><th style=\"width:70px\">Share</th></tr>";
            En["<table><tr><th style=\"width:60px\">#</th><th>文件</th><th style=\"width:110px\">大小</th><th style=\"width:150px\">修改时间</th></tr>"] = "<table><tr><th style=\"width:60px\">#</th><th>File</th><th style=\"width:110px\">Size</th><th style=\"width:150px\">Modified</th></tr>";
            En["<th onclick=\"sortBy(0,false)\">文件</th><th onclick=\"sortBy(1,false)\">类型</th><th onclick=\"sortBy(2,true)\">大小</th>"] = "<th onclick=\"sortBy(0,false)\">File</th><th onclick=\"sortBy(1,false)\">Type</th><th onclick=\"sortBy(2,true)\">Size</th>";
            En["<th onclick=\"sortBy(3,true)\">时长</th><th onclick=\"sortBy(4,true)\">分辨率</th><th onclick=\"sortBy(5,true)\">帧率</th>"] = "<th onclick=\"sortBy(3,true)\">Duration</th><th onclick=\"sortBy(4,true)\">Resolution</th><th onclick=\"sortBy(5,true)\">Frame rate</th>";
            En["<th onclick=\"sortBy(6,true)\">码率</th><th onclick=\"sortBy(7,true)\">拍摄时间</th><th onclick=\"sortBy(8,true)\">修改时间</th>"] = "<th onclick=\"sortBy(6,true)\">Bitrate</th><th onclick=\"sortBy(7,true)\">Captured</th><th onclick=\"sortBy(8,true)\">Modified</th>";
            En["撤销重命名_"] = "Undo_";
            En["拍摄时间"] = "Captured";
            En["视频"] = "Video";
            En["图片"] = "Photo";
            En["文件,类型,大小(字节),时长(秒),宽,高,帧率,码率(Mbps),拍摄时间,修改时间"] = "Name,Type,Size(bytes),Duration(s),Width,Height,FPS,Bitrate(Mbps),Captured,Modified";
            En["修改时间"] = "Modified";
            En["原名,新名,依据,时间"] = "Original,New name,Source,Time";
            En["重命名预览_"] = "RenamePreview_";
            En["echo 撤销完成。按任意键关闭。"] = "echo Undo complete. Press any key to close.";
            En["echo 正在撤销重命名（"] = "echo Reverting renames (";
            En["浏览..."] = "Browse...";
            En["    安全重命名　　按拍摄时间批量改名，先预览，改错可一键撤销\r\n\r\n"] = "    Safe Rename      Batch-rename by capture time; preview first, undo anytime.\r\n\r\n";
            En["    目录体检　　　看清一个文件夹的空间到底被什么占掉了\r\n"] = "    Folder Audit     See what is really taking up space in a folder.\r\n";
            En["    素材信息卡　　批量列出视频照片的时长、分辨率、帧率、码率\r\n"] = "    Media Card       List duration, resolution, frame rate and bitrate.\r\n";
            En[" 分"] = " min";
            En[" 个"] = " file(s)";
            En[" 个，已符合格式 "] = " to rename, ";
            En[" 个："] = ":";
            En[" 个。"] = " already correct.";
            En[" 个文件，"] = " files, ";
            En[" 个文件，需要改名 "] = " files, ";
            En[" 个文件..."] = " files...";
            En[" 个文件。"] = " files.";
            En[" 个文件。\r\n\r\n不会覆盖任何已有文件，执行后也会生成撤销脚本，可以随时改回来。\r\n\r\n继续吗？"] = " files.\r\n\r\nNo existing file will be overwritten, and an undo script is generated so you can always revert.\r\n\r\nContinue?";
            En[" 个文件改回原名？"] = " files back to their original names?";
            En[" 秒"] = " s";
            En[" 秒。"] = " s.";
            En[" 小时"] = " h";
            En[" 种"] = " types";
            En["，失败 "] = ", failed ";
            En["，图片 "] = ", photos ";
            En["，用时 "] = ", took ";
            En["\r\n\r\n撤销脚本已生成：\r\n"] = "\r\n\r\nUndo script created:\r\n";
            En["\r\n\r\n失败 "] = "\r\n\r\nFailed: ";
            En["安全重命名"] = "Safe Rename";
            En["安装"] = "Install";
            En["安装包不完整，缺少资源："] = "Installer package is incomplete. Missing resource: ";
            En["安装程序会把程序文件放到你指定的目录，并登记卸载信息，\r\n"] = "The installer copies the program files into the folder you choose and registers an uninstall entry,\r\n";
            En["安装后占用约 120 KB。程序数据不写入安装目录，卸载时不会带走你的文件。"] = "About 120 KB installed. Program data is never written into the install folder, so uninstalling leaves your own files alone.";
            En["安装失败"] = "Installation failed";
            En["安装失败："] = "Installation failed: ";
            En["安装完成"] = "Installation complete";
            En["安装完成。"] = "Installation complete.";
            En["安装位置"] = "Install location";
            En["安装位置为空"] = "Empty install location";
            En["安装向导 · 版本 1.1.0 · 目录体检 / 素材信息卡 / 安全重命名"] = "Setup \u00b7 version 1.1.0 \u00b7 Folder Audit / Media Card / Safe Rename";
            En["安装中"] = "Installing";
            En["按拍摄时间统一改名成 20260412_091200 格式。先预览，确认后才执行，执行完可一键撤销。"] = "Rename files to the 20260412_091200 format based on capture time. Preview first, apply after you confirm, and undo in one click.";
            En["把刚才改名的 "] = "Revert the ";
            En["保存失败："] = "Save failed: ";
            En["报告已保存，现在打开吗？"] = "Report saved. Open it now?";
            En["撤销"] = "Undo";
            En["撤销上次"] = "Undo last";
            En["撤销失败："] = "Undo failed: ";
            En["撤销完成。"] = "Undo complete.";
            En["成功改名 "] = "Renamed ";
            En["程序不会删除你自己创建的任何文件。"] = "The program never deletes any file you created yourself.";
            En["错误"] = "Error";
            En["大小"] = "Size";
            En["导出 CSV"] = "Export CSV";
            En["导出 HTML"] = "Export HTML";
            En["导出 HTML 报告"] = "Export HTML report";
            En["读取耗时"] = "Read time";
            En["读取失败："] = "Read failed: ";
            En["读取失败。"] = "Read failed.";
            En["读取信息"] = "Read info";
            En["分辨率"] = "Resolution";
            En["份额"] = "Share";
            En["关闭"] = "Close";
            En["欢迎安装 Windows 小工具集"] = "Welcome to WinTinyTools";
            En["即将重命名 "] = "About to rename ";
            En["将从下面这个目录移走程序文件，并删除快捷方式与注册表项："] = "Program files will be removed from this folder, and shortcuts and registry entries will be deleted:";
            En["仅为我安装（推荐，不需要管理员权限）"] = "Install for me only (recommended, no administrator rights needed)";
            En["开始扫描"] = "Start scan";
            En["可以从开始菜单或桌面快捷方式打开。\r\n以后要卸载，在「设置 → 应用 → 已安装的应用」里找到 Windows 小工具集即可。"] = "Open it from the Start menu or the desktop shortcut.\r\nTo uninstall later, find WinTinyTools in Settings \u2192 Apps \u2192 Installed apps.";
            En["类型"] = "Type";
            En["立即启动 Windows 小工具集"] = "Launch WinTinyTools now";
            En["列出所有视频和照片的时长、分辨率、帧率、码率。点表头可以排序。"] = "Duration, resolution, frame rate and bitrate for each video and photo. Click a column header to sort.";
            En["浏览…"] = "Browse...";
            En["路径无效"] = "Invalid path";
            En["码率"] = "Bitrate";
            En["目标目录中已经有一份 Windows 小工具集，请先卸载旧版本，或换一个安装位置。"] = "WinTinyTools is already installed in that folder. Uninstall the old version first, or choose a different location.";
            En["目录体检"] = "Folder Audit";
            En["目录体检 / 素材信息卡 / 安全重命名"] = "Folder Audit / Media Card / Safe Rename";
            En["目录体检_"] = "FolderAudit_";
            En["拍摄时间"] = "Captured";
            En["请先选择安装位置。"] = "Choose an install location first.";
            En["取消"] = "Cancel";
            En["权限不足"] = "Access denied";
            En["确认重命名"] = "Confirm rename";
            En["扫描耗时"] = "Scan time";
            En["扫描失败："] = "Scan failed: ";
            En["扫描失败。"] = "Scan failed.";
            En["扫描一个文件夹，说清楚空间到底被谁占了。只读，不会改动任何文件。"] = "Scan a folder and see what is really taking up the space. Read-only: nothing is modified.";
            En["上一步"] = "Back";
            En["生成预览"] = "Build preview";
            En["时间"] = "Time";
            En["时长"] = "Duration";
            En["视频 / 图片"] = "Videos / Photos";
            En["视频总时长"] = "Total video length";
            En["素材信息卡"] = "Media Card";
            En["素材信息卡_"] = "MediaCard_";
            En["提示"] = "Notice";
            En["跳过开始菜单快捷方式："] = "Skipped Start menu shortcut: ";
            En["跳过桌面快捷方式："] = "Skipped desktop shortcut: ";
            En["完成"] = "Done";
            En["完成："] = "Done: ";
            En["完成：成功改名 "] = "Done: renamed ";
            En["完成：视频 "] = "Done: ";
            En["为所有用户安装需要管理员权限，请改用「仅为我安装」，或以管理员身份运行安装程序。"] = "Installing for all users requires administrator rights. Use 'Install for me only', or run the installer as administrator.";
            En["为所有用户安装需要管理员权限。\r\n\r\n是否以管理员身份重新启动安装程序？"] = "Installing for all users requires administrator rights.\r\n\r\nRestart the installer as administrator?";
            En["为这台电脑上的所有用户安装（需要管理员权限）"] = "Install for all users on this PC (requires administrator rights)";
            En["文件"] = "File";
            En["文件类型"] = "File types";
            En["文件名前缀（可留空）："] = "Filename prefix (optional):";
            En["文件数"] = "Files";
            En["文件总数"] = "Total files";
            En["无法写入注册表卸载信息（权限不足）。"] = "Could not write the uninstall registry entry (access denied).";
            En["系统未提供 WScript.Shell，无法创建快捷方式。"] = "WScript.Shell is unavailable, so shortcuts could not be created.";
            En["下一步"] = "Next";
            En["先选择素材文件夹。"] = "Pick a media folder first.";
            En["先选择文件夹，再点“开始扫描”。"] = "Pick a folder, then click Start scan.";
            En["先选择文件夹，再生成预览。"] = "Pick a folder, then build a preview.";
            En["小工具集"] = "Toolbox";
            En["卸载"] = "Uninstall";
            En["卸载 Windows 小工具集"] = "Uninstall WinTinyTools";
            En["卸载时出错："] = "Uninstall error: ";
            En["卸载完成，窗口将自动关闭。"] = "Uninstall complete. This window will close automatically.";
            En["卸载完成。"] = "Uninstall complete.";
            En["新名"] = "New name";
            En["需要管理员权限"] = "Administrator rights required";
            En["选择安装位置"] = "Choose install location";
            En["选择素材所在的文件夹"] = "Choose the folder containing your media";
            En["选择要体检的文件夹"] = "Choose a folder to audit";
            En["选择要重命名的文件夹（只处理这一层）"] = "Choose the folder to rename (this level only)";
            En["依据"] = "Source";
            En["已保存，现在打开吗？"] = "Saved. Open it now?";
            En["已撤销 "] = "Reverted ";
            En["已处理 "] = "Processed ";
            En["已读 "] = "Read ";
            En["已扫描 "] = "Scanned ";
            En["预览失败："] = "Preview failed: ";
            En["预览失败。"] = "Preview failed.";
            En["预览完成：共 "] = "Preview done: ";
            En["原名"] = "Original";
            En["在桌面创建快捷方式"] = "Create a desktop shortcut";
            En["占用"] = "Used";
            En["占用空间"] = "Space used";
            En["这个安装位置不是合法的路径。"] = "That install location is not a valid path.";
            En["这个文件夹不存在，请重新选择。"] = "That folder does not exist. Pick another one.";
            En["这套工具包含三个小工具，装好后从开始菜单或桌面就能打开：\r\n\r\n"] = "This package contains three small tools. After setup you can open them from the Start menu or the desktop:\r\n\r\n";
            En["正在创建开始菜单快捷方式…"] = "Creating Start menu shortcut...";
            En["正在创建桌面快捷方式…"] = "Creating desktop shortcut...";
            En["正在登记卸载信息…"] = "Registering uninstall entry...";
            En["正在读取元数据..."] = "Reading metadata...";
            En["正在检查安装目录…"] = "Checking the install folder...";
            En["正在清理安装目录…"] = "Cleaning the install folder...";
            En["正在扫描..."] = "Scanning...";
            En["正在删除程序文件…"] = "Removing program files...";
            En["正在删除快捷方式…"] = "Removing shortcuts...";
            En["正在生成预览..."] = "Building preview...";
            En["正在释放 WinTinyTools.Core.dll…"] = "Extracting WinTinyTools.Core.dll...";
            En["正在释放 WinTinyTools.exe…"] = "Extracting WinTinyTools.exe...";
            En["正在写入卸载程序…"] = "Writing the uninstaller...";
            En["正在移除注册表卸载信息…"] = "Removing the uninstall registry entry...";
            En["正在准备安装…"] = "Preparing installation...";
            En["帧率"] = "Frame rate";
            En["之后可以在「设置 → 应用」里正常卸载。"] = "You can uninstall it later from Settings \u2192 Apps.";
            En["执行失败："] = "Rename failed: ";
            En["执行重命名"] = "Apply rename";
            En["只按修改时间（不读拍摄时间，更快）"] = "Modified time only (faster, skips capture time)";
            En["准备中…"] = "Preparing...";
            En["总大小"] = "Total size";
            En["最高分辨率"] = "Max resolution";
            En["CSV 文件|*.csv"] = "CSV file|*.csv";
            En["HTML 文件|*.html"] = "HTML file|*.html";
            En["Windows 小工具集"] = "WinTinyTools";
            En["Windows 小工具集 安装向导"] = "WinTinyTools Setup";
            En["Windows 小工具集已经装好，位置："] = "WinTinyTools is installed at:";
        }

        public static bool IsEnglish { get { return Code == "en"; } }

        public static string T(string key)
        {
            if (Code != "en" || key == null) return key;
            string v;
            if (En.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static void Set(string code)
        {
            Code = (code != null && code.ToLowerInvariant().StartsWith("en")) ? "en" : "zh";
        }

        public static string Detect()
        {
            try
            {
                string n = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return n == "zh" ? "zh" : "en";
            }
            catch { return "zh"; }
        }

        public static string SettingsPath
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinTinyTools");
                return Path.Combine(d, "settings.ini");
            }
        }

        public static void LoadSettings()
        {
            try
            {
                string p = SettingsPath;
                if (!File.Exists(p)) { Code = Detect(); return; }
                string[] lines = File.ReadAllLines(p);
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].StartsWith("lang=")) { Set(lines[i].Substring(5).Trim()); return; }
                }
                Code = Detect();
            }
            catch { Code = Detect(); }
        }

        public static void SaveSettings()
        {
            try
            {
                string p = SettingsPath;
                Directory.CreateDirectory(Path.GetDirectoryName(p));
                File.WriteAllText(p, "lang=" + Code + "\r\n");
            }
            catch { }
        }
    }
}