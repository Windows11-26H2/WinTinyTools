// setup.cs -> WinTinyTools-Setup.exe
// 安装向导 + 卸载程序（同一个可执行文件，--uninstall 切换）。
// 编译：
//   csc /target:winexe /out:bin\WinTinyTools-Setup.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll
//       /r:System.Windows.Forms.dll /win32icon:res\app.ico /win32manifest:res\setup.manifest
//       /resource:bin\WinTinyTools.exe,payload_app.exe
//       /resource:bin\WinTinyTools.Core.dll,payload_core.dll
//       src\Setup.cs src\AssemblyInfo.Setup.cs

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using WinTinyTools.Core;
using Microsoft.Win32;

namespace WinTinyTools.Setup
{
    internal static class Program
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            Lang.Set(Lang.Detect());
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].Equals("/LANG", StringComparison.OrdinalIgnoreCase) || args[i].Equals("--lang", StringComparison.OrdinalIgnoreCase))
                    Lang.Set(args[i + 1]);
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool uninstall = false, silent = false, allUsers = false, desktop = true;
            string dir = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                else if (a.Equals("/S", StringComparison.OrdinalIgnoreCase) || a.Equals("--silent", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (a.Equals("/ALLUSERS", StringComparison.OrdinalIgnoreCase) || a.Equals("--allusers", StringComparison.OrdinalIgnoreCase)) allUsers = true;
                else if (a.Equals("/NODESKTOP", StringComparison.OrdinalIgnoreCase)) desktop = false;
                else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) dir = a.Substring(3).Trim('"');
            }

            if (uninstall)
            {
                Application.Run(new UninstallForm(silent));
                return;
            }

            if (silent)
            {
                int code;
                try
                {
                    Ops.Install(dir, allUsers, desktop, null, null);
                    code = 0;
                }
                catch { code = 1; }
                Environment.Exit(code);
                return;
            }

            Application.Run(new SetupForm(dir, allUsers, desktop));
        }
    }

    internal static class Brand
    {
        public static readonly Color Bg = Color.FromArgb(246, 247, 249);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color TextMain = Color.FromArgb(31, 35, 40);
        public static readonly Color TextSub = Color.FromArgb(107, 114, 128);
        public static readonly Color Line = Color.FromArgb(226, 229, 234);
        public static readonly Color Ok = Color.FromArgb(22, 163, 74);
        public static readonly Color Danger = Color.FromArgb(220, 38, 38);

        public static Font F(float s) { return new Font("Microsoft YaHei", s); }
        public static Font FB(float s) { return new Font("Microsoft YaHei", s, FontStyle.Bold); }
    }

    // ============================================================
    //  安装 / 卸载的实际动作
    // ============================================================
    internal static class Ops
    {
        public const string RegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinTinyTools";
        public const string ShortcutName = "Windows 小工具集";

        /// <summary>1.1.0.0 -> 1.1.0</summary>
        public static string Version
        {
            get
            {
                string v = Application.ProductVersion;
                string[] ps = v.Split('.');
                if (ps.Length >= 3) return ps[0] + "." + ps[1] + "." + ps[2];
                return v;
            }
        }

        public static string DefaultDir(bool allUsers)
        {
            if (allUsers)
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WinTinyTools");
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\WinTinyTools");
        }

        public static bool IsAdmin()
        {
            try
            {
                System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent();
                System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }

        public static void Extract(string resName, string dest)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            Stream s = asm.GetManifestResourceStream(resName);
            if (s == null) throw new InvalidOperationException(Lang.T("安装包不完整，缺少资源：") + resName);
            using (s)
            using (FileStream fs = new FileStream(dest, FileMode.Create, FileAccess.Write))
            {
                byte[] buf = new byte[81920];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
            }
        }

        public static string StartMenuPath(bool allUsers)
        {
            string root = allUsers
                ? Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
                : Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            return Path.Combine(root, ShortcutName + ".lnk");
        }

        public static string DesktopPath(bool allUsers)
        {
            string root = allUsers
                ? Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
                : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            return Path.Combine(root, ShortcutName + ".lnk");
        }

        public static void CreateShortcut(string lnkPath, string target, string workDir, string desc)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new InvalidOperationException(Lang.T("系统未提供 WScript.Shell，无法创建快捷方式。"));
            object shell = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
            Type st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workDir });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { desc });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }

        public static void WriteUninstallEntry(string dir, bool allUsers)
        {
            RegistryKey root = allUsers ? Registry.LocalMachine : Registry.CurrentUser;
            RegistryKey k = root.CreateSubKey(RegPath);
            using (k)
            {
                if (k == null) throw new InvalidOperationException(Lang.T("无法写入注册表卸载信息（权限不足）。"));
                string exe = Path.Combine(dir, "WinTinyTools.exe");
                string un = Path.Combine(dir, "uninstall.exe");
                k.SetValue("DisplayName", Lang.T("Windows 小工具集"));
                k.SetValue("DisplayVersion", Ops.Version);
                k.SetValue("Publisher", "WinTinyTools");
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", dir);
                k.SetValue("UninstallString", "\"" + un + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + un + "\" --uninstall /S");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", EstimateKb(dir), RegistryValueKind.DWord);
            }
        }

        private static int EstimateKb(string dir)
        {
            long total = 0;
            try
            {
                string[] files = Directory.GetFiles(dir);
                for (int i = 0; i < files.Length; i++) total += new FileInfo(files[i]).Length;
            }
            catch { }
            int kb = (int)(total / 1024);
            return kb < 1 ? 1 : kb;
        }

        public static void RemoveUninstallEntry(bool allUsers)
        {
            RegistryKey root = allUsers ? Registry.LocalMachine : Registry.CurrentUser;
            try { root.DeleteSubKeyTree(RegPath, false); } catch { }
        }

        // --------------------------------------------------------
        //  安装主流程：log/progress 可为 null（静默模式）
        // --------------------------------------------------------
        public static void Install(string targetDir, bool allUsers, bool desktopShortcut, Action<string> log, Action<int> progress)
        {
            if (string.IsNullOrEmpty(targetDir)) targetDir = DefaultDir(allUsers);
            targetDir = Path.GetFullPath(targetDir.TrimEnd('\\'));

            Step(log, progress, 4, Lang.T("正在检查安装目录…"));
            if (Directory.Exists(targetDir))
            {
                string[] existing = Directory.GetFiles(targetDir);
                for (int i = 0; i < existing.Length; i++)
                {
                    string name = Path.GetFileName(existing[i]);
                    if (name.Equals("WinTinyTools.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new IOException(Lang.T("目标目录中已经有一份 Windows 小工具集，请先卸载旧版本，或换一个安装位置。"));
                    }
                }
            }
            Directory.CreateDirectory(targetDir);

            Step(log, progress, 18, Lang.T("正在释放 WinTinyTools.exe…"));
            Extract("payload_app.exe", Path.Combine(targetDir, "WinTinyTools.exe"));

            Step(log, progress, 42, Lang.T("正在释放 WinTinyTools.Core.dll…"));
            Extract("payload_core.dll", Path.Combine(targetDir, "WinTinyTools.Core.dll"));

            Step(log, progress, 58, Lang.T("正在写入卸载程序…"));
            string self = Application.ExecutablePath;
            string uninst = Path.Combine(targetDir, "uninstall.exe");
            if (!string.Equals(self, uninst, StringComparison.OrdinalIgnoreCase))
                File.Copy(self, uninst, true);

            Step(log, progress, 70, Lang.T("正在创建开始菜单快捷方式…"));
            string exePath = Path.Combine(targetDir, "WinTinyTools.exe");
            try
            {
                CreateShortcut(StartMenuPath(allUsers), exePath, targetDir, Lang.T("目录体检 / 素材信息卡 / 安全重命名"));
            }
            catch (Exception ex)
            {
                if (log != null) log(Lang.T("跳过开始菜单快捷方式：") + ex.Message);
            }

            if (desktopShortcut)
            {
                Step(log, progress, 80, Lang.T("正在创建桌面快捷方式…"));
                try
                {
                    CreateShortcut(DesktopPath(allUsers), exePath, targetDir, Lang.T("目录体检 / 素材信息卡 / 安全重命名"));
                }
                catch (Exception ex)
                {
                    if (log != null) log(Lang.T("跳过桌面快捷方式：") + ex.Message);
                }
            }

            Step(log, progress, 90, Lang.T("正在登记卸载信息…"));
            WriteUninstallEntry(targetDir, allUsers);

            Step(log, progress, 100, Lang.T("安装完成。"));
        }

        private static void Step(Action<string> log, Action<int> progress, int pct, string text)
        {
            if (log != null) log(text);
            if (progress != null) progress(pct);
        }

        // --------------------------------------------------------
        //  卸载
        // --------------------------------------------------------
        public static void Uninstall(string dir, bool allUsers, Action<string> log, Action<int> progress)
        {
            Step(log, progress, 10, Lang.T("正在删除快捷方式…"));
            TryDeleteFile(StartMenuPath(allUsers));
            TryDeleteFile(DesktopPath(false));
            TryDeleteFile(DesktopPath(true));

            Step(log, progress, 30, Lang.T("正在移除注册表卸载信息…"));
            RemoveUninstallEntry(allUsers);
            RemoveUninstallEntry(!allUsers);

            Step(log, progress, 55, Lang.T("正在删除程序文件…"));
            TryDeleteFile(Path.Combine(dir, "WinTinyTools.exe"));
            TryDeleteFile(Path.Combine(dir, "WinTinyTools.Core.dll"));

            Step(log, progress, 85, Lang.T("正在清理安装目录…"));
            ScheduleDirRemoval(dir);

            Step(log, progress, 100, Lang.T("卸载完成。"));
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        // 卸载程序自己正被占用，交给一个临时批处理收尾
        private static void ScheduleDirRemoval(string dir)
        {
            try
            {
                string bat = Path.Combine(Path.GetTempPath(), "wtt_uninstall_" + Guid.NewGuid().ToString("N") + ".bat");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("ping -n 3 127.0.0.1 >nul");
                sb.AppendLine("del /f /q \"" + Path.Combine(dir, "uninstall.exe") + "\" >nul 2>&1");
                sb.AppendLine("rmdir /s /q \"" + dir + "\" >nul 2>&1");
                sb.AppendLine("del /f /q \"%~f0\" >nul 2>&1");
                File.WriteAllText(bat, sb.ToString(), Encoding.Default);

                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = "cmd.exe";
                psi.Arguments = "/c \"" + bat + "\"";
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                System.Diagnostics.Process.Start(psi);
            }
            catch { }
        }
    }

    // ============================================================
    //  安装向导界面
    // ============================================================
    internal class SetupForm : Form
    {
        private readonly string initialDir;
        private readonly bool initialAllUsers;
        private readonly bool initialDesktop;

        private Panel body;
        private Panel[] pages;
        private Button btnBack, btnNext, btnCancel;

        private TextBox txtDir;
        private RadioButton rbMe, rbAll;
        private CheckBox chkDesktop, chkLaunchDone;
        private Label lblNeed;
        private ProgressBar bar;
        private TextBox txtLog;
        private Label lblStatus, lblDonePath;

        private int page;
        private bool dirEdited;
        private bool switchingRadio;
        private string installDir;

        public SetupForm(string dir, bool allUsers, bool desktop)
        {
            initialDir = dir;
            initialAllUsers = allUsers;
            initialDesktop = desktop;
            installDir = dir;

            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 500);
            Text = Lang.T("Windows 小工具集 安装向导");
            BackColor = Color.White;
            Font = Brand.F(9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildHeader();
            BuildBody();
            BuildFooter();
            InitPages();
            GoPage(0);
        }

        private void BuildHeader()
        {
            Panel head = new Panel();
            head.Dock = DockStyle.Top;
            head.Height = 104;
            head.BackColor = Color.White;
            Controls.Add(head);

            PictureBox pic = new PictureBox();
            pic.Size = new Size(48, 48);
            pic.Location = new Point(28, 28);
            pic.SizeMode = PictureBoxSizeMode.StretchImage;
            try { pic.Image = Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); } catch { }
            head.Controls.Add(pic);

            Label t = new Label();
            t.Text = Lang.T("Windows 小工具集");
            t.Font = Brand.FB(15f);
            t.ForeColor = Brand.TextMain;
            t.AutoSize = true;
            t.Location = new Point(92, 30);
            head.Controls.Add(t);

            Label s = new Label();
            s.Text = Lang.T("安装向导 · 版本 1.1.0 · 目录体检 / 素材信息卡 / 安全重命名");
            s.Font = Brand.F(9f);
            s.ForeColor = Brand.TextSub;
            s.AutoSize = true;
            s.Location = new Point(94, 60);
            head.Controls.Add(s);

            Panel line = new Panel();
            line.Dock = DockStyle.Bottom;
            line.Height = 1;
            line.BackColor = Brand.Line;
            head.Controls.Add(line);
        }

        private void BuildBody()
        {
            body = new Panel();
            body.Dock = DockStyle.Fill;
            body.BackColor = Brand.Bg;
            Controls.Add(body);
            body.BringToFront();
        }

        private void BuildFooter()
        {
            Panel foot = new Panel();
            foot.Dock = DockStyle.Bottom;
            foot.Height = 72;
            foot.BackColor = Color.White;
            Controls.Add(foot);
            foot.BringToFront();

            Panel line = new Panel();
            line.Dock = DockStyle.Top;
            line.Height = 1;
            line.BackColor = Brand.Line;
            foot.Controls.Add(line);

            btnCancel = MakeButton(Lang.T("取消"), false);
            btnCancel.Location = new Point(640 - 28 - 88, 18);
            btnCancel.Click += delegate { Close(); };
            foot.Controls.Add(btnCancel);

            btnNext = MakeButton(Lang.T("下一步"), true);
            btnNext.Location = new Point(btnCancel.Left - 8 - 100, 18);
            btnNext.Click += OnNext;
            foot.Controls.Add(btnNext);

            btnBack = MakeButton(Lang.T("上一步"), false);
            btnBack.Location = new Point(btnNext.Left - 8 - 80, 18);
            btnBack.Click += delegate { if (page > 0) GoPage(page - 1); };
            foot.Controls.Add(btnBack);

            AcceptButton = btnNext;
            CancelButton = btnCancel;
        }

        private Button MakeButton(string text, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.Font = Brand.F(9f);
            b.Size = new Size(primary ? 100 : 80, 36);
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            if (primary)
            {
                b.BackColor = Brand.Accent;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
            }
            else
            {
                b.BackColor = Color.White;
                b.ForeColor = Brand.TextMain;
                b.FlatAppearance.BorderColor = Brand.Line;
                b.FlatAppearance.BorderSize = 1;
            }
            return b;
        }

        private void InitPages()
        {
            pages = new Panel[4];
            for (int i = 0; i < 4; i++)
            {
                Panel p = new Panel();
                p.Dock = DockStyle.Fill;
                p.BackColor = Brand.Bg;
                p.Padding = new Padding(28, 22, 28, 12);
                p.Visible = false;
                body.Controls.Add(p);
                pages[i] = p;
            }
            BuildWelcome(pages[0]);
            BuildOptions(pages[1]);
            BuildProgress(pages[2]);
            BuildFinish(pages[3]);
        }

        private void BuildWelcome(Panel p)
        {
            Label h = new Label();
            h.Text = Lang.T("欢迎安装 Windows 小工具集");
            h.Font = Brand.FB(13f);
            h.ForeColor = Brand.TextMain;
            h.AutoSize = true;
            h.Location = new Point(28, 22);
            p.Controls.Add(h);

            Label txt = new Label();
            txt.Text =
                Lang.T("这套工具包含三个小工具，装好后从开始菜单或桌面就能打开：\r\n\r\n") +
                Lang.T("    目录体检　　　看清一个文件夹的空间到底被什么占掉了\r\n") +
                Lang.T("    素材信息卡　　批量列出视频照片的时长、分辨率、帧率、码率\r\n") +
                Lang.T("    安全重命名　　按拍摄时间批量改名，先预览，改错可一键撤销\r\n\r\n") +
                Lang.T("安装程序会把程序文件放到你指定的目录，并登记卸载信息，\r\n") +
                Lang.T("之后可以在「设置 → 应用」里正常卸载。");
            txt.Font = Brand.F(9f);
            txt.ForeColor = Brand.TextMain;
            txt.AutoSize = false;
            txt.Size = new Size(584, 210);
            txt.Location = new Point(28, 60);
            p.Controls.Add(txt);
        }

        private void BuildOptions(Panel p)
        {
            Label l1 = new Label();
            l1.Text = Lang.T("安装位置");
            l1.Font = Brand.FB(9f);
            l1.ForeColor = Brand.TextMain;
            l1.AutoSize = true;
            l1.Location = new Point(28, 16);
            p.Controls.Add(l1);

            txtDir = new TextBox();
            txtDir.Font = Brand.F(9f);
            txtDir.BorderStyle = BorderStyle.FixedSingle;
            txtDir.Size = new Size(468, 24);
            txtDir.Location = new Point(28, 40);
            txtDir.Text = initialDir != null ? initialDir : Ops.DefaultDir(initialAllUsers);
            txtDir.TextChanged += delegate { dirEdited = true; };
            p.Controls.Add(txtDir);

            Button browse = MakeButton(Lang.T("浏览…"), false);
            browse.Size = new Size(88, 26);
            browse.Location = new Point(504, 39);
            browse.Click += delegate
            {
                FolderBrowserDialog d = new FolderBrowserDialog();
                d.Description = Lang.T("选择安装位置");
                d.SelectedPath = txtDir.Text;
                if (d.ShowDialog(this) == DialogResult.OK) txtDir.Text = d.SelectedPath;
            };
            p.Controls.Add(browse);

            rbMe = new RadioButton();
            rbMe.Text = Lang.T("仅为我安装（推荐，不需要管理员权限）");
            rbMe.Font = Brand.F(9f);
            rbMe.AutoSize = true;
            rbMe.Location = new Point(28, 78);
            rbMe.Checked = !initialAllUsers;
            p.Controls.Add(rbMe);

            rbAll = new RadioButton();
            rbAll.Text = Lang.T("为这台电脑上的所有用户安装（需要管理员权限）");
            rbAll.Font = Brand.F(9f);
            rbAll.AutoSize = true;
            rbAll.Location = new Point(28, 104);
            rbAll.Checked = initialAllUsers;
            p.Controls.Add(rbAll);

            rbMe.CheckedChanged += OnScopeChanged;
            rbAll.CheckedChanged += OnScopeChanged;

            chkDesktop = new CheckBox();
            chkDesktop.Text = Lang.T("在桌面创建快捷方式");
            chkDesktop.Font = Brand.F(9f);
            chkDesktop.AutoSize = true;
            chkDesktop.Checked = initialDesktop;
            chkDesktop.Location = new Point(28, 140);
            p.Controls.Add(chkDesktop);

            Label need = new Label();
            need.Text = Lang.T("安装后占用约 120 KB。程序数据不写入安装目录，卸载时不会带走你的文件。");
            need.Font = Brand.F(8.5f);
            need.ForeColor = Brand.TextSub;
            need.AutoSize = false;
            need.Size = new Size(584, 40);
            need.Location = new Point(28, 176);
            p.Controls.Add(need);

            lblNeed = need;
        }

        private void OnScopeChanged(object sender, EventArgs e)
        {
            if (switchingRadio) return;
            RadioButton rb = sender as RadioButton;
            if (rb == null || !rb.Checked) return;

            if (rbAll.Checked && !Ops.IsAdmin())
            {
                DialogResult r = MessageBox.Show(this,
                    Lang.T("为所有用户安装需要管理员权限。\r\n\r\n是否以管理员身份重新启动安装程序？"),
                    Lang.T("需要管理员权限"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r == DialogResult.Yes)
                {
                    try
                    {
                        System.Diagnostics.ProcessStartInfo psi =
                            new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath,
                                "/ALLUSERS /D=\"" + Ops.DefaultDir(true) + "\"");
                        psi.UseShellExecute = true;
                        psi.Verb = "runas";
                        System.Diagnostics.Process.Start(psi);
                        Application.Exit();
                        return;
                    }
                    catch { }
                }
                switchingRadio = true;
                rbAll.Checked = false;
                rbMe.Checked = true;
                switchingRadio = false;
                return;
            }

            if (!dirEdited) txtDir.Text = Ops.DefaultDir(rbAll.Checked);
        }

        private void BuildProgress(Panel p)
        {
            lblStatus = new Label();
            lblStatus.Text = Lang.T("准备中…");
            lblStatus.Font = Brand.F(9f);
            lblStatus.ForeColor = Brand.TextMain;
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(28, 18);
            p.Controls.Add(lblStatus);

            bar = new ProgressBar();
            bar.Minimum = 0;
            bar.Maximum = 100;
            bar.Value = 0;
            bar.Size = new Size(584, 16);
            bar.Location = new Point(28, 46);
            p.Controls.Add(bar);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            txtLog.Font = new Font("Consolas", 8.5f);
            txtLog.BackColor = Color.White;
            txtLog.ForeColor = Brand.TextSub;
            txtLog.Size = new Size(584, 158);
            txtLog.Location = new Point(28, 74);
            p.Controls.Add(txtLog);
        }

        private void BuildFinish(Panel p)
        {
            Label h = new Label();
            h.Text = Lang.T("安装完成");
            h.Font = Brand.FB(13f);
            h.ForeColor = Brand.Ok;
            h.AutoSize = true;
            h.Location = new Point(28, 22);
            p.Controls.Add(h);

            Label t = new Label();
            t.Text = Lang.T("Windows 小工具集已经装好，位置：");
            t.Font = Brand.F(9f);
            t.ForeColor = Brand.TextMain;
            t.AutoSize = true;
            t.Location = new Point(28, 60);
            p.Controls.Add(t);

            lblDonePath = new Label();
            lblDonePath.Text = "";
            lblDonePath.Font = new Font("Consolas", 8.5f);
            lblDonePath.ForeColor = Brand.Accent;
            lblDonePath.AutoSize = false;
            lblDonePath.Size = new Size(584, 36);
            lblDonePath.Location = new Point(28, 84);
            p.Controls.Add(lblDonePath);

            Label tip = new Label();
            tip.Text = Lang.T("可以从开始菜单或桌面快捷方式打开。\r\n以后要卸载，在「设置 → 应用 → 已安装的应用」里找到 Windows 小工具集即可。");
            tip.Font = Brand.F(9f);
            tip.ForeColor = Brand.TextSub;
            tip.AutoSize = false;
            tip.Size = new Size(584, 60);
            tip.Location = new Point(28, 126);
            p.Controls.Add(tip);

            chkLaunchDone = new CheckBox();
            chkLaunchDone.Text = Lang.T("立即启动 Windows 小工具集");
            chkLaunchDone.Font = Brand.F(9f);
            chkLaunchDone.AutoSize = true;
            chkLaunchDone.Checked = true;
            chkLaunchDone.Location = new Point(28, 196);
            p.Controls.Add(chkLaunchDone);
        }

        private void GoPage(int idx)
        {
            page = idx;
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = (i == idx);
            pages[idx].BringToFront();

            btnBack.Visible = (idx == 1);
            btnCancel.Visible = (idx != 3);
            btnCancel.Enabled = (idx != 2);
            if (idx == 0) { btnNext.Text = Lang.T("下一步"); btnNext.Enabled = true; btnNext.Focus(); }
            else if (idx == 1) { btnNext.Text = Lang.T("安装"); btnNext.Enabled = true; txtDir.Focus(); }
            else if (idx == 2) { btnNext.Text = Lang.T("安装中"); btnNext.Enabled = false; }
            else { btnNext.Text = Lang.T("完成"); btnNext.Enabled = true; btnNext.Focus(); }
        }

        private void OnNext(object sender, EventArgs e)
        {
            if (page == 0) { GoPage(1); return; }
            if (page == 1) { StartInstall(); return; }
            if (page == 3)
            {
                if (chkLaunchDone.Checked && installDir != null)
                {
                    try
                    {
                        System.Diagnostics.Process.Start(Path.Combine(installDir, "WinTinyTools.exe"));
                    }
                    catch { }
                }
                Close();
            }
        }

        private void StartInstall()
        {
            string dir = txtDir.Text.Trim();
            if (dir.Length == 0)
            {
                MessageBox.Show(this, Lang.T("请先选择安装位置。"), Lang.T("安装位置为空"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try { dir = Path.GetFullPath(dir); }
            catch
            {
                MessageBox.Show(this, Lang.T("这个安装位置不是合法的路径。"), Lang.T("路径无效"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool allUsers = rbAll.Checked;
            if (allUsers && !Ops.IsAdmin())
            {
                MessageBox.Show(this, Lang.T("为所有用户安装需要管理员权限，请改用「仅为我安装」，或以管理员身份运行安装程序。"),
                    Lang.T("权限不足"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            installDir = dir;
            GoPage(2);
            txtLog.Clear();
            bar.Value = 0;
            Log(Lang.T("正在准备安装…"));

            Thread th = new Thread(delegate ()
            {
                try
                {
                    Ops.Install(dir, allUsers, chkDesktop.Checked,
                        delegate (string s) { Log(s); },
                        delegate (int v) { SetProgress(v); });
                    BeginInvoke((MethodInvoker)delegate
                    {
                        lblDonePath.Text = installDir;
                        GoPage(3);
                    });
                }
                catch (Exception ex)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        Log(Lang.T("安装失败：") + ex.Message);
                        lblStatus.Text = Lang.T("安装失败");
                        lblStatus.ForeColor = Brand.Danger;
                        btnNext.Text = Lang.T("关闭");
                        btnNext.Enabled = true;
                        btnNext.Click -= OnNext;
                        btnNext.Click += delegate { Close(); };
                    });
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void Log(string s)
        {
            if (txtLog.InvokeRequired)
            {
                txtLog.BeginInvoke((MethodInvoker)delegate { Log(s); });
                return;
            }
            txtLog.AppendText(s + Environment.NewLine);
            lblStatus.Text = s;
        }

        private void SetProgress(int v)
        {
            if (bar.InvokeRequired)
            {
                bar.BeginInvoke((MethodInvoker)delegate { SetProgress(v); });
                return;
            }
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            bar.Value = v;
        }
    }

    // ============================================================
    //  卸载界面
    // ============================================================
    internal class UninstallForm : Form
    {
        private readonly bool silent;
        private readonly string dir;
        private readonly bool allUsers;
        private Label lblStatus;
        private ProgressBar bar;

        public UninstallForm(bool silent)
        {
            this.silent = silent;
            dir = Path.GetDirectoryName(Application.ExecutablePath);
            allUsers = IsMachineInstall();

            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(460, 220);
            Text = Lang.T("卸载 Windows 小工具集");
            BackColor = Color.White;
            Font = Brand.F(9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label h = new Label();
            h.Text = Lang.T("卸载 Windows 小工具集");
            h.Font = Brand.FB(12f);
            h.ForeColor = Brand.TextMain;
            h.AutoSize = true;
            h.Location = new Point(24, 22);
            Controls.Add(h);

            Label t = new Label();
            t.Text = Lang.T("将从下面这个目录移走程序文件，并删除快捷方式与注册表项：");
            t.Font = Brand.F(9f);
            t.ForeColor = Brand.TextSub;
            t.AutoSize = false;
            t.Size = new Size(412, 22);
            t.Location = new Point(24, 58);
            Controls.Add(t);

            Label d = new Label();
            d.Text = dir;
            d.Font = new Font("Consolas", 8.5f);
            d.ForeColor = Brand.TextMain;
            d.AutoSize = false;
            d.Size = new Size(412, 34);
            d.Location = new Point(24, 82);
            Controls.Add(d);

            lblStatus = new Label();
            lblStatus.Text = Lang.T("程序不会删除你自己创建的任何文件。");
            lblStatus.Font = Brand.F(9f);
            lblStatus.ForeColor = Brand.TextSub;
            lblStatus.AutoSize = false;
            lblStatus.Size = new Size(300, 22);
            lblStatus.Location = new Point(24, 150);
            Controls.Add(lblStatus);

            bar = new ProgressBar();
            bar.Minimum = 0;
            bar.Maximum = 100;
            bar.Size = new Size(412, 8);
            bar.Location = new Point(24, 176);
            bar.Visible = false;
            Controls.Add(bar);

            Button ok = new Button();
            ok.Text = Lang.T("卸载");
            ok.Size = new Size(100, 34);
            ok.Location = new Point(460 - 24 - 100, 142);
            ok.FlatStyle = FlatStyle.Flat;
            ok.FlatAppearance.BorderSize = 0;
            ok.BackColor = Brand.Danger;
            ok.ForeColor = Color.White;
            ok.Font = Brand.F(9f);
            ok.Cursor = Cursors.Hand;
            ok.Click += delegate { DoUninstall(); };
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = Lang.T("取消");
            cancel.Size = new Size(80, 34);
            cancel.Location = new Point(ok.Left - 8 - 80, 142);
            cancel.FlatStyle = FlatStyle.Flat;
            cancel.FlatAppearance.BorderColor = Brand.Line;
            cancel.FlatAppearance.BorderSize = 1;
            cancel.BackColor = Color.White;
            cancel.ForeColor = Brand.TextMain;
            cancel.Font = Brand.F(9f);
            cancel.Cursor = Cursors.Hand;
            cancel.Click += delegate { Close(); };
            Controls.Add(cancel);

            Shown += delegate
            {
                if (silent)
                {
                    RunSilent();
                }
            };
        }

        private bool IsMachineInstall()
        {
            try
            {
                RegistryKey k = Registry.LocalMachine.OpenSubKey(Ops.RegPath);
                if (k != null) { k.Close(); return true; }
            }
            catch { }
            return false;
        }

        private void RunSilent()
        {
            int code = 1;
            try { Ops.Uninstall(dir, allUsers, null, null); code = 0; }
            catch { }
            Environment.Exit(code);
        }

        private void DoUninstall()
        {
            bar.Visible = true;
            lblStatus.ForeColor = Brand.TextSub;

            Thread th = new Thread(delegate ()
            {
                try
                {
                    Ops.Uninstall(dir, allUsers,
                        delegate (string s) { SetStatus(s); },
                        delegate (int v) { SetBar(v); });
                    BeginInvoke((MethodInvoker)delegate
                    {
                        lblStatus.Text = Lang.T("卸载完成，窗口将自动关闭。");
                        lblStatus.ForeColor = Brand.Ok;
                        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                        t.Interval = 1200;
                        t.Tick += delegate { t.Stop(); Close(); };
                        t.Start();
                    });
                }
                catch (Exception ex)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        lblStatus.Text = Lang.T("卸载时出错：") + ex.Message;
                        lblStatus.ForeColor = Brand.Danger;
                    });
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void SetStatus(string s)
        {
            if (lblStatus.InvokeRequired) { lblStatus.BeginInvoke((MethodInvoker)delegate { SetStatus(s); }); return; }
            lblStatus.Text = s;
        }

        private void SetBar(int v)
        {
            if (bar.InvokeRequired) { bar.BeginInvoke((MethodInvoker)delegate { SetBar(v); }); return; }
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            bar.Value = v;
        }
    }
}