// Claude Meter: a small floating bar that shows how much of your Claude plan is left.
//
// The numbers come from Claude Code's own "/usage" report, which Claude Code produces with the
// sign-in it already holds. This program never sees, stores or asks for a password or token.
// Format: https://code.claude.com/docs/en/agent-sdk/typescript (SDKUsageReport)

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Hey Claude Meter")]
[assembly: AssemblyProduct("Hey Claude")]
[assembly: AssemblyVersion("5.0.0.0")]

namespace ClaudeMeter
{
    enum State { Loading, Ready, NotInstalled, SignedOut, NoPlanData, Failed }

    class Limit
    {
        public string Kind = "";
        public string Name = "";
        public double Used;
        public DateTime? ResetsAt; // UTC
        public string Severity = "";

        public bool Expired(DateTime now) { return ResetsAt.HasValue && ResetsAt.Value <= now; }
    }

    class Report
    {
        public List<Limit> Limits = new List<Limit>();
        public bool HasExtra;
        public double ExtraUsed;       // in whole currency units
        public double? ExtraLimit;
        public string Currency = "USD";
    }

    static class UsageReader
    {
        const string UsageArgs =
            "-p /usage --output-format stream-json --verbose --no-session-persistence --safe-mode";

        public static string FindClaude()
        {
            var places = new List<string>();
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            places.Add(Path.Combine(home, ".local\\bin\\claude.exe"));
            places.Add(Path.Combine(local, "Microsoft\\WinGet\\Links\\claude.exe"));
            foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
            {
                string d = dir.Trim().Trim('"');
                if (d.Length == 0 || d.IndexOfAny(Path.GetInvalidPathChars()) >= 0) continue;
                // The Claude desktop app's own claude.exe is a different program.
                if (d.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                places.Add(Path.Combine(d, "claude.exe"));
                places.Add(Path.Combine(d, "claude.cmd"));
            }
            places.Add(Path.Combine(roaming, "npm\\claude.cmd"));
            foreach (string p in places) if (File.Exists(p)) return p;
            return null;
        }

        public static State Read(string workDir, out Report report, out string detail)
        {
            report = null;
            detail = "";
            string claude = FindClaude();
            if (claude == null) return State.NotInstalled;

            string output, error;
            if (!Run(claude, UsageArgs, workDir, 60000, out output, out error))
            {
                detail = error;
                return State.Failed;
            }
            report = Parse(output);
            if (report != null) return State.Ready;

            string status;
            if (Run(claude, "auth status --json", workDir, 30000, out status, out error))
            {
                var d = ParseObject(status);
                if (d != null && d.ContainsKey("loggedIn") && !Convert.ToBoolean(d["loggedIn"]))
                    return State.SignedOut;
            }
            if (output.IndexOf("\"type\":\"result\"", StringComparison.Ordinal) >= 0) return State.NoPlanData;
            detail = "Claude Code gave no usage report.";
            return State.Failed;
        }

        public static bool Run(string exe, string args, string workDir, int timeoutMs, out string output, out string error)
        {
            output = "";
            error = "";
            var info = new ProcessStartInfo();
            if (exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))
            {
                info.FileName = "cmd.exe";
                info.Arguments = "/d /s /c \"\"" + exe + "\" " + args + "\"";
            }
            else
            {
                info.FileName = exe;
                info.Arguments = args;
            }
            info.WorkingDirectory = workDir;
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardInput = true;
            info.RedirectStandardOutput = true;
            info.RedirectStandardError = true;
            info.StandardOutputEncoding = Encoding.UTF8;
            // Make Claude Code use the person's plan sign-in, not an API key set for other tools.
            foreach (string name in new[] { "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "CLAUDE_CODE_OAUTH_TOKEN" })
                info.EnvironmentVariables.Remove(name);
            try
            {
                using (var p = new Process())
                {
                    var text = new StringBuilder();
                    p.StartInfo = info;
                    var ended = new ManualResetEvent(false); // not in a using: a late line may still come
                    p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (e.Data == null) ended.Set(); else lock (text) text.AppendLine(e.Data);
                    };
                    p.ErrorDataReceived += delegate { };
                    p.Start();
                    p.StandardInput.Close();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        Stop(p);
                        error = "Claude Code took too long to answer.";
                        return false;
                    }
                    ended.WaitOne(3000); // lets the last lines arrive, but not for ever: something it started can keep its output open
                    lock (text) output = text.ToString();
                    return true;
                }
            }
            catch (Exception e)
            {
                error = "Could not start Claude Code: " + e.Message;
                return false;
            }
        }

        // Together with whatever it started: with an npm install, Claude Code itself runs below a cmd.exe.
        static void Stop(Process p)
        {
            try
            {
                var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "taskkill.exe"), "/T /F /PID " + p.Id) { UseShellExecute = false, CreateNoWindow = true };
                using (Process k = Process.Start(info)) k.WaitForExit(5000);
            }
            catch (Exception) { }
            try { if (!p.HasExited) p.Kill(); } catch (Exception) { }
        }

        public static Dictionary<string, object> ParseObject(string json)
        {
            try { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json) as Dictionary<string, object>; }
            catch (Exception) { return null; }
        }

        public static object Get(object o, string key)
        {
            var d = o as Dictionary<string, object>;
            object v;
            return d != null && d.TryGetValue(key, out v) ? v : null;
        }

        static double? Number(object o)
        {
            if (o == null || o is string || o is bool) return null;
            try { return Convert.ToDouble(o, CultureInfo.InvariantCulture); }
            catch (Exception) { return null; }
        }

        // Returns null when the output has no plan limits in it.
        public static Report Parse(string output)
        {
            foreach (string line in output.Split('\n'))
            {
                if (line.IndexOf("usage_report", StringComparison.Ordinal) < 0) continue;
                object limits = Get(Get(ParseObject(line), "usage_report"), "rate_limits");
                var rows = Get(limits, "limits") as IEnumerable;
                if (rows == null) continue;

                var r = new Report();
                foreach (object row in rows)
                {
                    double? used = Number(Get(row, "percent"));
                    if (used == null) continue;
                    var l = new Limit();
                    l.Used = Math.Max(0, Math.Min(100, used.Value));
                    l.Kind = Get(row, "kind") as string ?? "";
                    l.Severity = Get(row, "severity") as string ?? "";
                    l.Name = NameOf(l.Kind, Get(row, "scope"));
                    DateTime when;
                    if (DateTime.TryParse(Get(row, "resets_at") as string, CultureInfo.InvariantCulture,
                        DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out when))
                        l.ResetsAt = when;
                    r.Limits.Add(l);
                }
                object extra = Get(limits, "extra_usage");
                object enabled = Get(extra, "is_enabled");
                double? spent = Number(Get(extra, "used_credits"));
                if (enabled is bool && (bool)enabled && spent != null)
                {
                    r.HasExtra = true;
                    r.ExtraUsed = spent.Value / 100;
                    double? cap = Number(Get(extra, "monthly_limit"));
                    if (cap != null) r.ExtraLimit = cap.Value / 100;
                    r.Currency = Get(extra, "currency") as string ?? "USD";
                }
                if (r.Limits.Count > 0) return r;
            }
            return null;
        }

        static string NameOf(string kind, object scope)
        {
            if (kind == "session") return "Session";
            if (kind == "weekly_all") return "Weekly";
            string label = Get(Get(scope, "model"), "display_name") as string
                ?? Get(Get(scope, "surface"), "display_name") as string;
            if (!string.IsNullOrEmpty(label)) return label;
            string words = kind.Replace('_', ' ').Trim();
            return words.Length == 0 ? "Limit" : char.ToUpperInvariant(words[0]) + words.Substring(1);
        }
    }

    // One warning the person set: "tell me when this limit has N percent left".
    class Alert
    {
        public string Kind = "";
        public bool On = true;
        public int Left;
        public bool Fired;
        public long FiredWindow; // reset time of the window it fired in, in ticks

        // True once per window, when the limit first reaches the chosen point.
        public bool Check(Limit l, DateTime now)
        {
            if (l.Kind != Kind || l.Expired(now)) return false;
            // The reported reset time can shift slightly between reads, so only a big jump is a new window.
            long window = l.ResetsAt.HasValue ? l.ResetsAt.Value.Ticks : 0;
            if (Fired && window == 0) window = FiredWindow; // the time can be missing for a moment
            if (Fired && FiredWindow == 0) FiredWindow = window;
            if (Fired && Math.Abs(window - FiredWindow) > TimeSpan.FromMinutes(30).Ticks) Fired = false;
            if (100 - l.Used > Left) { Fired = false; return false; }
            if (Fired || !On) return false;
            Fired = true;
            FiredWindow = window;
            return true;
        }

        // What a warning says: every limit that is past one of its points now.
        public static List<string> Lines(List<Alert> alerts, List<Limit> limits, DateTime now)
        {
            var lines = new List<string>();
            foreach (Limit l in limits)
                if (!l.Expired(now) && alerts.Exists(a => a.On && a.Fired && a.Kind == l.Kind))
                    lines.Add(l.Name + ": " + Painter.Percent(l, false) + " left."
                        + (l.ResetsAt.HasValue ? " Resets in " + Painter.Countdown(l.ResetsAt.Value, now) + "." : ""));
            return lines;
        }
    }

    class Settings
    {
        public List<Alert> Alerts = new List<Alert>();
        public bool AlertSound = true;
        public bool CheckUpdates = true;
        public bool ShowUsed;
        public bool Compact;
        public bool OnTop = true;
        public bool InTray;
        public bool Hidden;            // inside Hey Claude: no bar and no plate, only the numbers in its window
        public bool Inside;            // it has moved into Hey Claude
        public int StripFromRight; // how far the taskbar plate was dragged away from the clock
        public int RefreshMinutes = 2;
        public string Theme = "Hey Claude";
        public int ClearBar, ClearSmall, ClearStrip; // how see-through each size is, in percent
        public bool Animate = true;                  // the shapes that move behind the numbers
        public bool SwitchThemes;                    // to the next one every so many hours
        public int SwitchHours = 6;
        public long ThemeSince;                      // when the theme was last changed, in ticks
        public bool SolidText = true;                // only the plate behind the numbers fades
        public List<string> HiddenProjects = new List<string>();
        public int RotateSeconds = 8;
        public bool TrackChats = true;
        public int X = int.MinValue, Y = int.MinValue; // bottom-right corner of the bar

        public static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClaudeMeter");
        static readonly string FileName = Path.Combine(Dir, "settings.json");

        public static Settings Load()
        {
            Settings s = null;
            foreach (string file in new[] { FileName, FileName + ".old" }) // the one before, when the newest can't be read
                if (s == null)
                    try { s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(file)); }
                    catch (Exception) { }
            s = s ?? new Settings();
            s.HiddenProjects = s.HiddenProjects ?? new List<string>();
            s.SwitchHours = Math.Max(1, Math.Min(48, s.SwitchHours));
            s.ClearBar = Math.Max(0, Math.Min(100, s.ClearBar));
            s.ClearSmall = Math.Max(0, Math.Min(100, s.ClearSmall));
            s.ClearStrip = Math.Max(0, Math.Min(100, s.ClearStrip));
            s.RotateSeconds = Math.Max(3, Math.Min(60, s.RotateSeconds));
            s.RefreshMinutes = Math.Max(1, Math.Min(60, s.RefreshMinutes));
            if (s.Alerts == null || s.Alerts.Count != 4) s.Alerts = DefaultAlerts();
            return s;
        }

        public static List<Alert> DefaultAlerts()
        {
            return new List<Alert>
            {
                new Alert { Kind = "weekly_all", Left = 25 }, new Alert { Kind = "weekly_all", Left = 10 },
                new Alert { Kind = "session", Left = 20 }, new Alert { Kind = "session", Left = 5 }
            };
        }

        public void Save()
        {
            try
            {
                string text = new JavaScriptSerializer().Serialize(this), next = FileName + ".new";
                File.WriteAllText(next, text); // written whole first, so that a power cut can't leave half a file
                if (File.Exists(FileName)) File.Replace(next, FileName, FileName + ".old"); else File.Move(next, FileName);
            }
            catch (Exception) { }
        }
    }

    // Looks for a newer version on the project's GitHub page and installs it when the person asks.
    static class Updater
    {
        public const string Repo = "naruio67-creator/claude-meter";
        public const string Page = "https://github.com/" + Repo + "/releases/latest";
        const string Asset = "ClaudeMeter.exe";

        public class Release { public Version Version; public string Url, Sha256; }

        public static Version Current { get { return Assembly.GetExecutingAssembly().GetName().Version; } }

        static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var c = new WebClient();
            c.Headers[HttpRequestHeader.UserAgent] = "ClaudeMeter";
            return c;
        }

        public static Release Latest()
        {
            using (var c = Client()) return Parse(c.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest"));
        }

        // Url is null while GitHub is still building the download. Null when the reply is no release at all.
        public static Release Parse(string json)
        {
            var d = UsageReader.ParseObject(json);
            Version v;
            if (!Version.TryParse((UsageReader.Get(d, "tag_name") as string ?? "").TrimStart('v'), out v)) return null;
            var assets = UsageReader.Get(d, "assets") as IEnumerable;
            if (assets == null) return new Release { Version = v };
            foreach (object a in assets)
            {
                string url = UsageReader.Get(a, "browser_download_url") as string ?? "";
                string digest = UsageReader.Get(a, "digest") as string ?? "";
                if (UsageReader.Get(a, "name") as string != Asset || !digest.StartsWith("sha256:")) continue;
                if (!url.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.OrdinalIgnoreCase)) continue;
                return new Release { Version = v, Url = url, Sha256 = digest.Substring(7) };
            }
            return new Release { Version = v };
        }

        public static bool IsNewer(Version a, Version b)
        {
            Func<Version, Version> full = v => new Version(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));
            return full(a) > full(b);
        }

        // Swaps in the new program. Windows lets a running program be renamed but not overwritten.
        public static void Install(Release r)
        {
            string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".old";
            using (var c = Client()) c.DownloadFile(r.Url, fresh);
            string hash;
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(fresh)) hash = BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "");
            if (!hash.Equals(r.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(fresh);
                throw new IOException("The download was damaged. Nothing was changed.");
            }
            if (File.Exists(old)) File.Delete(old);
            File.Move(exe, old);
            try { File.Move(fresh, exe); }
            catch (Exception) { File.Move(old, exe); throw; }
        }

        public static void CleanUp()
        {
            try { File.Delete(Application.ExecutablePath + ".old"); } catch (Exception) { }
        }
    }

    // The looks of the windows and the menu.
    static class Iron
    {
        public static Color Metal { get { return Theme.Now.Metal; } }
        public static Color Glass { get { return Theme.Now.Clean ? Theme.Now.Field : Painter.Blend(Color.Black, Theme.Now.Good, 0.07f); } }
        public static float Scale = 1;

        public static int Px(float n) { return (int)Math.Round(n * Scale); }

        public static void Frame(Graphics g, RectangleF r, Color fill, Color edge, float cut)
        {
            using (var path = Forge.Outline(r, cut))
            using (var b = new SolidBrush(fill))
            using (var pen = new Pen(edge, 1.3f * Scale))
            {
                g.FillPath(b, path);
                g.DrawPath(pen, path);
            }
        }
    }

    class IronForm : Form
    {
        readonly string title;

        protected IronForm(string title, int width, int height)
        {
            this.title = Text = title;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            TopMost = true;
            ClientSize = new Size(Iron.Px(width), Iron.Px(height));
            Dress();
        }

        // Asked for on Hey Claude's page: then it is a window of another program that has the keyboard, and this one has to get it.
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Host.On) Native.Front(Handle);
        }

        // Puts the window in the theme in use.
        protected void Dress()
        {
            BackColor = Iron.Metal;
            using (var shape = Forge.Outline(new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), 14 * Iron.Scale)) Region = new Region(shape);
            Invalidate(true);
        }

        protected T Put<T>(T c, float x, float y, float w, float h) where T : Control
        {
            c.SetBounds(Iron.Px(x), Iron.Px(y), Iron.Px(w), Iron.Px(h));
            Controls.Add(c);
            return c;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Iron.Scale;
            Painter.Smooth(g);
            float w = ClientSize.Width / s, h = ClientSize.Height / s;
            g.ScaleTransform(s, s);
            if (Theme.Now.Clean) { Painter.Window(g, w, h, title); return; }
            var top = new RectangleF(0, 0, w, 60);
            using (var head = new GraphicsPath())
            using (var fade = new LinearGradientBrush(RectangleF.Inflate(top, 1, 1), Theme.Now.PlateTop, Iron.Metal, 90f))
            {
                head.AddRectangle(top);
                g.FillRectangle(fade, top);
                Forge.Finish(g, head, top);
            }
            using (var path = Forge.Outline(new RectangleF(1.5f, 1.5f, w - 3, h - 3), 13.4f))
            using (var brass = new Pen(Painter.Brass, 3)) g.DrawPath(brass, path);
            using (var path = Forge.Outline(new RectangleF(6, 6, w - 12, h - 12), 11))
            using (var line = new Pen(Color.FromArgb(90, Painter.BrassLight), 1)) g.DrawPath(line, path);
            foreach (float x in new[] { 18f, w - 18 }) foreach (float y in new[] { 18f, h - 18 }) Painter.Rivet(g, x, y, 3);
            using (var f = Fonts.Make(Fonts.Gothic, 19)) Painter.Write(g, title, f, Painter.BrassLight, w / 2, 32, true);
            using (var pen = new Pen(Painter.Brass, 1.2f))
            {
                g.DrawLine(pen, 40, 54, w / 2 - 14, 54);
                g.DrawLine(pen, w / 2 + 14, 54, w - 40, 54);
            }
            Forge.DrawEmblem(g, w / 2, 54, 11);
        }

        protected override bool ProcessCmdKey(ref Message m, Keys key)
        {
            if (key == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            return base.ProcessCmdKey(ref m, key);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x84 || (int)m.Result != 1) return; // the top part drags the window
            long at = m.LParam.ToInt64();
            if (PointToClient(new Point((short)(at & 0xffff), (short)((at >> 16) & 0xffff))).Y < Iron.Px(60)) m.Result = (IntPtr)2;
        }
    }

    class IronLabel : Label
    {
        public Color Ink = Painter.Parchment;

        protected override void OnPaint(PaintEventArgs e)
        {
            Painter.Smooth(e.Graphics);
            using (var f = Fonts.Make(Fonts.Gothic, 14 * Iron.Scale))
            using (var b = new SolidBrush(Ink)) e.Graphics.DrawString(Text, f, b, ClientRectangle, StringFormat.GenericTypographic);
        }
    }

    class IronButton : Button
    {
        bool over, pressed;
        public bool Lit; // the page that is open

        public IronButton(string text) { Text = text; Cursor = Cursors.Hand; }

        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Iron.Metal);
            Painter.Smooth(g);
            var r = new RectangleF(1.5f, 1.5f, Width - 3, Height - 3);
            Color fill = !Enabled ? Painter.Blend(Iron.Metal, Theme.Now.Button, 0.3f) : pressed ? Theme.Now.AccentDark : over || Lit ? Theme.Now.Accent : Theme.Now.Button;
            Iron.Frame(g, r, fill, !Enabled ? Painter.BrassDark : over || Focused || Lit ? Painter.BrassLight : Painter.Brass, 6 * Iron.Scale);
            using (var f = Fonts.Make(Fonts.Gothic, 14 * Iron.Scale))
                Painter.Write(g, Text, f, Enabled ? Painter.Parchment : Painter.Faded, Width / 2f, Height / 2f, true);
        }
    }

    class IronCheck : CheckBox
    {
        public IronCheck(string text, bool ticked) { Text = text; Checked = ticked; Cursor = Cursors.Hand; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Iron.Metal);
            Painter.Smooth(g);
            float s = Iron.Scale, box = 18 * s, y = (Height - box) / 2;
            Iron.Frame(g, new RectangleF(1, y, box, box), Iron.Glass, Focused ? Painter.BrassLight : Painter.Brass, 3 * s);
            if (Checked) Painter.Tick(g, 1 + box / 2, y + box / 2, box * 0.28f);
            using (var f = Fonts.Make(Fonts.Gothic, 14 * s)) Painter.Write(g, Text, f, Painter.Parchment, box + 10 * s, Height / 2f, false);
        }
    }

    // A cogitator readout with a minus and a plus.
    class IronNumber : Control
    {
        int number;
        public int Min = 0, Max = 99;
        public string Unit = "%";

        public IronNumber(int value)
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            Value = value;
        }

        public int Value
        {
            get { return number; }
            set { number = Math.Max(Min, Math.Min(Max, value)); Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.X < Height) Value -= Value % 5 == 0 ? 5 : Value % 5;
            else if (e.X > Width - Height) Value += 5 - Value % 5;
        }

        protected override void OnMouseWheel(MouseEventArgs e) { Value += Math.Sign(e.Delta); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Right) Value++;
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Left) Value--;
            else if (e.KeyCode == Keys.Back) Value /= 10;
            else
            {
                int d = e.KeyCode >= Keys.D0 && e.KeyCode <= Keys.D9 ? e.KeyCode - Keys.D0
                    : e.KeyCode >= Keys.NumPad0 && e.KeyCode <= Keys.NumPad9 ? e.KeyCode - Keys.NumPad0 : -1;
                if (d >= 0) Value = Value * 10 + d <= Max ? Value * 10 + d : d;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Iron.Metal);
            Painter.Smooth(g);
            float s = Iron.Scale, h = Height;
            Color edge = Focused ? Painter.BrassLight : Painter.Brass;
            Iron.Frame(g, new RectangleF(1, 1, h - 3, h - 3), Theme.Now.Button, edge, 5 * s);
            Iron.Frame(g, new RectangleF(Width - h + 1, 1, h - 3, h - 3), Theme.Now.Button, edge, 5 * s);
            Iron.Frame(g, new RectangleF(h + 1, 1, Width - 2 * h - 2, h - 3), Iron.Glass, edge, 4 * s);
            using (var pen = new Pen(Painter.Parchment, 2 * s))
            {
                float a = 5 * s, y = h / 2 - 1, right = Width - h / 2;
                g.DrawLine(pen, h / 2 - a, y, h / 2 + a, y);
                g.DrawLine(pen, right - a, y, right + a, y);
                g.DrawLine(pen, right, y - a, right, y + a);
            }
            using (var f = Fonts.Make(Fonts.Machine, 18 * s)) Painter.Write(g, number + Unit, f, Painter.Good, Width / 2f, h / 2 - 1, true);
        }
    }

    // Draws the right-click menu.
    class IronMenu : ToolStripRenderer
    {
        static Font TextFont(ToolStripItem item)
        {
            return "readout".Equals(item.Tag) ? Fonts.Make(Fonts.Machine, 14 * Iron.Scale) : Fonts.Make(Fonts.Gothic, 13.5f * Iron.Scale);
        }

        // The menu's font is built in, so Windows can't measure it for us.
        public static void Arrange(ToolStripDropDownMenu menu)
        {
            ToolStripItemCollection items = menu.Items;
            float widest = 0;
            using (var probe = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(probe))
                foreach (ToolStripItem i in items)
                    using (var f = TextFont(i)) widest = Math.Max(widest, g.MeasureString(i.Text, f, 4000, StringFormat.GenericTypographic).Width);
            int height = menu.Padding.Vertical, width = (int)widest + Iron.Px(68);
            foreach (ToolStripItem i in items)
            {
                i.AutoSize = false;
                i.Margin = Padding.Empty;
                i.Size = new Size(width, Iron.Px(i is ToolStripSeparator ? 11 : "readout".Equals(i.Tag) ? 21 : 27));
                height += i.Height;
            }
            menu.AutoSize = false;
            menu.Size = new Size(width + menu.Padding.Horizontal, height);
        }

        public static void Dress(ToolStripDropDownMenu menu)
        {
            menu.ShowImageMargin = menu.ShowCheckMargin = false; // the ticks are drawn with the text
            menu.Renderer = new IronMenu();
            menu.BackColor = Iron.Metal;
            menu.Padding = new Padding(Iron.Px(5), Iron.Px(8), Iron.Px(5), Iron.Px(8));
            menu.DropShadowEnabled = true;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) { e.Graphics.Clear(Iron.Metal); }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var brass = new Pen(Painter.Brass, 2 * Iron.Scale) { Alignment = PenAlignment.Inset })
                e.Graphics.DrawRectangle(brass, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            Painter.Smooth(e.Graphics);
            Iron.Frame(e.Graphics, new RectangleF(3 * Iron.Scale, 1, e.Item.Width - 7 * Iron.Scale, e.Item.Height - 3), Theme.Now.Accent, Painter.Brass, 5 * Iron.Scale);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            Painter.Smooth(e.Graphics);
            bool readout = "readout".Equals(e.Item.Tag);
            using (var f = TextFont(e.Item))
                Painter.Write(e.Graphics, e.Item.Text, f, readout ? Painter.Good : Painter.Parchment, (readout ? 14 : 34) * Iron.Scale, e.Item.Height / 2f, false);
            var parent = e.Item as ToolStripMenuItem;
            if (parent != null && parent.Checked) Painter.Tick(e.Graphics, 19 * Iron.Scale, e.Item.Height / 2f, 5 * Iron.Scale);
            if (parent == null || !parent.HasDropDownItems) return;
            float x = e.Item.Width - 18 * Iron.Scale, y = e.Item.Height / 2f, r = 4 * Iron.Scale;
            using (var b = new SolidBrush(Painter.BrassLight)) e.Graphics.FillPolygon(b, new[] { new PointF(x, y - r), new PointF(x + r, y), new PointF(x, y + r) });
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { } // drawn with the text

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Painter.Smooth(e.Graphics);
            float y = e.Item.Height / 2f, w = e.Item.Width;
            using (var pen = new Pen(Painter.BrassDark, Iron.Scale)) e.Graphics.DrawLine(pen, 12 * Iron.Scale, y, w - 12 * Iron.Scale, y);
            Painter.Rivet(e.Graphics, w / 2, y, 2.2f * Iron.Scale);
        }
    }

    // A notice that floats above other windows without taking the keyboard.
    class Notice : Form
    {
        readonly System.Windows.Forms.Timer life = new System.Windows.Forms.Timer();

        public Notice()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Cursor = Cursors.Hand;
            life.Tick += delegate { Hide(); };
            Click += delegate { Hide(); };
        }

        public int Tall { get; private set; }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x80 | 0x8000000 /* never active */; return p; }
        }

        // near: the window to sit above, or empty for the corner of the screen. seconds 0: until hidden.
        public void Say(string title, string[] lines, int seconds, Rectangle near, int lift = 0)
        {
            life.Stop();
            using (var bmp = Painter.DrawNotice(title, lines, Iron.Scale))
            {
                Rectangle area = near.IsEmpty ? Screen.PrimaryScreen.WorkingArea : Screen.FromRectangle(near).WorkingArea;
                int gap = Iron.Px(10);
                var at = new Point(area.Right - bmp.Width - gap, area.Bottom - bmp.Height - gap - lift);
                Tall = bmp.Height + gap;
                if (!near.IsEmpty)
                {
                    at.X = Math.Max(area.Left, Math.Min(near.Left + near.Width / 2 - bmp.Width / 2, area.Right - bmp.Width));
                    at.Y = near.Top - bmp.Height - gap;
                    if (at.Y < area.Top) at.Y = near.Bottom + gap;
                }
                Location = at;
                if (!Visible) Show();
                Native.Paint(Handle, bmp, at);
                Native.ToTop(Handle);
            }
            if (seconds > 0) { life.Interval = seconds * 1000; life.Start(); }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) life.Dispose();
            base.Dispose(disposing);
        }
    }

    class SetupForm : IronForm
    {
        readonly IronLabel note = new IronLabel();

        public SetupForm(State state) : base("Set up the meter", 500, 396)
        {
            Put(new IronLabel { Text = "The meter reads your usage through Claude Code, Anthropic's own program. " +
                "You sign in with Anthropic in your browser. This app never sees your password." }, 34, 76, 432, 88);
            bool missing = state == State.NotInstalled;
            var install = Put(new IronButton(missing ? "1.  Install Claude Code" : "1.  Claude Code is installed"), 34, 170, 432, 42);
            install.Enabled = missing;
            install.Click += delegate
            {
                // Anthropic's documented Windows installer: https://code.claude.com/docs/en/setup
                Launch("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"irm https://claude.ai/install.ps1 | iex; Read-Host 'Finished. Press Enter to close this window'\"");
                Say("When the black window says it has finished, close it and click step 2.");
            };
            var signIn = Put(new IronButton("2.  Sign in to Claude"), 34, 220, 432, 42);
            signIn.Click += delegate
            {
                string claude = UsageReader.FindClaude();
                if (claude == null) { Say("Claude Code is not installed yet. Do step 1 first."); return; }
                Launch("cmd.exe", "/d /s /c \"\"" + claude + "\" auth login & pause\"");
                Say("Sign in in your browser with the account that has your Claude plan. Then click Done.");
            };
            note.Ink = Painter.Good;
            Put(note, 34, 272, 432, 62);
            var done = Put(new IronButton("Done") { DialogResult = DialogResult.OK }, 356, 338, 110, 36);
            AcceptButton = done;
        }

        void Say(string text) { note.Text = text; note.Invalidate(); }

        void Launch(string file, string args)
        {
            try
            {
                Process.Start(new ProcessStartInfo(file, args)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
                });
            }
            catch (Exception e) { Say("Could not start it: " + e.Message); }
        }
    }

    class AlertForm : IronForm
    {
        public AlertForm(Settings settings, Action test) : base("Alerts", 470, 370)
        {
            Put(new IronLabel { Text = "Warn me when I have this much left:" }, 34, 78, 400, 24);
            var ticks = new List<IronCheck>();
            var amounts = new List<IronNumber>();
            for (int i = 0; i < settings.Alerts.Count; i++)
            {
                Alert a = settings.Alerts[i];
                ticks.Add(Put(new IronCheck(a.Kind == "session" ? "Session (5 hours)" : "Weekly", a.On), 34, 110 + i * 40, 230, 32));
                amounts.Add(Put(new IronNumber(a.Left), 290, 110 + i * 40, 146, 32));
            }
            var sound = Put(new IronCheck("Play a sound", settings.AlertSound), 34, 274, 230, 30);
            var tryIt = Put(new IronButton("Test alert"), 34, 314, 130, 36);
            tryIt.Click += delegate { bool was = settings.AlertSound; settings.AlertSound = sound.Checked; test(); settings.AlertSound = was; };
            var save = Put(new IronButton("Save") { DialogResult = DialogResult.OK }, 222, 314, 104, 36);
            var cancel = Put(new IronButton("Cancel") { DialogResult = DialogResult.Cancel }, 332, 314, 104, 36);
            save.Click += delegate
            {
                for (int i = 0; i < settings.Alerts.Count; i++)
                {
                    Alert a = settings.Alerts[i];
                    if (a.Left != amounts[i].Value) a.Fired = false;
                    a.On = ticks[i].Checked;
                    a.Left = amounts[i].Value;
                }
                settings.AlertSound = sound.Checked;
            };
            AcceptButton = save;
            CancelButton = cancel;
        }
    }

    // One theme to choose, drawn in its own colours.
    class ThemeCard : Control
    {
        public readonly Theme Theme;
        bool over, ticked;
        Scene scene;
        double now = -1; // the moment to show; below 0 it stands still

        public ThemeCard(Theme theme)
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Theme = theme;
            Text = theme.Name;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.RadioButton;
        }

        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Space) OnClick(e); base.OnKeyDown(e); }

        // Asks for the next picture when the card is one that moves: the one that is pointed at, and the chosen one.
        public void Advance(double time) { if (over || ClaudeMeter.Theme.Now == Theme) { now = time; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Iron.Metal);
            Painter.Smooth(g);
            bool chosen = ClaudeMeter.Theme.Now == Theme;
            if (chosen || over || Focused)
                using (var ring = Forge.Outline(new RectangleF(1, 1, Width - 3, Height - 3), 10 * Iron.Scale))
                using (var pen = new Pen(chosen ? Painter.Good : Painter.Brass, 2 * Iron.Scale)) g.DrawPath(pen, ring);
            if (scene == null || chosen != ticked)
            {
                if (scene != null) scene.Dispose();
                ticked = chosen;
                Theme.Wear(delegate { scene = Painter.BuildCard(Width, Height, Iron.Scale, chosen); });
            }
            g.DrawImage(scene.Paint(now).Face, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && scene != null) scene.Dispose();
            base.Dispose(disposing);
        }
    }

    class ThemeForm : IronForm
    {
        readonly Action<Theme> pick;
        readonly List<IronButton> tabs = new List<IronButton>();
        readonly List<ThemeCard> cards = new List<ThemeCard>();
        readonly List<string> sets = new List<string>();
        readonly System.Windows.Forms.Timer moving = new System.Windows.Forms.Timer { Interval = 31 };
        readonly Stopwatch clock = Stopwatch.StartNew();

        public ThemeForm(Settings settings, Action<Theme> pick) : base("Themes", 722, 526)
        {
            this.pick = pick;
            foreach (Theme t in Theme.All) if (!sets.Contains(t.Set)) sets.Add(t.Set);
            for (int i = 0; i < sets.Count; i++)
            {
                string set = sets[i];
                float wide = (662f + 6) / sets.Count;
                IronButton tab = Put(new IronButton(set), 30 + i * wide, 72, wide - 6, 34);
                tab.Click += delegate { Open(set); };
                tabs.Add(tab);
            }
            CancelButton = AcceptButton = Put(new IronButton("Done") { DialogResult = DialogResult.OK }, 582, 470, 110, 36);
            var turn = Put(new IronCheck("Next theme every", settings.SwitchThemes), 34, 472, 186, 32);
            var hours = Put(new IronNumber(settings.SwitchHours) { Min = 1, Max = 48, Unit = "h" }, 224, 472, 146, 32);
            var move = Put(new IronCheck("Animate", settings.Animate), 398, 472, 150, 32);
            // Counts from now, so that the theme does not change the moment this is ticked.
            turn.CheckedChanged += delegate { settings.SwitchThemes = turn.Checked; settings.ThemeSince = DateTime.UtcNow.Ticks; };
            FormClosed += delegate { settings.SwitchHours = hours.Value; };
            move.CheckedChanged += delegate { settings.Animate = move.Checked; pick(Theme.Now); };
            Open(Theme.Now.Set);
            moving.Tick += delegate { if (settings.Animate) foreach (ThemeCard card in cards) card.Advance(4 + clock.Elapsed.TotalSeconds); };
            moving.Start();
            FormClosed += delegate { moving.Dispose(); };
        }

        // Shows one page of themes.
        void Open(string set)
        {
            foreach (ThemeCard old in cards) { Controls.Remove(old); old.Dispose(); }
            cards.Clear();
            for (int i = 0; i < sets.Count; i++) { tabs[i].Lit = sets[i] == set; tabs[i].Invalidate(); }
            foreach (Theme t in Theme.All.FindAll(t => t.Set == set))
            {
                int i = cards.Count;
                bool few = Theme.All.FindAll(q => q.Set == set).Count < 3; // a page with room to spare shows them larger
                var card = few ? Put(new ThemeCard(t), 30, 122 + i * 112, 662, 102) : Put(new ThemeCard(t), 30 + i % 2 * 334, 118 + i / 2 * 86, 328, 80);
                card.Click += delegate { pick(card.Theme); Dress(); };
                cards.Add(card);
                if (t == Theme.Now) ActiveControl = card;
            }
        }
    }

    // A bar to drag, from 0 to 100.
    class IronSlider : Control
    {
        int number;
        public event EventHandler Moved;

        public IronSlider(string name, int value)
        {
            SetStyle(ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            Text = AccessibleName = name;
            number = value;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Slider;
        }

        public int Value
        {
            get { return number; }
            set
            {
                value = Math.Max(0, Math.Min(100, value));
                if (value == number) return;
                number = value;
                Invalidate();
                if (Moved != null) Moved(this, EventArgs.Empty);
            }
        }

        float From { get { return 150 * Iron.Scale; } }
        float To { get { return Width - 74 * Iron.Scale; } }

        // Stops at every 5 percent.
        void Follow(int x) { Value = (int)Math.Round((x - From) / (To - From) * 20) * 5; }

        protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.Button == MouseButtons.Left) Follow(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Follow(e.X); base.OnMouseMove(e); }
        protected override void OnMouseWheel(MouseEventArgs e) { Value += Math.Sign(e.Delta) * 5; }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value += 5;
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value -= 5;
            if (e.KeyCode == Keys.Home) Value = 0;
            if (e.KeyCode == Keys.End) Value = 100;
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            float s = Iron.Scale, mid = Height / 2f, at = From + (To - From) * number / 100f;
            g.Clear(Iron.Metal);
            Painter.Smooth(g);
            using (var f = Fonts.Make(Fonts.Gothic, 14 * s)) Painter.Write(g, Text, f, Painter.Parchment, 0, mid, false);
            Iron.Frame(g, new RectangleF(From - 4 * s, mid - 5 * s, To - From + 8 * s, 10 * s), Iron.Glass, Painter.Brass, 3 * s);
            if (number > 0) using (var b = new SolidBrush(Painter.Good)) g.FillRectangle(b, From, mid - 2 * s, at - From, 4 * s);
            if (Focused) using (var b = new SolidBrush(Color.FromArgb(70, Painter.Good))) g.FillEllipse(b, at - 14 * s, mid - 14 * s, 28 * s, 28 * s);
            Painter.Rivet(g, at, mid, 9 * s);
            using (var f = Fonts.Make(Fonts.Machine, 18 * s)) Painter.Write(g, number + "%", f, Painter.Good, Width - 30 * s, mid, true);
        }
    }

    // The meter in front of something light and something dark, to judge the transparency by.
    class ClearPreview : Control
    {
        public Bitmap Meter;
        public byte Alpha = 255;

        public ClearPreview() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var sky = new LinearGradientBrush(new Rectangle(-1, -1, Width + 2, Height + 2), Color.FromArgb(236, 242, 250), Color.FromArgb(18, 44, 92), 0f)) g.FillRectangle(sky, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(90, 40, 120, 200))) g.FillEllipse(b, Width * 0.12f, -Height * 0.3f, Width * 0.5f, Height * 1.8f);
            if (Meter != null)
                using (var look = new ImageAttributes())
                {
                    look.SetColorMatrix(new ColorMatrix { Matrix33 = Alpha / 255f });
                    int x = Math.Max(Iron.Px(12), (Width - Meter.Width) / 2);
                    g.DrawImage(Meter, new Rectangle(x, (Height - Meter.Height) / 2, Meter.Width, Meter.Height), 0, 0, Meter.Width, Meter.Height, GraphicsUnit.Pixel, look);
                }
            using (var pen = new Pen(Painter.Brass, 2 * Iron.Scale)) g.DrawRectangle(pen, 1, 1, Width - 2, Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Meter != null) Meter.Dispose();
            base.Dispose(disposing);
        }
    }

    class TransparencyForm : IronForm
    {
        readonly Settings settings;
        readonly View view;
        readonly ClearPreview preview = new ClearPreview();
        int shown;

        public static byte Whole(int clear) { return (byte)Math.Max(26, 255 - 255 * clear / 100); }

        // changed: redraws the meter itself, which follows the sliders at once.
        public TransparencyForm(Settings settings, View view, Action changed) : base("Transparency", 600, 400)
        {
            this.settings = settings;
            this.view = view;
            shown = settings.InTray ? 2 : settings.Compact ? 1 : 0;
            var sliders = new[]
            {
                Put(new IronSlider("Full bar", settings.ClearBar), 34, 76, 532, 36),
                Put(new IronSlider("Small bar", settings.ClearSmall), 34, 116, 532, 36),
                Put(new IronSlider("Taskbar plate", settings.ClearStrip), 34, 156, 532, 36)
            };
            var solid = Put(new IronCheck("Keep the numbers solid", settings.SolidText), 34, 200, 400, 30);
            Put(preview, 34, 242, 532, 90);
            for (int i = 0; i < sliders.Length; i++)
            {
                int which = i;
                EventHandler show = delegate
                {
                    settings.ClearBar = sliders[0].Value;
                    settings.ClearSmall = sliders[1].Value;
                    settings.ClearStrip = sliders[2].Value;
                    shown = which;
                    Draw();
                    changed();
                };
                sliders[i].Moved += show;
                sliders[i].GotFocus += delegate { if (shown != which) { shown = which; Draw(); } };
            }
            solid.CheckedChanged += delegate { settings.SolidText = solid.Checked; Draw(); changed(); };
            CancelButton = AcceptButton = Put(new IronButton("Done") { DialogResult = DialogResult.OK }, 456, 346, 110, 36);
            ActiveControl = sliders[shown];
            Draw();
        }

        void Draw()
        {
            int clear = shown == 0 ? settings.ClearBar : shown == 1 ? settings.ClearSmall : settings.ClearStrip;
            view.Clear = settings.SolidText ? clear / 100f : 0;
            view.Compact = shown == 1;
            Rectangle a, b;
            Bitmap old = preview.Meter;
            preview.Meter = shown == 2 ? Painter.DrawStrip(view, Iron.Scale, Iron.Px(44)) : Painter.Draw(view, Iron.Scale, out a, out b);
            preview.Alpha = settings.SolidText ? (byte)255 : Whole(clear);
            if (old != null) old.Dispose();
            preview.Invalidate();
        }
    }

    class MeterForm : Form
    {
        const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

        readonly Settings settings = Settings.Load();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer stripTimer = new System.Windows.Forms.Timer();
        readonly Notice notice = new Notice(), details = new Notice(), warning = new Notice();
        State state = State.Loading;
        Report report;
        string detail = "";
        DateTime readAt = DateTime.MinValue, triedAt = DateTime.MinValue;
        bool busy, again, quitting, updating;
        Updater.Release update;
        DateTime updateCheckedAt = DateTime.MinValue;
        Rectangle seal, close;
        Point downAt, formAt;
        bool down, dragged;
        float scale = 1;
        readonly System.Windows.Forms.Timer turn = new System.Windows.Forms.Timer(), fadeIn = new System.Windows.Forms.Timer();
        List<Project> projects = new List<Project>(); // the ones to show
        int projectAt;
        float fade = 1;
        bool readingProjects;
        Scene scene; // what is on the screen now
        readonly System.Windows.Forms.Timer moving = new System.Windows.Forms.Timer { Interval = 40 };
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Flow flow = new Flow();
        readonly Pane pane = new Pane();
        double lastFrame, lastLook;
        Point corner; // the upper right corner of the meter
        bool melted;
        bool covered, locked;
        readonly ChatWatch chats = new ChatWatch(); // used only while reading projects

        public MeterForm()
        {
            Text = Host.On ? "Meter" : "Claude Meter";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = settings.OnTop;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = Math.Max(1, g.DpiX / 96f);
            Iron.Scale = scale;
            Theme.Now = Theme.Named(settings.Theme);
            IronMenu.Dress(menu);

            menu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e) { FillMenu(); e.Cancel = false; };
            menu.Items.Add("...");
            tray.ContextMenuStrip = menu;
            tray.Text = "Claude Meter";
            tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) SetInTray(!settings.InTray);
            };
            timer.Interval = 20000;
            timer.Tick += delegate { Tick(); };
            stripTimer.Interval = 500;
            stripTimer.Tick += delegate { KeepStrip(); };
            turn.Tick += delegate { projectAt = (projectAt + 1) % Math.Max(1, projects.Count); fade = 0; fadeIn.Start(); };
            fadeIn.Interval = 40;
            fadeIn.Tick += delegate
            {
                fade = Math.Min(1, fade + 0.2f);
                if (fade >= 1) fadeIn.Stop();
                DrawMeter();
            };
            moving.Tick += delegate { NextFrame(); };
            SystemEvents.SessionSwitch += Locked;
            SystemEvents.PowerModeChanged += Woke;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= 0x80000 /* layered */ | 0x80 /* tool window */ | 0x8000000 /* a click on it leaves the keyboard where it is */;
                return p;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Host.On && !settings.Inside)
            {
                settings.Inside = true; // the first time inside Hey Claude it wears purple, everything else stays as it was
                Theme.Now = Theme.Named(settings.Theme = "Hey Claude");
                settings.ThemeSince = DateTime.UtcNow.Ticks;
                settings.Save();
            }
            Redraw();
            tray.Visible = !Host.On;
            timer.Start();
            stripTimer.Enabled = settings.InTray && !Out;
            if (Host.On) { Host.Listen(this, Obey); TellHost(); }
            BeginRead();
            ReadProjects();
            if (settings.CheckUpdates && !Host.On) CheckForUpdate(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!quitting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; HideBar(); return; }
            tray.Visible = false;
            settings.Save();
            base.OnFormClosing(e);
        }

        // ---- inside Hey Claude ----
        bool Out { get { return Host.On && settings.Hidden; } } // nothing on the screen, only numbers

        void TellHost()
        {
            Host.Tell("look", new { show = settings.Hidden ? "none" : settings.InTray ? "strip" : settings.Compact ? "small" : "bar", theme = settings.Theme, used = settings.ShowUsed, animate = settings.Animate });
        }

        void Obey(string line)
        {
            if (line == null) { quitting = true; Close(); return; }
            string[] a = line.Trim().Split(new[] { ' ' }, 2);
            string more = a.Length > 1 ? a[1] : "";
            switch (a[0])
            {
                case "show":
                    settings.Hidden = more == "none";
                    if (more != "none") settings.Compact = more == "small";
                    SetInTray(more == "strip" || (more == "none" && settings.InTray));
                    break;
                case "level":
                    float v;
                    if (float.TryParse(more, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) Mover.Level = Math.Max(0, Math.Min(1, v));
                    break;
                case "used": settings.ShowUsed = more == "on"; settings.Save(); Redraw(); break;
                case "animate": settings.Animate = more == "on"; settings.Save(); Redraw(); break;
                case "theme": PickTheme(Theme.Named(more)); break;
                case "refresh": BeginRead(); break;
                case "quiet": quiet = more == "on"; return;
                case "say": Host.Say("spoke", Host.Speak(more) ? "yes" : "no"); return;
                case "open": OpenWindow(more); break;
                case "quit": quitting = true; Close(); return;
            }
            TellHost();
        }

        // Hey Claude's page has a row for each of these. Only one is open at a time.
        void OpenWindow(string which)
        {
            foreach (Form f in Application.OpenForms) if (f is IronForm) { Native.Front(f.Handle); return; }
            IntPtr from = Native.GetForegroundWindow(); // the window you came from gets the keyboard back afterwards
            switch (which)
            {
                case "themes": using (var f = new ThemeForm(settings, PickTheme)) f.ShowDialog(); break;
                case "clear": using (var f = new TransparencyForm(settings, CurrentView(), DrawMeter)) f.ShowDialog(); break;
                case "alerts": using (var f = new AlertForm(settings, TestAlert)) f.ShowDialog(); if (report != null) CheckAlerts(); break;
                case "projects": using (var f = new ProjectForm(settings, Project.Dir, projects.FindAll(p => p.State != null).Count)) f.ShowDialog(); ReadProjects(); break;
                case "setup": OpenSetup(); break;
                default: return;
            }
            if (from != IntPtr.Zero && from != Handle) Native.Front(from);
            settings.Save();
            Redraw();
        }

        void ShowBar() { SetInTray(false); }
        void HideBar() { SetInTray(true); }

        void SetInTray(bool on)
        {
            settings.InTray = on;
            settings.Save();
            details.Hide();
            stripTimer.Enabled = on && !Out;
            TopMost = on || settings.OnTop;
            Redraw();
            if (!on && !Visible && !Out) { Show(); Redraw(); }
            TellHost();
            if (IsOld(1)) BeginRead();
        }

        // Where the plate goes on the taskbar. Empty when there is no room for it: the taskbar is hidden,
        // stands upright, or something fills the screen. The icon near the clock is always there.
        Rectangle StripArea()
        {
            Rectangle bar, clock;
            if (!Native.Taskbar(out bar, out clock)) return Rectangle.Empty;
            Rectangle screen = Screen.PrimaryScreen.Bounds;
            if (bar.Width < bar.Height || bar.Top > screen.Bottom - 10 || bar.Bottom < screen.Top + 10) return Rectangle.Empty;
            if (Native.FullScreenApp(screen)) return Rectangle.Empty;
            int height = Math.Min(bar.Height - Iron.Px(4), Iron.Px(44));
            return new Rectangle(bar.Left, bar.Top + (bar.Height - height) / 2, clock.Left - Iron.Px(6) - bar.Left, height);
        }

        void DrawStrip()
        {
            Rectangle area = StripArea();
            if (area.IsEmpty) { details.Hide(); if (Visible) Hide(); return; }
            Show(Painter.BuildStrip(flow.At(CurrentView(), Now, !settings.Animate), area.Height));
            seal = close = Rectangle.Empty;
            if (!down)
            {
                int x = area.Right - scene.Size.Width - Math.Max(0, settings.StripFromRight);
                Stand(new Point(Math.Max(area.Left, x), area.Top));
            }
            if (!Visible) Show();
            PaintScene();
            if (!menu.Visible) Native.ToTop(Handle);
        }

        // The taskbar comes forward whenever it is used, so the plate has to follow it.
        void KeepStrip()
        {
            if (!settings.InTray || down || Out) return;
            Rectangle area = StripArea();
            if (area.IsEmpty == Visible || (Visible && (area.Top != Top || area.Height != Height))) DrawStrip();
            else if (Visible && !menu.Visible) Native.ToTop(Handle);
            if (details.Visible && !Bounds.Contains(Cursor.Position)) details.Hide();
        }

        void ShowDetails()
        {
            if (!settings.InTray || report == null || details.Visible || menu.Visible) return;
            var lines = new List<string>();
            foreach (Limit l in report.Limits)
                if (!l.Expired(DateTime.UtcNow))
                    lines.Add(l.Name + ": " + Painter.Percent(l, settings.ShowUsed) + (settings.ShowUsed ? " used" : " left")
                        + (l.ResetsAt.HasValue ? ", resets in " + Painter.Countdown(l.ResetsAt.Value, DateTime.UtcNow) : ""));
            for (int i = 0; i < projects.Count && i < 8; i++)
                lines.Add(Painter.Short(projects[i].Name, 28) + ": " + projects[i].Phrase);
            int minutes = (int)(DateTime.UtcNow - readAt).TotalMinutes;
            lines.Add(minutes < 1 ? "Updated just now" : "Updated " + minutes + " min ago");
            details.Say("Claude usage", lines.ToArray(), 0, Bounds);
            if (IsOld(1)) BeginRead();
        }

        void Locked(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
            if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false;
        }

        void Woke(object sender, PowerModeChangedEventArgs e)
        {
            // Give the network a moment to come back.
            if (e.Mode == PowerModes.Resume) triedAt = DateTime.UtcNow.AddSeconds(15).AddMinutes(-settings.RefreshMinutes);
        }

        bool IsOld(int minutes) { return DateTime.UtcNow - triedAt > TimeSpan.FromMinutes(minutes); }

        bool quiet, held; // quiet: nothing over a full-screen program. held: a warning waits for its end

        void Tick()
        {
            var now = DateTime.UtcNow;
            if (held && report != null && !Native.FullScreenApp(Screen.PrimaryScreen.Bounds)) CheckAlerts();
            // Ask less often while Claude Code can't answer: its usage service limits how often it may be asked.
            int wait = state == State.Failed || state == State.NoPlanData ? Math.Max(5, settings.RefreshMinutes) : settings.RefreshMinutes;
            bool due = now - triedAt >= TimeSpan.FromMinutes(wait);
            if (report != null && now - triedAt >= TimeSpan.FromMinutes(1))
                foreach (Limit l in report.Limits)
                    if (l.Expired(now) && l.ResetsAt.Value > triedAt) due = true;
            if (due) BeginRead();
            if (settings.CheckUpdates && !Host.On && now - updateCheckedAt > TimeSpan.FromHours(12)) CheckForUpdate(false);
            ReadProjects();
            SwitchTheme();
            Redraw();
        }

        void ReadProjects()
        {
            if (readingProjects) return;
            readingProjects = true;
            bool track = settings.TrackChats;
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Project> all = null;
                try
                {
                    Project.Collect(Project.Inbox, Project.Dir, false);
                    Project.ClearFinished(Project.Dir, DateTime.UtcNow);
                    all = Project.Load(Project.Dir);
                    if (track) all.AddRange(chats.Read(Settings.Dir, DateTime.UtcNow));
                }
                catch (Exception) { }
                try { BeginInvoke((Action)delegate { readingProjects = false; if (all != null) ShowProjects(all); }); }
                catch (InvalidOperationException) { } // closed meanwhile
            });
        }

        void ShowProjects(List<Project> all)
        {
            string current = projects.Count == 0 ? null : projects[projectAt % projects.Count].Name;
            projects = all.FindAll(p => p.State != null || !settings.HiddenProjects.Contains(p.Name));
            projectAt = Math.Max(0, projects.FindIndex(p => p.Name == current));
            if (turn.Interval != settings.RotateSeconds * 1000) turn.Interval = settings.RotateSeconds * 1000;
            if (turn.Enabled != projects.Count > 1) turn.Enabled = projects.Count > 1;
            Redraw();
        }

        void BeginRead()
        {
            if (busy) { again = true; return; }
            busy = true;
            again = false;
            triedAt = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Report r = null;
                string d = "";
                State s;
                try { s = UsageReader.Read(Settings.Dir, out r, out d); }
                catch (Exception e) { s = State.Failed; d = e.Message; }
                try { BeginInvoke((Action)delegate { EndRead(s, r, d); }); }
                catch (InvalidOperationException) { } // closed meanwhile
            });
        }

        void EndRead(State s, Report r, string d)
        {
            busy = false;
            if (again) BeginRead();
            state = s;
            detail = d;
            if (s == State.Ready) { report = r; readAt = DateTime.UtcNow; CheckAlerts(); }
            // Old numbers may belong to an account that is no longer signed in.
            else if (s == State.SignedOut || s == State.NotInstalled) report = null;
            Host.Say("usage", Host.Usage(state, detail, report, readAt));
            Redraw();
        }

        void CheckAlerts()
        {
            var now = DateTime.UtcNow;
            bool changed = false, fire = false;
            foreach (Limit l in report.Limits)
                foreach (Alert a in settings.Alerts)
                {
                    bool was = a.Fired;
                    if (a.Check(l, now)) fire = changed = true; // several points passed at once make one alert
                    if (a.Fired != was) changed = true;
                }
            if (changed) settings.Save();
            if ((fire || held) && Host.On && quiet && Native.FullScreenApp(Screen.PrimaryScreen.Bounds)) { held = true; return; }
            fire |= held;
            if (!fire && !warning.Visible) return;
            held = false;
            var low = Alert.Lines(settings.Alerts, report.Limits, now);
            if (low.Count == 0) warning.Hide(); // there is enough again
            else Warn("Claude usage is running low", low);
            if (fire && settings.AlertSound) System.Media.SystemSounds.Exclamation.Play();
            if (fire && low.Count > 0) Host.Say("low", new { lines = low.FindAll(x => x != "Click to close."), full = Native.FullScreenApp(Screen.PrimaryScreen.Bounds) });
        }

        // Stays until it is clicked, so that it can't be missed by looking away or be covered by another notice.
        void Warn(string title, List<string> lines)
        {
            lines.Add("Click to close.");
            notice.Hide();
            warning.Say(title, lines.ToArray(), 0, Beside());
        }

        void Notify(string title, string text) { notice.Say(title, new[] { text }, 10, warning.Visible ? Rectangle.Empty : Beside(), warning.Visible ? warning.Tall : 0); }

        // Notices come up in the corner by the clock. When the bar lies there, they go above it instead of over its numbers.
        Rectangle Beside()
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            var corner = new Rectangle(area.Right - Iron.Px(400), area.Bottom - Iron.Px(190), Iron.Px(400), Iron.Px(190));
            return Visible && !settings.InTray && Bounds.IntersectsWith(corner) ? Bounds : Rectangle.Empty;
        }

        void CheckForUpdate(bool asked)
        {
            updateCheckedAt = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Updater.Release r = null;
                bool failed = false;
                try { r = Updater.Latest(); } catch (Exception) { failed = true; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        bool known = update != null;
                        bool newer = r != null && Updater.IsNewer(r.Version, Updater.Current);
                        if (r != null) update = newer && r.Url != null ? r : null;
                        if (update != null && (asked || !known))
                            Notify("Claude Meter " + update.Version + " is ready", "Right-click Claude Meter and choose Update.");
                        else if (asked && newer) Notify("Claude Meter " + r.Version + " is almost ready", "GitHub is still preparing the download. Try again in a minute.");
                        else if (asked && failed) Notify("Couldn't check for updates", "No public release was reachable on GitHub.");
                        else if (asked) Notify("Claude Meter is up to date", "You have version " + Updater.Current.ToString(3) + ".");
                    });
                }
                catch (InvalidOperationException) { } // closed meanwhile
            });
        }

        void InstallUpdate()
        {
            if (updating) return;
            updating = true;
            Updater.Release r = update;
            Notify("Updating Claude Meter", "It will restart by itself.");
            ThreadPool.QueueUserWorkItem(delegate
            {
                string problem = null;
                try { Updater.Install(r); } catch (Exception e) { problem = e.Message; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        updating = false;
                        if (problem != null) { Notify("The update did not install", problem); return; }
                        settings.Save();
                        Process.Start(Application.ExecutablePath, "--updated");
                        quitting = true;
                        Close();
                    });
                }
                catch (InvalidOperationException) { }
            });
        }

        void Redraw()
        {
            if (!IsHandleCreated) return;
            UpdateTray();
            DrawMeter();
        }

        void DrawMeter()
        {
            if (Out) { if (Visible) Hide(); return; }
            if (settings.InTray) { DrawStrip(); return; }
            Show(Painter.Build(flow.At(CurrentView(), Now, !settings.Animate), scale, out seal, out close));
            if (!down) Stand(Place(scene.Size));
            PaintScene();
        }

        void Stand(Point at) { Location = at; corner = new Point(at.X + scene.Size.Width, at.Y); }

        double Now { get { return clock.Elapsed.TotalSeconds; } }

        void Show(Scene next)
        {
            if (scene != null && scene.Theme != next.Theme && settings.Animate && Visible) flow.Leave(scene, Now); // one theme melts into the next
            if (scene != null) scene.Dispose();
            scene = next;
            if (moving.Enabled != settings.Animate) moving.Enabled = settings.Animate;
        }

        void PaintScene()
        {
            Sheet picture = flow.Paint(scene, settings.Animate ? Now : -1);
            bool melts = picture.W != scene.Size.Width; // the old theme was wider: the window is too, until it is gone
            if (!melts && !melted) corner = new Point(Location.X + scene.Size.Width, Location.Y);
            pane.Show(Handle, picture, new Point(corner.X - picture.W, corner.Y), Alpha());
            melted = melts;
        }

        // The next picture of the animation. It rests while nobody can see it, and while the meter is dragged.
        void NextFrame()
        {
            double now = Now;
            if (now - lastLook > 1) { lastLook = now; covered = Native.FullScreenApp(Screen.FromControl(this).Bounds); }
            Mover.Listen(now - lastFrame);
            lastFrame = now;
            int pause = scene == null ? 93 : flow.Busy ? 15 : Mover.Pause(scene, now);
            if (moving.Interval != pause) moving.Interval = pause;
            if (scene == null || !Visible || down || covered || locked) return;
            if (flow.Step(scene, now)) DrawMeter(); else PaintScene();
        }

        // Moves on to the next theme when it is time, but not while a window is open.
        void SwitchTheme()
        {
            if (!settings.SwitchThemes || menu.Visible) return;
            foreach (Form f in Application.OpenForms) if (f is IronForm) return;
            if (!ThemeIsDue(settings, DateTime.UtcNow)) return;
            PickTheme(Theme.All[(Theme.All.IndexOf(Theme.Now) + 1) % Theme.All.Count]);
        }

        public static bool ThemeIsDue(Settings settings, DateTime now)
        {
            long age = now.Ticks - settings.ThemeSince;
            return age < 0 || age >= TimeSpan.FromHours(settings.SwitchHours).Ticks; // below 0: the clock was set back
        }

        int ClearNow { get { return settings.InTray ? settings.ClearStrip : settings.Compact ? settings.ClearSmall : settings.ClearBar; } }

        // The whole meter fades when the numbers may fade too, but never so far that it can't be found again.
        byte Alpha() { return settings.SolidText ? (byte)255 : TransparencyForm.Whole(ClearNow); }

        View CurrentView()
        {
            return new View { Clear = settings.SolidText ? ClearNow / 100f : 0, State = state, Report = report, Stale = IsStale(), ShowUsed = settings.ShowUsed, Compact = settings.Compact,
                Projects = projects, ProjectAt = projectAt, Fade = fade };
        }

        // Keeps the bar's bottom-right corner where it was put, and the bar on a screen.
        Point Place(Size size)
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int right = area.Right - 12, bottom = area.Bottom - 12;
            if (settings.X != int.MinValue)
            {
                right = settings.X;
                bottom = settings.Y;
                area = Screen.FromPoint(new Point(right - size.Width / 2, bottom - size.Height / 2)).Bounds;
            }
            int x = Math.Max(area.Left, Math.Min(right - size.Width, area.Right - size.Width));
            int y = Math.Max(area.Top, Math.Min(bottom - size.Height, area.Bottom - size.Height));
            return new Point(x, y);
        }

        bool IsStale() { return DateTime.UtcNow - readAt > TimeSpan.FromMinutes(Math.Max(15, settings.RefreshMinutes * 3)); }

        void UpdateTray()
        {
            Limit week = Weekly();
            double left = week == null ? -1 : 1 - week.Used / 100;
            var lines = new List<string>();
            if (report != null)
                foreach (Limit l in report.Limits)
                    if ((l.Kind == "session" || l.Kind == "weekly_all") && !l.Expired(DateTime.UtcNow))
                        lines.Add(l.Name + " " + Painter.Percent(l, settings.ShowUsed) + (settings.ShowUsed ? " used" : " left")
                            + (l.ResetsAt.HasValue ? ", " + Painter.Countdown(l.ResetsAt.Value, DateTime.UtcNow) : ""));
            string text = lines.Count == 0 ? "Claude Meter" : string.Join("\n", lines.ToArray());
            tray.Text = text.Length > 63 ? text.Substring(0, 63) : text; // Windows allows no more
            int size = SystemInformation.SmallIconSize.Width;
            using (var bmp = Painter.IconImage(size, left))
            {
                IntPtr handle = bmp.GetHicon();
                Icon old = tray.Icon;
                using (var temp = Icon.FromHandle(handle)) tray.Icon = (Icon)temp.Clone();
                Native.DestroyIcon(handle);
                if (old != null) old.Dispose();
            }
        }

        Limit Weekly()
        {
            if (report != null)
                foreach (Limit l in report.Limits)
                    if (l.Kind == "weekly_all" && !l.Expired(DateTime.UtcNow)) return l;
            return null;
        }

        void FillMenu()
        {
            menu.Items.Clear();
            menu.BackColor = Iron.Metal;
            if (report != null)
            {
                foreach (Limit l in report.Limits)
                {
                    string t = l.Name + ": " + Painter.Percent(l, settings.ShowUsed) + (settings.ShowUsed ? " used" : " left");
                    if (l.ResetsAt.HasValue) t += ", resets " + l.ResetsAt.Value.ToLocalTime().ToString("ddd d MMM, h:mm tt");
                    Readout(t);
                }
                Readout("Updated " + readAt.ToLocalTime().ToString("h:mm tt"));
            }
            if (state == State.Failed && detail.Length > 0) Readout(detail);
            if (state == State.NoPlanData)
                {
                Readout("Claude sent no plan limits.");
                Readout("Check your internet, and that this account has a paid plan.");
            }
            if (menu.Items.Count > 0) menu.Items.Add(new ToolStripSeparator());

            if (update != null) Add("Update to " + update.Version, false, delegate { InstallUpdate(); });
            if (Host.On) Add("Open Hey Claude", false, delegate { Host.Say("open", "home"); });
            Add(settings.InTray ? "Open the full bar" : Host.On ? "Shrink to the taskbar" : "Shrink to tray", false, delegate { SetInTray(!settings.InTray); });
            Add("Refresh now", false, delegate { BeginRead(); });
            var every = new ToolStripMenuItem("Refresh by itself");
            var choices = (ToolStripDropDownMenu)every.DropDown;
            IronMenu.Dress(choices);
            foreach (int n in new[] { 1, 2, 5, 15 })
            {
                int minutes = n;
                var choice = new ToolStripMenuItem("Every " + (n == 1 ? "minute" : n + " minutes")) { Checked = settings.RefreshMinutes == n };
                choice.Click += delegate { settings.RefreshMinutes = minutes; settings.Save(); if (IsOld(minutes)) BeginRead(); };
                every.DropDownItems.Add(choice);
            }
            IronMenu.Arrange(choices);
            menu.Items.Add(every);
            Add("Open Claude usage page", false, delegate { Process.Start("https://claude.ai/settings/usage"); });
            menu.Items.Add(new ToolStripSeparator());
            Add("Themes...", false, delegate { using (var f = new ThemeForm(settings, PickTheme)) f.ShowDialog(); });
            Add("Animate the theme", settings.Animate, delegate { settings.Animate = !settings.Animate; });
            Add("Transparency...", false, delegate { using (var f = new TransparencyForm(settings, CurrentView(), DrawMeter)) f.ShowDialog(); });
            Add("Show percent used instead of left", settings.ShowUsed, delegate { settings.ShowUsed = !settings.ShowUsed; });
            Add("Small size", settings.Compact, delegate { settings.Compact = !settings.Compact; });
            Add("Keep on top of other windows", settings.OnTop, delegate { settings.OnTop = !settings.OnTop; TopMost = settings.InTray || settings.OnTop; });
            if (!Host.On) Add("Start with Windows", StartsWithWindows(), delegate { SetStartWithWindows(!StartsWithWindows()); });
            menu.Items.Add(new ToolStripSeparator());
            Add("Projects and chats...", false, delegate
            {
                using (var f = new ProjectForm(settings, Project.Dir, projects.FindAll(p => p.State != null).Count)) f.ShowDialog();
                ReadProjects();
            });
            Add("Alerts...", false, delegate { using (var f = new AlertForm(settings, TestAlert)) f.ShowDialog(); if (report != null) CheckAlerts(); });
            Add("Set up or change account...", false, delegate { OpenSetup(); });
            menu.Items.Add(new ToolStripSeparator());
            if (Host.On) { Add("Hide the meter", false, delegate { settings.Hidden = true; SetInTray(settings.InTray); }); IronMenu.Arrange(menu); return; }
            Add("Check for updates (" + Updater.Current.ToString(3) + ")", false, delegate { CheckForUpdate(true); });
            Add("Look for updates by itself", settings.CheckUpdates, delegate { settings.CheckUpdates = !settings.CheckUpdates; });
            menu.Items.Add(new ToolStripSeparator());
            Add("Quit", false, delegate { quitting = true; Close(); });
            IronMenu.Arrange(menu);
        }

        void Readout(string text) { menu.Items.Add(new ToolStripMenuItem(text) { Enabled = false, Tag = "readout" }); }

        void Add(string text, bool ticked, Action action)
        {
            var item = new ToolStripMenuItem(text) { Checked = ticked };
            item.Click += delegate
            {
                action();
                if (quitting) return;
                settings.Save();
                Redraw();
            };
            menu.Items.Add(item);
        }

        void PickTheme(Theme t)
        {
            Theme.Now = t;
            settings.Theme = t.Name;
            settings.ThemeSince = DateTime.UtcNow.Ticks;
            settings.Save();
            notice.Hide();
            Redraw();
            TellHost();
        }

        void TestAlert()
        {
            Warn("Test alert", new List<string> { "This is how a Claude usage warning will look." });
            if (settings.AlertSound) System.Media.SystemSounds.Exclamation.Play();
        }

        void OpenSetup()
        {
            State s = UsageReader.FindClaude() == null ? State.NotInstalled : State.SignedOut;
            using (var f = new SetupForm(s)) f.ShowDialog();
            state = State.Loading;
            BeginRead();
        }

        static bool StartsWithWindows()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && string.Equals(k.GetValue("ClaudeMeter") as string, "\"" + Application.ExecutablePath + "\"", StringComparison.OrdinalIgnoreCase);
        }

        static void SetStartWithWindows(bool on)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue("ClaudeMeter", "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue("ClaudeMeter", false);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            down = true;
            dragged = false;
            downAt = Cursor.Position;
            formAt = Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = seal.Contains(e.Location) || close.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
            if (!down) { ShowDetails(); return; }
            Point c = Cursor.Position;
            if (!dragged && Math.Abs(c.X - downAt.X) + Math.Abs(c.Y - downAt.Y) < 5) return;
            dragged = true;
            if (!settings.InTray && OnTaskbar(c)) { if (!details.Visible) details.Say("Shrink to tray", new[] { "Let go here to shrink the bar." }, 0, new Rectangle(c.X, Screen.FromPoint(c).WorkingArea.Bottom, 1, 1)); }
            else details.Hide();
            Location = new Point(formAt.X + c.X - downAt.X, settings.InTray ? formAt.Y : formAt.Y + c.Y - downAt.Y);
        }

        // Over a taskbar on any screen, or at the very bottom where a hidden one waits.
        public static bool OnTaskbar(Point c)
        {
            Screen screen = Screen.FromPoint(c);
            return !screen.WorkingArea.Contains(c) || c.Y >= screen.Bounds.Bottom - 2;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { OpenMenu(); return; }
            if (!down) return;
            down = false;
            if (settings.InTray)
            {
                if (dragged)
                {
                    Rectangle area = StripArea();
                    if (!area.IsEmpty) settings.StripFromRight = Math.Max(0, Math.Min(area.Right - Right, area.Width - Width));
                    settings.Save();
                    Redraw();
                }
                else if (report == null && (state == State.NotInstalled || state == State.SignedOut)) OpenSetup();
                else ShowBar();
            }
            else if (dragged && OnTaskbar(Cursor.Position)) SetInTray(true); // the bar opens again where it was before
            else if (dragged)
            {
                settings.X = Right;
                settings.Y = Bottom;
                settings.Save();
                Redraw();
            }
            else if (close.Contains(e.Location)) HideBar();
            else if (seal.Contains(e.Location)) OpenMenu();
            else if (report == null)
            {
                if (state == State.NotInstalled || state == State.SignedOut) OpenSetup();
                else { state = State.Loading; BeginRead(); Redraw(); }
            }
            else
            {
                settings.Compact = !settings.Compact;
                settings.Save();
                Redraw();
            }
        }

        void OpenMenu()
        {
            details.Hide();
            Native.SetForegroundWindow(Handle); // so that a click elsewhere closes the menu
            menu.Show(Cursor.Position);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.PowerModeChanged -= Woke;
                SystemEvents.SessionSwitch -= Locked;
                moving.Dispose(); flow.Dispose(); pane.Dispose();
                if (scene != null) scene.Dispose();
                tray.Dispose(); timer.Dispose(); stripTimer.Dispose(); turn.Dispose(); fadeIn.Dispose(); menu.Dispose(); notice.Dispose(); details.Dispose(); warning.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] struct P { public int X, Y; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Blend { public byte Op, Flags, Alpha, Format; }

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint mine, uint its, bool on);
        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint ThreadOf(IntPtr h, IntPtr none);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

        public static void Front(IntPtr h)
        {
            IntPtr f = GetForegroundWindow();
            if (f == h) return;
            uint mine = GetCurrentThreadId(), its = f == IntPtr.Zero ? 0 : ThreadOf(f, IntPtr.Zero);
            bool tied = its != 0 && its != mine && AttachThreadInput(mine, its, true); // Windows only lets the program in front hand the keyboard on
            SetForegroundWindow(h);
            if (tied) AttachThreadInput(mine, its, false);
        }

        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref P pos, ref P size, IntPtr src, ref P from, int key, ref Blend b, int flags);

        [StructLayout(LayoutKind.Sequential)] struct R
        {
            public int Left, Top, Right, Bottom;
            public Rectangle Box { get { return Rectangle.FromLTRB(Left, Top, Right, Bottom); } }
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string name);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int process);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder text, int max);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, int flags);

        // Keeps the size and place, and doesn't take the keyboard.
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FileJob { public IntPtr Window; public int Do; public string From, To; public short Flags; public bool Stopped; public IntPtr Names; public string Title; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FileJob job);

        public static void Recycle(string file)
        {
            var job = new FileJob { Do = 3 /* delete */, From = file + "\0", Flags = 0x40 | 0x10 | 0x4 | 0x400 /* can be undone, and asks and shows nothing */ };
            SHFileOperation(ref job);
        }

        public static void ToTop(IntPtr h) { SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10); }

        // The main taskbar, and the part of it that holds the icons and the clock.
        public static bool Taskbar(out Rectangle bar, out Rectangle clock)
        {
            bar = clock = Rectangle.Empty;
            R r;
            IntPtr h = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            if (h == IntPtr.Zero || !IsWindowVisible(h) || !GetWindowRect(h, out r)) return false;
            bar = r.Box;
            IntPtr c = FindWindowEx(h, IntPtr.Zero, "TrayNotifyWnd", null);
            if (c != IntPtr.Zero && GetWindowRect(c, out r) && r.Right > r.Left && r.Left > bar.Left) clock = r.Box;
            else clock = new Rectangle(bar.Right - Iron.Px(240), bar.Top, Iron.Px(240), bar.Height);
            return true;
        }

        public static bool FullScreenApp(Rectangle screen)
        {
            IntPtr h = GetForegroundWindow();
            R r;
            int process;
            if (h == IntPtr.Zero || !GetWindowRect(h, out r)) return false;
            GetWindowThreadProcessId(h, out process);
            if (process == Process.GetCurrentProcess().Id) return false;
            var kind = new StringBuilder(64);
            GetClassName(h, kind, 64);
            string k = kind.ToString();
            // The desktop itself, and the Start menu and task view, also cover the screen.
            if (k == "Progman" || k == "WorkerW" || k == "Shell_TrayWnd" || k == "Windows.UI.Core.CoreWindow" || k == "XamlExplorerHostIslandWindow") return false;
            return r.Box.Contains(screen);
        }

        // Shows a picture with soft edges as the whole window.
        public static void Paint(IntPtr window, Bitmap bmp, Point at, byte alpha = 255)
        {
            IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen);
            IntPtr image = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(mem, image);
            try
            {
                var pos = new P { X = at.X, Y = at.Y };
                var size = new P { X = bmp.Width, Y = bmp.Height };
                var from = new P();
                var blend = new Blend { Alpha = alpha, Format = 1 };
                UpdateLayeredWindow(window, screen, ref pos, ref size, mem, ref from, 0, ref blend, 2);
            }
            finally
            {
                SelectObject(mem, old);
                DeleteObject(image);
                DeleteDC(mem);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--old") { Host.On = true; Host.Say("old", Host.Old()); return; }
            if (args.Length > 0 && args[0] == "--retire") { Host.On = true; Host.Say("old", Host.Retire()); return; }
            Host.On = args.Length > 0 && args[0] == "--host"; // started by Hey Claude, as a part of it
            using (var single = new Mutex(false, Host.On ? "HeyClaude.Meter" : "ClaudeMeter.SingleInstance"))
            {
                bool updated = Host.On || args.Length > 0 && args[0] == "--updated"; // the old version is still closing
                try { if (!single.WaitOne(updated ? 15000 : 0)) return; }
                catch (AbandonedMutexException) { }
                Updater.CleanUp();
                Native.SetProcessDPIAware();
                Directory.CreateDirectory(Settings.Dir);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MeterForm());
            }
        }
    }
}
