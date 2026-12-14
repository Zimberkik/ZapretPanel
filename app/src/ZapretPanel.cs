using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ZapretPanel
{
    // ------------------------------------------------------------------ палитра
    static class C
    {
        public static readonly Color Bg      = Color.FromArgb(13, 15, 20);
        public static readonly Color Bg2     = Color.FromArgb(18, 21, 28);
        public static readonly Color Card    = Color.FromArgb(23, 27, 35);
        public static readonly Color CardHi  = Color.FromArgb(31, 37, 47);
        public static readonly Color Line    = Color.FromArgb(39, 45, 57);
        public static readonly Color Text    = Color.FromArgb(233, 237, 244);
        public static readonly Color Muted   = Color.FromArgb(124, 134, 152);
        public static readonly Color Accent  = Color.FromArgb(91, 140, 255);
        public static readonly Color Accent2 = Color.FromArgb(168, 85, 247);
        public static readonly Color On1     = Color.FromArgb(48, 227, 180);
        public static readonly Color On2     = Color.FromArgb(15, 160, 124);
        public static readonly Color Off1    = Color.FromArgb(64, 72, 87);
        public static readonly Color Off2    = Color.FromArgb(37, 43, 53);
        public static readonly Color Danger  = Color.FromArgb(255, 110, 110);
        public static readonly Color Warn    = Color.FromArgb(255, 189, 89);
    }

    // ------------------------------------------------------------------ рисование
    static class Gfx
    {
        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            if (rad <= 0 || r.Width <= 0 || r.Height <= 0) { p.AddRectangle(r); return p; }
            int d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static void FillRound(Graphics g, Rectangle r, int rad, Color c)
        {
            using (GraphicsPath p = Round(r, rad))
            using (SolidBrush b = new SolidBrush(c))
                g.FillPath(b, p);
        }

        public static void StrokeRound(Graphics g, Rectangle r, int rad, Color c, float w)
        {
            using (GraphicsPath p = Round(r, rad))
            using (Pen pen = new Pen(c, w))
                g.DrawPath(pen, p);
        }

        // молния по центру квадрата
        public static void Bolt(Graphics g, RectangleF box, Color color)
        {
            float x = box.X, y = box.Y, w = box.Width, h = box.Height;
            PointF[] pts = new PointF[] {
                new PointF(x + w * 0.60f, y + h * 0.06f),
                new PointF(x + w * 0.24f, y + h * 0.56f),
                new PointF(x + w * 0.47f, y + h * 0.56f),
                new PointF(x + w * 0.38f, y + h * 0.94f),
                new PointF(x + w * 0.78f, y + h * 0.42f),
                new PointF(x + w * 0.53f, y + h * 0.42f)
            };
            using (SolidBrush b = new SolidBrush(color))
                g.FillPolygon(b, pts);
        }
    }

    // ------------------------------------------------------------------ карточка
    class Card : Panel
    {
        public int Radius = 14;
        public Color Fill = C.Card;
        public Color Border = C.Line;

        public Card()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = C.Bg;
            DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : C.Bg);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Gfx.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(Border)) g.DrawPath(pen, p);
            }
        }
    }

    // ------------------------------------------------------------------ круглая кнопка
    class PowerButton : Control
    {
        public bool IsOn;
        public bool Busy;
        public Color BackFill = C.Card;
        public Action ClickAction;

        bool hover;
        float anim;
        float pulse;
        Timer t;

        public PowerButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = C.Card;
            Cursor = Cursors.Hand;
            t = new Timer();
            t.Interval = 16;
            t.Tick += new EventHandler(OnTick);
            t.Start();
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            Click += delegate { if (ClickAction != null) ClickAction(); };
        }

        void OnTick(object s, EventArgs e)
        {
            float target = IsOn ? 1f : 0f;
            bool repaint = false;
            if (Math.Abs(anim - target) > 0.001f)
            {
                anim += (target - anim) * 0.20f;
                if (Math.Abs(anim - target) < 0.01f) anim = target;
                repaint = true;
            }
            pulse = (float)((Math.Sin(Environment.TickCount / 620.0) + 1.0) / 2.0);
            if (IsOn || Busy) repaint = true;
            if (repaint) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackFill);

            float cx = Width / 2f, cy = Height / 2f;
            float R = Math.Min(Width, Height) / 2f - 8f;
            float a = anim;

            // свечение
            float glow = (0.55f + 0.45f * pulse) * a;
            if (glow > 0.02f)
            {
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(cx - R - 16, cy - R - 16, (R + 16) * 2, (R + 16) * 2);
                    using (PathGradientBrush pgb = new PathGradientBrush(gp))
                    {
                        pgb.CenterColor = Color.FromArgb((int)(78 * glow), C.On1);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, C.On1) };
                        g.FillPath(pgb, gp);
                    }
                }
            }

            RectangleF circ = new RectangleF(cx - R, cy - R, R * 2, R * 2);

            // тело кнопки
            Color top = Gfx.Mix(C.Off1, C.On1, a);
            Color bot = Gfx.Mix(C.Off2, C.On2, a);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(circ);
                using (LinearGradientBrush br = new LinearGradientBrush(
                    new RectangleF(circ.X, circ.Y, circ.Width, circ.Height + 1), top, bot, 90f))
                    g.FillPath(br, path);

                if (hover)
                {
                    using (LinearGradientBrush br = new LinearGradientBrush(
                        new RectangleF(circ.X, circ.Y, circ.Width, circ.Height + 1),
                        Color.FromArgb(26, 255, 255, 255), Color.FromArgb(3, 255, 255, 255), 90f))
                        g.FillPath(br, path);
                }
                using (Pen p = new Pen(Color.FromArgb(46, 255, 255, 255), 1f))
                    g.DrawPath(p, path);
            }

            // иконка питания
            Color ic = a > 0.5f ? Color.White : Color.FromArgb(200, C.Text);
            float ir = R * 0.30f;
            using (Pen pen = new Pen(ic, Math.Max(3f, R * 0.088f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawArc(pen, cx - ir, cy - ir, ir * 2, ir * 2, -62f, 304f);
                g.DrawLine(pen, cx, cy - ir - R * 0.13f, cx, cy - ir * 0.10f);
            }

            if (Busy)
            {
                float ang = (float)(Environment.TickCount / 3.4 % 360.0);
                using (Pen pen = new Pen(Color.FromArgb(150, 255, 255, 255), 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, cx - R + 3, cy - R + 3, R * 2 - 6, R * 2 - 6, ang, 70);
                }
            }
        }
    }

    // ------------------------------------------------------------------ плитка сценария
    class ScenarioChip : Control
    {
        public int Number;
        public string FileName;
        public bool Selected;
        public Action ClickAction;

        bool hover;

        public ScenarioChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = C.Bg;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; Invalidate(); };
            Click += delegate { if (ClickAction != null) ClickAction(); };
        }

        public bool HasFile { get { return !string.IsNullOrEmpty(FileName); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : C.Bg);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Gfx.Round(r, 9))
            {
                if (Selected)
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(
                        new Rectangle(r.X, r.Y, r.Width, r.Height + 1),
                        Color.FromArgb(70, C.Accent), Color.FromArgb(66, C.Accent2), 35f))
                        g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(150, C.Accent))) g.DrawPath(pen, p);
                }
                else if (hover && HasFile)
                {
                    using (SolidBrush b = new SolidBrush(C.CardHi)) g.FillPath(b, p);
                    using (Pen pen = new Pen(Color.FromArgb(70, C.Accent))) g.DrawPath(pen, p);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(C.Card)) g.FillPath(b, p);
                    using (Pen pen = new Pen(C.Line)) g.DrawPath(pen, p);
                }
            }

            Color fc;
            if (Selected) fc = Color.White;
            else if (!HasFile) fc = Color.FromArgb(70, C.Muted);
            else fc = C.Text;

            string s = Number.ToString();
            TextRenderer.DrawText(g, s, Font, r, fc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (HasFile && !Selected)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(190, C.Accent)))
                    g.FillEllipse(b, new Rectangle(r.Right - 8, r.Y + 5, 3, 3));
            }
        }
    }

    // ------------------------------------------------------------------ маленькая кнопка
    class IconButton : Control
    {
        public string Glyph;
        public bool AccentStyle;
        public bool Outlined;
        public Action ClickAction;

        bool hover, down;

        public IconButton(string glyph)
        {
            Glyph = glyph;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = C.Bg;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            MouseEnter += delegate { hover = true; Invalidate(); };
            MouseLeave += delegate { hover = false; down = false; Invalidate(); };
            MouseDown += delegate { down = true; Invalidate(); };
            MouseUp += delegate { down = false; Invalidate(); };
            Click += delegate { if (ClickAction != null) ClickAction(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Parent != null ? Parent.BackColor : C.Bg);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Gfx.Round(r, 9))
            {
                if (AccentStyle)
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(
                        new Rectangle(r.X, r.Y, r.Width, r.Height + 1),
                        down ? C.Accent2 : C.Accent, C.Accent2, 30f))
                        g.FillPath(b, p);
                }
                else if (Outlined)
                {
                    using (SolidBrush b = new SolidBrush(hover ? C.CardHi : C.Card)) g.FillPath(b, p);
                    using (Pen pen = new Pen(hover ? Color.FromArgb(110, C.Accent) : C.Line)) g.DrawPath(pen, p);
                }
                else if (hover)
                {
                    using (SolidBrush b = new SolidBrush(down ? C.CardHi : Color.FromArgb(45, 255, 255, 255)))
                        g.FillPath(b, p);
                }
            }

            Color fc = AccentStyle ? Color.White : (hover ? C.Text : C.Muted);
            TextRenderer.DrawText(g, Glyph, Font, r, fc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // ------------------------------------------------------------------ настройки
    class Settings
    {
        public readonly string File;
        readonly Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Settings(string file)
        {
            File = file;
            try
            {
                if (System.IO.File.Exists(file))
                {
                    foreach (string raw in System.IO.File.ReadAllLines(file, Encoding.UTF8))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#")) continue;
                        int i = line.IndexOf('=');
                        if (i <= 0) continue;
                        map[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                    }
                }
            }
            catch { }
        }

        public string Get(string k)
        {
            string v;
            return map.TryGetValue(k, out v) ? v : "";
        }

        public int GetInt(string k, int def)
        {
            int v;
            return int.TryParse(Get(k), out v) ? v : def;
        }

        public void Set(string k, string v) { map[k] = v == null ? "" : v; }

        public void Save()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Zapret Panel settings");
                for (int i = 1; i <= 40; i++) sb.AppendLine("scenario_" + i + "=" + Get("scenario_" + i));
                sb.AppendLine("selected=" + Get("selected"));
                sb.AppendLine("zapret_dir=" + Get("zapret_dir"));
                sb.AppendLine("autostart=" + Get("autostart"));
                sb.AppendLine("autostart_path=" + Get("autostart_path"));
                sb.AppendLine("first_run_done=" + Get("first_run_done"));
                System.IO.File.WriteAllText(File, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ движок zapret
    class Zapret
    {
        public string Dir;

        static readonly string[] EngineNames = new string[] { "winws", "winws2" };

        public Zapret(string dir) { Dir = dir; }

        public bool Ready
        {
            get { return !string.IsNullOrEmpty(Dir) && Directory.Exists(Dir); }
        }

        public string ListsDir { get { return Path.Combine(Dir, "lists"); } }
        public string ListFile { get { return Path.Combine(ListsDir, "list-general-user.txt"); } }
        public string ListMainFile { get { return Path.Combine(ListsDir, "list-general.txt"); } }

        public static bool EngineAlive()
        {
            foreach (string name in EngineNames)
            {
                try
                {
                    Process[] ps = Process.GetProcessesByName(name);
                    if (ps.Length > 0)
                    {
                        foreach (Process p in ps) p.Dispose();
                        return true;
                    }
                }
                catch { }
            }
            return false;
        }

        public static void KillEngine()
        {
            foreach (string name in EngineNames)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(name))
                    {
                        try { p.Kill(); } catch { }
                        p.Dispose();
                    }
                }
                catch { }
            }
        }

        // прячем консольные окна движка, чтобы ни мигало, ни висело в панели задач
        public static void HideEngineWindows()
        {
            foreach (string name in EngineNames)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            IntPtr h = p.MainWindowHandle;
                            if (h != IntPtr.Zero && Native.IsWindowVisible(h)) Native.ShowWindow(h, 0);
                        }
                        catch { }
                        p.Dispose();
                    }
                }
                catch { }
            }
        }

        public int CountListEntries()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (string f in new string[] { ListMainFile, ListFile })
                {
                    if (!System.IO.File.Exists(f)) continue;
                    foreach (string l in System.IO.File.ReadAllLines(f, Encoding.UTF8))
                    {
                        string t = l.Trim();
                        if (t.Length > 0 && !t.StartsWith("#")) set.Add(t);
                    }
                }
                return set.Count;
            }
            catch { return -1; }
        }

        public bool ListExists { get { return System.IO.File.Exists(ListFile); } }

        public static bool IsServiceBat(string fileName)
        {
            string n = fileName.ToLowerInvariant();
            return n.Contains("service") || n.Contains("install") || n.Contains("uninstall")
                || n.Contains("remove") || n.Contains("update") || n.Contains("restart")
                || n.Contains("delete");
        }

        public string[] GetScenarioBats()
        {
            if (!Ready) return new string[0];
            try
            {
                List<string> files = new List<string>(Directory.GetFiles(Dir, "*.bat", SearchOption.TopDirectoryOnly));
                files = files.Where(f => !IsServiceBat(Path.GetFileName(f))).ToList();
                files.Sort(delegate(string a, string b)
                {
                    string na = Path.GetFileName(a), nb = Path.GetFileName(b);
                    int ka = na.Equals("general.bat", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                    int kb = nb.Equals("general.bat", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                    if (ka != kb) return ka - kb;
                    int cmp = Native.StrCmpLogicalW(na, nb);
                    return cmp != 0 ? cmp : string.Compare(na, nb, StringComparison.OrdinalIgnoreCase);
                });
                return files.ToArray();
            }
            catch { return new string[0]; }
        }

        public string NormalizeHost(string raw)
        {
            if (raw == null) return "";
            string s = raw.Trim().Trim('.').ToLowerInvariant();
            s = s.Replace("http://", "").Replace("https://", "").Replace("ftp://", "");
            int at = s.IndexOf('@');
            if (at >= 0) s = s.Substring(at + 1);
            int slash = s.IndexOf('/');
            if (slash >= 0) s = s.Substring(0, slash);
            int q = s.IndexOf('?');
            if (q >= 0) s = s.Substring(0, q);
            int colon = s.IndexOf(':');
            if (colon > 0) s = s.Substring(0, colon);
            s = s.Trim().Trim('.');
            return s;
        }

        public bool IsValidHost(string host)
        {
            if (string.IsNullOrEmpty(host) || host.Length > 253) return false;
            if (host.Contains("..") || host.StartsWith(".") || host.StartsWith("-")) return false;
            if (!Regex.IsMatch(host, @"^[a-z0-9]([a-z0-9\-\.]*[a-z0-9])?$")) return false;
            return true;
        }

        // возвращает: 0 — добавили, 1 — уже было, -1 — ошибка
        public int AddHost(string host, out string message)
        {
            message = "";
            try
            {
                if (!Directory.Exists(ListsDir)) Directory.CreateDirectory(ListsDir);
                List<string> lines = new List<string>();
                if (System.IO.File.Exists(ListFile))
                    lines.AddRange(System.IO.File.ReadAllLines(ListFile, Encoding.UTF8));

                foreach (string l in lines)
                {
                    if (l.Trim().Equals(host, StringComparison.OrdinalIgnoreCase))
                    {
                        message = "already in the list";
                        return 1;
                    }
                }

                if (!System.IO.File.Exists(ListFile) || lines.Count == 0)
                {
                    System.IO.File.AppendAllText(ListFile, host + Environment.NewLine, new UTF8Encoding(false));
                }
                else
                {
                    string prefix = lines[lines.Count - 1].Trim().Length > 0 ? Environment.NewLine : "";
                    System.IO.File.AppendAllText(ListFile, prefix + host + Environment.NewLine, new UTF8Encoding(false));
                }
                message = "added to list-general-user";
                return 0;
            }
            catch (Exception ex)
            {
                message = "could not write: " + ex.Message;
                return -1;
            }
        }
    }

    // ------------------------------------------------------------------ p/invoke
    static class Native
    {
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        public static extern int StrCmpLogicalW(string x, string y);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string className, string windowName);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);
    }

    // ------------------------------------------------------------------ главное окно
    public class MainForm : Form, IMessageFilter
    {
        enum State { Off, Starting, On, Stopping, Error }

        const int WM_NCLBUTTONDOWN = 0xA1;
        const int HTCAPTION = 0x2;
        const int EM_SETCUEBANNER = 0x1501;
        const int WM_LBUTTONDOWN = 0x0201;
        const int WM_LBUTTONDBLCLK = 0x0203;
        const int WM_RBUTTONDOWN = 0x0204;

        readonly string appDir;
        readonly Settings st;
        Zapret zap;

        // папка zapret вшита в exe (ресурс), кнопка выбора не нужна
        const int MaxChips = 40;
        const int GridCols = 6;

        PowerButton power;
        ScenarioChip[] chips = new ScenarioChip[MaxChips];
        int chipCount;
        int scenarioHeaderY = 254, listHeaderY = 444;
        TextBox txtDomain;
        Card boxWrap;
        bool editMode;
        IconButton btnAdd;
        Label lblState, lblSub, lblListInfo, lblFoot;
#if MIT
        Label lblMark;
#endif
        ToolTip tip;
        NotifyIcon tray;
        ToolStripMenuItem trayAuto;
        bool exitRequested;
        bool allowVisible;
        readonly bool startHidden;
        readonly bool autoStart;

        State state = State.Off;
        DateTime deadline = DateTime.MaxValue;
        Process cmdProc;
        string footColor = "muted";

        public MainForm(bool startHidden, bool autoStart)
        {
            this.startHidden = startHidden;
            this.autoStart = autoStart;
            appDir = Path.GetDirectoryName(Application.ExecutablePath);
            st = new Settings(Path.Combine(appDir, Brand.SettingsFile));

            // папка zapret вшита в exe ресурсом и распаковывается при старте
            string dir = EmbeddedZapret.Ensure();
            zap = new Zapret(dir);
            st.Set("zapret_dir", dir);

            SuspendLayout();
            BuildUi();
            ResumeLayout(false);
            PerformLayout();
            Application.AddMessageFilter(this);

            LoadScenarios();
            BuildTray();
            StartShowListener();
            if (Zapret.EngineAlive()) state = State.On;
            ApplyState(false);
            RefreshListInfo();

            timer.Interval = 600;
            timer.Tick += new EventHandler(OnTimer);
            timer.Start();

            if (!zap.Ready)
            {
                Foot("embedded zapret folder failed to unpack", "warn");
                if (tray != null)
                    tray.ShowBalloonTip(4000, Brand.WindowTitle, "Could not unpack the embedded zapret folder — restart the panel as administrator.", ToolTipIcon.Warning);
            }

            allowVisible = !startHidden;
            if (startHidden) ShowInTaskbar = false;

            // автозапуск: сразу поднимаем выбранный сценарий
            if (autoStart && state != State.On && zap.Ready && SelectedFileName().Length > 0)
                StartZapret();
        }

        // не показывать окно при тихом старте (--tray), даже когда Application.Run вызывает Show
        protected override void SetVisibleCore(bool value)
        {
            if (!allowVisible)
            {
                value = false;
                if (!IsHandleCreated) CreateHandle();
            }
            base.SetVisibleCore(value);
        }
        readonly Timer timer = new Timer();
        System.Threading.EventWaitHandle showEvent;

        void StartShowListener()
        {
            try
            {
                showEvent = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, Brand.ShowEventName);
                System.Threading.Thread t = new System.Threading.Thread(delegate()
                {
                    while (true)
                    {
                        try { showEvent.WaitOne(); } catch { break; }
                        try { BeginInvoke(new Action(ShowPanel)); } catch { }
                    }
                });
                t.IsBackground = true;
                t.Start();
            }
            catch { }
        }

        // -------------------------------------------------------------- каркас
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        void BuildUi()
        {
            Text = Brand.WindowTitle;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 664);
            BackColor = C.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 9f);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            tip = new ToolTip();
            tip.InitialDelay = 350;

            // кнопки заголовка
            IconButton btnClose = new IconButton("\u2715");
            btnClose.SetBounds(ClientSize.Width - 40, 11, 30, 24);
            btnClose.ClickAction = delegate { Close(); };
            btnClose.Font = new Font("Segoe UI", 10f, FontStyle.Bold);

            IconButton btnMin = new IconButton("\u2014");
            btnMin.SetBounds(ClientSize.Width - 72, 11, 30, 24);
            btnMin.ClickAction = delegate { HideToTray(); };
            btnMin.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

            Controls.Add(btnClose);
            Controls.Add(btnMin);

            // карточка с кнопкой
            Card cardTop = new Card();
            cardTop.SetBounds(14, 58, 392, 186);
            Controls.Add(cardTop);

            power = new PowerButton();
            power.SetBounds(140, 12, 112, 112);
            power.BackFill = cardTop.Fill;
            power.ClickAction = delegate { Toggle(); };
            cardTop.Controls.Add(power);

            lblState = new Label();
            lblState.SetBounds(0, 126, 392, 24);
            lblState.TextAlign = ContentAlignment.MiddleCenter;
            lblState.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            lblState.ForeColor = C.Muted;
            lblState.BackColor = C.Card;
            cardTop.Controls.Add(lblState);

            lblSub = new Label();
            lblSub.SetBounds(0, 150, 392, 18);
            lblSub.TextAlign = ContentAlignment.MiddleCenter;
            lblSub.Font = new Font("Segoe UI", 8.5f);
            lblSub.ForeColor = C.Muted;
            lblSub.BackColor = C.Card;
            cardTop.Controls.Add(lblSub);

            // плитки сценариев — все найденные .bat, мелкой сеткой
            chipCount = Math.Min(zap.GetScenarioBats().Length, MaxChips);
            int gapX = 6, gapY = 6, chipH = 26;
            int chipW = (392 - gapX * (GridCols - 1)) / GridCols;
            int gridTop = 272;
            int rows = Math.Max(1, (chipCount + GridCols - 1) / GridCols);
            int gridW = chipW * GridCols + gapX * (GridCols - 1);
            int x0 = 14 + (392 - gridW) / 2;
            for (int i = 0; i < chipCount; i++)
            {
                int col = i % GridCols, row = i / GridCols;
                ScenarioChip chip = new ScenarioChip();
                chip.Number = i + 1;
                chip.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                chip.SetBounds(x0 + col * (chipW + gapX), gridTop + row * (chipH + gapY), chipW, chipH);
                int idx = i;
                chip.ClickAction = delegate { SelectScenario(idx + 1); };
                Controls.Add(chip);
                chips[i] = chip;
            }

            int gridBottom = gridTop + rows * chipH + (rows - 1) * gapY;
            scenarioHeaderY = 254;
            listHeaderY = gridBottom + 16;
            int cardListTop = listHeaderY + 18;

            // карточка list-general
            Card cardList = new Card();
            cardList.SetBounds(14, cardListTop, 392, 92);
            Controls.Add(cardList);

            boxWrap = new Card();
            boxWrap.Radius = 9;
            boxWrap.Fill = C.Bg2;
            boxWrap.Border = C.Line;
            boxWrap.SetBounds(14, 14, 296, 34);
            boxWrap.Cursor = Cursors.IBeam;
            cardList.Controls.Add(boxWrap);

            // поле ввода выключено, пока не сделан двойной клик по нему
            txtDomain = new TextBox();
            txtDomain.BorderStyle = BorderStyle.None;
            txtDomain.BackColor = C.Bg2;
            txtDomain.ForeColor = C.Text;
            txtDomain.Font = new Font("Segoe UI", 9.5f);
            txtDomain.SetBounds(10, 8, 276, 20);
            txtDomain.Enabled = false;
            txtDomain.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    if (txtDomain.Text.Trim().Length == 0) { EndEdit(); return; }
                    if (AddDomain()) EndEdit();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    EndEdit();
                }
            };
            boxWrap.Controls.Add(txtDomain);

            btnAdd = new IconButton("+");
            btnAdd.AccentStyle = true;
            btnAdd.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            btnAdd.SetBounds(322, 14, 56, 34);
            btnAdd.ClickAction = delegate { AddDomain(); };
            cardList.Controls.Add(btnAdd);

            lblListInfo = new Label();
            lblListInfo.SetBounds(16, 56, 360, 18);
            lblListInfo.Font = new Font("Segoe UI", 8.5f);
            lblListInfo.ForeColor = C.Muted;
            lblListInfo.BackColor = C.Card;
            cardList.Controls.Add(lblListInfo);

            // футер
            lblFoot = new Label();
            lblFoot.SetBounds(16, cardListTop + 122, 392, 18);
            lblFoot.Font = new Font("Segoe UI", 8f);
            lblFoot.ForeColor = C.Muted;
            lblFoot.BackColor = C.Bg;
            Controls.Add(lblFoot);

#if MIT
            // маленькая плашка автора, тихо в правом нижнем углу
            lblMark = new Label();
            lblMark.Text = "MIT GUI · @Zimberkik";
            lblMark.Font = new Font("Segoe UI", 7.25f);
            lblMark.ForeColor = Color.FromArgb(104, 112, 128);
            lblMark.BackColor = C.Bg2;
            lblMark.TextAlign = ContentAlignment.MiddleCenter;
            Size ms = TextRenderer.MeasureText(lblMark.Text, lblMark.Font);
            int mw = ms.Width + 16, mh = 16;
            lblMark.SetBounds(ClientSize.Width - 16 - mw, lblFoot.Top + 1, mw, mh);
            lblMark.Region = new Region(Gfx.Round(new Rectangle(0, 0, mw, mh), 8));
            Controls.Add(lblMark);
            lblFoot.Width = ClientSize.Width - 32 - mw - 8;
#endif

            ClientSize = new Size(420, lblFoot.Bottom + 10);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SetCue("double-click to edit");
        }

        // -------------------------------------------------------------- ввод домена
        // двойной клик по полю включает ввод; выход — Enter (пустое поле) или клик мимо поля
        void SetCue(string text)
        {
            try
            {
                if (txtDomain != null && txtDomain.IsHandleCreated)
                    Native.SendMessage(txtDomain.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
            }
            catch { }
        }

        void BeginEdit()
        {
            if (editMode) return;
            if (!zap.Ready) { Foot("zapret folder not found — nowhere to write", "warn"); return; }
            editMode = true;
            txtDomain.Enabled = true;
            boxWrap.Border = C.Accent;
            boxWrap.Invalidate();
            txtDomain.Focus();
            txtDomain.SelectAll();
            SetCue("domain or site address");
        }

        void EndEdit()
        {
            if (!editMode) return;
            editMode = false;
            txtDomain.Enabled = false;
            boxWrap.Border = C.Line;
            boxWrap.Invalidate();
            SetCue("double-click to edit");
            try { ActiveControl = null; } catch { }
        }

        bool IsOverControl(Control c, Point screenPt)
        {
            try { return c != null && c.IsHandleCreated && c.RectangleToScreen(c.ClientRectangle).Contains(screenPt); }
            catch { return false; }
        }

        public bool PreFilterMessage(ref Message m)
        {
            Point pt = Cursor.Position;

            // двойной клик по полю — включить ввод
            if (m.Msg == WM_LBUTTONDBLCLK && !editMode && IsOverControl(boxWrap, pt))
            {
                BeginEdit();
                return true;
            }

            // клик по пустому месту (вне поля) — выйти из ввода
            if (editMode && (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK || m.Msg == WM_RBUTTONDOWN))
            {
                if (!IsOverControl(txtDomain, pt)) EndEdit();
            }
            return false;
        }

        // -------------------------------------------------------------- рисование окна
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Rectangle r = ClientRectangle;
            using (LinearGradientBrush br = new LinearGradientBrush(
                new Rectangle(0, 0, r.Width, Math.Max(2, r.Height)), C.Bg2, C.Bg, 90f))
                e.Graphics.FillRectangle(br, r);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // логотип
            Rectangle logo = new Rectangle(18, 13, 22, 22);
            using (GraphicsPath p = Gfx.Round(logo, 7))
            using (LinearGradientBrush br = new LinearGradientBrush(
                new Rectangle(logo.X, logo.Y, logo.Width, logo.Height + 1), C.Accent, C.Accent2, 45f))
                g.FillPath(br, p);
            Gfx.Bolt(g, new RectangleF(logo.X, logo.Y, logo.Width, logo.Height), Color.White);

            using (Font f1 = new Font("Segoe UI", 10f, FontStyle.Bold))
            using (Font f2 = new Font("Segoe UI", 10f))
            {
                Size s1 = TextRenderer.MeasureText("ZAPRET", f1);
                TextRenderer.DrawText(g, "ZAPRET", f1, new Point(logo.Right + 9, 17), C.Text);
                TextRenderer.DrawText(g, "PANEL", f2, new Point(logo.Right + 9 + s1.Width - 4, 17), C.Muted);
            }

            // разделитель
            using (Pen pen = new Pen(Color.FromArgb(60, C.Line)))
                g.DrawLine(pen, 0, 47, ClientSize.Width, 47);

            // заголовки секций
            using (Font fh = new Font("Segoe UI", 8f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, "SCENARIO", fh, new Point(18, scenarioHeaderY), C.Muted);
                TextRenderer.DrawText(g, "LIST GENERAL", fh, new Point(18, listHeaderY), C.Muted);
            }
        }

        // -------------------------------------------------------------- перетаскивание
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < 47)
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }

        // -------------------------------------------------------------- сценарии
        string SelectedFileName()
        {
            int n = st.GetInt("selected", 1);
            if (n < 1 || n > chipCount || chips[n - 1] == null) return "";
            ScenarioChip c = chips[n - 1];
            return c.FileName == null ? "" : c.FileName;
        }

        void LoadScenarios()
        {
            string[] bats = zap.GetScenarioBats();
            int sel = st.GetInt("selected", 1);
            if (sel < 1 || sel > chipCount) sel = 1;
            if (chipCount == 0)
            {
                Foot("no .bat files found in the zapret folder", "warn");
                return;
            }

            HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] assigned = new string[chipCount];

            // 1) привязки из настроек
            for (int i = 0; i < chipCount; i++)
            {
                string saved = st.Get("scenario_" + (i + 1));
                if (saved.Length == 0) continue;
                if (!zap.Ready || !File.Exists(Path.Combine(zap.Dir, saved))) continue;
                if (used.Contains(saved)) continue;
                assigned[i] = saved;
                used.Add(saved);
            }

            // 2) свободные слоты — остальные .bat по порядку
            int next = 0;
            for (int i = 0; i < chipCount; i++)
            {
                if (assigned[i] != null) continue;
                while (next < bats.Length && used.Contains(Path.GetFileName(bats[next]))) next++;
                if (next >= bats.Length) break;
                assigned[i] = Path.GetFileName(bats[next]);
                used.Add(assigned[i]);
                next++;
            }

            for (int i = 0; i < chipCount; i++)
            {
                chips[i].FileName = assigned[i];
                st.Set("scenario_" + (i + 1), assigned[i] == null ? "" : assigned[i]);
                tip.SetToolTip(chips[i], assigned[i] == null ? "slot is empty" : assigned[i]);
                chips[i].Invalidate();
            }

            // выбранный слот, если пуст — берём первый непустой
            bool hasAny = chips[sel - 1].FileName != null;
            if (!hasAny)
            {
                for (int i = 0; i < chipCount; i++)
                    if (chips[i].FileName != null) { sel = i + 1; hasAny = true; break; }
            }
            st.Set("selected", sel.ToString());
            for (int i = 0; i < chipCount; i++) chips[i].Selected = false;
            if (hasAny) chips[sel - 1].Selected = true;
            for (int i = 0; i < chipCount; i++) chips[i].Invalidate();
            st.Save();
            ApplyState(false);
        }

        void SelectScenario(int number)
        {
            if (number < 1 || number > chipCount) return;
            ScenarioChip target = chips[number - 1];
            if (!target.HasFile)
            {
                Foot("slot " + number + " is empty — no matching .bat in the folder", "warn");
                return;
            }
            if (st.GetInt("selected", 1) == number) return;

            for (int i = 0; i < chipCount; i++) chips[i].Selected = false;
            target.Selected = true;
            for (int i = 0; i < chipCount; i++) chips[i].Invalidate();
            st.Set("selected", number.ToString());
            st.Save();
            ApplyState(false);
            Invalidate(new Rectangle(0, scenarioHeaderY - 4, ClientSize.Width, 24));

            if (state == State.On)
                Foot("scenario " + number + " — restart protection to apply", "warn");
            else
                Foot("scenario " + number + " · " + target.FileName, "muted");
        }

        // -------------------------------------------------------------- вкл / выкл
        void Toggle()
        {
            if (state == State.On) StopZapret();
            else if (state == State.Off || state == State.Error) StartZapret();
        }

        void StartZapret()
        {
            if (!zap.Ready)
            {
                Foot("embedded zapret folder failed to unpack: " + zap.Dir, "warn");
                return;
            }

            string file = SelectedFileName();
            if (file.Length == 0)
            {
                Foot("no scenario selected — no .bat in the folder", "warn");
                return;
            }

            string batPath = Path.Combine(zap.Dir, file);
            if (!File.Exists(batPath))
            {
                Foot("scenario file not found: " + file, "warn");
                LoadScenarios();
                return;
            }

            try
            {
                string logFile = Path.Combine(appDir, "zapret-run.log");
                string args = "/c \"\"" + batPath + "\" > \"" + logFile + "\" 2>&1\"";

                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", args);
                psi.WorkingDirectory = zap.Dir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.EnvironmentVariables["NO_UPDATE_CHECK"] = "1";

                cmdProc = Process.Start(psi);
                state = State.Starting;
                deadline = DateTime.Now.AddSeconds(7);
                timer.Interval = 120;
                ApplyState(true);
                Foot("starting scenario " + file + " …", "muted");
            }
            catch (Exception ex)
            {
                state = State.Error;
                ApplyState(false);
                Foot("could not start: " + ex.Message, "warn");
            }
        }

        void StopZapret()
        {
            Zapret.KillEngine();
            try
            {
                if (cmdProc != null && !cmdProc.HasExited) cmdProc.Kill();
            }
            catch { }
            cmdProc = null;
            state = State.Off;
            ApplyState(true);
            Foot("protection is off", "muted");
        }

        void OnTimer(object s, EventArgs e)
        {
            Zapret.HideEngineWindows();
            bool alive = Zapret.EngineAlive();

            if (state == State.Starting)
            {
                if (alive) { state = State.On; timer.Interval = 600; ApplyState(true); Foot("protection on · " + SelectedFileName(), "ok"); }
                else if (DateTime.Now > deadline)
                {
                    state = State.Error;
                    timer.Interval = 600;
                    ApplyState(false);
                    string hint = ReadLogTail();
                    Foot("engine did not start" + (hint.Length > 0 ? " · " + hint : ""), "warn");
                }
            }
            else if (state == State.On && !alive)
            {
                state = State.Off;
                ApplyState(false);
                Foot("engine stopped", "muted");
            }
        }

        string ReadLogTail()
        {
            try
            {
                string logFile = Path.Combine(appDir, "zapret-run.log");
                if (!File.Exists(logFile)) return "";
                string[] lines = File.ReadAllLines(logFile, Encoding.Default);
                for (int i = lines.Length - 1; i >= 0; i--)
                {
                    string l = lines[i].Trim();
                    if (l.Length > 0) return l.Length > 90 ? l.Substring(0, 90) + "…" : l;
                }
            }
            catch { }
            return "";
        }

        void ApplyState(bool repaint)
        {
            bool on = state == State.On;
            power.IsOn = on;
            power.Busy = state == State.Starting || state == State.Stopping;

            string caption;
            Color color;

            if (state == State.On) { caption = "ON"; color = C.On1; }
            else if (state == State.Starting) { caption = "STARTING…"; color = C.Warn; }
            else if (state == State.Stopping) { caption = "STOPPING…"; color = C.Warn; }
            else if (state == State.Error) { caption = "ERROR"; color = C.Danger; }
            else { caption = "OFF"; color = C.Muted; }

            lblState.Text = caption;
            lblState.ForeColor = color;

            int n = st.GetInt("selected", 1);
            string file = SelectedFileName();
            lblSub.Text = file.Length > 0 ? "scenario " + n + " · " + file : "no scenario selected";

            if (tray != null)
            {
                string t = "Zapret: " + caption.ToLowerInvariant();
                if (file.Length > 0) t += " · " + file;
                if (t.Length > 63) t = t.Substring(0, 63);
                try { tray.Text = t; } catch { }
            }

            if (repaint) { lblState.Refresh(); lblSub.Refresh(); }
        }

        // -------------------------------------------------------------- list general
        void RefreshListInfo()
        {
            if (!zap.Ready)
            {
                lblListInfo.Text = "no access to the zapret folder";
                lblListInfo.ForeColor = Color.FromArgb(200, C.Warn);
                return;
            }
            int n = zap.CountListEntries();
            if (n < 0)
            {
                lblListInfo.Text = "could not read lists\\list-general.txt";
                lblListInfo.ForeColor = Color.FromArgb(200, C.Warn);
            }
            else
            {
                lblListInfo.Text = "in list " + n + " domain(s) · writing to list-general-user.txt";
                lblListInfo.ForeColor = C.Muted;
            }
        }

        bool AddDomain()
        {
            string raw = txtDomain.Text.Trim();
            if (raw.Length == 0) { Foot("enter a site address", "warn"); return false; }

            if (!zap.Ready)
            {
                Foot("zapret folder not found — nowhere to write", "warn");
                return false;
            }

            string host = zap.NormalizeHost(raw);
            if (!zap.IsValidHost(host))
            {
                Foot("«" + raw + "» does not look like an address", "warn");
                return false;
            }

            string msg;
            int res = zap.AddHost(host, out msg);

            if (res == 0)
            {
                txtDomain.Clear();
                Foot(host + " — " + msg, "ok");
                RefreshListInfo();
                if (state == State.On) Foot(host + " added · restart the scenario", "warn");
                return true;
            }
            else if (res == 1)
            {
                txtDomain.Clear();
                Foot(host + " — " + msg, "muted");
                RefreshListInfo();
                return true;
            }
            else
            {
                Foot(msg, "warn");
                return false;
            }
        }

        // -------------------------------------------------------------- трей
        void BuildTray()
        {
            tray = new NotifyIcon();
            try { tray.Icon = Icon; } catch { }
            if (tray.Icon == null) tray.Icon = SystemIcons.Application;
            tray.Text = Brand.TrayText;
            tray.Visible = true;

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Font = new Font("Segoe UI", 9f);
            menu.Items.Add("Open panel", null, delegate { ShowPanel(); });
            menu.Items.Add("Turn on / off", null, delegate { Toggle(); });
            menu.Items.Add(new ToolStripSeparator());
            trayAuto = new ToolStripMenuItem("Start with Windows");
            trayAuto.Click += delegate { ToggleAutoStart(); };
            menu.Items.Add(trayAuto);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit", null, delegate { ExitApp(); });
            menu.Opening += delegate { try { trayAuto.Checked = AutoStart.IsEnabled(); } catch { } };
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowPanel(); };
        }

        void ShowPanel()
        {
            allowVisible = true;
            ShowInTaskbar = true;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        void HideToTray()
        {
            Hide();
            ShowInTaskbar = false;
        }

        // -------------------------------------------------------------- автозапуск
        void ToggleAutoStart()
        {
            try
            {
                if (AutoStart.IsEnabled())
                {
                    AutoStart.Disable();
                    st.Set("autostart", "0");
                    Foot("autostart is off", "");
                }
                else
                {
                    st.Set("autostart", "1");
                    st.Set("autostart_path", Application.ExecutablePath);
                    if (AutoStart.Enable(Application.ExecutablePath)) Foot("autostart enabled", "ok");
                    else Foot("could not enable autostart", "warn");
                }
                st.Save();
                if (trayAuto != null) trayAuto.Checked = AutoStart.IsEnabled();
            }
            catch { }
        }

        void ExitApp()
        {
            exitRequested = true;
            Close();
        }

        // -------------------------------------------------------------- папка
        void Foot(string text, string kind)
        {
            lblFoot.Text = text;
            footColor = kind;
            if (kind == "warn") lblFoot.ForeColor = Color.FromArgb(220, C.Warn);
            else if (kind == "ok") lblFoot.ForeColor = Color.FromArgb(220, C.On1);
            else lblFoot.ForeColor = C.Muted;
            lblFoot.Refresh();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // любое закрытие (крестик, Alt+F4, свёртывание системы) — в трей,
            // кроме выключения Windows и явного «Выход» из меню трея
            if (!exitRequested && e.CloseReason != CloseReason.WindowsShutDown
                && e.CloseReason != CloseReason.ApplicationExitCall)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            timer.Stop();
            try { if (tray != null) { tray.Visible = false; tray.Dispose(); } } catch { }
            try { st.Save(); } catch { }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { Application.RemoveMessageFilter(this); } catch { }
            base.OnFormClosed(e);
        }
    }

    // ------------------------------------------------------------------ брендинг сборки
    static class Brand
    {
#if MIT
        public const string TaskName = "ZapretPanelMIT";
        public const string MutexName = "ZapretPanelMIT_SingleInstance";
        public const string ShowEventName = "ZapretPanelMIT_Show";
        public const string WindowTitle = "Zapret Panel MIT";
        public const string TrayText = "Zapret Panel MIT";
        public const bool Mark = true;
        public const string SettingsFile = "settings-mit.ini";
#else
        public const string TaskName = "ZapretPanel";
        public const string MutexName = "ZapretPanel_SingleInstance";
        public const string ShowEventName = "ZapretPanel_Show";
        public const string WindowTitle = "Zapret Panel";
        public const string TrayText = "Zapret Panel";
        public const bool Mark = false;
        public const string SettingsFile = "settings.ini";
#endif
    }

    // ------------------------------------------------------------------ автозапуск
    static class AutoStart
    {
        public const string TaskName = Brand.TaskName;

        public static bool IsEnabled()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", "/Query /TN \"" + TaskName + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (!p.WaitForExit(5000)) { try { p.Kill(); } catch { } return false; }
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        public static bool Enable(string exePath)
        {
            // через XML: путь с пробелами не ломает команду, как с /TR
            string xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n"
                + "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n"
                + "  <RegistrationInfo><Author>ZimSoft</Author></RegistrationInfo>\r\n"
                + "  <Triggers><LogonTrigger><Enabled>true</Enabled></LogonTrigger></Triggers>\r\n"
                + "  <Principals><Principal id=\"Author\"><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\r\n"
                + "  <Settings>\r\n"
                + "    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n"
                + "    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n"
                + "    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n"
                + "    <AllowHardTerminate>true</AllowHardTerminate>\r\n"
                + "    <StartWhenAvailable>false</StartWhenAvailable>\r\n"
                + "    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n"
                + "    <IdleSettings><StopOnIdleEnd>true</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>\r\n"
                + "    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n"
                + "    <Enabled>true</Enabled>\r\n"
                + "    <Hidden>false</Hidden>\r\n"
                + "    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n"
                + "    <WakeToRun>false</WakeToRun>\r\n"
                + "    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n"
                + "    <Priority>7</Priority>\r\n"
                + "  </Settings>\r\n"
                + "  <Actions Context=\"Author\"><Exec><Command>" + XmlEsc(exePath) + "</Command><Arguments>--tray --start</Arguments></Exec></Actions>\r\n"
                + "</Task>\r\n";
            string tmp = Path.Combine(Path.GetTempPath(), "zapretpanel-task-" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                File.WriteAllText(tmp, xml, Encoding.Unicode);
                return Run("/Create /TN \"" + TaskName + "\" /XML \"" + tmp + "\" /F");
            }
            catch { return false; }
            finally { try { File.Delete(tmp); } catch { } }
        }

        static string XmlEsc(string s)
        {
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        public static bool Disable()
        {
            return Run("/Delete /TN \"" + TaskName + "\" /F");
        }

        static bool Run(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { } return false; }
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }
    }

    // ---------------------------------------------------------- вшитая папка zapret
    static class EmbeddedZapret
    {
        const string ResName = "ZapretPanel.zapret.zip";

        // распаковка ресурса в %LOCALAPPDATA%\ZapretPanel\zapret-<версия> и возврат пути
        public static string Ensure()
        {
            try
            {
                System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
                Stream s = asm.GetManifestResourceStream(ResName);
                if (s == null) return "";

                long len;
                using (s)
                {
                    len = s.Length;
                    string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZapretPanel");
                    string dir = Path.Combine(baseDir, "zapret-" + len.ToString("x"));

                    if (File.Exists(Path.Combine(dir, "bin", "winws2.exe")) || File.Exists(Path.Combine(dir, "bin", "winws.exe")))
                        return dir;

                    try { Directory.CreateDirectory(baseDir); } catch { }
                    string tmp = Path.Combine(baseDir, "unpack-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    Directory.CreateDirectory(tmp);

                    using (System.IO.Compression.ZipArchive zip = new System.IO.Compression.ZipArchive(s, System.IO.Compression.ZipArchiveMode.Read))
                    {
                        foreach (System.IO.Compression.ZipArchiveEntry e in zip.Entries)
                        {
                            string rel = e.FullName.Replace('/', '\\');
                            string full = Path.Combine(tmp, rel);
                            if (rel.EndsWith("\\"))
                            {
                                Directory.CreateDirectory(full);
                                continue;
                            }
                            string par = Path.GetDirectoryName(full);
                            if (!string.IsNullOrEmpty(par)) Directory.CreateDirectory(par);
                            using (Stream src = e.Open())
                            using (FileStream dst = new FileStream(full, FileMode.Create, FileAccess.Write))
                                src.CopyTo(dst);
                        }
                    }

                    try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
                    try
                    {
                        Directory.Move(tmp, dir);
                        return dir;
                    }
                    catch
                    {
                        // папка занята работающим движком — работаем из временной
                        return tmp;
                    }
                }
            }
            catch { return ""; }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool tray = false, autoStart = false;
            if (args != null)
                foreach (string a in args)
                {
                    if (a == null) continue;
                    string k = a.Trim().TrimStart('-', '/').ToLowerInvariant();
                    if (k == "tray") tray = true;
                    else if (k == "start" || k == "on" || k == "auto") autoStart = true;
                }

            bool created;
            System.Threading.Mutex mutex = new System.Threading.Mutex(true, Brand.MutexName, out created);
            if (!created)
            {
                // уже запущено — просим показать панель и выходим
                bool signalled = false;
                try
                {
                    System.Threading.EventWaitHandle ev;
                    if (System.Threading.EventWaitHandle.TryOpenExisting(Brand.ShowEventName, out ev))
                    {
                        ev.Set();
                        ev.Dispose();
                        signalled = true;
                    }
                }
                catch { }

                if (!signalled)
                {
                    // запасной путь: показать окно первого экземпляра напрямую
                    try
                    {
                        IntPtr h = Native.FindWindow(null, Brand.WindowTitle);
                        if (h != IntPtr.Zero)
                        {
                            Native.ShowWindow(h, 9);
                            Native.SetForegroundWindow(h);
                        }
                    }
                    catch { }
                }
                return;
            }

            // страховка: без прав администратора движок не поднимется — перезапускаемся с UAC
            if (!IsElevated())
            {
                if (RelaunchElevated(args)) return;
                MessageBox.Show("Zapret Panel needs administrator rights: without them the bypass engine cannot start.\n\nRun the exe and confirm the UAC prompt.",
                    Brand.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // первый запуск / смена расположения exe — включаем автозапуск
            try
            {
                string iniPath = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), Brand.SettingsFile);
                Settings boot = new Settings(iniPath);
                bool firstRun = boot.Get("first_run_done") != "1";
                if (firstRun)
                {
                    boot.Set("first_run_done", "1");
                    boot.Set("autostart", "1");
                    boot.Set("autostart_path", Application.ExecutablePath);
                    boot.Save();
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate { AutoStart.Enable(Application.ExecutablePath); });
                }
                else if (boot.Get("autostart") == "1" && boot.Get("autostart_path") != Application.ExecutablePath)
                {
                    boot.Set("autostart_path", Application.ExecutablePath);
                    boot.Save();
                    System.Threading.ThreadPool.QueueUserWorkItem(delegate { AutoStart.Enable(Application.ExecutablePath); });
                }
            }
            catch { }

            Application.Run(new MainForm(tray, autoStart));
            GC.KeepAlive(mutex);
        }

        static bool IsElevated()
        {
            try
            {
                using (System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    System.Security.Principal.WindowsPrincipal p = new System.Security.Principal.WindowsPrincipal(id);
                    return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        static bool RelaunchElevated(string[] args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                if (args != null && args.Length > 0)
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (string a in args)
                    {
                        if (a == null) continue;
                        if (sb.Length > 0) sb.Append(' ');
                        sb.Append('"').Append(a.Replace("\"", "\\\"")).Append('"');
                    }
                    psi.Arguments = sb.ToString();
                }
                Process.Start(psi);
                return true;
            }
            catch { return false; }
        }
    }
}
