// WinTinyTools.Core.dll
// 业务逻辑层：目录扫描、媒体元数据读取、安全重命名。
// 编译：csc /target:library /out:WinTinyTools.Core.dll Core.cs

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace WinTinyTools.Core
{
    // ============================================================
    //  通用工具
    // ============================================================
    public static class Util
    {
        public static string HumanSize(double b)
        {
            if (b >= 1099511627776.0) return (b / 1099511627776.0).ToString("N2") + " TB";
            if (b >= 1073741824.0) return (b / 1073741824.0).ToString("N2") + " GB";
            if (b >= 1048576.0) return (b / 1048576.0).ToString("N2") + " MB";
            if (b >= 1024.0) return (b / 1024.0).ToString("N1") + " KB";
            return ((long)b).ToString("N0") + " B";
        }

        public static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        public static string TimeText(TimeSpan t)
        {
            if (t.TotalHours >= 1)
                return string.Format("{0}:{1:00}:{2:00}", (int)Math.Floor(t.TotalHours), t.Minutes, t.Seconds);
            return string.Format("{0:00}:{1:00}", t.Minutes, t.Seconds);
        }
    }

    // ============================================================
    //  一、目录体检
    // ============================================================
    public class FileEntry
    {
        public string Name;
        public string FullPath;
        public string Ext;
        public double Size;
        public DateTime Mtime;
    }

    public class ExtStat
    {
        public string Ext;
        public int Count;
        public double Size;
    }

    public class YearStat
    {
        public int Year;
        public int Count;
        public double Size;
    }

    public class AuditResult
    {
        public string Root;
        public int TotalFiles;
        public double TotalSize;
        public int Skipped;
        public double ElapsedSec;
        public List<ExtStat> ByExt = new List<ExtStat>();
        public List<FileEntry> TopFiles = new List<FileEntry>();
        public List<YearStat> ByYear = new List<YearStat>();
    }

    public static class FolderAuditor
    {
        public static AuditResult Scan(string root, Action<int> progress)
        {
            var r = new AuditResult();
            r.Root = root;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var files = new List<FileEntry>();
            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                string cur = stack.Pop();
                try
                {
                    var di = new DirectoryInfo(cur);
                    foreach (var fi in di.EnumerateFiles())
                    {
                        files.Add(new FileEntry
                        {
                            Name = fi.Name,
                            FullPath = fi.FullName,
                            Ext = fi.Extension,
                            Size = fi.Length,
                            Mtime = fi.LastWriteTime
                        });
                        if (progress != null && (files.Count % 300) == 0) progress(files.Count);
                    }
                    foreach (var sub in di.EnumerateDirectories())
                    {
                        if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        stack.Push(sub.FullName);
                    }
                }
                catch
                {
                    r.Skipped++;
                }
            }

            r.TotalFiles = files.Count;
            r.TotalSize = files.Sum(f => f.Size);

            var map = new Dictionary<string, ExtStat>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in files)
            {
                string key = string.IsNullOrEmpty(f.Ext) ? Lang.T("(无扩展名)") : f.Ext.ToLower();
                ExtStat s;
                if (!map.TryGetValue(key, out s))
                {
                    s = new ExtStat();
                    s.Ext = key;
                    map[key] = s;
                }
                s.Count++;
                s.Size += f.Size;
            }
            r.ByExt = map.Values.OrderByDescending(x => x.Size).ToList();

            r.TopFiles = files.OrderByDescending(f => f.Size).Take(20).ToList();

            r.ByYear = files.GroupBy(f => f.Mtime.Year)
                            .Select(g => new YearStat { Year = g.Key, Count = g.Count(), Size = g.Sum(x => x.Size) })
                            .OrderByDescending(y => y.Year)
                            .ToList();

            sw.Stop();
            r.ElapsedSec = Math.Round(sw.Elapsed.TotalSeconds, 1);
            return r;
        }

        public static string BuildHtml(AuditResult r)
        {
            var sb = new StringBuilder();
            double maxExt = 1.0;
            if (r.ByExt.Count > 0 && r.ByExt[0].Size > 0) maxExt = r.ByExt[0].Size;

            sb.AppendLine(Lang.T("<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><title>目录体检报告</title>"));
            sb.AppendLine("<style>");
            sb.AppendLine("*{box-sizing:border-box}body{margin:0;padding:32px 40px;background:#f6f7f9;color:#1f2328;font:14px/1.7 'Microsoft YaHei','Segoe UI',sans-serif}");
            sb.AppendLine("h1{font-size:22px;margin:0 0 4px}h2{font-size:16px;margin:36px 0 14px;padding-left:10px;border-left:4px solid #3b82f6}");
            sb.AppendLine(".path{color:#6b7280;font-size:13px;word-break:break-all;margin-bottom:24px}");
            sb.AppendLine(".cards{display:flex;gap:16px;flex-wrap:wrap}");
            sb.AppendLine(".card{flex:1;min-width:160px;background:#fff;border:1px solid #e5e7eb;border-radius:10px;padding:16px 18px}");
            sb.AppendLine(".card .k{font-size:12px;color:#6b7280;margin-bottom:6px}.card .v{font-size:22px;font-weight:600}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;background:#fff;border:1px solid #e5e7eb;border-radius:10px;overflow:hidden}");
            sb.AppendLine("th,td{padding:9px 14px;text-align:left;border-bottom:1px solid #f0f1f3;font-size:13px}");
            sb.AppendLine("th{background:#fafbfc;font-weight:600;color:#4b5563;font-size:12px}tr:last-child td{border-bottom:none}");
            sb.AppendLine("td.num{text-align:right;font-variant-numeric:tabular-nums;white-space:nowrap}");
            sb.AppendLine("td.path{color:#6b7280;font-size:12px;word-break:break-all}");
            sb.AppendLine(".bar{height:8px;background:#eef2f7;border-radius:4px;overflow:hidden;min-width:120px}");
            sb.AppendLine(".bar i{display:block;height:100%;background:linear-gradient(90deg,#3b82f6,#60a5fa);border-radius:4px}");
            sb.AppendLine(".foot{margin-top:40px;color:#9ca3af;font-size:12px}");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine(Lang.T("<h1>目录体检报告</h1>"));
            sb.AppendLine("<div class=\"path\">" + Util.Esc(r.Root) + "</div>");

            sb.AppendLine("<div class=\"cards\">");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">文件总数</div><div class=\"v\">") + r.TotalFiles.ToString("N0") + "</div></div>");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">占用空间</div><div class=\"v\">") + Util.HumanSize(r.TotalSize) + "</div></div>");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">文件类型</div><div class=\"v\">") + r.ByExt.Count + Lang.T(" 种</div></div>"));
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">扫描耗时</div><div class=\"v\">") + r.ElapsedSec + Lang.T(" 秒</div></div>"));
            sb.AppendLine("</div>");

            sb.AppendLine(Lang.T("<h2>空间被谁占了（按文件类型）</h2>"));
            sb.AppendLine(Lang.T("<table><tr><th style=\"width:130px\">类型</th><th style=\"width:90px\">文件数</th><th style=\"width:110px\">占用</th><th>占比</th><th style=\"width:70px\">份额</th></tr>"));
            int shown = 0;
            foreach (var e in r.ByExt)
            {
                if (shown >= 20) break;
                double w = Math.Round(e.Size / maxExt * 100, 1);
                if (w < 0.5) w = 0.5;
                double pct = r.TotalSize > 0 ? Math.Round(e.Size / r.TotalSize * 100, 1) : 0;
                sb.AppendLine("<tr><td>" + Util.Esc(e.Ext) + "</td><td class=\"num\">" + e.Count.ToString("N0") +
                              "</td><td class=\"num\">" + Util.HumanSize(e.Size) +
                              "</td><td><div class=\"bar\"><i style=\"width:" + w.ToString("0.0", CultureInfo.InvariantCulture) + "%\"></i></div></td>" +
                              "<td class=\"num\">" + pct.ToString("0.0") + "%</td></tr>");
                shown++;
            }
            sb.AppendLine("</table>");

            sb.AppendLine(Lang.T("<h2>最大的 20 个文件</h2>"));
            sb.AppendLine(Lang.T("<table><tr><th style=\"width:60px\">#</th><th>文件</th><th style=\"width:110px\">大小</th><th style=\"width:150px\">修改时间</th></tr>"));
            int rank = 0;
            foreach (var f in r.TopFiles)
            {
                rank++;
                sb.AppendLine("<tr><td class=\"num\">" + rank + "</td><td class=\"path\">" + Util.Esc(f.FullPath) +
                              "</td><td class=\"num\">" + Util.HumanSize(f.Size) +
                              "</td><td class=\"num\">" + f.Mtime.ToString("yyyy-MM-dd HH:mm") + "</td></tr>");
            }
            sb.AppendLine("</table>");

            if (r.ByYear.Count > 0)
            {
                sb.AppendLine(Lang.T("<h2>按修改年份分布</h2>"));
                sb.AppendLine(Lang.T("<table><tr><th style=\"width:110px\">年份</th><th style=\"width:100px\">文件数</th><th style=\"width:120px\">占用</th><th style=\"width:80px\">份额</th></tr>"));
                foreach (var y in r.ByYear)
                {
                    double p = r.TotalSize > 0 ? Math.Round(y.Size / r.TotalSize * 100, 1) : 0;
                    sb.AppendLine("<tr><td>" + y.Year + Lang.T(" 年</td><td class=\"num\">") + y.Count.ToString("N0") +
                                  "</td><td class=\"num\">" + Util.HumanSize(y.Size) +
                                  "</td><td class=\"num\">" + p.ToString("0.0") + "%</td></tr>");
                }
                sb.AppendLine("</table>");
            }

            sb.AppendLine(Lang.T("<div class=\"foot\">生成时间：") + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Lang.T(" ｜ 目录体检 v1.1"));
            if (r.Skipped > 0) sb.AppendLine(Lang.T(" ｜ 有 ") + r.Skipped + Lang.T(" 个文件夹因权限不足被跳过"));
            sb.AppendLine("</div></body></html>");
            return sb.ToString();
        }
    }

    // ============================================================
    //  二、素材信息卡
    // ============================================================
    public class MediaItem
    {
        public string Rel;
        public string Name;
        public string Kind;
        public double Size;
        public TimeSpan? Dur;
        public int? W;
        public int? H;
        public double? Fps;
        public double? Bitrate;
        public DateTime? Taken;
        public DateTime Mtime;
    }

    public class MediaScanResult
    {
        public string Root;
        public List<MediaItem> Items = new List<MediaItem>();
        public double ElapsedSec;
        public int VideoCount;
        public int ImageCount;
        public TimeSpan TotalDur;
        public int MaxW;
        public int MaxH;
    }

    // 通过 Shell.Application COM 读 Windows 属性系统
    internal class ShellProps : IDisposable
    {
        private object _shell;
        private Dictionary<string, object> _cache = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        public ShellProps()
        {
            try
            {
                Type t = Type.GetTypeFromProgID("Shell.Application");
                if (t != null) _shell = Activator.CreateInstance(t);
            }
            catch { _shell = null; }
        }

        private object GetNamespace(string dir)
        {
            object ns = null;
            if (_cache.TryGetValue(dir, out ns)) return ns;
            try
            {
                if (_shell != null)
                    ns = _shell.GetType().InvokeMember("Namespace", BindingFlags.InvokeMethod, null, _shell, new object[] { dir });
            }
            catch { ns = null; }
            _cache[dir] = ns;
            return ns;
        }

        public object Get(string dir, string name, string prop)
        {
            try
            {
                object ns = GetNamespace(dir);
                if (ns == null) return null;
                object item = ns.GetType().InvokeMember("ParseName", BindingFlags.InvokeMethod, null, ns, new object[] { name });
                if (item == null) return null;
                return item.GetType().InvokeMember("ExtendedProperty", BindingFlags.InvokeMethod, null, item, new object[] { prop });
            }
            catch { return null; }
        }

        public void Dispose()
        {
            if (_shell != null)
            {
                try { Marshal.ReleaseComObject(_shell); } catch { }
                _shell = null;
            }
        }
    }

    public static class MediaScanner
    {
        private static readonly string[] VideoExt = { ".mp4", ".mov", ".mkv", ".avi", ".m4v", ".wmv", ".flv", ".webm", ".mts", ".m2ts", ".3gp", ".ts", ".mpg", ".mpeg" };
        private static readonly string[] ImageExt = { ".jpg", ".jpeg", ".png", ".heic", ".heif", ".dng", ".cr2", ".cr3", ".nef", ".arw", ".raf", ".tif", ".tiff", ".bmp", ".webp" };

        public static MediaScanResult Scan(string root, Action<int> progress)
        {
            var res = new MediaScanResult();
            res.Root = root;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            var raw = new List<MediaItem>();
            var dirs = new List<string>();
            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                string cur = stack.Pop();
                try
                {
                    var di = new DirectoryInfo(cur);
                    foreach (var fi in di.EnumerateFiles())
                    {
                        string ext = fi.Extension.ToLower();
                        string kind = null;
                        if (Array.IndexOf(VideoExt, ext) >= 0) kind = Lang.T("视频");
                        else if (Array.IndexOf(ImageExt, ext) >= 0) kind = Lang.T("图片");
                        if (kind == null) continue;

                        string rel = fi.FullName.Substring(root.Length).TrimStart('\\');
                        raw.Add(new MediaItem { Rel = rel, Name = fi.Name, Kind = kind, Size = fi.Length, Mtime = fi.LastWriteTime });
                        dirs.Add(fi.DirectoryName);
                    }
                    foreach (var sub in di.EnumerateDirectories())
                    {
                        if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        stack.Push(sub.FullName);
                    }
                }
                catch { }
            }

            var props = new ShellProps();
            try
            {
                for (int i = 0; i < raw.Count; i++)
                {
                    var it = raw[i];
                    string dir = System.IO.Path.GetDirectoryName(System.IO.Path.Combine(root, it.Rel));

                    object v = props.Get(dir, it.Name, "System.Media.Duration");
                    if (v != null)
                    {
                        try
                        {
                            ulong ticks = Convert.ToUInt64(v, CultureInfo.InvariantCulture);
                            if (ticks > 0) it.Dur = TimeSpan.FromTicks((long)ticks);
                        }
                        catch { }
                    }

                    object w = props.Get(dir, it.Name, "System.Video.FrameWidth");
                    object h = props.Get(dir, it.Name, "System.Video.FrameHeight");
                    if (w == null) w = props.Get(dir, it.Name, "System.Image.HorizontalSize");
                    if (h == null) h = props.Get(dir, it.Name, "System.Image.VerticalSize");
                    try { if (w != null) it.W = Convert.ToInt32(w, CultureInfo.InvariantCulture); } catch { }
                    try { if (h != null) it.H = Convert.ToInt32(h, CultureInfo.InvariantCulture); } catch { }

                    object f = props.Get(dir, it.Name, "System.Video.FrameRate");
                    if (f != null)
                    {
                        try
                        {
                            double fps = Convert.ToDouble(f, CultureInfo.InvariantCulture);
                            if (fps > 1000) fps = fps / 1000.0;
                            if (fps > 0) it.Fps = fps;
                        }
                        catch { }
                    }

                    object b = props.Get(dir, it.Name, "System.Video.TotalBitrate");
                    if (b != null)
                    {
                        try
                        {
                            double br = Convert.ToDouble(b, CultureInfo.InvariantCulture);
                            if (br > 0) it.Bitrate = br;
                        }
                        catch { }
                    }

                    object t = props.Get(dir, it.Name, "System.Photo.DateTaken");
                    if (t != null)
                    {
                        try
                        {
                            DateTime dt = Convert.ToDateTime(t, CultureInfo.InvariantCulture);
                            if (dt.Year > 1990) it.Taken = dt;
                        }
                        catch { }
                    }

                    if (progress != null && (i % 10) == 0) progress(i + 1);
                }
            }
            finally
            {
                props.Dispose();
            }

            res.Items = raw;
            res.VideoCount = raw.Count(x => x.Kind == Lang.T("视频"));
            res.ImageCount = raw.Count(x => x.Kind == Lang.T("图片"));
            res.TotalDur = TimeSpan.FromTicks(raw.Where(x => x.Dur.HasValue).Sum(x => x.Dur.Value.Ticks));
            foreach (var it in raw)
            {
                if (it.W.HasValue && it.H.HasValue)
                {
                    long px = (long)it.W.Value * it.H.Value;
                    long best = (long)res.MaxW * res.MaxH;
                    if (px > best) { res.MaxW = it.W.Value; res.MaxH = it.H.Value; }
                }
            }
            sw.Stop();
            res.ElapsedSec = Math.Round(sw.Elapsed.TotalSeconds, 1);
            return res;
        }

        public static string BuildCsv(MediaScanResult r)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Lang.T("文件,类型,大小(字节),时长(秒),宽,高,帧率,码率(Mbps),拍摄时间,修改时间"));
            foreach (var it in r.Items)
            {
                sb.Append(Quote(it.Rel)).Append(',');
                sb.Append(Quote(it.Kind)).Append(',');
                sb.Append(((long)it.Size).ToString()).Append(',');
                sb.Append(it.Dur.HasValue ? ((long)it.Dur.Value.TotalSeconds).ToString() : "").Append(',');
                sb.Append(it.W.HasValue ? it.W.Value.ToString() : "").Append(',');
                sb.Append(it.H.HasValue ? it.H.Value.ToString() : "").Append(',');
                sb.Append(it.Fps.HasValue ? it.Fps.Value.ToString("0.##", CultureInfo.InvariantCulture) : "").Append(',');
                sb.Append(it.Bitrate.HasValue ? (it.Bitrate.Value / 1048576.0).ToString("0.##", CultureInfo.InvariantCulture) : "").Append(',');
                sb.Append(it.Taken.HasValue ? it.Taken.Value.ToString("yyyy-MM-dd HH:mm:ss") : "").Append(',');
                sb.AppendLine(it.Mtime.ToString("yyyy-MM-dd HH:mm:ss"));
            }
            return sb.ToString();
        }

        private static string Quote(string s)
        {
            if (s == null) return "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        public static string BuildHtml(MediaScanResult r)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Lang.T("<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><title>素材信息卡</title>"));
            sb.AppendLine("<style>");
            sb.AppendLine("*{box-sizing:border-box}body{margin:0;padding:32px 40px;background:#f6f7f9;color:#1f2328;font:13px/1.6 'Microsoft YaHei','Segoe UI',sans-serif}");
            sb.AppendLine("h1{font-size:22px;margin:0 0 4px}.path{color:#6b7280;font-size:13px;word-break:break-all;margin-bottom:22px}");
            sb.AppendLine(".cards{display:flex;gap:14px;flex-wrap:wrap;margin-bottom:26px}");
            sb.AppendLine(".card{flex:1;min-width:140px;background:#fff;border:1px solid #e5e7eb;border-radius:10px;padding:14px 16px}");
            sb.AppendLine(".card .k{font-size:12px;color:#6b7280;margin-bottom:5px}.card .v{font-size:20px;font-weight:600}");
            sb.AppendLine(".tip{color:#9ca3af;font-size:12px;margin-bottom:10px}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;background:#fff;border:1px solid #e5e7eb;border-radius:10px;overflow:hidden}");
            sb.AppendLine("th,td{padding:8px 12px;text-align:left;border-bottom:1px solid #f0f1f3;font-size:12.5px;white-space:nowrap}");
            sb.AppendLine("th{background:#fafbfc;font-weight:600;color:#4b5563;cursor:pointer;user-select:none}");
            sb.AppendLine("th:hover{background:#f0f4fa}th:after{content:' ⇅';color:#c3c8d0;font-size:11px}");
            sb.AppendLine("tr:last-child td{border-bottom:none}tr:hover td{background:#fafcff}");
            sb.AppendLine("td.num{text-align:right;font-variant-numeric:tabular-nums}");
            sb.AppendLine("td.name{white-space:normal;word-break:break-all;max-width:420px}");
            sb.AppendLine(".tag{display:inline-block;padding:1px 7px;border-radius:4px;font-size:11px}");
            sb.AppendLine(".v-tag{background:#eef4ff;color:#2563eb}.i-tag{background:#f0fdf4;color:#16a34a}");
            sb.AppendLine(".na{color:#c0c4cc}.foot{margin-top:30px;color:#9ca3af;font-size:12px}");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine(Lang.T("<h1>素材信息卡</h1>"));
            sb.AppendLine("<div class=\"path\">" + Util.Esc(r.Root) + "</div>");
            sb.AppendLine("<div class=\"cards\">");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">视频 / 图片</div><div class=\"v\">") + r.VideoCount + " / " + r.ImageCount + "</div></div>");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">总大小</div><div class=\"v\">") + Util.HumanSize(r.Items.Sum(x => x.Size)) + "</div></div>");
            string durText = "—";
            if (r.TotalDur.TotalSeconds > 0)
                durText = r.TotalDur.TotalHours >= 1 ? r.TotalDur.TotalHours.ToString("N1") + Lang.T(" 小时") : r.TotalDur.TotalMinutes.ToString("N1") + Lang.T(" 分钟");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">视频总时长</div><div class=\"v\">") + durText + "</div></div>");
            string resText = r.MaxW > 0 ? r.MaxW + "×" + r.MaxH : "—";
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">最高分辨率</div><div class=\"v\">") + resText + "</div></div>");
            sb.AppendLine(Lang.T("<div class=\"card\"><div class=\"k\">读取耗时</div><div class=\"v\">") + r.ElapsedSec + Lang.T(" 秒</div></div>"));
            sb.AppendLine("</div>");

            sb.AppendLine(Lang.T("<div class=\"tip\">点表头可以按这一列排序。“—”表示 Windows 没读到这项信息，文件本身没问题。</div>"));
            sb.AppendLine("<table id=\"t\"><thead><tr>");
            sb.AppendLine(Lang.T("<th onclick=\"sortBy(0,false)\">文件</th><th onclick=\"sortBy(1,false)\">类型</th><th onclick=\"sortBy(2,true)\">大小</th>"));
            sb.AppendLine(Lang.T("<th onclick=\"sortBy(3,true)\">时长</th><th onclick=\"sortBy(4,true)\">分辨率</th><th onclick=\"sortBy(5,true)\">帧率</th>"));
            sb.AppendLine(Lang.T("<th onclick=\"sortBy(6,true)\">码率</th><th onclick=\"sortBy(7,true)\">拍摄时间</th><th onclick=\"sortBy(8,true)\">修改时间</th>"));
            sb.AppendLine("</tr></thead><tbody>");

            foreach (var it in r.Items)
            {
                string durStr = "<span class=\"na\">—</span>";
                double durVal = -1;
                if (it.Dur.HasValue) { durStr = Util.TimeText(it.Dur.Value); durVal = Math.Round(it.Dur.Value.TotalSeconds, 1); }

                string resStr = "<span class=\"na\">—</span>";
                long resVal = -1;
                if (it.W.HasValue && it.H.HasValue) { resStr = it.W.Value + "×" + it.H.Value; resVal = (long)it.W.Value * it.H.Value; }

                string fpsStr = "<span class=\"na\">—</span>";
                double fpsVal = -1;
                if (it.Fps.HasValue) { fpsStr = it.Fps.Value.ToString("0.##") + " fps"; fpsVal = Math.Round(it.Fps.Value, 2); }

                string brStr = "<span class=\"na\">—</span>";
                double brVal = -1;
                if (it.Bitrate.HasValue) { brStr = (it.Bitrate.Value / 1048576.0).ToString("0.0") + " Mbps"; brVal = Math.Round(it.Bitrate.Value / 1048576.0, 2); }

                string takenStr = "<span class=\"na\">—</span>";
                long takenVal = 0;
                if (it.Taken.HasValue) { takenStr = it.Taken.Value.ToString("yyyy-MM-dd HH:mm"); takenVal = long.Parse(it.Taken.Value.ToString("yyyyMMddHHmm")); }

                string tag = it.Kind == Lang.T("视频")
                    ? Lang.T("<span class=\"tag v-tag\">视频</span>")
                    : Lang.T("<span class=\"tag i-tag\">图片</span>");

                sb.AppendLine("<tr>");
                sb.AppendLine("<td class=\"name\" data-v=\"" + Util.Esc(it.Rel) + "\">" + Util.Esc(it.Rel) + "</td>");
                sb.AppendLine("<td data-v=\"" + it.Kind + "\">" + tag + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + (long)it.Size + "\">" + Util.HumanSize(it.Size) + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + durVal.ToString(CultureInfo.InvariantCulture) + "\">" + durStr + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + resVal + "\">" + resStr + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + fpsVal.ToString(CultureInfo.InvariantCulture) + "\">" + fpsStr + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + brVal.ToString(CultureInfo.InvariantCulture) + "\">" + brStr + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + takenVal + "\">" + takenStr + "</td>");
                sb.AppendLine("<td class=\"num\" data-v=\"" + long.Parse(it.Mtime.ToString("yyyyMMddHHmm")) + "\">" + it.Mtime.ToString("yyyy-MM-dd HH:mm") + "</td>");
                sb.AppendLine("</tr>");
            }
            sb.AppendLine("</tbody></table>");
            sb.AppendLine(Lang.T("<div class=\"foot\">生成时间：") + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Lang.T(" ｜ 素材信息卡 v1.1</div>"));
            sb.AppendLine("<script>");
            sb.AppendLine("function sortBy(idx,numeric){");
            sb.AppendLine("var tb=document.getElementById('t').tBodies[0];var rows=[].slice.call(tb.rows);");
            sb.AppendLine("var cur=tb.getAttribute('data-s')||'';var dir=(cur===idx+'1')?-1:1;tb.setAttribute('data-s',idx+(dir===1?'1':'0'));");
            sb.AppendLine("rows.sort(function(a,b){var x=a.cells[idx].getAttribute('data-v')||'';var y=b.cells[idx].getAttribute('data-v')||'';");
            sb.AppendLine("if(numeric){x=parseFloat(x);y=parseFloat(y);if(isNaN(x))x=-999999;if(isNaN(y))y=-999999;return (x-y)*dir;}");
            sb.AppendLine("return String(x).localeCompare(String(y),'zh')*dir;});");
            sb.AppendLine("rows.forEach(function(r){tb.appendChild(r);});}");
            sb.AppendLine("</script></body></html>");
            return sb.ToString();
        }
    }

    // ============================================================
    //  三、安全重命名
    // ============================================================
    public class RenamePlanItem
    {
        public string OldName;
        public string NewName;
        public DateTime Time;
        public string Source;
        public bool Changed;
    }

    public class RenameRecord
    {
        public string NewName;
        public string OldName;
    }

    public static class Renamer
    {
        public static List<RenamePlanItem> BuildPlan(string root, string prefix, bool fast, Action<int> progress)
        {
            var items = new List<RenamePlanItem>();
            var di = new DirectoryInfo(root);
            foreach (var fi in di.GetFiles())
            {
                if ((fi.Attributes & FileAttributes.Hidden) != 0) continue;
                if ((fi.Attributes & FileAttributes.System) != 0) continue;
                if (fi.Name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                items.Add(new RenamePlanItem
                {
                    OldName = fi.Name,
                    Time = fi.LastWriteTime,
                    Source = Lang.T("修改时间"),
                    NewName = null,
                    Changed = false
                });
                if (progress != null && items.Count % 200 == 0) progress(items.Count);
            }

            if (!fast && items.Count > 0)
            {
                var props = new ShellProps();
                try
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        object v = props.Get(root, items[i].OldName, "System.Photo.DateTaken");
                        if (v != null)
                        {
                            try
                            {
                                DateTime dt = Convert.ToDateTime(v, CultureInfo.InvariantCulture);
                                if (dt.Year > 1990)
                                {
                                    items[i].Time = dt;
                                    items[i].Source = Lang.T("拍摄时间");
                                }
                            }
                            catch { }
                        }
                        if (progress != null && i % 20 == 0) progress(i + 1);
                    }
                }
                finally { props.Dispose(); }
            }

            items = items.OrderBy(x => x.Time).ThenBy(x => x.OldName).ToList();

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in items)
            {
                string ext = System.IO.Path.GetExtension(it.OldName);
                string stamp = it.Time.ToString("yyyyMMdd_HHmmss");
                string baseName = string.IsNullOrWhiteSpace(prefix) ? stamp : prefix.Trim('_') + "_" + stamp;

                string candidate = baseName + ext;
                int n = 1;
                while (true)
                {
                    bool conflict = used.Contains(candidate);
                    if (!conflict)
                    {
                        string full = System.IO.Path.Combine(root, candidate);
                        if (File.Exists(full) && !string.Equals(candidate, it.OldName, StringComparison.OrdinalIgnoreCase))
                            conflict = true;
                    }
                    if (!conflict) break;
                    n++;
                    candidate = baseName + "_" + n.ToString("00") + ext;
                }
                used.Add(candidate);
                it.NewName = candidate;
                it.Changed = !string.Equals(candidate, it.OldName, StringComparison.Ordinal);
            }
            return items;
        }

        public static List<RenameRecord> Apply(string root, List<RenamePlanItem> plan, List<string> errors)
        {
            var records = new List<RenameRecord>();
            foreach (var p in plan)
            {
                if (!p.Changed) continue;
                try
                {
                    string src = System.IO.Path.Combine(root, p.OldName);
                    string dst = System.IO.Path.Combine(root, p.NewName);
                    if (File.Exists(dst))
                    {
                        if (errors != null) errors.Add(p.OldName + " → " + p.NewName + Lang.T("：目标已存在，跳过"));
                        continue;
                    }
                    File.Move(src, dst);
                    records.Add(new RenameRecord { NewName = p.NewName, OldName = p.OldName });
                }
                catch (Exception ex)
                {
                    if (errors != null) errors.Add(p.OldName + "：" + ex.Message);
                }
            }
            return records;
        }

        public static void Undo(string root, List<RenameRecord> records, List<string> errors)
        {
            for (int i = records.Count - 1; i >= 0; i--)
            {
                var r = records[i];
                try
                {
                    string src = System.IO.Path.Combine(root, r.NewName);
                    string dst = System.IO.Path.Combine(root, r.OldName);
                    if (File.Exists(src) && !File.Exists(dst))
                        File.Move(src, dst);
                }
                catch (Exception ex)
                {
                    if (errors != null) errors.Add(r.NewName + "：" + ex.Message);
                }
            }
        }

        // 生成一个双击即可撤销的 bat（GBK 编码，兼容中文文件名）
        public static string WriteUndoScript(string root, List<RenameRecord> records, string stamp)
        {
            if (records == null || records.Count == 0) return null;
            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("chcp 936 >nul 2>nul");
            sb.AppendLine("cd /d \"%~dp0\"");
            sb.AppendLine(Lang.T("echo 正在撤销重命名（") + records.Count + Lang.T(" 个文件）..."));
            sb.AppendLine("echo.");
            for (int i = records.Count - 1; i >= 0; i--)
            {
                var r = records[i];
                sb.AppendLine("ren \"" + r.NewName.Replace("%", "%%") + "\" \"" + r.OldName.Replace("%", "%%") + "\"");
            }
            sb.AppendLine("echo.");
            sb.AppendLine(Lang.T("echo 撤销完成。按任意键关闭。"));
            sb.AppendLine("pause >nul");
            string path = System.IO.Path.Combine(root, Lang.T("撤销重命名_") + stamp + ".bat");
            File.WriteAllText(path, sb.ToString(), Encoding.GetEncoding(936));
            return path;
        }

        public static string WritePlanCsv(string root, List<RenamePlanItem> plan, string stamp)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Lang.T("原名,新名,依据,时间"));
            foreach (var p in plan)
            {
                sb.AppendLine(Csv(p.OldName) + "," + Csv(p.NewName) + "," + Csv(p.Source) + "," + p.Time.ToString("yyyy-MM-dd HH:mm:ss"));
            }
            string path = System.IO.Path.Combine(root, Lang.T("重命名预览_") + stamp + ".csv");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            return path;
        }

        private static string Csv(string s)
        {
            if (s == null) return "";
            if (s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0) return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }
}