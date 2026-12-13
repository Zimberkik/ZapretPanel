using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ZapretPanelSetup
{
    static class Brand
    {
        public const string AppName = "Zapret Panel";
        public const string Version = "1.0.0";
        public const string Publisher = "ZimSoft";
        public const string ExeName = "ZapretPanel.exe";
        public const string TaskName = "ZapretPanel";
        public const string ResName = "ZapretPanel.payload.exe";
        public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ZapretPanel";

        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\ZapretPanel"); }
        }
        public static string AppPath { get { return Path.Combine(InstallDir, ExeName); } }
        public static string UninstallPath { get { return Path.Combine(InstallDir, "uninstall.exe"); } }
        public static string DataDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZapretPanel"); } }
        public static bool Installed { get { return File.Exists(AppPath); } }
    }

    static class C
    {
        public static readonly Color Bg = Color.FromArgb(13, 15, 20);
        public static readonly Color Card = Color.FromArgb(23, 27, 35);
        public static readonly Color Line = Color.FromArgb(39, 45, 57);
        public static readonly Color Text = Color.FromArgb(233, 237, 244);
        public static readonly Color Muted = Color.FromArgb(124, 134, 152);
        public static readonly Color Accent = Color.FromArgb(91, 140, 255);
        public static readonly Color Accent2 = Color.FromArgb(168, 85, 247);
        public static readonly Color Ok = Color.FromArgb(48, 227, 180);
        public static readonly Color Warn = Color.FromArgb(255, 176, 74);
    }

    // закруглённая кнопка
    class RoundButton : Control
    {
        public Color Fill = C.Accent;
        public Color Hover = Color.FromArgb(112, 156, 255);
        public Color TextColor = Color.White;
        public int Radius = 10;
        bool hovered, pressed;

        public RoundButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold);
            Height = 42;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Round(r, Radius))
            {
                Color c = pressed ? ControlPaint.Dark(Fill, 0.15f) : (hovered ? Hover : Fill);
                using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
            }
            TextRenderer.DrawText(g, Text, Font, r, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            int d = rad * 2;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // кастомный чекбокс под тёмную тему
    class CheckItem : Control
    {
        public bool Checked = true;

        public CheckItem()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f);
            Height = 22;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            Invalidate();
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(1, (Height - 16) / 2, 16, 16);
            using (GraphicsPath p = RoundButton.Round(box, 4))
            {
                using (SolidBrush b = new SolidBrush(Checked ? C.Accent : C.Card)) g.FillPath(b, p);
                using (Pen pen = new Pen(Checked ? C.Accent : C.Line)) g.DrawPath(pen, p);
            }
            if (Checked)
            {
                using (Pen pen = new Pen(Color.White, 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, new Point[] {
                        new Point(box.Left + 4, box.Top + 8),
                        new Point(box.Left + 7, box.Top + 11),
                        new Point(box.Left + 12, box.Top + 5)
                    });
                }
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(26, 0, Width - 26, Height), C.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }

    class SetupForm : Form
    {
        readonly bool uninstallMode;
        readonly Label lblStatus;
        readonly RoundButton btnMain;
        readonly CheckItem chkDesktop;
        readonly CheckItem chkRun;
        bool busy;

        public SetupForm(bool uninstallMode)
        {
            this.uninstallMode = uninstallMode;
            Text = Brand.AppName + " — Setup";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(470, 410);
            BackColor = C.Bg;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            Font = new Font("Segoe UI", 9f);

            // заголовок
            Label lblTitle = new Label();
            lblTitle.Text = Brand.AppName;
            lblTitle.Font = new Font("Segoe UI Semibold", 17f, FontStyle.Bold);
            lblTitle.ForeColor = C.Text;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(24, 20);
            Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "Bypass tool · Setup";
            lblSub.Font = new Font("Segoe UI", 9f);
            lblSub.ForeColor = C.Muted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(26, 54);
            Controls.Add(lblSub);

            Label lblVer = new Label();
            lblVer.Text = "v" + Brand.Version + "  ·  " + Brand.Publisher;
            lblVer.ForeColor = C.Muted;
            lblVer.AutoSize = true;
            lblVer.Location = new Point(26, 74);
            Controls.Add(lblVer);

            // крестик
            Label close = new Label();
            close.Text = "✕";
            close.Font = new Font("Segoe UI", 11f);
            close.ForeColor = C.Muted;
            close.AutoSize = false;
            close.Size = new Size(30, 30);
            close.TextAlign = ContentAlignment.MiddleCenter;
            close.Cursor = Cursors.Hand;
            close.Location = new Point(ClientSize.Width - 40, 10);
            close.Click += delegate { Close(); };
            close.MouseEnter += delegate { close.ForeColor = C.Text; };
            close.MouseLeave += delegate { close.ForeColor = C.Muted; };
            Controls.Add(close);

            // карточка с путём
            Panel card = new Panel();
            card.BackColor = C.Card;
            card.Location = new Point(24, 108);
            card.Size = new Size(ClientSize.Width - 48, 62);
            card.Paint += delegate (object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath p = RoundButton.Round(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 10))
                using (Pen pen = new Pen(C.Line)) e.Graphics.DrawPath(pen, p);
            };
            Controls.Add(card);

            Label lblPathCap = new Label();
            lblPathCap.Text = "Install location";
            lblPathCap.ForeColor = C.Muted;
            lblPathCap.AutoSize = true;
            lblPathCap.Location = new Point(14, 10);
            card.Controls.Add(lblPathCap);

            Label lblPath = new Label();
            lblPath.Text = Brand.InstallDir;
            lblPath.ForeColor = C.Text;
            lblPath.AutoSize = false;
            lblPath.AutoEllipsis = true;
            lblPath.Size = new Size(card.Width - 28, 20);
            lblPath.Location = new Point(14, 31);
            card.Controls.Add(lblPath);

            // чекбоксы
            chkDesktop = new CheckItem();
            chkDesktop.Text = "Desktop shortcut";
            chkDesktop.Location = new Point(24, 190);
            chkDesktop.Size = new Size(300, 22);
            chkDesktop.Checked = true;
            Controls.Add(chkDesktop);

            chkRun = new CheckItem();
            chkRun.Text = "Launch after install";
            chkRun.Location = new Point(24, 220);
            chkRun.Size = new Size(300, 22);
            chkRun.Checked = true;
            Controls.Add(chkRun);

            // статус
            lblStatus = new Label();
            lblStatus.ForeColor = C.Muted;
            lblStatus.AutoSize = false;
            lblStatus.Size = new Size(ClientSize.Width - 48, 40);
            lblStatus.Location = new Point(24, 254);
            lblStatus.Text = Brand.Installed ? "Already installed — you can update." : "Ready to install.";
            Controls.Add(lblStatus);

            // кнопка
            btnMain = new RoundButton();
            btnMain.Text = Brand.Installed ? "Update" : "Install";
            btnMain.Location = new Point(24, 300);
            btnMain.Size = new Size(ClientSize.Width - 48, 46);            btnMain.Click += delegate { OnMain(); };
            Controls.Add(btnMain);

            if (Brand.Installed)
            {
                Label lnkDel = new Label();
                lnkDel.Text = "Uninstall";
                lnkDel.ForeColor = C.Muted;
                lnkDel.AutoSize = true;
                lnkDel.Cursor = Cursors.Hand;
                lnkDel.Location = new Point(26, 360);
                lnkDel.Click += delegate { DoUninstall(); };
                lnkDel.MouseEnter += delegate { lnkDel.ForeColor = C.Warn; };
                lnkDel.MouseLeave += delegate { lnkDel.ForeColor = C.Muted; };
                Controls.Add(lnkDel);
            }

            MouseDown += DragWindow;
            foreach (Control c in Controls) if (!(c is RoundButton) && !(c is CheckBox)) c.MouseDown += DragWindow;
        }

        void DragWindow(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            }
        }

        void OnMain()
        {
            if (busy) return;
            busy = true;
            btnMain.Enabled = false;
            lblStatus.ForeColor = C.Muted;
            lblStatus.Text = "Installing…";
            Application.DoEvents();
            try
            {
                string err = Installer.Install(chkDesktop.Checked, chkRun.Checked);
                if (err == null)
                {
                    lblStatus.ForeColor = C.Ok;
                    lblStatus.Text = "Done! Panel installed.";
                    btnMain.Text = "Close";
                    btnMain.Click -= null;
                    btnMain.Click += delegate { Close(); };
                    btnMain.Enabled = true;
                    busy = false;
                    return;
                }
                lblStatus.ForeColor = C.Warn;
                lblStatus.Text = err;
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = C.Warn;
                lblStatus.Text = "Error: " + ex.Message;
            }
            btnMain.Enabled = true;
            busy = false;
        }

        void DoUninstall()
        {
            if (busy) return;
            if (MessageBox.Show("Uninstall Zapret Panel with its settings and autostart?", Brand.AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            busy = true;
            lblStatus.Text = "Uninstalling…";
            Application.DoEvents();
            string err = Installer.Uninstall();
            if (err == null)
            {
                lblStatus.ForeColor = C.Ok;
                lblStatus.Text = "Uninstalled.";
                btnMain.Text = "Close";
                btnMain.Click += delegate { Close(); };
            }
            else
            {
                lblStatus.ForeColor = C.Warn;
                lblStatus.Text = err;
            }
            busy = false;
        }
    }

    static class Native
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    }

    static class Installer
    {
        public static string Install(bool desktopShortcut, bool runAfter)
        {
            try
            {
                KillApp();
                Directory.CreateDirectory(Brand.InstallDir);

                // payload -> ZapretPanel.exe
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Brand.ResName))
                {
                    if (s == null) return "installer has no embedded panel";
                    string tmp = Brand.AppPath + ".new";
                    using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                        s.CopyTo(fs);
                    try { if (File.Exists(Brand.AppPath)) File.Delete(Brand.AppPath); } catch { }
                    File.Move(tmp, Brand.AppPath);
                }

                // копия установщика для удаления
                try { File.Copy(Application.ExecutablePath, Brand.UninstallPath, true); } catch { }

                // ярлыки
                string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Zapret Panel.lnk");
                MakeShortcut(startMenu, Brand.AppPath);
                string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Zapret Panel.lnk");
                if (desktopShortcut) MakeShortcut(desktop, Brand.AppPath);
                else try { if (File.Exists(desktop)) File.Delete(desktop); } catch { }

                // запись в установку/удаление
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Brand.UninstallKey))
                {
                    if (k != null)
                    {
                        k.SetValue("DisplayName", Brand.AppName);
                        k.SetValue("DisplayVersion", Brand.Version);
                        k.SetValue("Publisher", Brand.Publisher);
                        k.SetValue("InstallLocation", Brand.InstallDir);
                        k.SetValue("DisplayIcon", Brand.AppPath);
                        k.SetValue("UninstallString", "\"" + Brand.UninstallPath + "\" /uninstall");
                        k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }

                if (runAfter)
                {
                    try { Process.Start(new ProcessStartInfo(Brand.AppPath) { UseShellExecute = true, WorkingDirectory = Brand.InstallDir }); }
                    catch { }
                }
                return null;
            }
            catch (Exception ex) { return "Install error: " + ex.Message; }
        }

        public static string Uninstall()
        {
            try
            {
                KillApp();
                try { Run("schtasks.exe", "/Delete /TN \"" + Brand.TaskName + "\" /F"); } catch { }

                try
                {
                    string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Zapret Panel.lnk");
                    if (File.Exists(startMenu)) File.Delete(startMenu);
                    string desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Zapret Panel.lnk");
                    if (File.Exists(desktop)) File.Delete(desktop);
                }
                catch { }

                try { Registry.CurrentUser.DeleteSubKeyTree(Brand.UninstallKey, false); } catch { }

                // папка приложения и распакованный zapret
                try { if (Directory.Exists(Brand.InstallDir)) Directory.Delete(Brand.InstallDir, true); } catch { }
                try { if (Directory.Exists(Brand.DataDir)) Directory.Delete(Brand.DataDir, true); } catch { }

                // самоудаление установщика
                try
                {
                    string self = Application.ExecutablePath;
                    if (string.Equals(Path.GetFullPath(self), Path.GetFullPath(Brand.UninstallPath), StringComparison.OrdinalIgnoreCase))
                        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"" + self + "\"")
                        { CreateNoWindow = true, UseShellExecute = false });
                }
                catch { }
                return null;
            }
            catch (Exception ex) { return "Uninstall error: " + ex.Message; }
        }

        static void KillApp()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("ZapretPanel"))
                    try { p.Kill(); p.WaitForExit(3000); } catch { }
                foreach (Process p in Process.GetProcessesByName("winws2"))
                    try { p.Kill(); } catch { }
                foreach (Process p in Process.GetProcessesByName("winws"))
                    try { p.Kill(); } catch { }
            }
            catch { }
        }

        static void MakeShortcut(string lnkPath, string target)
        {
            try
            {
                object sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                object lnk = sh.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnkPath });
                lnk.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { target });
                lnk.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(target) });
                lnk.GetType().InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { target + ",0" });
                lnk.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
            }
            catch { }
        }

        static void Run(string file, string args)
        {
            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            using (Process p = Process.Start(psi)) p.WaitForExit(15000);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool uninstall = false, silent = false;
            if (args != null)
                foreach (string a in args)
                {
                    if (a == null) continue;
                    string k = a.Trim().TrimStart('-', '/').ToLowerInvariant();
                    if (k == "uninstall") uninstall = true;
                    else if (k == "silent") silent = true;
                }

            if (silent)
            {
                string err = uninstall ? Installer.Uninstall() : Installer.Install(true, false);
                Environment.Exit(err == null ? 0 : 1);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(uninstall));
        }
    }
}
