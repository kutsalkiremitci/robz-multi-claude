// Robz Multi Claude for Windows: a window over the `multi-claude` command.
//
// Everything a button does is the command's own: the window runs
//   powershell.exe -File %USERPROFILE%\.multi-claude\app\multi-claude.ps1 <command> ...
// and shows what it printed. The command's files travel inside this exe, so on first start (or when
// it carries a newer version than the installed one) the window installs them as install.ps1 does:
// into %USERPROFILE%\.multi-claude, with its bin folder on the user PATH. No admin, no network.
// Existing profiles stay as they are: the window lists what `multi-claude list` lists.
//
// Built by build.ps1 with the .NET Framework 4 compiler, together with ..\windows\MultiClaude.cs
// (UserPath). C# 5, WinForms, no other dependencies. Colors follow the README (GitHub dark, orange
// and blue from the logo).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Robz Multi Claude")]
[assembly: AssemblyProduct("Robz Multi Claude")]
[assembly: AssemblyDescription("Several Claude Desktop accounts side by side")]
[assembly: AssemblyVersion("0.3.0.0")]
[assembly: AssemblyFileVersion("0.3.0.0")]

namespace RobzMultiClaude {
    static class Program {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main() {
            try { SetProcessDPIAware(); } catch { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) T.K = g.DpiX / 96f;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool first;
            using (var single = new Mutex(true, @"Local\RobzMultiClaude-Gui", out first)) {
                if (!first) {
                    // Bring the open window forward instead of starting a second one.
                    int self = Process.GetCurrentProcess().Id;
                    foreach (var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))
                        if (p.Id != self && p.MainWindowHandle != IntPtr.Zero) Native.SetForegroundWindow(p.MainWindowHandle);
                    return;
                }
                Application.Run(new MainForm());
            }
        }
    }

    static class Native {
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        // A dark title bar (Windows 10 20H1 and later use 20, earlier builds 19).
        public static void DarkTitleBar(IntPtr hwnd) {
            int on = 1;
            try { if (DwmSetWindowAttribute(hwnd, 20, ref on, 4) != 0) DwmSetWindowAttribute(hwnd, 19, ref on, 4); } catch { }
        }
    }

    // The README's palette and the drawing helpers every control shares.
    static class T {
        public static float K = 1f;
        public static int S(float v) { return (int)Math.Round(v * K); }

        public static readonly Color Bg = Hex(0x0D1117), Surface = Hex(0x161B22), SurfaceHover = Hex(0x1C2128),
            Inset = Hex(0x010409), Border = Hex(0x30363D), BorderHover = Hex(0x484F58),
            Text = Hex(0xE6EDF3), Muted = Hex(0x8B949E), Subtle = Hex(0x6E7681),
            Orange = Hex(0xFB8F44), Primary = Hex(0xBD561D), PrimaryHover = Hex(0xCF6427), PrimaryDown = Hex(0xA24917),
            Blue = Hex(0x4493F8), Green = Hex(0x3FB950), Red = Hex(0xF85149), Danger = Hex(0xDA3633), DangerHover = Hex(0xE5534B),
            Yellow = Hex(0xD29922);

        static Color Hex(int rgb) { return Color.FromArgb(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255); }

        public static Font UI(float size) { return new Font("Segoe UI", size); }
        public static Font Semibold(float size) {
            try { var f = new Font("Segoe UI Semibold", size); if (f.Name == "Segoe UI Semibold") return f; f.Dispose(); } catch { }
            return new Font("Segoe UI", size, FontStyle.Bold);
        }
        public static Font Mono(float size) {
            try { var f = new Font("Cascadia Mono", size); if (f.Name == "Cascadia Mono") return f; f.Dispose(); } catch { }
            return new Font("Consolas", size);
        }

        public static GraphicsPath Round(RectangleF r, float radius) {
            var p = new GraphicsPath(); float d = radius * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        // A rounded card: fill and a 1px border.
        public static void Card(Graphics g, Rectangle bounds, Color fill, Color border, float radius) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f);
            using (var path = Round(r, radius)) {
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
                using (var pen = new Pen(border, Math.Max(1f, K))) g.DrawPath(pen, path);
            }
        }

        public static void Dot(Graphics g, Color color, float cx, float cy, float diameter) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(color)) g.FillEllipse(b, cx - diameter / 2, cy - diameter / 2, diameter, diameter);
        }

        public static void Draw(Graphics g, string text, Font font, Color color, Rectangle r, TextFormatFlags flags) {
            TextRenderer.DrawText(g, text, font, r, color, flags | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }

        // Double-buffered, fully owner-drawn.
        public static void Prepare(Control c) {
            typeof(Control).GetMethod("SetStyle", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(c, new object[] { ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true });
        }
    }

    // English, or Turkish on a Turkish Windows.
    static class L {
        static readonly bool Tr = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr";
        static readonly Dictionary<string, string[]> Text = new Dictionary<string, string[]> {
            { "Subtitle",         new[] { "Several Claude Desktop accounts, side by side", "Claude Desktop'ta birden çok hesap, aynı anda" } },
            { "Add",              new[] { "Add profile", "Profil ekle" } },
            { "AddFirst",         new[] { "Add your first profile", "İlk profilini ekle" } },
            { "Profiles",         new[] { "PROFILES", "PROFİLLER" } },
            { "EmptyTitle",       new[] { "No profiles yet", "Henüz profil yok" } },
            { "EmptyBody",        new[] { "A profile is Claude Desktop with its own sign-in, color and taskbar button. Your regular Claude stays as it is.", "Profil, kendi girişi, rengi ve görev çubuğu düğmesi olan bir Claude Desktop'tır. Normal Claude'unuz olduğu gibi kalır." } },
            { "Open",             new[] { "Open", "Aç" } },
            { "Show",             new[] { "Show", "Göster" } },
            { "StateOpen",        new[] { "Open", "Açık" } },
            { "StateClosed",      new[] { "Closed", "Kapalı" } },
            { "Mode.own",         new[] { "Own Claude Code folder", "Kendi Claude Code klasörü" } },
            { "Mode.synced",      new[] { "Claude Code synced with ~/.claude", "Claude Code ~/.claude ile eşitli" } },
            { "Mode.shared",      new[] { "Shares ~/.claude", "~/.claude'u paylaşır" } },
            { "Edit",             new[] { "Color and settings...", "Renk ve ayarlar..." } },
            { "Code",             new[] { "Claude Code terminal", "Claude Code terminali" } },
            { "Remove",           new[] { "Remove...", "Kaldır..." } },
            { "Doctor",           new[] { "Check this PC", "Bilgisayarı denetle" } },
            { "Uninstall",        new[] { "Uninstall", "Tamamen kaldır" } },
            { "ShowDetails",      new[] { "Details", "Ayrıntılar" } },
            { "HideDetails",      new[] { "Hide details", "Ayrıntıları gizle" } },
            { "Install",          new[] { "Install", "Kur" } },
            { "Ready",            new[] { "Ready", "Hazır" } },
            { "Working",          new[] { "Working...", "Çalışıyor..." } },
            { "Installed",        new[] { "multi-claude {0}", "multi-claude {0}" } },
            { "InstalledShort",   new[] { "Installed multi-claude {0}.", "multi-claude {0} kuruldu." } },
            { "InstalledNow",     new[] { "Installed multi-claude {0} in {1}.", "multi-claude {0}, {1} klasörüne kuruldu." } },
            { "UpdatedNow",       new[] { "Updated multi-claude to {0}. Your profiles are unchanged.", "multi-claude {0} sürümüne güncellendi. Profilleriniz olduğu gibi duruyor." } },
            { "NotInstalledTitle", new[] { "multi-claude is not installed", "multi-claude kurulu değil" } },
            { "NotInstalledBody", new[] { "Install it for your user: no admin rights, nothing downloaded.", "Kullanıcınız için kurun: yönetici izni gerekmez, hiçbir şey indirilmez." } },
            { "InstallFailed",    new[] { "Could not install multi-claude: {0}", "multi-claude kurulamadı: {0}" } },
            { "NoClaudeTitle",    new[] { "Claude Desktop was not found", "Claude Desktop bulunamadı" } },
            { "NoClaudeBody",     new[] { "Install it from claude.ai or the Microsoft Store, then come back.", "claude.ai'den ya da Microsoft Store'dan kurun, sonra geri gelin." } },
            { "GetClaude",        new[] { "Get Claude Desktop", "Claude Desktop'ı indir" } },
            { "SignInTitle",      new[] { "Signing in to a new profile", "Yeni profile giriş" } },
            { "SignInBody",       new[] { "Use e-mail, not \"Continue with Google\": open the link in your browser, ask for a code and type it in the profile's window.", "\"Google ile devam et\" yerine e-postayı kullanın: bağlantıyı tarayıcıda açın, kod isteyin ve kodu profilin penceresine yazın." } },
            { "Failed",           new[] { "The command failed. See details.", "Komut başarısız oldu. Ayrıntılara bakın." } },
            { "AddedMsg",         new[] { "Claude {0} is ready. Open it to sign in.", "Claude {0} hazır. Giriş yapmak için açın." } },
            { "SavedMsg",         new[] { "Claude {0} is updated.", "Claude {0} güncellendi." } },
            { "RemovedMsg",       new[] { "Claude {0} is removed. Its sign-in data is kept.", "Claude {0} kaldırıldı. Giriş verisi saklandı." } },
            { "OpeningMsg",       new[] { "Opening Claude {0}...", "Claude {0} açılıyor..." } },
            { "CheckedMsg",       new[] { "Check finished. See details.", "Denetim bitti. Ayrıntılara bakın." } },
            { "UninstalledMsg",   new[] { "multi-claude is removed. Sign-in data stays in {0}.", "multi-claude kaldırıldı. Giriş verisi {0} içinde kalır." } },
            { "AddTitle",         new[] { "Add profile", "Profil ekle" } },
            { "AddLead",          new[] { "A new Claude Desktop with its own sign-in, icon and taskbar button.", "Kendi girişi, simgesi ve görev çubuğu düğmesi olan yeni bir Claude Desktop." } },
            { "EditTitle",        new[] { "Claude {0}", "Claude {0}" } },
            { "EditLead",         new[] { "Change its color or its Claude Code folder. Its sign-in stays.", "Rengini ya da Claude Code klasörünü değiştirin. Girişi korunur." } },
            { "Name",             new[] { "Name", "Ad" } },
            { "NameHint",         new[] { "Letters, digits and dashes, up to 24. Shown as \"Claude <name>\".", "Harf, rakam ve tire; en fazla 24. \"Claude <ad>\" olarak görünür." } },
            { "BadName",          new[] { "Use English letters, digits and dashes only, up to 24.", "Yalnız İngilizce harf, rakam ve tire kullanın; en fazla 24." } },
            { "Reserved",         new[] { "That name is reserved. Pick another one.", "Bu ad ayrılmış. Başka bir ad seçin." } },
            { "Exists",           new[] { "There is already a profile named {0}.", "{0} adında bir profil zaten var." } },
            { "Color",            new[] { "Color", "Renk" } },
            { "Keep",             new[] { "Keep current", "Aynı kalsın" } },
            { "Custom",           new[] { "Custom color", "Özel renk" } },
            { "CodeMode",         new[] { "Claude Code folder", "Claude Code klasörü" } },
            { "ModeOwnTitle",     new[] { "Own", "Kendi" } },
            { "ModeOwnBody",      new[] { "Its own settings, sessions and memory", "Ayrı ayarlar, oturumlar ve hafıza" } },
            { "ModeSyncedTitle",  new[] { "Synced", "Eşitli" } },
            { "ModeSyncedBody",   new[] { "Own, plus your skills and CLAUDE.md", "Kendi; ayrıca skill'leriniz ve CLAUDE.md" } },
            { "ModeSharedTitle",  new[] { "Shared", "Ortak" } },
            { "ModeSharedBody",   new[] { "The same ~/.claude as regular Claude", "Normal Claude ile aynı ~/.claude" } },
            { "Save",             new[] { "Save", "Kaydet" } },
            { "Cancel",           new[] { "Cancel", "Vazgeç" } },
            { "RemoveTitle",      new[] { "Remove Claude {0}?", "Claude {0} kaldırılsın mı?" } },
            { "RemoveBody",       new[] { "Its shortcuts are deleted. Its sign-in data is kept, so adding {0} again later signs it back in.", "Kısayolları silinir. Giriş verisi saklanır; {0} adıyla yeniden eklerseniz oturum geri gelir." } },
            { "RemoveConfirm",    new[] { "Remove", "Kaldır" } },
            { "UninstallTitle",   new[] { "Uninstall multi-claude?", "multi-claude tamamen kaldırılsın mı?" } },
            { "UninstallBody",    new[] { "The command and every profile shortcut are removed. Profiles' sign-in data stays in {0}. Your regular Claude is not touched.", "Komut ve bütün profil kısayolları kaldırılır. Profillerin giriş verisi {0} içinde kalır. Normal Claude'unuz etkilenmez." } },
            { "UninstallConfirm", new[] { "Uninstall", "Kaldır" } },
        };

        public static string T(string key) { string[] pair; return Text.TryGetValue(key, out pair) ? pair[Tr ? 1 : 0] : key; }
        public static string F(string key, params object[] args) { return string.Format(T(key), args); }
    }

    // The installed command and how to run it.
    static class Engine {
        public static readonly string Root = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".multi-claude");
        public static readonly string App = Path.Combine(Root, "app");
        public static readonly string Bin = Path.Combine(Root, "bin");
        public static string Script { get { return Path.Combine(App, "multi-claude.ps1"); } }
        public static string Cmd { get { return Path.Combine(Bin, "multi-claude.cmd"); } }
        const string Prefix = "engine.";

        static string VersionIn(string text) {
            var m = Regex.Match(text ?? "", @"^\$Version = '([0-9.]+)'", RegexOptions.Multiline);
            return m.Success ? m.Groups[1].Value : null;
        }
        static string Embedded(string file) {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Prefix + file))
            using (var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd();
        }
        public static string BundledVersion { get { return VersionIn(Embedded("multi-claude.ps1")); } }
        public static string InstalledVersion { get { try { return File.Exists(Script) ? VersionIn(File.ReadAllText(Script)) : null; } catch { return null; } } }

        // Missing, or older than the one inside this exe. A newer installed command is left alone.
        public static bool NeedsInstall() {
            string have = InstalledVersion, bundled = BundledVersion;
            if (have == null) return true;
            try { return new Version(bundled) > new Version(have); } catch { return false; }
        }

        // What install.ps1 does with a downloaded archive, from the files inside this exe.
        public static void Install() {
            Directory.CreateDirectory(App);
            Directory.CreateDirectory(Bin);
            foreach (string name in Assembly.GetExecutingAssembly().GetManifestResourceNames()) {
                if (!name.StartsWith(Prefix)) continue;
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                using (var f = File.Create(Path.Combine(App, name.Substring(Prefix.Length)))) s.CopyTo(f);
            }
            File.WriteAllText(Cmd, "@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"%~dp0..\\app\\multi-claude.ps1\" %*\r\n", Encoding.ASCII);
            var path = new List<string>(MultiClaude.UserPath.Get());
            if (!path.Exists(p => string.Equals(Environment.ExpandEnvironmentVariables(p).TrimEnd('\\'), Bin, StringComparison.OrdinalIgnoreCase))) {
                path.Add(Bin);
                MultiClaude.UserPath.Set(path.ToArray());
            }
        }

        // Tests point LocalAppData elsewhere, as for the command itself.
        public static bool ClaudeFound() {
            string local = Environment.GetEnvironmentVariable("MULTI_CLAUDE_LOCALAPPDATA");
            if (string.IsNullOrEmpty(local)) local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return File.Exists(Path.Combine(local, @"Microsoft\WindowsApps\claude-desktop.exe"));
        }

        static ProcessStartInfo Info(string[] args) {
            var sb = new StringBuilder("-NoProfile -ExecutionPolicy Bypass -File " + Quote(Script));
            foreach (string a in args) sb.Append(' ').Append(Quote(a));
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            return new ProcessStartInfo(ps, sb.ToString()) {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
                WorkingDirectory = Directory.Exists(Root) ? Root : Path.GetTempPath(),
            };
        }
        static string Quote(string a) { return Regex.IsMatch(a, @"^[A-Za-z0-9_\-.:\\#]+$") ? a : "\"" + a.Replace("\"", "\\\"") + "\""; }

        // Runs the command and returns its exit code; stdout and stderr go to `output` line by line.
        public static int Run(string[] args, Action<string, bool> output) {
            using (var p = new Process { StartInfo = Info(args) }) {
                p.OutputDataReceived += (s, e) => { if (e.Data != null) output(e.Data, false); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) output(e.Data, true); };
                p.Start();
                p.StandardInput.Close();   // never wait for a key: the command sees no console
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        // `open` may keep running (on Claude 2.42304 it watches the profile), so it is not waited for.
        public static void Start(string[] args) {
            var info = Info(args);
            info.RedirectStandardOutput = info.RedirectStandardError = info.RedirectStandardInput = false;
            Process.Start(info).Dispose();
        }

        // `code` needs a console a person types in.
        public static void Terminal(string name) {
            var info = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe"),
                "/k \"\"" + Cmd + "\" code " + name + "\"") { UseShellExecute = true, WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) };
            Process.Start(info).Dispose();
        }

        public static Image ProfileIcon(string name) {
            try {
                string png = Path.Combine(Root, @"profiles\" + name + @"\icon.png");
                using (var s = new MemoryStream(File.ReadAllBytes(png))) using (var img = Image.FromStream(s)) return new Bitmap(img);
            } catch { return null; }
        }
    }

    class ProfileInfo { public string Name; public bool Running; public string Mode; }

    // Screen readers (and UI Automation) see owner-drawn controls as real buttons and radio buttons.
    class Accessible : Control.ControlAccessibleObject {
        readonly AccessibleRole role; readonly Func<bool> isChecked; readonly Action press;
        public Accessible(Control owner, AccessibleRole role, Func<bool> isChecked, Action press) : base(owner) { this.role = role; this.isChecked = isChecked; this.press = press; }
        public override AccessibleRole Role { get { return role; } }
        public override string Name { get { return string.IsNullOrEmpty(Owner.AccessibleName) ? Owner.Text : Owner.AccessibleName; } }
        public override string DefaultAction { get { return "Press"; } }
        public override AccessibleStates State {
            get {
                var s = base.State;
                if (isChecked != null && isChecked()) s |= AccessibleStates.Checked;
                if (!Owner.Enabled) s |= AccessibleStates.Unavailable;
                return s;
            }
        }
        public override void DoDefaultAction() { if (Owner.Enabled) Owner.BeginInvoke(press); }
    }

    // ---------------------------------------------------------------------------------------------------
    // Controls

    enum Kind { Primary, Secondary, Ghost, Danger }

    // A flat rounded button in the palette: primary (orange), secondary (outlined), ghost (text), danger.
    class Btn : Control {
        public Kind Kind;
        public bool Dots;   // draws "..." instead of text
        public Color Backdrop = Color.Empty;   // what is behind it, when that is not the parent's BackColor (a card)
        bool hover, down;

        public Btn(string text, Kind kind) {
            T.Prepare(this);
            SetStyle(ControlStyles.Selectable, true);
            Kind = kind; Cursor = Cursors.Hand; TabStop = true;
            Font = kind == Kind.Ghost ? T.UI(9f) : T.Semibold(9f);
            Height = T.S(32);
            Text = text;
            FitWidth();
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new Accessible(this, AccessibleRole.PushButton, null, () => OnClick(EventArgs.Empty)); }

        public void FitWidth() { Width = Dots ? T.S(32) : TextRenderer.MeasureText(Text, Font).Width + T.S(Kind == Kind.Ghost ? 20 : 28); }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); FitWidth(); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyUp(e); }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            Color back = !Backdrop.IsEmpty ? Backdrop : Parent != null ? Parent.BackColor : T.Bg;
            g.Clear(back);
            Color fill, border, text;
            switch (Kind) {
                case Kind.Primary:
                    fill = !Enabled ? T.Border : down ? T.PrimaryDown : hover ? T.PrimaryHover : T.Primary; border = fill;
                    text = Enabled ? Color.White : T.Subtle; break;
                case Kind.Danger:
                    fill = !Enabled ? T.Border : hover || down ? T.DangerHover : T.Danger; border = fill;
                    text = Enabled ? Color.White : T.Subtle; break;
                case Kind.Secondary:
                    fill = !Enabled ? T.Surface : down ? T.Bg : hover ? T.Border : T.SurfaceHover; border = hover && Enabled ? T.BorderHover : T.Border;
                    text = Enabled ? T.Text : T.Subtle; break;
                default:
                    fill = down ? T.Border : hover && Enabled ? T.SurfaceHover : back; border = fill;
                    text = !Enabled ? T.Subtle : hover ? T.Text : T.Muted; break;
            }
            T.Card(g, ClientRectangle, fill, border, T.S(6));
            if (Focused && ShowFocusCues) {
                using (var pen = new Pen(T.Blue, T.S(2)))
                using (var path = T.Round(new RectangleF(1, 1, Width - 2, Height - 2), T.S(6))) g.DrawPath(pen, path);
            }
            if (Dots) {
                for (int i = -1; i <= 1; i++) T.Dot(g, text, Width / 2f + i * T.S(5), Height / 2f, T.S(3.2f));
            } else {
                T.Draw(g, Text, Font, text, ClientRectangle, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    // A notice above the list: a colored bar, a title, a line of text, an optional action and close.
    class Banner : Control {
        public Color Accent = T.Blue;
        public string Title = "", Body = "";
        public readonly Btn Action = new Btn("", Kind.Secondary);
        public readonly Btn Close = new Btn("×", Kind.Ghost);
        readonly Font titleFont = T.Semibold(9.5f), bodyFont = T.UI(9f);
        bool hasAction, hasClose;   // Visible reads false while the banner itself is hidden

        public Banner() {
            T.Prepare(this);
            BackColor = T.Bg;
            Close.Font = T.UI(12f); Close.Width = Close.Height = T.S(28);
            Action.Visible = false;
            Controls.Add(Action); Controls.Add(Close);
        }

        public void Set(Color accent, string title, string body, string action, bool closable) {
            Accent = accent; Title = title; Body = body;
            hasAction = action != null; if (hasAction) Action.Text = action;
            hasClose = closable;
            Action.Visible = hasAction; Close.Visible = hasClose;
            Arrange(); Invalidate();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Arrange(); }

        void Arrange() {
            int right = Width - T.S(14);
            if (Close == null || Action == null) return;
            if (hasClose) { Close.Location = new Point(right - Close.Width, (Height - Close.Height) / 2); right = Close.Left - T.S(6); }
            if (hasAction) Action.Location = new Point(right - Action.Width, (Height - Action.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics; g.Clear(BackColor);
            T.Card(g, ClientRectangle, T.Surface, T.Border, T.S(8));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Accent)) using (var path = T.Round(new RectangleF(T.S(1), T.S(12), T.S(3), Height - T.S(24)), T.S(1.5f))) g.FillPath(b, path);
            int textRight = hasAction ? Action.Left - T.S(12) : hasClose ? Close.Left - T.S(8) : Width - T.S(16);
            T.Draw(g, Title, titleFont, T.Text, new Rectangle(T.S(18), T.S(11), textRight - T.S(18), T.S(20)), TextFormatFlags.SingleLine);
            T.Draw(g, Body, bodyFont, T.Muted, new Rectangle(T.S(18), T.S(31), textRight - T.S(18), Height - T.S(34)), TextFormatFlags.WordBreak);
        }
    }

    // One profile: its icon, name, state and Claude Code mode, with Open and a "more" menu.
    class ProfileRow : Control {
        public readonly ProfileInfo Profile;
        public readonly Btn OpenButton, MoreButton;
        readonly Image icon;
        readonly Font nameFont = T.Semibold(10.5f), metaFont = T.UI(9f);
        bool hover;

        public ProfileRow(ProfileInfo profile) {
            T.Prepare(this);
            Profile = profile; BackColor = T.Bg;
            icon = Engine.ProfileIcon(profile.Name);
            OpenButton = new Btn(L.T(profile.Running ? "Show" : "Open"), Kind.Secondary);
            MoreButton = new Btn("", Kind.Ghost) { Dots = true, AccessibleName = "More " + profile.Name }; MoreButton.FitWidth();
            OpenButton.AccessibleName = "Open " + profile.Name;
            Controls.Add(OpenButton); Controls.Add(MoreButton);
            Height = T.S(68);
            OpenButton.Backdrop = MoreButton.Backdrop = T.Surface;
            foreach (Control c in Controls) {
                c.MouseEnter += delegate { SetHover(true); };
                c.MouseLeave += delegate { SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position))); };
            }
        }

        // The row stays highlighted while the pointer is on it or on its buttons.
        void SetHover(bool on) {
            if (hover == on && !OpenButton.Backdrop.IsEmpty) return;
            hover = on;
            OpenButton.Backdrop = MoreButton.Backdrop = on ? T.SurfaceHover : T.Surface;
            OpenButton.Invalidate(); MoreButton.Invalidate(); Invalidate();
        }
        protected override void OnMouseEnter(EventArgs e) { SetHover(true); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { SetHover(ClientRectangle.Contains(PointToClient(Cursor.Position))); base.OnMouseLeave(e); }

        protected override void OnResize(EventArgs e) {
            base.OnResize(e);
            if (OpenButton == null || MoreButton == null) return;   // the constructor is still building the row
            MoreButton.Location = new Point(Width - T.S(14) - MoreButton.Width, (Height - MoreButton.Height) / 2);
            OpenButton.Location = new Point(MoreButton.Left - T.S(8) - OpenButton.Width, (Height - OpenButton.Height) / 2);
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics; g.Clear(BackColor);
            T.Card(g, ClientRectangle, hover ? T.SurfaceHover : T.Surface, hover ? T.BorderHover : T.Border, T.S(8));
            int size = T.S(36), x = T.S(16), y = (Height - size) / 2;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (icon != null) g.DrawImage(icon, x, y, size, size);
            else T.Card(g, new Rectangle(x, y, size, size), T.Border, T.Border, T.S(8));
            int textX = x + size + T.S(14), textW = Math.Max(0, OpenButton.Left - textX - T.S(12));
            T.Draw(g, "Claude " + Profile.Name, nameFont, T.Text, new Rectangle(textX, T.S(12), textW, T.S(24)), TextFormatFlags.SingleLine);
            int metaY = T.S(38);
            T.Dot(g, Profile.Running ? T.Green : T.Subtle, textX + T.S(4), metaY + T.S(9), T.S(7));
            string state = L.T(Profile.Running ? "StateOpen" : "StateClosed");
            int stateW = TextRenderer.MeasureText(g, state, metaFont, Size.Empty, TextFormatFlags.NoPadding).Width;
            T.Draw(g, state, metaFont, Profile.Running ? T.Text : T.Muted, new Rectangle(textX + T.S(14), metaY, stateW + T.S(4), T.S(18)), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            int modeX = textX + T.S(24) + stateW;
            T.Draw(g, "·   " + L.T("Mode." + Profile.Mode), metaFont, T.Muted, new Rectangle(modeX, metaY, Math.Max(0, textX + textW - modeX), T.S(18)), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        protected override void Dispose(bool disposing) { if (disposing && icon != null) icon.Dispose(); base.Dispose(disposing); }
    }

    // The list of profile rows, or the empty state.
    class ProfileList : Panel {
        public readonly List<ProfileRow> Rows = new List<ProfileRow>();
        public readonly Btn EmptyAdd = new Btn(L.T("AddFirst"), Kind.Primary);
        readonly Font titleFont = T.Semibold(12f), bodyFont = T.UI(9.5f);
        public bool ShowEmpty;

        public ProfileList() {
            T.Prepare(this);
            BackColor = T.Bg; AutoScroll = true;
            Padding = new Padding(T.S(24), T.S(4), T.S(24), T.S(16));
            EmptyAdd.Visible = false; Controls.Add(EmptyAdd);
        }

        public void SetRows(List<ProfileRow> rows) {
            SuspendLayout();
            foreach (var r in Rows) { Controls.Remove(r); r.Dispose(); }
            Rows.Clear(); Rows.AddRange(rows);
            foreach (var r in rows) Controls.Add(r);
            ResumeLayout(false);
            Refresh2();
        }

        public void Refresh2() { EmptyAdd.Visible = ShowEmpty && Rows.Count == 0; Arrange(); Invalidate(); }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Arrange(); Invalidate(); }

        void Arrange() {
            int y = Padding.Top, width = ClientSize.Width - Padding.Horizontal;
            foreach (var r in Rows) { r.SetBounds(Padding.Left, y + AutoScrollPosition.Y, width, T.S(68)); y += T.S(76); }
            AutoScrollMinSize = new Size(0, Rows.Count == 0 ? 0 : y + Padding.Bottom);
            EmptyAdd.Location = new Point((ClientSize.Width - EmptyAdd.Width) / 2, ClientSize.Height / 2 + T.S(28));
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if (!(ShowEmpty && Rows.Count == 0)) return;
            var g = e.Graphics;
            int w = Math.Min(T.S(440), ClientSize.Width - T.S(48)), x = (ClientSize.Width - w) / 2, mid = ClientSize.Height / 2;
            T.Draw(g, L.T("EmptyTitle"), titleFont, T.Text, new Rectangle(x, mid - T.S(58), w, T.S(26)), TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
            T.Draw(g, L.T("EmptyBody"), bodyFont, T.Muted, new Rectangle(x, mid - T.S(28), w, T.S(46)), TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
        }
    }

    // One line of status text, cut with an ellipsis rather than wrapped.
    class StatusLine : Control {
        public StatusLine() { T.Prepare(this); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) {
            e.Graphics.Clear(BackColor);
            T.Draw(e.Graphics, Text, Font, ForeColor, ClientRectangle, TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }
    }

    // The orange and blue line at the bottom, as under the README banner.
    class AccentStrip : Control {
        public AccentStrip() { T.Prepare(this); Height = Math.Max(2, T.S(3)); }
        protected override void OnPaint(PaintEventArgs e) {
            using (var o = new SolidBrush(T.Orange)) e.Graphics.FillRectangle(o, 0, 0, Width / 2, Height);
            using (var b = new SolidBrush(T.Blue)) e.Graphics.FillRectangle(b, Width / 2, 0, Width - Width / 2, Height);
        }
    }

    // Dark menus for the "..." button.
    class MenuColors : ProfessionalColorTable {
        public override Color ToolStripDropDownBackground { get { return T.Surface; } }
        public override Color MenuBorder { get { return T.Border; } }
        public override Color MenuItemBorder { get { return T.SurfaceHover; } }
        public override Color MenuItemSelected { get { return T.SurfaceHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return T.SurfaceHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return T.SurfaceHover; } }
        public override Color ImageMarginGradientBegin { get { return T.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return T.Surface; } }
        public override Color ImageMarginGradientEnd { get { return T.Surface; } }
        public override Color SeparatorDark { get { return T.Border; } }
        public override Color SeparatorLight { get { return T.Surface; } }
    }
    class MenuRenderer : ToolStripProfessionalRenderer {
        public MenuRenderer() : base(new MenuColors()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
            e.TextColor = !e.Item.Enabled ? T.Subtle : "danger".Equals(e.Item.Tag) ? T.Red : T.Text;
            base.OnRenderItemText(e);
        }
    }

    // A dark dialog: title, text and two buttons. Used for confirmations.
    class ConfirmBox : Form {
        ConfirmBox(string title, string body, string confirm, bool danger) {
            Text = "Robz Multi Claude"; BackColor = T.Bg; ForeColor = T.Text; Font = T.UI(9.5f);
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            int textW = T.S(412);
            int bodyH = TextRenderer.MeasureText(body, Font, new Size(textW, 0), TextFormatFlags.WordBreak).Height + T.S(4);
            ClientSize = new Size(T.S(460), T.S(58) + bodyH + T.S(24) + T.S(72));
            var t = new Label { Text = title, Font = T.Semibold(12f), ForeColor = T.Text, Location = new Point(T.S(24), T.S(22)), Size = new Size(textW, T.S(28)) };
            var b = new Label { Text = body, ForeColor = T.Muted, Location = new Point(T.S(24), T.S(58)), Size = new Size(textW, bodyH) };
            var ok = new Btn(confirm, danger ? Kind.Danger : Kind.Primary);
            var cancel = new Btn(L.T("Cancel"), Kind.Secondary);
            ok.Click += delegate { DialogResult = DialogResult.OK; };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            ok.Location = new Point(ClientSize.Width - T.S(24) - ok.Width, ClientSize.Height - T.S(20) - ok.Height);
            cancel.Location = new Point(ok.Left - T.S(8) - cancel.Width, ok.Top);
            Controls.AddRange(new Control[] { t, b, cancel, ok });
            KeyPreview = true; KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; };
            Shown += delegate { cancel.Focus(); };
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.DarkTitleBar(Handle); }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            using (var pen = new Pen(T.Border)) e.Graphics.DrawLine(pen, 0, ClientSize.Height - T.S(72), ClientSize.Width, ClientSize.Height - T.S(72));
        }

        public static bool Ask(IWin32Window owner, string title, string body, string confirm, bool danger) {
            using (var box = new ConfirmBox(title, body, confirm, danger)) return box.ShowDialog(owner) == DialogResult.OK;
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // The main window

    class MainForm : Form {
        readonly ProfileList list = new ProfileList();
        readonly Banner banner = new Banner(), tip = new Banner();
        readonly Panel bannerWrap = new Panel(), tipWrap = new Panel(), footer = new Panel(), detailsPanel = new Panel();
        readonly Label version = new Label(), section = new Label();
        readonly StatusLine status = new StatusLine();
        readonly Btn add = new Btn(L.T("Add"), Kind.Primary);
        readonly Btn details = new Btn(L.T("ShowDetails"), Kind.Ghost), doctor = new Btn(L.T("Doctor"), Kind.Ghost), uninstall = new Btn(L.T("Uninstall"), Kind.Ghost);
        readonly TextBox log = new TextBox();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer { Interval = 15000 };
        bool busy, refreshing, bannerInstalls;
        DateTime lastRefresh;
        ProfileInfo menuProfile;
        List<ProfileInfo> profiles = new List<ProfileInfo>();

        public MainForm() {
            Text = "Robz Multi Claude";
            AutoScaleMode = AutoScaleMode.None;
            BackColor = T.Bg; ForeColor = T.Text; Font = T.UI(9.5f);
            ClientSize = new Size(T.S(820), T.S(620));
            MinimumSize = SizeFromClientSize(new Size(T.S(640), T.S(480)));
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Header: logo, name, version line, Add profile.
            var header = new Panel { Dock = DockStyle.Top, Height = T.S(96), BackColor = T.Bg };
            var logo = new PictureBox { Size = new Size(T.S(44), T.S(44)), Location = new Point(T.S(24), T.S(26)), SizeMode = PictureBoxSizeMode.Zoom, BackColor = T.Bg };
            try { using (var exe = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath)) using (var big = new System.Drawing.Icon(exe, 256, 256)) logo.Image = big.ToBitmap(); } catch { }
            var title = new Label { Text = "Robz Multi Claude", Font = T.Semibold(15f), ForeColor = T.Text, AutoSize = true, Location = new Point(T.S(80), T.S(22)), BackColor = T.Bg };
            version.Font = T.UI(9f); version.ForeColor = T.Muted; version.AutoSize = true; version.Location = new Point(T.S(83), T.S(55)); version.BackColor = T.Bg;
            header.Controls.AddRange(new Control[] { logo, title, version, add });
            header.Resize += delegate { add.Location = new Point(header.Width - T.S(24) - add.Width, T.S(32)); };
            add.Click += delegate { AddProfile(); };

            // Notices: install / Claude missing, and the sign-in tip after adding a profile.
            Wrap(bannerWrap, banner); Wrap(tipWrap, tip);
            banner.Action.Click += delegate { if (bannerInstalls) InstallEngine(Engine.InstalledVersion); else Process.Start("https://claude.ai/download"); };
            tip.Close.Click += delegate { tipWrap.Visible = false; };

            section.Text = L.T("Profiles"); section.Font = T.Semibold(8.5f); section.ForeColor = T.Muted; section.BackColor = T.Bg;
            section.Dock = DockStyle.Top; section.Height = T.S(30); section.Padding = new Padding(T.S(23), T.S(8), 0, 0);
            list.Dock = DockStyle.Fill;
            list.EmptyAdd.Click += delegate { AddProfile(); };

            // Details: what the command printed.
            detailsPanel.Dock = DockStyle.Bottom; detailsPanel.Height = T.S(180); detailsPanel.Visible = false; detailsPanel.BackColor = T.Bg;
            detailsPanel.Padding = new Padding(T.S(24), T.S(4), T.S(24), T.S(12));
            var logFrame = new Panel { Dock = DockStyle.Fill, BackColor = T.Inset, Padding = new Padding(T.S(12), T.S(10), T.S(4), T.S(10)) };
            logFrame.Paint += (s, e) => { using (var pen = new Pen(T.Border)) e.Graphics.DrawRectangle(pen, 0, 0, logFrame.Width - 1, logFrame.Height - 1); };
            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical; log.Dock = DockStyle.Fill; log.BorderStyle = BorderStyle.None;
            log.BackColor = T.Inset; log.ForeColor = T.Muted; log.Font = T.Mono(9f); log.WordWrap = true; log.TabStop = false;
            logFrame.Controls.Add(log); detailsPanel.Controls.Add(logFrame);

            // Footer: status on the left, PC-wide actions on the right.
            footer.Dock = DockStyle.Bottom; footer.Height = T.S(52); footer.BackColor = T.Bg;
            footer.Paint += (s, e) => { using (var pen = new Pen(T.Border)) e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0); };
            status.Font = T.UI(9f); status.ForeColor = T.Muted; status.BackColor = T.Bg;
            footer.Controls.AddRange(new Control[] { status, details, doctor, uninstall });
            footer.Resize += delegate { LayoutFooter(); };
            details.Click += delegate { ToggleDetails(!detailsPanel.Visible); };
            doctor.Click += delegate { Run(new[] { "doctor" }, code => { if (code == 0) { Say(L.T("CheckedMsg"), T.Muted); ToggleDetails(true); } }); };
            uninstall.Click += delegate { Uninstall(); };

            // The "..." menu of a profile.
            menu.Renderer = new MenuRenderer(); menu.ShowImageMargin = false; menu.Font = T.UI(9.5f);
            menu.Padding = new Padding(T.S(2), T.S(4), T.S(2), T.S(4)); menu.BackColor = T.Surface;
            MenuItem(L.T("Edit"), delegate { EditProfile(menuProfile); }, null);
            MenuItem(L.T("Code"), delegate { if (menuProfile != null) Engine.Terminal(menuProfile.Name); }, null);
            menu.Items.Add(new ToolStripSeparator());
            MenuItem(L.T("Remove"), delegate { RemoveProfile(menuProfile); }, "danger");

            // Docking runs from the last control added: the outer edges go last.
            Controls.Add(list); Controls.Add(section); Controls.Add(tipWrap); Controls.Add(bannerWrap); Controls.Add(header);
            Controls.Add(detailsPanel); Controls.Add(footer); Controls.Add(new AccentStrip { Dock = DockStyle.Bottom });
            bannerWrap.Visible = tipWrap.Visible = false;

            Shown += delegate { Startup(); };
            Activated += delegate { if ((DateTime.Now - lastRefresh).TotalSeconds > 5) RefreshList(); };
            poll.Tick += delegate { if (ContainsFocus) RefreshList(); };
            poll.Start();
            Say(L.T("Ready"), T.Muted);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.DarkTitleBar(Handle); }

        void Wrap(Panel wrap, Banner b) {
            wrap.Dock = DockStyle.Top; wrap.Height = T.S(78); wrap.BackColor = T.Bg;
            wrap.Padding = new Padding(T.S(24), T.S(2), T.S(24), T.S(10));
            b.Dock = DockStyle.Fill; wrap.Controls.Add(b);
        }

        void MenuItem(string text, EventHandler click, string tag) {
            var item = new ToolStripMenuItem(text) { Tag = tag, Padding = new Padding(T.S(6), T.S(5), T.S(16), T.S(5)) };
            item.Click += click;
            menu.Items.Add(item);
        }

        void LayoutFooter() {
            int x = footer.Width - T.S(16), y = (footer.Height - details.Height) / 2;
            foreach (var b in new[] { uninstall, doctor, details }) { x -= b.Width; b.Location = new Point(x, y); x -= T.S(4); }
            status.SetBounds(T.S(24), 1, Math.Max(0, details.Left - T.S(36)), footer.Height - 1);
        }

        void ToggleDetails(bool show) {
            detailsPanel.Visible = show;
            details.Text = L.T(show ? "HideDetails" : "ShowDetails");
            LayoutFooter();
        }

        void Say(string text, Color color) { status.ForeColor = color; status.Text = text; status.Invalidate(); }

        void Log(string line) {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), line); return; }
            log.AppendText(line + Environment.NewLine);
        }

        void Startup() {
            if (Engine.NeedsInstall()) InstallEngine(Engine.InstalledVersion);
            else { UpdateState(); RefreshList(); }
        }

        void InstallEngine(string before) {
            try {
                Engine.Install();
                string now = Engine.InstalledVersion;
                Log(before == null ? L.F("InstalledNow", now, Engine.Root) : L.F("UpdatedNow", now));
                Say(before == null ? L.F("InstalledShort", now) : L.F("UpdatedNow", now), T.Green);
            } catch (Exception e) {
                string msg = L.F("InstallFailed", e.Message);
                Log(msg); Say(msg, T.Red);
            }
            UpdateState();
            RefreshList();
        }

        // Header version line, the install / Claude notices, and which buttons work.
        void UpdateState() {
            string installed = Engine.InstalledVersion;
            bool claude = Engine.ClaudeFound();
            version.Text = installed == null ? L.T("Subtitle") : L.F("Installed", installed) + "   ·   " + L.T("Subtitle");
            if (installed == null) {
                bannerInstalls = true;
                banner.Set(T.Orange, L.T("NotInstalledTitle"), L.T("NotInstalledBody"), L.T("Install"), false);
                bannerWrap.Visible = true;
            } else if (!claude) {
                bannerInstalls = false;
                banner.Set(T.Yellow, L.T("NoClaudeTitle"), L.T("NoClaudeBody"), L.T("GetClaude"), false);
                bannerWrap.Visible = true;
            } else bannerWrap.Visible = false;
            list.ShowEmpty = installed != null;
            list.Refresh2();
            UpdateButtons();
        }

        void UpdateButtons() {
            bool installed = Engine.InstalledVersion != null, ready = installed && !busy;
            add.Enabled = ready && Engine.ClaudeFound(); list.EmptyAdd.Enabled = add.Enabled;
            doctor.Enabled = ready; uninstall.Enabled = ready;
            banner.Action.Enabled = !busy;
            foreach (var r in list.Rows) { r.OpenButton.Enabled = ready; r.MoreButton.Enabled = ready; }
            UseWaitCursor = busy;
        }

        // Runs a command off the UI thread; `done` gets the exit code back on it.
        void Run(string[] args, Action<int> done) {
            if (busy) return;
            busy = true; UpdateButtons();
            Say(L.T("Working"), T.Muted);
            log.Clear();
            Log("> multi-claude " + string.Join(" ", args));
            var worker = new Thread(() => {
                int code;
                try { code = Engine.Run(args, (line, isError) => Log(line)); }
                catch (Exception e) { Log(e.Message); code = 1; }
                BeginInvoke(new Action(() => {
                    busy = false; UpdateButtons();
                    if (code != 0) { Say(L.T("Failed"), T.Red); ToggleDetails(true); }
                    if (done != null) done(code);
                }));
            }) { IsBackground = true };
            worker.Start();
        }

        // `list` prints: name, "running" when open, Claude Code mode, data folder.
        void RefreshList() {
            if (Engine.InstalledVersion == null) { ShowProfiles(new List<ProfileInfo>()); return; }
            if (refreshing) return;
            refreshing = true; lastRefresh = DateTime.Now;
            var lines = new List<string>();
            var worker = new Thread(() => {
                try { Engine.Run(new[] { "list" }, (line, isError) => { if (!isError) lock (lines) lines.Add(line); }); } catch { }
                var found = new List<ProfileInfo>();
                foreach (string line in lines) {
                    var parts = Regex.Split(line.Trim(), @"\s+");
                    if (parts.Length < 3 || !Regex.IsMatch(parts[0], "^[A-Za-z0-9-]{1,24}$")) continue;
                    bool running = parts[1] == "running";
                    string mode = running ? parts[2] : parts[1];
                    if (mode != "own" && mode != "synced" && mode != "shared") continue;
                    found.Add(new ProfileInfo { Name = parts[0], Running = running, Mode = mode });
                }
                BeginInvoke(new Action(() => { refreshing = false; ShowProfiles(found); }));
            }) { IsBackground = true };
            worker.Start();
        }

        void ShowProfiles(List<ProfileInfo> found) {
            // Skip the rebuild when nothing changed, so the list does not flicker on every poll.
            bool same = found.Count == profiles.Count && list.Rows.Count == found.Count;
            for (int i = 0; same && i < found.Count; i++)
                same = found[i].Name == profiles[i].Name && found[i].Running == profiles[i].Running && found[i].Mode == profiles[i].Mode;
            profiles = found;
            section.Text = L.T("Profiles") + (found.Count > 0 ? "   ·   " + found.Count : "");
            if (same && found.Count > 0) return;
            var rows = new List<ProfileRow>();
            foreach (var p in found) {
                var row = new ProfileRow(p);
                var profile = p;
                row.OpenButton.Click += delegate { OpenProfile(profile); };
                row.DoubleClick += delegate { OpenProfile(profile); };
                row.MoreButton.Click += delegate {
                    menuProfile = profile;
                    menu.Show(row.MoreButton, new Point(row.MoreButton.Width - menu.PreferredSize.Width, row.MoreButton.Height + T.S(4)));
                };
                rows.Add(row);
            }
            list.SetRows(rows);
            UpdateButtons();
        }

        void ShowTip() {
            tip.Set(T.Blue, L.T("SignInTitle"), L.T("SignInBody"), null, true);
            tipWrap.Visible = true;
        }

        void AddProfile() {
            if (busy) return;
            using (var dialog = new ProfileDialog(null, profiles)) {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string name = dialog.ProfileName;
                Run(new[] { "add", name, "--color", dialog.ColorValue ?? "green", "--claude-code", dialog.Mode }, code => {
                    if (code == 0) { Say(L.F("AddedMsg", name), T.Green); ShowTip(); }
                    RefreshList();
                });
            }
        }

        void EditProfile(ProfileInfo p) {
            if (p == null || busy) return;
            using (var dialog = new ProfileDialog(p, profiles)) {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var args = new List<string> { "add", p.Name };
                if (dialog.ColorValue != null) { args.Add("--color"); args.Add(dialog.ColorValue); }
                if (dialog.Mode != p.Mode || dialog.ColorValue == null) { args.Add("--claude-code"); args.Add(dialog.Mode); }
                Run(args.ToArray(), code => { if (code == 0) Say(L.F("SavedMsg", p.Name), T.Green); profiles = new List<ProfileInfo>(); RefreshList(); });
            }
        }

        void OpenProfile(ProfileInfo p) {
            if (p == null || busy) return;
            string opening = L.F("OpeningMsg", p.Name);
            try { Engine.Start(new[] { "open", p.Name }); Log("> multi-claude open " + p.Name); Say(opening, T.Muted); }
            catch (Exception e) { Log(e.Message); Say(L.T("Failed"), T.Red); return; }
            // Show it as open once Claude is up.
            var timer = new System.Windows.Forms.Timer { Interval = 6000 };
            timer.Tick += delegate { timer.Stop(); timer.Dispose(); RefreshList(); if (status.Text == opening) Say(L.T("Ready"), T.Muted); };
            timer.Start();
        }

        void RemoveProfile(ProfileInfo p) {
            if (p == null || busy) return;
            if (!ConfirmBox.Ask(this, L.F("RemoveTitle", p.Name), L.F("RemoveBody", p.Name), L.T("RemoveConfirm"), true)) return;
            Run(new[] { "remove", p.Name }, code => { if (code == 0) Say(L.F("RemovedMsg", p.Name), T.Muted); RefreshList(); });
        }

        void Uninstall() {
            string data = @"%USERPROFILE%\.multi-claude\data";
            if (!ConfirmBox.Ask(this, L.T("UninstallTitle"), L.F("UninstallBody", data), L.T("UninstallConfirm"), true)) return;
            Run(new[] { "uninstall" }, code => {
                if (code != 0) return;
                // uninstall deletes its folders a moment after it exits.
                var timer = new System.Windows.Forms.Timer { Interval = 4000 };
                timer.Tick += delegate {
                    timer.Stop(); timer.Dispose();
                    Say(L.F("UninstalledMsg", data), T.Muted); tipWrap.Visible = false;
                    UpdateState(); ShowProfiles(new List<ProfileInfo>());
                };
                timer.Start();
            });
        }
    }

    // ---------------------------------------------------------------------------------------------------
    // Add a profile, or change one's color and Claude Code folder.

    class Swatch : Control {
        public string Value; public Color Color; public bool Checked, IsCustom, IsKeep;
        public event EventHandler Picked;
        bool hover;
        protected override AccessibleObject CreateAccessibilityInstance() { return new Accessible(this, AccessibleRole.RadioButton, () => Checked, () => OnClick(EventArgs.Empty)); }
        public Swatch() { T.Prepare(this); SetStyle(ControlStyles.Selectable, true); Cursor = Cursors.Hand; Size = new Size(T.S(36), T.S(36)); TabStop = true; }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); if (Picked != null) Picked(this, e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Space || base.IsInputKey(k); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics; g.Clear(Parent.BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            float pad = T.S(6), d = Width - pad * 2, ring = T.S(1.5f);
            if (Checked || (Focused && ShowFocusCues) || hover) {
                Color c = Checked ? T.Text : (Focused && ShowFocusCues) ? T.Blue : T.BorderHover;
                using (var pen = new Pen(c, T.S(2))) g.DrawEllipse(pen, ring, ring, Width - ring * 2 - 1, Height - ring * 2 - 1);
            }
            if (IsKeep) {
                using (var pen = new Pen(T.Muted, T.S(1.5f)) { DashStyle = DashStyle.Dash }) g.DrawEllipse(pen, pad, pad, d, d);
            } else if (IsCustom && Color.IsEmpty) {
                using (var pen = new Pen(T.Muted, T.S(1.5f))) {
                    g.DrawEllipse(pen, pad, pad, d, d);
                    float c = Width / 2f, arm = d / 4.5f;
                    g.DrawLine(pen, c - arm, c, c + arm, c); g.DrawLine(pen, c, c - arm, c, c + arm);
                }
            } else {
                using (var b = new SolidBrush(Color)) g.FillEllipse(b, pad, pad, d, d);
            }
        }
    }

    // One Claude Code mode as a selectable card.
    class ModeCard : Control {
        public string Mode, Title, Body; public bool Checked;
        public event EventHandler Picked;
        readonly Font titleFont = T.Semibold(9.5f), bodyFont = T.UI(8.5f);
        bool hover;
        protected override AccessibleObject CreateAccessibilityInstance() { return new Accessible(this, AccessibleRole.RadioButton, () => Checked, () => OnClick(EventArgs.Empty)); }
        public ModeCard() { T.Prepare(this); SetStyle(ControlStyles.Selectable, true); Cursor = Cursors.Hand; TabStop = true; }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); Focus(); if (Picked != null) Picked(this, e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Space || base.IsInputKey(k); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics; g.Clear(Parent.BackColor);
            Color border = Checked ? T.Orange : (Focused && ShowFocusCues) ? T.Blue : hover ? T.BorderHover : T.Border;
            T.Card(g, ClientRectangle, Checked ? T.SurfaceHover : T.Surface, border, T.S(8));
            float cx = T.S(21), cy = T.S(22);
            using (var pen = new Pen(Checked ? T.Orange : T.BorderHover, T.S(1.5f))) { g.SmoothingMode = SmoothingMode.AntiAlias; g.DrawEllipse(pen, cx - T.S(7), cy - T.S(7), T.S(14), T.S(14)); }
            if (Checked) T.Dot(g, T.Orange, cx, cy, T.S(7));
            T.Draw(g, Title, titleFont, T.Text, new Rectangle(T.S(36), T.S(12), Width - T.S(44), T.S(20)), TextFormatFlags.SingleLine);
            T.Draw(g, Body, bodyFont, T.Muted, new Rectangle(T.S(14), T.S(40), Width - T.S(24), Height - T.S(44)), TextFormatFlags.WordBreak);
        }
    }

    class ProfileDialog : Form {
        static readonly string[] Names = { "green", "blue", "purple", "red", "teal", "pink", "gray" };
        static readonly int[] Hex = { 0x1F6F43, 0x1F4E8C, 0x5B3A8E, 0x9B2C2C, 0x146C6C, 0xA0346B, 0x4A4F57 };
        static readonly string[] Reserved = { "3p", "data", "con", "prn", "aux", "nul", "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9", "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9" };

        readonly TextBox name = new TextBox();
        readonly Panel nameFrame = new Panel();
        readonly Label nameHint = new Label();
        readonly List<Swatch> swatches = new List<Swatch>();
        readonly List<ModeCard> modes = new List<ModeCard>();
        readonly List<ProfileInfo> existing;
        readonly ToolTip tips = new ToolTip();
        readonly bool editing;
        bool nameError;
        string custom;

        public string ProfileName { get { return name.Text.Trim(); } }
        public string ColorValue { get; private set; }
        public string Mode { get { var m = modes.Find(c => c.Checked); return m != null ? m.Mode : "own"; } }

        public ProfileDialog(ProfileInfo profile, List<ProfileInfo> existing) {
            this.existing = existing;
            editing = profile != null;
            Text = editing ? L.F("EditTitle", profile.Name) : L.T("AddTitle");
            BackColor = T.Bg; ForeColor = T.Text; Font = T.UI(9.5f);
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent;
            int W = T.S(540), pad = T.S(28), inner = W - pad * 2;
            int y = T.S(24);

            Controls.Add(new Label { Text = editing ? L.F("EditTitle", profile.Name) : L.T("AddTitle"), Font = T.Semibold(14f), ForeColor = T.Text, Location = new Point(pad, y), Size = new Size(inner, T.S(32)) });
            y += T.S(36);
            Controls.Add(new Label { Text = L.T(editing ? "EditLead" : "AddLead"), ForeColor = T.Muted, Location = new Point(pad, y), Size = new Size(inner, T.S(22)) });
            y += T.S(42);

            if (!editing) {
                Controls.Add(FieldLabel(L.T("Name"), pad, y)); y += T.S(24);
                nameFrame.Location = new Point(pad, y); nameFrame.Size = new Size(inner, T.S(40)); nameFrame.BackColor = T.Bg;
                nameFrame.Padding = new Padding(T.S(12), T.S(10), T.S(12), T.S(6));
                nameFrame.Paint += (s, e) => {
                    e.Graphics.Clear(T.Bg);
                    T.Card(e.Graphics, nameFrame.ClientRectangle, T.Inset, nameError ? T.Red : name.Focused ? T.Blue : T.Border, T.S(6));
                };
                name.BorderStyle = BorderStyle.None; name.BackColor = T.Inset; name.ForeColor = T.Text; name.Font = T.UI(10.5f); name.MaxLength = 24;
                name.Dock = DockStyle.Fill;
                name.GotFocus += delegate { nameFrame.Invalidate(); };
                name.LostFocus += delegate { nameFrame.Invalidate(); };
                name.TextChanged += delegate { if (nameError) { nameError = false; nameHint.Text = L.T("NameHint"); nameHint.ForeColor = T.Muted; nameFrame.Invalidate(); } };
                nameFrame.Controls.Add(name); Controls.Add(nameFrame);
                y += T.S(46);
                nameHint.Text = L.T("NameHint"); nameHint.ForeColor = T.Muted; nameHint.Font = T.UI(8.5f);
                nameHint.Location = new Point(pad, y); nameHint.Size = new Size(inner, T.S(20)); Controls.Add(nameHint);
                y += T.S(36);
            }

            Controls.Add(FieldLabel(L.T("Color"), pad, y)); y += T.S(26);
            int x = pad - T.S(5);
            if (editing) { var keep = AddSwatch(x, y, "keep", Color.Empty); keep.IsKeep = true; keep.Checked = true; tips.SetToolTip(keep, L.T("Keep")); x += T.S(42); }
            for (int i = 0; i < Names.Length; i++) {
                var s = AddSwatch(x, y, Names[i], Color.FromArgb(Hex[i] >> 16 & 255, Hex[i] >> 8 & 255, Hex[i] & 255));
                tips.SetToolTip(s, Names[i]);
                if (!editing && i == 0) s.Checked = true;
                x += T.S(42);
            }
            var pick = AddSwatch(x, y, "custom", Color.Empty); pick.IsCustom = true; tips.SetToolTip(pick, L.T("Custom"));
            pick.Picked += delegate {
                using (var cd = new ColorDialog { FullOpen = true }) {
                    if (cd.ShowDialog(this) == DialogResult.OK) {
                        custom = cd.Color.R.ToString("X2") + cd.Color.G.ToString("X2") + cd.Color.B.ToString("X2");
                        pick.Color = cd.Color; pick.Invalidate();
                    } else if (custom == null) Choose(swatches[0]);
                }
            };
            y += T.S(56);

            Controls.Add(FieldLabel(L.T("CodeMode"), pad, y)); y += T.S(26);
            string[] keys = { "own", "synced", "shared" }, titles = { "ModeOwnTitle", "ModeSyncedTitle", "ModeSharedTitle" }, bodies = { "ModeOwnBody", "ModeSyncedBody", "ModeSharedBody" };
            int cardW = (inner - T.S(16)) / 3;
            for (int i = 0; i < 3; i++) {
                var card = new ModeCard { Mode = keys[i], AccessibleName = keys[i], Title = L.T(titles[i]), Body = L.T(bodies[i]), Location = new Point(pad + i * (cardW + T.S(8)), y), Size = new Size(cardW, T.S(88)) };
                card.Checked = editing ? profile.Mode == keys[i] : i == 0;
                card.Picked += delegate { foreach (var m in modes) { m.Checked = m == card; m.Invalidate(); } };
                modes.Add(card); Controls.Add(card);
            }
            y += T.S(88 + 28);

            int footerLine = y;
            var ok = new Btn(L.T(editing ? "Save" : "Add"), Kind.Primary);
            var cancel = new Btn(L.T("Cancel"), Kind.Secondary);
            y += T.S(18);
            ok.Location = new Point(W - pad - ok.Width, y); cancel.Location = new Point(ok.Left - T.S(8) - cancel.Width, y);
            ok.Click += delegate { Accept(); };
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; };
            Controls.Add(cancel); Controls.Add(ok);
            ClientSize = new Size(W, y + ok.Height + T.S(20));
            Paint += (s, e) => { using (var pen = new Pen(T.Border)) e.Graphics.DrawLine(pen, 0, footerLine, ClientSize.Width, footerLine); };
            KeyPreview = true;
            KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
                else if (e.KeyCode == Keys.Enter && !(ActiveControl is Btn)) { e.SuppressKeyPress = true; Accept(); }
            };
            Shown += delegate { if (!editing) name.Focus(); else ok.Focus(); };
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.DarkTitleBar(Handle); }

        static Label FieldLabel(string text, int x, int y) {
            return new Label { Text = text, Font = T.Semibold(9f), ForeColor = T.Text, Location = new Point(x, y), AutoSize = true };
        }

        Swatch AddSwatch(int x, int y, string value, Color color) {
            var s = new Swatch { Value = value, Color = color, Location = new Point(x, y), AccessibleName = value };
            s.Picked += delegate { Choose(s); };
            swatches.Add(s); Controls.Add(s);
            return s;
        }

        void Choose(Swatch chosen) { foreach (var s in swatches) { s.Checked = s == chosen; s.Invalidate(); } }

        void Error(string text) { nameError = true; nameHint.Text = text; nameHint.ForeColor = T.Red; nameFrame.Invalidate(); name.Focus(); }

        void Accept() {
            if (!editing) {
                string n = ProfileName;
                if (!Regex.IsMatch(n, "^[A-Za-z0-9-]{1,24}$")) { Error(L.T("BadName")); return; }
                if (Array.IndexOf(Reserved, n.ToLowerInvariant()) >= 0) { Error(L.T("Reserved")); return; }
                if (existing.Exists(p => string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase))) { Error(L.F("Exists", n)); return; }
            }
            var chosen = swatches.Find(s => s.Checked);
            string value = chosen == null ? null : chosen.Value;
            if (value == "keep") ColorValue = null;
            else if (value == "custom") ColorValue = custom ?? (editing ? null : "green");
            else ColorValue = value;
            DialogResult = DialogResult.OK;
        }
    }
}
