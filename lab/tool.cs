// The eyes and hands of the test, for real Windows.
//   tool.exe normal "<title>" x y w h     an ordinary window with a text box, to have something in front
//   tool.exe watch <samples file>         writes down every 40 ms where the windows are, and does what it is told: clicks, key presses, screenshots
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices; using System.Text; using System.Threading; using System.Windows.Forms;
static class Tool {
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
  [StructLayout(LayoutKind.Explicit, Size = 40)] struct INPUT {
    [FieldOffset(0)] public uint type; [FieldOffset(8)] public int dx; [FieldOffset(12)] public int dy; [FieldOffset(16)] public uint data; [FieldOffset(20)] public uint mflags; [FieldOffset(24)] public uint mtime; [FieldOffset(32)] public IntPtr mextra;
    [FieldOffset(8)] public ushort vk; [FieldOffset(10)] public ushort scan; [FieldOffset(12)] public uint kflags; [FieldOffset(16)] public uint ktime; [FieldOffset(24)] public IntPtr kextra; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct DEVMODE {
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public ushort Spec, Driver, Size, Extra; public uint Fields; public int PosX, PosY; public uint Orient, Fixed; public short Color, Duplex, YRes, TT, Collate;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form; public ushort LogPixels; public uint Bits, W, H, Flags, Freq, a, b, c, d, e, f, g, i; }
  [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplaySettingsW")] static extern bool EnumDisplaySettings(string dev, int n, ref DEVMODE m);
  [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsW")] static extern int ChangeDisplaySettings(ref DEVMODE m, uint f);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, EnumProc p, IntPtr l);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref PT p);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint f);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int n);
  [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int size);
  [DllImport("user32.dll")] static extern short VkKeyScanW(char c);
  [DllImport("user32.dll")] static extern uint MapVirtualKeyW(uint c, uint t);
  [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
  [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
  [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
  [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageText(IntPtr h, uint m, IntPtr w, StringBuilder l, uint f, uint ms, out IntPtr r);
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool SystemParametersInfo(uint a, uint b, out uint v, uint f);
  [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] static extern bool SetParameter(uint a, uint b, IntPtr v, uint f);
  [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
  [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int fx, int fy, uint how);
  static string Text(IntPtr h) { StringBuilder b = new StringBuilder(512); GetWindowText(h, b, 512); return b.ToString(); }
  static string Cls(IntPtr h) { StringBuilder b = new StringBuilder(256); GetClassName(h, b, 256); return b.ToString(); }
  static readonly Dictionary<string, string> procs = new Dictionary<string, string>();   // by number and birth: Windows gives the number of a program that has ended to a new one
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int rights, bool pass, uint pid); [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr p, out long born, out long ended, out long kernel, out long user); [DllImport("kernel32.dll", EntryPoint = "CloseHandle")] static extern bool LetGo(IntPtr h);
  static long Born(uint pid) { IntPtr h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return 0; long b, e, k, u; bool ok = GetProcessTimes(h, out b, out e, out k, out u); LetGo(h); return ok ? b : 0; }
  static string Proc(uint pid) { string n, id = pid + "/" + Born(pid); lock (procs) { if (procs.TryGetValue(id, out n)) return n; } try { n = Process.GetProcessById((int)pid).ProcessName; } catch { n = "?"; } lock (procs) procs[id] = n; return n; }

  [STAThread] static int Main(string[] a) {
    try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
    if (a.Length > 5 && a[0] == "normal") {
      Form f = new Form(); f.Text = a[1]; f.StartPosition = FormStartPosition.Manual; f.Bounds = new Rectangle(int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]), int.Parse(a[5])); f.BackColor = Color.White;
      TextBox t = new TextBox(); t.Multiline = true; t.Dock = DockStyle.Fill; t.Font = new Font("Segoe UI", 12); t.BorderStyle = BorderStyle.None; f.Controls.Add(t); int n = 0; Button b = new Button(); b.Text = "Pressed 0"; b.Dock = DockStyle.Top; b.Height = 40; b.Click += delegate { b.Text = "Pressed " + ++n; }; f.Controls.Add(b); if (a.Length > 6) f.WindowState = FormWindowState.Minimized; Application.Run(f); return 0; }
    if (a.Length > 1 && a[0] == "full") { Form f = new Form(); f.Text = a[1]; f.FormBorderStyle = FormBorderStyle.None; f.StartPosition = FormStartPosition.Manual; f.Bounds = Screen.PrimaryScreen.Bounds; f.BackColor = Color.Black; f.Shown += delegate { f.Activate(); }; Application.Run(f); return 0; }      // fills the whole screen, as a game or a film does
    if (a.Length > 1 && a[0] == "watch") return Watch(a[1]);
    return 2;
  }

  // ---- the watcher ----
  static readonly string[] names = { "app", "bar", "claude", "normal", "second" }; static volatile int pace = 40; static string normalTitle = "Normal window";
  static readonly IntPtr[] now = new IntPtr[5]; static volatile string latest = ""; static volatile bool stop;
  static string One(IntPtr h) {
    if (h == IntPtr.Zero) return "-"; RECT r; GetWindowRect(h, out r); int ex = GetWindowLong(h, -20), al = 255, cl = 0; uint k, f; byte v;
    if ((ex & 0x80000) != 0) al = GetLayeredWindowAttributes(h, out k, out v, out f) ? ((f & 2) != 0 ? v : 255) : -1;      // -1: a layered window that draws itself, like the bar
    try { DwmGetWindowAttribute(h, 14, out cl, 4); } catch { }
    return (IsWindowVisible(h) ? 1 : 0) + "," + (IsIconic(h) ? 1 : 0) + "," + r.L + "," + r.T + "," + (r.R - r.L) + "," + (r.B - r.T) + "," + al + "," + cl + "," + ((ex & 0x20) != 0 ? 1 : 0) + "," + ((ex & 8) != 0 ? 1 : 0);
  }
  static volatile int torn;
  // Which window of the program in front the keys really go to: a window can be in front without having the keyboard, or be stuck in a menu
  [StructLayout(LayoutKind.Sequential)] struct GUIINFO { public int Size; public uint Flags; public IntPtr Active, Focus, Capture, Menu, Move, Caret; public RECT R; }
  [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GUIINFO i);
  static string Name(IntPtr h) { if (h == IntPtr.Zero) return "nothing"; int i = Array.IndexOf(now, GetAncestor(h, 2)); return i >= 0 ? names[i] : Cls(h); }
  static string Keyboard() { GUIINFO g = new GUIINFO(); g.Size = Marshal.SizeOf(typeof(GUIINFO)); if (!GetGUIThreadInfo(0, ref g)) return "?"; return Name(g.Active) + "," + Name(g.Focus) + ((g.Flags & 0x1C) != 0 ? ",MENU" : ""); }
  static string Look() { for (int i = 0; ; i++) { string order, l = LookOnce(out order); if (i > 6 || Order() == order) return l; torn++; } }
  static string Order() { StringBuilder o = new StringBuilder(); EnumWindows(delegate(IntPtr h, IntPtr l) { int i = Array.IndexOf(now, h); if (i >= 0 && IsWindowVisible(h) && !IsIconic(h)) o.Append(i); return true; }, IntPtr.Zero); return o.ToString(); }
  static string LookOnce(out string quick) {
    IntPtr[] seen = new IntPtr[5]; long[] area = new long[5]; IntPtr task = IntPtr.Zero; List<IntPtr> order = new List<IntPtr>(); IntPtr fg = GetForegroundWindow();
    EnumWindows(delegate(IntPtr h, IntPtr l) {
      string t = Text(h); if (t.Length == 0) { if (task == IntPtr.Zero && Cls(h) == "Shell_TrayWnd") { task = h; order.Add(h); } return true; } int i = -1; uint pid;
      if (t == "Hey Claude bar") i = 1; else if (t == normalTitle) i = 3; else if (t == "Second window") i = 4;
      else if (Cls(h) == "Chrome_WidgetWin_1") { GetWindowThreadProcessId(h, out pid); string p = Proc(pid).ToLowerInvariant(); if (p == "hey claude" && t == "Hey Claude") i = 0; else if (p == "claude" && (t == "Claude" || t.EndsWith("Claude"))) i = 2; }
      if (i < 0) return true; RECT r; GetWindowRect(h, out r); long sz = (long)(r.R - r.L) * (r.B - r.T) + (IsWindowVisible(h) ? 1L << 40 : 0) + 1; if (sz > area[i]) { area[i] = sz; seen[i] = h; } order.Add(h); return true;
    }, IntPtr.Zero);
    StringBuilder s = new StringBuilder(); s.Append((DateTime.UtcNow.Ticks - 621355968000000000L) / 10000).Append('|'); string who = fg == IntPtr.Zero ? "none" : "";
    for (int i = 0; i < 5; i++) { now[i] = seen[i]; if (fg != IntPtr.Zero && fg == seen[i]) who = names[i]; }
    if (who == "") { uint pid; GetWindowThreadProcessId(fg, out pid); who = "other:" + Proc(pid) + "/" + Cls(fg) + "/" + Text(fg).Replace('|', '/'); }
    s.Append(who).Append('|'); string o = "", q = ""; foreach (IntPtr h in order) { if (h == task) { if (IsWindowVisible(h)) o += (o == "" ? "" : ">") + "taskbar"; continue; } int i = Array.IndexOf(seen, h); if (i >= 0 && IsWindowVisible(h) && !IsIconic(h)) { o += (o == "" ? "" : ">") + names[i]; q += i; } } s.Append(o); quick = q;
    for (int i = 0; i < 5; i++) s.Append('|').Append(One(seen[i])); s.Append('|').Append(Keyboard().Replace('|', '/')); return s.ToString();
  }
  // Did a button on the taskbar start to flash? Windows does that when a program wants to come to the front and may not
  [DllImport("user32.dll")] static extern bool RegisterShellHookWindow(IntPtr h); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
  static readonly List<string> flashes = new List<string>();
  class Ear : Form { readonly int shell; public Ear() { ShowInTaskbar = false; IntPtr h = Handle; RegisterShellHookWindow(h); shell = (int)RegisterWindowMessage("SHELLHOOK"); } protected override void WndProc(ref Message m) { if (m.Msg == shell && m.WParam.ToInt64() == 0x8006) lock (flashes) flashes.Add((DateTime.UtcNow.Ticks - 621355968000000000L) / 10000 + "," + Name(m.LParam)); base.WndProc(ref m); } }
  static int Watch(string file) {
    Thread ear = new Thread(delegate() { new Ear(); Application.Run(); }); ear.SetApartmentState(ApartmentState.STA); ear.IsBackground = true; ear.Start();
    timeBeginPeriod(1); Console.InputEncoding = new UTF8Encoding(false); StreamWriter say = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)); say.AutoFlush = true; StreamReader ask = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
    Thread t = new Thread(delegate() { using (StreamWriter w = new StreamWriter(file, true, new UTF8Encoding(false))) { w.AutoFlush = true; Stopwatch c = Stopwatch.StartNew(); long next = 0; while (!stop) { try { string l = Look(); latest = l; w.WriteLine(l); } catch (Exception e) { w.WriteLine("# " + e.Message); } next += pace; long left = next - c.ElapsedMilliseconds; if (left > 0) Thread.Sleep((int)left); else next = c.ElapsedMilliseconds; } } });
    t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Start(); while (latest == "") Thread.Sleep(5);
    string line; while ((line = ask.ReadLine()) != null) { int i = line.IndexOf(' '); if (i < 0) continue; string id = line.Substring(0, i), r; try { r = Do(line.Substring(i + 1)); } catch (Exception e) { r = "ERR " + e.Message; } say.WriteLine(id + " " + r.Replace("\r", "").Replace('\n', ' ')); if (stop) break; }
    stop = true; Thread.Sleep(100); return 0;
  }
  static IntPtr Win(string n) { int i = Array.IndexOf(names, n); if (i < 0 || now[i] == IntPtr.Zero) throw new Exception("no window " + n); return now[i]; }

  // ---- the hands ----
  static void Send(params INPUT[] k) { if (SendInput((uint)k.Length, k, 40) != k.Length) throw new Exception("Windows did not take the input"); }
  static INPUT Mouse(int x, int y, uint f) { INPUT i = new INPUT(); i.dx = (int)Math.Round(x * 65535.0 / (GetSystemMetrics(0) - 1)); i.dy = (int)Math.Round(y * 65535.0 / (GetSystemMetrics(1) - 1)); i.mflags = f; return i; }
  static INPUT Key(int vk, bool up) { INPUT i = new INPUT(); i.type = 1; i.vk = (ushort)vk; i.scan = (ushort)MapVirtualKeyW((uint)vk, 0); i.kflags = (up ? 2u : 0) | (vk == 0x2E ? 1u : 0); return i; }   // Delete is one of the extra keys
  static void Small(Bitmap m, string file) { // a small picture, to be read out of the run's log
    int w = Math.Min(m.Width, 1280), h = m.Height * w / m.Width; using (Bitmap s = new Bitmap(w, h)) { using (Graphics g = Graphics.FromImage(s)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(m, new Rectangle(0, 0, w, h)); }
      ImageCodecInfo c = null; foreach (ImageCodecInfo x in ImageCodecInfo.GetImageEncoders()) if (x.MimeType == "image/jpeg") c = x; EncoderParameters q = new EncoderParameters(1); q.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 82L); s.Save(file, c, q); } }
  static string Click(int x, int y) { // returns what was under the pointer when it was pressed
    Send(Mouse(x, y, 0x8001)); Thread.Sleep(30); PT p; GetCursorPos(out p); IntPtr h = GetAncestor(WindowFromPoint(p), 2); uint pid; GetWindowThreadProcessId(h, out pid); string on = p.X + "," + p.Y + " on " + Proc(pid) + "/" + Cls(h) + "/" + Text(h);
    Send(Mouse(x, y, 0x8001), Mouse(x, y, 2)); Thread.Sleep(30); Send(Mouse(x, y, 4)); return on; }
  [DllImport("user32.dll")] static extern bool GetCursorPos(out PT p);
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(PT p);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
  static void Tap(int vk, bool shift, bool ctrl) { if (ctrl) Send(Key(0x11, false)); if (shift) Send(Key(0x10, false)); Send(Key(vk, false)); Thread.Sleep(8); Send(Key(vk, true)); if (shift) Send(Key(0x10, true)); if (ctrl) Send(Key(0x11, true)); }
  [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmBounds(IntPtr h, int a, out RECT v, int n);
  [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
  static Point Frame(IntPtr h, string what) { // where Windows drew the minimize and close buttons, or a spot on the title well away from them
    RECT r, b; GetWindowRect(h, out r); if (DwmBounds(h, 5, out b, 16) != 0 || b.R <= b.L || b.B <= b.T) throw new Exception("Windows does not say where the buttons are"); int w = (b.R - b.L) / 3, y = r.T + (b.T + b.B) / 2;
    return new Point(what == "close" ? r.L + b.R - w / 2 : what == "min" ? r.L + b.L + w / 2 : r.L + 170, y);
  }
  // what GetForegroundWindow says 0, 50, 200 and 1000 ms after a press on the X or the minimize button
  static volatile string fronts = ""; static volatile bool fronting;
  static string Front1() { IntPtr f = GetForegroundWindow(); if (f == IntPtr.Zero) return "no window"; uint pid; GetWindowThreadProcessId(f, out pid); return "\"" + Text(f) + "\" (" + Proc(pid) + ", " + Cls(f) + "), IsWindowVisible " + IsWindowVisible(f) + (IsIconic(f) ? ", minimized" : ""); }
  static void Fronts() { fronting = true; Stopwatch c = Stopwatch.StartNew(); fronts = "0 ms: " + Front1(); Thread t = new Thread(delegate() { foreach (int ms in new int[] { 50, 200, 1000 }) { int left = ms - (int)c.ElapsedMilliseconds; if (left > 0) Thread.Sleep(left); fronts += "; " + ms + " ms: " + Front1(); } fronting = false; }); t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Start(); }
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  static double Lum(int c) { double[] v = new double[3]; for (int i = 0; i < 3; i++) { double x = ((c >> (16 - 8 * i)) & 255) / 255.0; v[i] = x <= .03928 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); } return .2126 * v[0] + .7152 * v[1] + .0722 * v[2]; }
  static double Ratio(int a, int b) { double x = Lum(a), y = Lum(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }
  // ---- a program that has several windows, some without a title ----
  [StructLayout(LayoutKind.Sequential)] struct ICONID { public int Size; public IntPtr Window; public uint Id; public Guid Guid; }
  [DllImport("shell32.dll")] static extern int Shell_NotifyIconGetRect(ref ICONID i, out RECT r);
  [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint c);
  static HashSet<uint> Pids(string name) { HashSet<uint> s = new HashSet<uint>(); foreach (Process p in Process.GetProcessesByName(name)) s.Add((uint)p.Id); return s; }
  static string Wins(string name, bool all) { // hwnd|visible|minimized|x,y,w,h|topmost|layered|takes no focus|taskbar button|enabled|front|class|title, one after another, from top to bottom
    HashSet<uint> who = Pids(name); StringBuilder s = new StringBuilder(); IntPtr fg = GetForegroundWindow();
    EnumWindows(delegate(IntPtr h, IntPtr l) { uint pid; GetWindowThreadProcessId(h, out pid); if (!who.Contains(pid)) return true; bool v = IsWindowVisible(h); if (!v && !all) return true; RECT r; GetWindowRect(h, out r); int ex = GetWindowLong(h, -20); bool button = v && ((ex & 0x40000) != 0 || (ex & 0x80) == 0 && GetWindow(h, 4) == IntPtr.Zero);
      s.Append(h.ToInt64()).Append('|').Append(v ? 1 : 0).Append('|').Append(IsIconic(h) ? 1 : 0).Append('|').Append(r.L + "," + r.T + "," + (r.R - r.L) + "," + (r.B - r.T)).Append('|').Append((ex & 8) != 0 ? 1 : 0).Append('|').Append((ex & 0x80000) != 0 ? 1 : 0).Append('|').Append((ex & 0x8000000) != 0 ? 1 : 0).Append('|').Append(button ? 1 : 0).Append('|').Append(IsWindowEnabled(h) ? 1 : 0).Append('|').Append(h == fg ? 1 : 0).Append('|').Append(Cls(h).Replace('|', '/')).Append('|').Append(Text(h).Replace('|', '/')).Append("\u001f"); return true; }, IntPtr.Zero); return s.ToString(); }
  static string Icons(string name) { // its icons by the clock: Windows tells where an icon is only if there is one
    HashSet<uint> who = Pids(name); List<IntPtr> own = new List<IntPtr>(); EnumWindows(delegate(IntPtr h, IntPtr l) { uint pid; GetWindowThreadProcessId(h, out pid); if (who.Contains(pid)) own.Add(h); return true; }, IntPtr.Zero); int n = 0; string where = "";
    foreach (IntPtr h in own) for (uint id = 0; id < 40; id++) { ICONID i = new ICONID(); i.Size = Marshal.SizeOf(typeof(ICONID)); i.Window = h; i.Id = id; RECT r; if (Shell_NotifyIconGetRect(ref i, out r) == 0) { n++; where += " " + r.L + "," + r.T; } } return n + where; }
  static string Do(string line) {
    string[] a = line.Split(' '); string rest = line.IndexOf(' ') < 0 ? "" : line.Substring(line.IndexOf(' ') + 1);
    switch (a[0]) {
      case "now": return latest;
      case "look": return Look();
      case "click": return Click(int.Parse(a[1]), int.Parse(a[2]));
      case "rclick": Send(Mouse(int.Parse(a[1]), int.Parse(a[2]), 0x8001)); Thread.Sleep(40); Send(Mouse(int.Parse(a[1]), int.Parse(a[2]), 8)); Thread.Sleep(30); Send(Mouse(int.Parse(a[1]), int.Parse(a[2]), 16)); return "ok";
      case "move": Send(Mouse(int.Parse(a[1]), int.Parse(a[2]), 0x8001)); return "ok";
      case "frame": { IntPtr f = Win(a[1]); if (!IsWindowVisible(f)) throw new Exception("that window is hidden already"); Point p = Frame(f, a[2]); string on = Click(p.X, p.Y); if (a[2] != "title") Fronts(); return on; }
      case "fronts": { for (int i = 0; i < 60 && fronting; i++) Thread.Sleep(25); return fronts; }
      case "poke": { IntPtr h = Win(a[1]); ShowWindow(h, 5); INPUT[] none = new INPUT[1]; SendInput(1, none, 40); bool ok = SetForegroundWindow(h); return "shown, SetForegroundWindow said " + ok + ", the front is then " + (GetForegroundWindow() == h ? "that window" : "another one"); }
      case "aside": ShowWindow(Win(a[1]), 7); return "ok";
      case "max": ShowWindow(Win(a[1]), 3); return "ok";
      case "under": { IntPtr h = Win(a[1]); SetWindowPos(h, Win(a[2]), 0, 0, 0, 0, 0x13); return "ok"; }      // a goes right below b
      case "fonts": { string r = ""; foreach (string n in rest.Split(',')) using (Font f = new Font(n, 17, FontStyle.Regular, GraphicsUnit.Pixel)) r += n + (f.Name == n ? ": yes  " : ": no  "); return r; }
      case "colours": { // the two main colours in a part of the screen, the most common one and the one that stands out most from it, and how well they can be told apart (1 to 21, 4.5 is enough for text)
        int W = int.Parse(a[3]), H = int.Parse(a[4]); using (Bitmap m = new Bitmap(W, H)) { using (Graphics g = Graphics.FromImage(m)) g.CopyFromScreen(int.Parse(a[1]), int.Parse(a[2]), 0, 0, m.Size); Dictionary<int, int> n = new Dictionary<int, int>(); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int c = m.GetPixel(x, y).ToArgb(), k; n.TryGetValue(c, out k); n[c] = k + 1; }
          int common = 0, best = 0, far = 0; double top = 1; foreach (KeyValuePair<int, int> e in n) if (e.Value > best) { best = e.Value; common = e.Key; } foreach (KeyValuePair<int, int> e in n) if (e.Value > 2) { double r = Ratio(common, e.Key); if (r > top) { top = r; far = e.Key; } }
          return "#" + (common & 0xFFFFFF).ToString("X6") + " " + best * 100 / (W * H) + " " + (top <= 1 ? "-" : "#" + (far & 0xFFFFFF).ToString("X6")) + " " + top.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture); } }
      case "icon": { // the small icon in the title bar: its size, how much of it is filled and its mean colour
        IntPtr h = Win(a[1]), ic = IntPtr.Zero; foreach (int w in new int[] { 2, 0, 1 }) { SendMessageTimeout(h, 0x7F, new IntPtr(w), IntPtr.Zero, 2, 500, out ic); if (ic != IntPtr.Zero) break; } if (ic == IntPtr.Zero) return "Windows gives no icon for this window";
        using (Bitmap m = Icon.FromHandle(ic).ToBitmap()) { long n = 0, R = 0, G = 0, B = 0, solid = 0; for (int y = 0; y < m.Height; y++) for (int x = 0; x < m.Width; x++) { Color p = m.GetPixel(x, y); n++; if (p.A > 200) { solid++; R += p.R; G += p.G; B += p.B; } }
          return m.Width + "x" + m.Height + ", " + solid * 100 / n + "% filled, mean colour " + (solid == 0 ? "none, it is empty" : "#" + ((int)(R / solid)).ToString("X2") + ((int)(G / solid)).ToString("X2") + ((int)(B / solid)).ToString("X2")); } }
      case "sharp": { // how steep the edges in a part of the screen are: text drawn at its real size jumps from dark to light within one or two pixels
        int X = int.Parse(a[1]), Y = int.Parse(a[2]), W = int.Parse(a[3]), H = int.Parse(a[4]); using (Bitmap m = new Bitmap(W, H)) { using (Graphics g = Graphics.FromImage(m)) g.CopyFromScreen(X, Y, 0, 0, m.Size); int lo = 255, hi = 0, top = 0, steep = 0, edge = 0; int[,] v = new int[W, H]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { Color c = m.GetPixel(x, y); int l = (c.R * 3 + c.G * 6 + c.B) / 10; v[x, y] = l; if (l < lo) lo = l; if (l > hi) hi = l; }
          int span = Math.Max(1, hi - lo); for (int y = 0; y < H; y++) for (int x = 1; x < W; x++) { int d = Math.Abs(v[x, y] - v[x - 1, y]); if (d > top) top = d; if (d * 100 > span * 15) edge++; if (d * 100 > span * 45) steep++; } return "darkest " + lo + ", lightest " + hi + ", steepest step " + top * 100 / span + "% of that, " + (edge == 0 ? 0 : steep * 100 / edge) + "% of the edges are steep"; } }
      case "torn": return torn.ToString();
      case "wins": return Wins(a.Length > 2 ? rest.Substring(0, rest.LastIndexOf(' ')).Replace('_', ' ') : a[1].Replace('_', ' '), a.Length > 2 && a[a.Length - 1] == "all");
      case "icons": return Icons(rest.Replace('_', ' '));
      case "procs": { string r = ""; foreach (Process p in Process.GetProcessesByName(rest.Replace('_', ' '))) { double cpu = -1; string from = "?"; try { cpu = p.TotalProcessorTime.TotalMilliseconds; } catch { } try { from = p.MainModule.FileName; } catch { } r += p.Id + "|" + cpu.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "|" + from + "\u001f"; } return r; }
      case "end": { int n = 0; foreach (Process p in Process.GetProcessesByName(rest.Replace('_', ' '))) try { p.Kill(); n++; } catch { } return n.ToString(); }
      case "endpid": Process.GetProcessById(int.Parse(a[1])).Kill(); return "ok";
      case "level": { IntPtr h = new IntPtr(long.Parse(a[1])); SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x13); return "ok"; }
      case "flashes": lock (flashes) return string.Join(" ", flashes.ToArray());
      case "pace": pace = int.Parse(a[1]); return "ok";
      case "at": { PT p = new PT(); p.X = int.Parse(a[1]); p.Y = int.Parse(a[2]); IntPtr h = GetAncestor(WindowFromPoint(p), 2); uint pid; GetWindowThreadProcessId(h, out pid); return Proc(pid) + "/" + Cls(h) + "/" + Text(h); }
      case "killbar": { uint pid; GetWindowThreadProcessId(Win("bar"), out pid); Process k = Process.GetProcessById((int)pid); if (k.ProcessName.ToLowerInvariant() != "powershell") throw new Exception("that is not the helper but " + k.ProcessName); k.Kill(); return "killed " + k.ProcessName + " " + pid; }
      case "button": { string r = "no button"; EnumChildWindows(Win("normal"), delegate(IntPtr h, IntPtr l) { string t = Text(h); if (!t.StartsWith("Pressed ")) return true; RECT q; GetWindowRect(h, out q); r = (q.L + q.R) / 2 + " " + (q.T + q.B) / 2 + " " + t.Substring(8); return false; }, IntPtr.Zero); return r; }
      case "client": { PT p = new PT(); ClientToScreen(Win(a[1]), ref p); return p.X + " " + p.Y; }
      case "place": { IntPtr h = Win(a[1]); if (IsIconic(h) || IsZoomed(h)) ShowWindow(h, 4); SetWindowPos(h, IntPtr.Zero, int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]), int.Parse(a[5]), 0x14); return "ok"; }
      case "keys": foreach (char c in rest) { short v = VkKeyScanW(c); if (v == -1) throw new Exception("no key for " + c); Tap(v & 0xff, (v & 0x100) != 0, false); Thread.Sleep(22); } return "ok";
      case "key": { int n = a.Length > 2 ? int.Parse(a[2]) : 1; for (int i = 0; i < n; i++) { switch (a[1]) { case "enter": Tap(0x0D, false, false); break; case "esc": Tap(0x1B, false, false); break; case "back": Tap(8, false, false); break; case "ctrl+back": Tap(8, false, true); break; case "ctrl+a": Tap(0x41, false, true); break; case "delete": Tap(0x2E, false, false); break; case "f11": Tap(0x7A, false, false); break; default: throw new Exception("which key?"); } Thread.Sleep(20); } return "ok"; }
      case "shot": { Rectangle b = new Rectangle(0, 0, GetSystemMetrics(0), GetSystemMetrics(1)); if (a.Length > 5) b = new Rectangle(int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]), int.Parse(a[5])); using (Bitmap m = new Bitmap(b.Width, b.Height)) { using (Graphics g = Graphics.FromImage(m)) { IntPtr from = GetDC(IntPtr.Zero), to = g.GetHdc(); bool ok = BitBlt(to, 0, 0, b.Width, b.Height, from, b.X, b.Y, 0x40CC0020); g.ReleaseHdc(to); ReleaseDC(IntPtr.Zero, from); if (!ok) throw new Exception("Windows gave no picture"); } if (a[1].EndsWith(".jpg")) Small(m, a[1]); else m.Save(a[1], ImageFormat.Png); } return "ok"; }
      case "text": { string s = ""; EnumChildWindows(Win("normal"), delegate(IntPtr h, IntPtr l) { if (Cls(h).IndexOf("EDIT", StringComparison.OrdinalIgnoreCase) < 0) return true; IntPtr r; StringBuilder b = new StringBuilder(4000); SendMessageText(h, 0x0D, new IntPtr(4000), b, 2, 500, out r); s = b.ToString(); return false; }, IntPtr.Zero); return s; }
      case "screen": { DEVMODE m = new DEVMODE(); m.Size = (ushort)Marshal.SizeOf(typeof(DEVMODE)); string had = GetSystemMetrics(0) + "x" + GetSystemMetrics(1); int r = 99; for (int i = 0; EnumDisplaySettings(null, i, ref m); i++) if (m.W == int.Parse(a[1]) && m.H == int.Parse(a[2]) && m.Bits == 32) { r = ChangeDisplaySettings(ref m, 0); break; } Thread.Sleep(700); uint lock0, lockMs; SystemParametersInfo(0x2000, 0, out lock0, 0); SetParameter(0x2001, 0, new IntPtr(200000), 0); SystemParametersInfo(0x2000, 0, out lockMs, 0); return had + " -> " + GetSystemMetrics(0) + "x" + GetSystemMetrics(1) + " (" + r + "), foreground lock " + lock0 + " -> " + lockMs + " ms (200000 is what a PC has)"; }
      case "tidy": { string s = ""; EnumWindows(delegate(IntPtr h, IntPtr l) { string t = Text(h); if (!IsWindowVisible(h) || IsIconic(h) || t.Length == 0 || Array.IndexOf(now, h) >= 0) return true; string c = Cls(h); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return true; int cl = 0; DwmGetWindowAttribute(h, 14, out cl, 4); if (cl != 0) return true; uint pid; GetWindowThreadProcessId(h, out pid); s += Proc(pid) + "/" + c + "/" + t + "; "; ShowWindow(h, 6); return true; }, IntPtr.Zero); return s == "" ? "nothing else open" : "put aside: " + s; }
      case "quit": stop = true; return "ok";
    }
    throw new Exception("unknown: " + a[0]);
  }
}
