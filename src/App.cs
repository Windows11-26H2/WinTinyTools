// WinTinyTools.exe
// 界面层：WinForms 三页应用，引用 WinTinyTools.Core.dll 完成全部实际工作。
// 编译：csc /target:winexe /out:WinTinyTools.exe /r:WinTinyTools.Core.dll App.cs

using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinTinyTools.Core;

namespace WinTinyTools.App
{
    static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Lang.LoadSettings();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], "--lang", StringComparison.OrdinalIgnoreCase)) Lang.Set(args[i + 1]);
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args));
        }
    }

    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(246, 247, 249);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(228, 231, 236);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentSoft = Color.FromArgb(238, 244, 255);
        public static readonly Color TextMain = Color.FromArgb(31, 35, 40);
        public static readonly Color TextSub = Color.FromArgb(107, 114, 128);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);
        public static readonly Color Ok = Color.FromArgb(22, 163, 74);

        public static Font F(float size) { return new Font("Microsoft YaHei", size); }
        public static Font FB(float size) { return new Font("Microsoft YaHei", size, FontStyle.Bold); }
    }

    static class Ui
    {
        public static Button PrimaryButton(string text, int width)
        {
            var b = new Button();
            b.Text = text;
            b.Font = Theme.F(9f);
            b.Width = Math.Max(width, TextRenderer.MeasureText(text, b.Font).Width + 30);
            b.Height = 32;
            b.Dock = DockStyle.Right;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Theme.Accent;
            b.ForeColor = Color.White;
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(8, 0, 0, 0);
            return b;
        }

        public static Button GhostButton(string text, int width)
        {
            var b = new Button();
            b.Text = text;
            b.Font = Theme.F(9f);
            b.Width = Math.Max(width, TextRenderer.MeasureText(text, b.Font).Width + 30);
            b.Height = 32;
            b.Dock = DockStyle.Right;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Theme.Border;
            b.BackColor = Color.White;
            b.ForeColor = Theme.TextMain;
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(8, 0, 0, 0);
            return b;
        }

        public static TextBox PathBox()
        {
            var t = new TextBox();
            t.Dock = DockStyle.Fill;
            t.Font = Theme.F(9.5f);
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Color.White;
            return t;
        }

        public static Panel StatCard(string caption, out Label valueLabel)
        {
            var p = new Panel();
            p.Dock = DockStyle.Fill;
            p.BackColor = Color.White;
            p.Margin = new Padding(0, 0, 10, 0);
            p.Paint += delegate (object s, PaintEventArgs e)
            {
                var pp = (Panel)s;
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, pp.Width - 1, pp.Height - 1);
            };

            var k = new Label();
            k.Text = caption;
            k.AutoSize = true;
            k.ForeColor = Theme.TextSub;
            k.Font = Theme.F(8.5f);
            k.Location = new Point(14, 12);

            var v = new Label();
            v.Text = "—";
            v.AutoSize = true;
            v.ForeColor = Theme.TextMain;
            v.Font = Theme.FB(15f);
            v.Location = new Point(14, 34);

            p.Controls.Add(k);
            p.Controls.Add(v);
            valueLabel = v;
            return p;
        }

        public static ListView DataList()
        {
            var lv = new ListView();
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = false;
            lv.HideSelection = false;
            lv.MultiSelect = false;
            lv.BorderStyle = BorderStyle.FixedSingle;
            lv.BackColor = Color.White;
            lv.Font = Theme.F(9f);
            lv.Dock = DockStyle.Fill;
            lv.ColumnClick += delegate (object s, ColumnClickEventArgs e)
            {
                var list = (ListView)s;
                var cmp = list.ListViewItemSorter as SortComparer;
                if (cmp != null && cmp.Column == e.Column) cmp.Ascending = !cmp.Ascending;
                else
                {
                    cmp = new SortComparer();
                    cmp.Column = e.Column;
                    cmp.Ascending = true;
                }
                list.ListViewItemSorter = cmp;
                list.Sort();
            };
            return lv;
        }
    }

    // 通用排序器：按 Tag 里的对象 + 列索引比较，Tag 必须是有 SortKey(col) 的类型
    public interface ISortable
    {
        IComparable SortKey(int column);
    }

    class SortComparer : IComparer
    {
        public int Column;
        public bool Ascending = true;

        public int Compare(object x, object y)
        {
            var a = ((ListViewItem)x).Tag as ISortable;
            var b = ((ListViewItem)y).Tag as ISortable;
            int r;
            if (a == null || b == null) r = 0;
            else
            {
                var ka = a.SortKey(Column);
                var kb = b.SortKey(Column);
                if (ka == null && kb == null) r = 0;
                else if (ka == null) r = -1;
                else if (kb == null) r = 1;
                else r = ka.CompareTo(kb);
            }
            return Ascending ? r : -r;
        }
    }

    // ============================================================
    //  主窗体
    // ============================================================
    public class MainForm : Form
    {
        private Panel nav;
        private Panel content;
        private List<Button> navButtons = new List<Button>();
        private List<UserControl> pages = new List<UserControl>();

        public MainForm() : this(new string[0]) { }

        public MainForm(string[] args)
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Text = Lang.T("Windows 小工具集");
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1180, 760);
            MinimumSize = new Size(1000, 660);
            BackColor = Theme.Bg;
            Font = Theme.F(9f);

            content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Bg;
            Controls.Add(content);

            nav = new Panel();
            nav.Dock = DockStyle.Left;
            nav.Width = 200;
            nav.BackColor = Color.White;
            nav.Paint += delegate (object s, PaintEventArgs e)
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, nav.Width - 1, 0, nav.Width - 1, nav.Height);
            };
            Controls.Add(nav);

            BuildNav();

            pages.Add(new PageAudit());
            pages.Add(new PageMedia());
            pages.Add(new PageRename());
            foreach (var p in pages)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                content.Controls.Add(p);
            }

            int pageIdx = 0;
            if (args != null)
            {
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (args[i] == "--page")
                    {
                        int n;
                        if (int.TryParse(args[i + 1], out n)) pageIdx = Math.Max(0, Math.Min(2, n - 1));
                    }
                }
            }
            SelectPage(pageIdx);

            // 支持命令行/拖放打开：WinTinyTools.exe "D:\素材"  或  --scan "D:\素材"
            string initial = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length - 1; i++)
                {
                    if (args[i] == "--scan") { initial = args[i + 1]; break; }
                }
                if (string.IsNullOrEmpty(initial) && args.Length >= 1 && Directory.Exists(args[0])) initial = args[0];
            }

            if (!string.IsNullOrEmpty(initial))
            {
                string p0 = initial;
                int pi = pageIdx;
                Shown += delegate
                {
                    if (pi == 0) { var pa = pages[0] as PageAudit; if (pa != null) pa.BeginScan(p0); }
                    else if (pi == 1) { var pm = pages[1] as PageMedia; if (pm != null) pm.BeginScan(p0); }
                    else { var pr = pages[2] as PageRename; if (pr != null) pr.BeginPreview(p0); }
                };
            }
        }

        private void BuildNav()
        {
            var brand = new Label();
            brand.Text = Lang.T("小工具集");
            brand.Font = Theme.FB(14f);
            brand.ForeColor = Theme.TextMain;
            brand.AutoSize = true;
            brand.Location = new Point(22, 26);
            nav.Controls.Add(brand);

            var sub = new Label();
            sub.Text = "WinTinyTools";
            sub.Font = Theme.F(8f);
            sub.ForeColor = Theme.TextSub;
            sub.AutoSize = true;
            sub.Location = new Point(23, 56);
            nav.Controls.Add(sub);

            string[] names = { Lang.T("目录体检"), Lang.T("素材信息卡"), Lang.T("安全重命名") };
            for (int i = 0; i < names.Length; i++)
            {
                var b = new Button();
                b.Text = "   " + names[i];
                b.TextAlign = ContentAlignment.MiddleLeft;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderSize = 0;
                b.BackColor = Color.White;
                b.ForeColor = Theme.TextSub;
                b.Font = Theme.F(10f);
                b.Cursor = Cursors.Hand;
                b.Location = new Point(0, 100 + i * 48);
                b.Size = new Size(nav.Width, 44);
                b.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                b.Tag = i;
                b.Click += delegate (object s, EventArgs e)
                {
                    SelectPage((int)((Button)s).Tag);
                };
                nav.Controls.Add(b);
                navButtons.Add(b);
            }

            var ver = new Label();
            string pv = Application.ProductVersion;
            string[] ps = pv.Split('.');
            if (ps.Length >= 3) pv = ps[0] + "." + ps[1] + "." + ps[2];
            ver.Text = "v" + pv + "  ·  .NET 4.8";
            ver.Font = Theme.F(8f);
            ver.ForeColor = Color.FromArgb(156, 163, 175);
            ver.TextAlign = ContentAlignment.MiddleCenter;
            ver.Dock = DockStyle.Bottom;
            ver.Height = 48;
            ver.AutoEllipsis = true;
            ver.Cursor = Cursors.Default;
            nav.Controls.Add(ver);

            var lang = new Label();
            lang.Text = Lang.IsEnglish ? "\u4e2d\u6587" : "English";
            lang.Font = Theme.F(9f);
            lang.ForeColor = Theme.Accent;
            lang.AutoSize = true;
            lang.Cursor = Cursors.Hand;
            lang.Location = new Point(22, Math.Max(180, nav.Height - 92));
            nav.Resize += delegate { lang.Location = new Point(22, Math.Max(180, nav.Height - 92)); };
            lang.Click += delegate
            {
                bool toEnglish = !Lang.IsEnglish;
                Lang.Set(toEnglish ? "en" : "zh");
                Lang.SaveSettings();
                string tip = toEnglish
                    ? "Language changed to English. The app will restart now."
                    : "\u8bed\u8a00\u5df2\u5207\u6362\u4e3a\u4e2d\u6587\uff0c\u7a0b\u5e8f\u5c06\u91cd\u65b0\u542f\u52a8\u3002";
                MessageBox.Show(tip, toEnglish ? "Language" : "\u8bed\u8a00",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath);
                    psi.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath);
                    System.Diagnostics.Process.Start(psi);
                }
                catch { }
                Application.Exit();
            };
            nav.Controls.Add(lang);
        }

        private void SelectPage(int idx)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                bool on = (i == idx);
                pages[i].Visible = on;
                navButtons[i].BackColor = on ? Theme.AccentSoft : Color.White;
                navButtons[i].ForeColor = on ? Theme.Accent : Theme.TextSub;
                navButtons[i].Font = on ? Theme.FB(10f) : Theme.F(10f);
            }
            pages[idx].BringToFront();
        }
    }

    // ============================================================
    //  页面一：目录体检
    // ============================================================
    public class PageAudit : UserControl
    {
        private TextBox txtPath;
        private Button btnBrowse, btnScan, btnExport;
        private ProgressBar bar;
        private Label lblStatus;
        private Label lbFiles, lbSize, lbTypes, lbTime;
        private ListView list;
        private AuditResult last;

        public PageAudit()
        {
            BackColor = Theme.Bg;
            Padding = new Padding(30, 24, 30, 20);
            Build();
        }

        private void Build()
        {
            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 7;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(root);

            var title = new Label();
            title.Text = Lang.T("目录体检");
            title.Font = Theme.FB(17f);
            title.ForeColor = Theme.TextMain;
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 2);
            root.Controls.Add(title, 0, 0);

            var desc = new Label();
            desc.Text = Lang.T("扫描一个文件夹，说清楚空间到底被谁占了。只读，不会改动任何文件。");
            desc.Font = Theme.F(9f);
            desc.ForeColor = Theme.TextSub;
            desc.AutoSize = true;
            desc.Margin = new Padding(0, 0, 0, 10);
            root.Controls.Add(desc, 0, 1);

            var row = new Panel();
            row.Dock = DockStyle.Fill;
            row.Margin = new Padding(0);
            txtPath = Ui.PathBox();
            btnScan = Ui.PrimaryButton(Lang.T("开始扫描"), 104);
            btnBrowse = Ui.GhostButton(Lang.T("浏览..."), 82);
            row.Controls.Add(txtPath);
            row.Controls.Add(btnBrowse);
            row.Controls.Add(btnScan);
            root.Controls.Add(row, 0, 2);

            bar = new ProgressBar();
            bar.Dock = DockStyle.Fill;
            bar.Style = ProgressBarStyle.Marquee;
            bar.MarqueeAnimationSpeed = 28;
            bar.Visible = false;
            bar.Margin = new Padding(0, 2, 0, 2);
            root.Controls.Add(bar, 0, 3);

            var cards = new TableLayoutPanel();
            cards.Dock = DockStyle.Fill;
            cards.ColumnCount = 4;
            cards.RowCount = 1;
            cards.Margin = new Padding(0, 6, 0, 10);
            for (int i = 0; i < 4; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            cards.Controls.Add(Ui.StatCard(Lang.T("文件总数"), out lbFiles), 0, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("占用空间"), out lbSize), 1, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("文件类型"), out lbTypes), 2, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("扫描耗时"), out lbTime), 3, 0);
            root.Controls.Add(cards, 0, 4);

            list = Ui.DataList();
            list.Columns.Add(Lang.T("类型"), 150);
            list.Columns.Add(Lang.T("文件数"), 100, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("占用"), 120, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("份额"), 90, HorizontalAlignment.Right);
            list.Margin = new Padding(0);
            root.Controls.Add(list, 0, 5);

            var bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            bottom.Margin = new Padding(0, 10, 0, 0);
            btnExport = Ui.PrimaryButton(Lang.T("导出 HTML 报告"), 140);
            btnExport.Enabled = false;
            lblStatus = new Label();
            lblStatus.Text = Lang.T("先选择文件夹，再点“开始扫描”。");
            lblStatus.Font = Theme.F(9f);
            lblStatus.ForeColor = Theme.TextSub;
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            bottom.Controls.Add(lblStatus);
            bottom.Controls.Add(btnExport);
            root.Controls.Add(bottom, 0, 6);

            btnBrowse.Click += BtnBrowse_Click;
            btnScan.Click += BtnScan_Click;
            btnExport.Click += BtnExport_Click;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = Lang.T("选择要体检的文件夹");
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog(this) == DialogResult.OK) txtPath.Text = dlg.SelectedPath;
            }
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            DoScan();
        }

        public void BeginScan(string path)
        {
            txtPath.Text = path;
            DoScan();
        }

        private async void DoScan()
        {
            string path = txtPath.Text.Trim();
            if (!Directory.Exists(path))
            {
                MessageBox.Show(Lang.T("这个文件夹不存在，请重新选择。"), Lang.T("提示"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            lblStatus.Text = Lang.T("正在扫描...");
            try
            {
                var prog = new Progress<int>(delegate (int n) { lblStatus.Text = Lang.T("已扫描 ") + n.ToString("N0") + Lang.T(" 个文件..."); });
                var res = await Task.Run(() => FolderAuditor.Scan(path, delegate (int n) { ((IProgress<int>)prog).Report(n); }));
                last = res;
                Fill(res);
                btnExport.Enabled = true;
                lblStatus.Text = Lang.T("完成：") + res.TotalFiles.ToString("N0") + Lang.T(" 个文件，") + Util.HumanSize(res.TotalSize) + Lang.T("，用时 ") + res.ElapsedSec + Lang.T(" 秒。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("扫描失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = Lang.T("扫描失败。");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void Fill(AuditResult r)
        {
            lbFiles.Text = r.TotalFiles.ToString("N0");
            lbSize.Text = Util.HumanSize(r.TotalSize);
            lbTypes.Text = r.ByExt.Count + Lang.T(" 种");
            lbTime.Text = r.ElapsedSec + Lang.T(" 秒");

            list.BeginUpdate();
            list.Items.Clear();
            foreach (var ext in r.ByExt)
            {
                var it = new ListViewItem(ext.Ext);
                it.SubItems.Add(ext.Count.ToString("N0"));
                it.SubItems.Add(Util.HumanSize(ext.Size));
                double pct = r.TotalSize > 0 ? ext.Size / r.TotalSize * 100 : 0;
                it.SubItems.Add(pct.ToString("0.0") + "%");
                it.Tag = new ExtRow(ext, pct);
                list.Items.Add(it);
            }
            list.EndUpdate();
        }

        private void SetBusy(bool busy)
        {
            btnScan.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            bar.Visible = busy;
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (last == null) return;
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = Lang.T("HTML 文件|*.html");
                dlg.FileName = Lang.T("目录体检_") + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html";
                try { dlg.InitialDirectory = last.Root; } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, FolderAuditor.BuildHtml(last), new UTF8Encoding(true));
                    if (MessageBox.Show(Lang.T("报告已保存，现在打开吗？"), Lang.T("完成"), MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        System.Diagnostics.Process.Start(dlg.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Lang.T("保存失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    // 目录体检列表行（用于排序）
    class ExtRow : ISortable
    {
        public ExtStat S;
        public double Pct;
        public ExtRow(ExtStat s, double p) { S = s; Pct = p; }

        public IComparable SortKey(int column)
        {
            switch (column)
            {
                case 0: return S.Ext;
                case 1: return S.Count;
                case 2: return S.Size;
                case 3: return Pct;
            }
            return null;
        }
    }

    // ============================================================
    //  页面二：素材信息卡
    // ============================================================
    public class PageMedia : UserControl
    {
        private TextBox txtPath;
        private Button btnBrowse, btnScan, btnHtml, btnCsv;
        private ProgressBar bar;
        private Label lblStatus;
        private Label lbCount, lbSize, lbDur, lbRes, lbTime;
        private ListView list;
        private MediaScanResult last;

        public PageMedia()
        {
            BackColor = Theme.Bg;
            Padding = new Padding(30, 24, 30, 20);
            Build();
        }

        private void Build()
        {
            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 7;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(root);

            var title = new Label();
            title.Text = Lang.T("素材信息卡");
            title.Font = Theme.FB(17f);
            title.ForeColor = Theme.TextMain;
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 2);
            root.Controls.Add(title, 0, 0);

            var desc = new Label();
            desc.Text = Lang.T("列出所有视频和照片的时长、分辨率、帧率、码率。点表头可以排序。");
            desc.Font = Theme.F(9f);
            desc.ForeColor = Theme.TextSub;
            desc.AutoSize = true;
            desc.Margin = new Padding(0, 0, 0, 10);
            root.Controls.Add(desc, 0, 1);

            var row = new Panel();
            row.Dock = DockStyle.Fill;
            txtPath = Ui.PathBox();
            btnScan = Ui.PrimaryButton(Lang.T("读取信息"), 104);
            btnBrowse = Ui.GhostButton(Lang.T("浏览..."), 82);
            row.Controls.Add(txtPath);
            row.Controls.Add(btnBrowse);
            row.Controls.Add(btnScan);
            root.Controls.Add(row, 0, 2);

            bar = new ProgressBar();
            bar.Dock = DockStyle.Fill;
            bar.Style = ProgressBarStyle.Marquee;
            bar.MarqueeAnimationSpeed = 28;
            bar.Visible = false;
            bar.Margin = new Padding(0, 2, 0, 2);
            root.Controls.Add(bar, 0, 3);

            var cards = new TableLayoutPanel();
            cards.Dock = DockStyle.Fill;
            cards.ColumnCount = 5;
            cards.RowCount = 1;
            cards.Margin = new Padding(0, 6, 0, 10);
            for (int i = 0; i < 5; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            cards.Controls.Add(Ui.StatCard(Lang.T("视频 / 图片"), out lbCount), 0, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("总大小"), out lbSize), 1, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("视频总时长"), out lbDur), 2, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("最高分辨率"), out lbRes), 3, 0);
            cards.Controls.Add(Ui.StatCard(Lang.T("读取耗时"), out lbTime), 4, 0);
            root.Controls.Add(cards, 0, 4);

            list = Ui.DataList();
            list.Columns.Add(Lang.T("文件"), 250);
            list.Columns.Add(Lang.T("类型"), 52);
            list.Columns.Add(Lang.T("大小"), 82, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("时长"), 70, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("分辨率"), 100, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("帧率"), 66, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("码率"), 80, HorizontalAlignment.Right);
            list.Columns.Add(Lang.T("拍摄时间"), 130, HorizontalAlignment.Right);
            if (Lang.IsEnglish)
            {
                list.Columns[0].Width = 190;
                list.Columns[1].Width = 62;
                list.Columns[2].Width = 84;
                list.Columns[3].Width = 76;
                list.Columns[4].Width = 110;
                list.Columns[5].Width = 94;
                list.Columns[6].Width = 84;
                list.Columns[7].Width = 104;
            }
            list.Margin = new Padding(0);
            root.Controls.Add(list, 0, 5);

            var bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            bottom.Margin = new Padding(0, 10, 0, 0);
            btnHtml = Ui.PrimaryButton(Lang.T("导出 HTML"), 110);
            btnCsv = Ui.GhostButton(Lang.T("导出 CSV"), 100);
            btnHtml.Enabled = false;
            btnCsv.Enabled = false;
            lblStatus = new Label();
            lblStatus.Text = Lang.T("先选择素材文件夹。");
            lblStatus.Font = Theme.F(9f);
            lblStatus.ForeColor = Theme.TextSub;
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            bottom.Controls.Add(lblStatus);
            bottom.Controls.Add(btnCsv);
            bottom.Controls.Add(btnHtml);
            root.Controls.Add(bottom, 0, 6);

            btnBrowse.Click += BtnBrowse_Click;
            btnScan.Click += BtnScan_Click;
            btnHtml.Click += BtnHtml_Click;
            btnCsv.Click += BtnCsv_Click;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = Lang.T("选择素材所在的文件夹");
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog(this) == DialogResult.OK) txtPath.Text = dlg.SelectedPath;
            }
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            DoScan();
        }

        public void BeginScan(string path)
        {
            txtPath.Text = path;
            DoScan();
        }

        private async void DoScan()
        {
            string path = txtPath.Text.Trim();
            if (!Directory.Exists(path))
            {
                MessageBox.Show(Lang.T("这个文件夹不存在，请重新选择。"), Lang.T("提示"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            lblStatus.Text = Lang.T("正在读取元数据...");
            try
            {
                var prog = new Progress<int>(delegate (int n) { lblStatus.Text = Lang.T("已读 ") + n.ToString("N0") + Lang.T(" 个文件..."); });
                var res = await Task.Run(() => MediaScanner.Scan(path, delegate (int n) { ((IProgress<int>)prog).Report(n); }));
                last = res;
                Fill(res);
                btnHtml.Enabled = res.Items.Count > 0;
                btnCsv.Enabled = res.Items.Count > 0;
                lblStatus.Text = string.Format(Lang.IsEnglish
                    ? "Done: {0} {3}, {1} {4}, took {2} s."
                    : Lang.T("完成：视频 {0}，图片 {1}，用时 {2} 秒。"),
                    res.VideoCount, res.ImageCount, res.ElapsedSec, res.VideoCount == 1 ? Lang.T("video") : Lang.T("videos"), res.ImageCount == 1 ? Lang.T("photo") : Lang.T("photos"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("读取失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = Lang.T("读取失败。");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void Fill(MediaScanResult r)
        {
            lbCount.Text = r.VideoCount + " / " + r.ImageCount;
            lbSize.Text = Util.HumanSize(r.Items.Sum(x => x.Size));
            lbDur.Text = r.TotalDur.TotalSeconds > 0
                ? (r.TotalDur.TotalHours >= 1 ? r.TotalDur.TotalHours.ToString("N1") + Lang.T(" 小时") : r.TotalDur.TotalMinutes.ToString("N1") + Lang.T(" 分"))
                : "—";
            lbRes.Text = r.MaxW > 0 ? r.MaxW + "×" + r.MaxH : "—";
            lbTime.Text = r.ElapsedSec + Lang.T(" 秒");

            list.BeginUpdate();
            list.Items.Clear();
            foreach (var m in r.Items)
            {
                var it = new ListViewItem(m.Rel);
                it.SubItems.Add(m.Kind);
                it.SubItems.Add(Util.HumanSize(m.Size));
                it.SubItems.Add(m.Dur.HasValue ? Util.TimeText(m.Dur.Value) : "—");
                it.SubItems.Add(m.W.HasValue && m.H.HasValue ? m.W.Value + "×" + m.H.Value : "—");
                it.SubItems.Add(m.Fps.HasValue ? m.Fps.Value.ToString("0.##") + " fps" : "—");
                it.SubItems.Add(m.Bitrate.HasValue ? (m.Bitrate.Value / 1048576.0).ToString("0.0") + " Mbps" : "—");
                it.SubItems.Add(m.Taken.HasValue ? m.Taken.Value.ToString("yyyy-MM-dd HH:mm") : "—");
                it.Tag = new MediaRow(m);
                list.Items.Add(it);
            }
            list.EndUpdate();
        }

        private void SetBusy(bool busy)
        {
            btnScan.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            bar.Visible = busy;
        }

        private void BtnHtml_Click(object sender, EventArgs e)
        {
            if (last == null) return;
            SaveWith(delegate (string f) { File.WriteAllText(f, MediaScanner.BuildHtml(last), new UTF8Encoding(true)); },
                     Lang.T("HTML 文件|*.html"), Lang.T("素材信息卡_") + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".html");
        }

        private void BtnCsv_Click(object sender, EventArgs e)
        {
            if (last == null) return;
            SaveWith(delegate (string f) { File.WriteAllText(f, MediaScanner.BuildCsv(last), new UTF8Encoding(true)); },
                     Lang.T("CSV 文件|*.csv"), Lang.T("素材信息卡_") + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
        }

        private void SaveWith(Action<string> write, string filter, string name)
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = filter;
                dlg.FileName = name;
                try { dlg.InitialDirectory = last.Root; } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    write(dlg.FileName);
                    if (MessageBox.Show(Lang.T("已保存，现在打开吗？"), Lang.T("完成"), MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        System.Diagnostics.Process.Start(dlg.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Lang.T("保存失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    class MediaRow : ISortable
    {
        public MediaItem M;
        public MediaRow(MediaItem m) { M = m; }

        public IComparable SortKey(int column)
        {
            switch (column)
            {
                case 0: return M.Rel;
                case 1: return M.Kind;
                case 2: return M.Size;
                case 3: return M.Dur.HasValue ? M.Dur.Value.Ticks : -1L;
                case 4: return (M.W.HasValue && M.H.HasValue) ? (double)M.W.Value * M.H.Value : -1.0;
                case 5: return M.Fps.HasValue ? M.Fps.Value : -1.0;
                case 6: return M.Bitrate.HasValue ? M.Bitrate.Value : -1.0;
                case 7: return M.Taken.HasValue ? M.Taken.Value.Ticks : 0L;
            }
            return null;
        }
    }

    // ============================================================
    //  页面三：安全重命名
    // ============================================================
    public class PageRename : UserControl
    {
        private TextBox txtPath;
        private TextBox txtPrefix;
        private CheckBox chkFast;
        private Button btnBrowse, btnPreview, btnApply, btnUndo;
        private ProgressBar bar;
        private Label lblStatus;
        private ListView list;
        private List<RenamePlanItem> plan;
        private List<RenameRecord> lastRecords;
        private string lastRoot;
        private string lastStamp;

        public PageRename()
        {
            BackColor = Theme.Bg;
            Padding = new Padding(30, 24, 30, 20);
            Build();
        }

        private void Build()
        {
            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 7;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            Controls.Add(root);

            var title = new Label();
            title.Text = Lang.T("安全重命名");
            title.Font = Theme.FB(17f);
            title.ForeColor = Theme.TextMain;
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, 2);
            root.Controls.Add(title, 0, 0);

            var desc = new Label();
            desc.Text = Lang.T("按拍摄时间统一改名成 20260412_091200 格式。先预览，确认后才执行，执行完可一键撤销。");
            desc.Font = Theme.F(9f);
            desc.ForeColor = Theme.TextSub;
            desc.AutoSize = true;
            desc.Margin = new Padding(0, 0, 0, 10);
            root.Controls.Add(desc, 0, 1);

            var row = new Panel();
            row.Dock = DockStyle.Fill;
            txtPath = Ui.PathBox();
            btnPreview = Ui.PrimaryButton(Lang.T("生成预览"), 104);
            btnBrowse = Ui.GhostButton(Lang.T("浏览..."), 82);
            row.Controls.Add(txtPath);
            row.Controls.Add(btnBrowse);
            row.Controls.Add(btnPreview);
            root.Controls.Add(row, 0, 2);

            var opt = new Panel();
            opt.Dock = DockStyle.Fill;
            opt.Margin = new Padding(0, 0, 0, 4);
            var lbPrefix = new Label();
            lbPrefix.Text = Lang.T("文件名前缀（可留空）：");
            lbPrefix.AutoSize = true;
            lbPrefix.ForeColor = Theme.TextSub;
            lbPrefix.Font = Theme.F(9f);
            lbPrefix.Location = new Point(0, 8);
            opt.Controls.Add(lbPrefix);

            txtPrefix = new TextBox();
            txtPrefix.Width = 120;
            txtPrefix.Font = Theme.F(9f);
            txtPrefix.BorderStyle = BorderStyle.FixedSingle;
            txtPrefix.Location = new Point(205, 5);
            opt.Controls.Add(txtPrefix);

            chkFast = new CheckBox();
            chkFast.Text = Lang.T("只按修改时间（不读拍摄时间，更快）");
            chkFast.AutoSize = true;
            chkFast.ForeColor = Theme.TextSub;
            chkFast.Font = Theme.F(9f);
            chkFast.Location = new Point(345, 6);
            opt.Controls.Add(chkFast);
            root.Controls.Add(opt, 0, 3);

            bar = new ProgressBar();
            bar.Dock = DockStyle.Fill;
            bar.Style = ProgressBarStyle.Marquee;
            bar.MarqueeAnimationSpeed = 28;
            bar.Visible = false;
            bar.Margin = new Padding(0, 2, 0, 2);
            root.Controls.Add(bar, 0, 4);

            list = Ui.DataList();
            list.Columns.Add(Lang.T("原名"), 290);
            list.Columns.Add(Lang.T("新名"), 290);
            list.Columns.Add(Lang.T("依据"), 80);
            list.Columns.Add(Lang.T("时间"), 170, HorizontalAlignment.Right);
            list.Margin = new Padding(0);
            root.Controls.Add(list, 0, 5);

            var bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            bottom.Margin = new Padding(0, 10, 0, 0);
            btnApply = Ui.PrimaryButton(Lang.T("执行重命名"), 130);
            btnUndo = Ui.GhostButton(Lang.T("撤销上次"), 100);
            btnApply.Enabled = false;
            btnUndo.Enabled = false;
            lblStatus = new Label();
            lblStatus.Text = Lang.T("先选择文件夹，再生成预览。");
            lblStatus.Font = Theme.F(9f);
            lblStatus.ForeColor = Theme.TextSub;
            lblStatus.Dock = DockStyle.Fill;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            bottom.Controls.Add(lblStatus);
            bottom.Controls.Add(btnUndo);
            bottom.Controls.Add(btnApply);
            root.Controls.Add(bottom, 0, 6);

            btnBrowse.Click += BtnBrowse_Click;
            btnPreview.Click += BtnPreview_Click;
            btnApply.Click += BtnApply_Click;
            btnUndo.Click += BtnUndo_Click;
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = Lang.T("选择要重命名的文件夹（只处理这一层）");
                dlg.ShowNewFolderButton = false;
                if (dlg.ShowDialog(this) == DialogResult.OK) txtPath.Text = dlg.SelectedPath;
            }
        }

        private void BtnPreview_Click(object sender, EventArgs e)
        {
            DoPreview();
        }

        public void BeginPreview(string path)
        {
            txtPath.Text = path;
            DoPreview();
        }

        private async void DoPreview()
        {
            string path = txtPath.Text.Trim();
            if (!Directory.Exists(path))
            {
                MessageBox.Show(Lang.T("这个文件夹不存在，请重新选择。"), Lang.T("提示"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            lblStatus.Text = Lang.T("正在生成预览...");
            try
            {
                string prefix = txtPrefix.Text.Trim();
                bool fast = chkFast.Checked;
                var prog = new Progress<int>(delegate (int n) { lblStatus.Text = Lang.T("已处理 ") + n.ToString("N0") + Lang.T(" 个文件..."); });
                var res = await Task.Run(() => Renamer.BuildPlan(path, prefix, fast, delegate (int n) { ((IProgress<int>)prog).Report(n); }));

                plan = res;
                list.BeginUpdate();
                list.Items.Clear();
                int changed = 0;
                foreach (var p in res)
                {
                    var it = new ListViewItem(p.OldName);
                    it.SubItems.Add(p.NewName);
                    it.SubItems.Add(p.Source);
                    it.SubItems.Add(p.Time.ToString("yyyy-MM-dd HH:mm:ss"));
                    it.ForeColor = p.Changed ? Theme.TextMain : Theme.TextSub;
                    list.Items.Add(it);
                    if (p.Changed) changed++;
                }
                list.EndUpdate();

                btnApply.Enabled = changed > 0;
                btnUndo.Enabled = false;
                lblStatus.Text = Lang.T("预览完成：共 ") + res.Count + Lang.T(" 个文件，需要改名 ") + changed + Lang.T(" 个，已符合格式 ") + (res.Count - changed) + Lang.T(" 个。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("预览失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = Lang.T("预览失败。");
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void BtnApply_Click(object sender, EventArgs e)
        {
            if (plan == null) return;
            int changed = plan.Count(p => p.Changed);
            if (changed == 0) return;

            var answer = MessageBox.Show(
                Lang.T("即将重命名 ") + changed + Lang.T(" 个文件。\r\n\r\n不会覆盖任何已有文件，执行后也会生成撤销脚本，可以随时改回来。\r\n\r\n继续吗？"),
                Lang.T("确认重命名"), MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            string path = txtPath.Text.Trim();
            var errors = new List<string>();
            try
            {
                var records = Renamer.Apply(path, plan, errors);
                lastRecords = records;
                lastRoot = path;
                lastStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");

                string undoPath = null;
                try { undoPath = Renamer.WriteUndoScript(path, records, lastStamp); } catch { }
                try { Renamer.WritePlanCsv(path, plan, lastStamp); } catch { }

                // 刷新列表，显示执行后的真实名字
                plan = Renamer.BuildPlan(path, txtPrefix.Text.Trim(), chkFast.Checked, null);
                list.BeginUpdate();
                list.Items.Clear();
                foreach (var p in plan)
                {
                    var it = new ListViewItem(p.OldName);
                    it.SubItems.Add(p.NewName);
                    it.SubItems.Add(p.Source);
                    it.SubItems.Add(p.Time.ToString("yyyy-MM-dd HH:mm:ss"));
                    it.ForeColor = Theme.TextSub;
                    list.Items.Add(it);
                }
                list.EndUpdate();

                btnApply.Enabled = false;
                btnUndo.Enabled = records.Count > 0;
                lblStatus.Text = Lang.T("完成：成功改名 ") + records.Count + Lang.T(" 个") + (errors.Count > 0 ? Lang.T("，失败 ") + errors.Count + Lang.T(" 个") : "") + "。";

                string msg = Lang.T("成功改名 ") + records.Count + Lang.T(" 个文件。");
                if (errors.Count > 0)
                {
                    msg += Lang.T("\r\n\r\n失败 ") + errors.Count + Lang.T(" 个：");
                    for (int i = 0; i < Math.Min(5, errors.Count); i++) msg += "\r\n· " + errors[i];
                }
                if (!string.IsNullOrEmpty(undoPath)) msg += Lang.T("\r\n\r\n撤销脚本已生成：\r\n") + Path.GetFileName(undoPath);
                MessageBox.Show(msg, Lang.T("完成"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("执行失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUndo_Click(object sender, EventArgs e)
        {
            if (lastRecords == null || lastRecords.Count == 0 || lastRoot == null) return;
            if (MessageBox.Show(Lang.T("把刚才改名的 ") + lastRecords.Count + Lang.T(" 个文件改回原名？"),
                Lang.T("撤销"), MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            var errors = new List<string>();
            try
            {
                Renamer.Undo(lastRoot, lastRecords, errors);

                plan = Renamer.BuildPlan(lastRoot, txtPrefix.Text.Trim(), chkFast.Checked, null);
                list.BeginUpdate();
                list.Items.Clear();
                foreach (var p in plan)
                {
                    var it = new ListViewItem(p.OldName);
                    it.SubItems.Add(p.NewName);
                    it.SubItems.Add(p.Source);
                    it.SubItems.Add(p.Time.ToString("yyyy-MM-dd HH:mm:ss"));
                    it.ForeColor = Theme.TextSub;
                    list.Items.Add(it);
                }
                list.EndUpdate();

                lblStatus.Text = Lang.T("已撤销 ") + (lastRecords.Count - errors.Count) + Lang.T(" 个文件。");
                btnUndo.Enabled = false;
                lastRecords = null;
                MessageBox.Show(Lang.T("撤销完成。"), Lang.T("完成"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Lang.T("撤销失败：") + ex.Message, Lang.T("错误"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetBusy(bool busy)
        {
            btnPreview.Enabled = !busy;
            btnBrowse.Enabled = !busy;
            bar.Visible = busy;
        }
    }
}