# Hey Claude helper. The app starts this in the background; it waits for one-line orders and answers in one line.
# What it does: open Claude, start and stop Claude's voice mode, send what you type in the pop-up, show the conversation
# there, keep Claude's window out of sight meanwhile and put it back after, and add or remove this app from the Windows
# start-up folder. It never presses Allow, and it never sends anything you did not say or type.
$ErrorActionPreference = 'Stop'
$AppTitle = '%%TITLE%%'
$ownName = '(^|\W )' + [regex]::Escape($AppTitle) + '( \(Artifact\))?$'      # this app's own window, "Claude . Hey Claude": never the one to press
$otherApp = '^Claude [' + [char]0xB7 + [char]0x2022 + [char]0x22C5 + '] '     # other small apps that run inside Claude
$pipe = New-Object IO.StreamWriter([Console]::OpenStandardOutput(), (New-Object Text.UTF8Encoding($false))); $pipe.AutoFlush = $true
function Say($tag, $text) { try { $pipe.WriteLine($tag + "`t" + (([string]$text) -replace '[\r\n\t]+', ' ')) } catch { } }

$native = $true; $lastChat = ''; $trayOnly = $false; $wasGone = $false; $tabFail = $false; $hangAfter = 6000; $guard = ''; $watch = $null; $since = [Diagnostics.Stopwatch]::StartNew()
try {
  Add-Type -IgnoreWarnings -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public class HcWin { public IntPtr Handle; public uint Pid; public string Title; public int Area; public bool Visible; public bool Iconic; }
public static class Hc {
  delegate bool EnumProc(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
  [StructLayout(LayoutKind.Sequential)] struct PLACE { public int Size, Flags, Show, MinX, MinY, MaxX, MaxY; public RECT Normal; }
  [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int Size; public RECT Monitor; public RECT Work; public uint Flags; }
  [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public MOUSEINPUT mi; }
  [StructLayout(LayoutKind.Explicit, Size = 40)] public struct KEYIN { [FieldOffset(0)] public uint type; [FieldOffset(8)] public ushort vk; [FieldOffset(10)] public ushort scan; [FieldOffset(12)] public uint flags; [FieldOffset(16)] public uint time; [FieldOffset(24)] public IntPtr extra; }
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, EnumProc p, IntPtr l);
  [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
  [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref PLACE p);
  [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref PLACE p);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool on);
  [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong(IntPtr h, int i, int v);
  [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint f);
  [DllImport("user32.dll", EntryPoint = "SetPropW", CharSet = CharSet.Unicode)] static extern bool SetProp(IntPtr h, string n, IntPtr v);
  [DllImport("user32.dll", EntryPoint = "GetPropW", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h, string n);
  [DllImport("user32.dll", EntryPoint = "RemovePropW", CharSet = CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr h, string n);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
  [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
  [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int size);
  [DllImport("user32.dll", EntryPoint = "SendInput")] static extern uint SendKeys(uint n, KEYIN[] i, int size);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
  [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
  [DllImport("kernel32.dll")] static extern IntPtr GetConsoleWindow();
  [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
  [DllImport("user32.dll")] static extern bool LockSetForegroundWindow(uint c);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);

  // Orders arrive on their own thread, so following a conversation never blocks them.
  static readonly Queue<string> lines = new Queue<string>(); static bool closed;
  public static bool Closed { get { lock (lines) return closed && lines.Count == 0; } }
  public static bool Waiting { get { lock (lines) return closed || lines.Count > 0; } }
  // Is a "Hey Claude" waiting, or is the app closing? The sound level comes in all the time and does not count.
  public static bool Urgent { get { lock (lines) { if (closed) return true; foreach (string l in lines) if (l.StartsWith("wake")) return true; return false; } } }
  public static void Listen() {
    System.Threading.Thread t = new System.Threading.Thread(delegate() { for (;;) { string l = Console.In.ReadLine(); lock (lines) { if (l == null) closed = true; else lines.Enqueue(l); System.Threading.Monitor.PulseAll(lines); } if (l == null) return; } });
    t.IsBackground = true; t.Start();
  }
  public static string Next(int ms) { lock (lines) { if (lines.Count == 0 && !closed) System.Threading.Monitor.Wait(lines, ms); return lines.Count > 0 ? lines.Dequeue() : null; } }

  // Types only while that window is in front.
  public static bool TypeText(IntPtr into, string text) {
    foreach (char c in text) {
      if (GetForegroundWindow() != into) return false;
      KEYIN[] k = new KEYIN[2]; for (int j = 0; j < 2; j++) { k[j].type = 1; k[j].scan = c; k[j].flags = j == 0 ? 4u : 6u; }
      if (SendKeys(2, k, Marshal.SizeOf(typeof(KEYIN))) != 2) return false; System.Threading.Thread.Sleep(2);
    }
    return true;
  }
  public static bool PressKey(IntPtr into, int vk) {
    if (GetForegroundWindow() != into) return false;
    KEYIN[] k = new KEYIN[2]; for (int j = 0; j < 2; j++) { k[j].type = 1; k[j].vk = (ushort)vk; k[j].flags = j == 0 ? 0u : 2u; }
    return SendKeys(2, k, Marshal.SizeOf(typeof(KEYIN))) == 2;
  }

  // Did the person bring a window up themselves, or did it come up by itself? A sign that it was them: the mouse or keyboard was
  // just used, and the pointer is on the taskbar or the desktop, or the taskbar, Start or the window switcher was in front a moment ago.
  [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public int Size; public int Time; }
  [StructLayout(LayoutKind.Sequential)] struct SPOT { public int X, Y; }
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUT i);
  [DllImport("user32.dll")] static extern bool GetCursorPos(out SPOT p);
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(SPOT p);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
  static int switchedAt;
  static readonly string[] switchers = new string[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "TaskListThumbnailWnd", "XamlExplorerHostIslandWindow", "MultitaskingViewFrame", "TaskSwitcherWnd", "ForegroundStaging", "Windows.UI.Core.CoreWindow" };
  static bool Switcher(IntPtr h) { return h != IntPtr.Zero && Array.IndexOf(switchers, Cls(h)) >= 0; }
  public static int Idle() { LASTINPUT i = new LASTINPUT(); i.Size = 8; return GetLastInputInfo(ref i) ? unchecked(Environment.TickCount - i.Time) : 0; }
  public static void Watch() { if (Switcher(GetForegroundWindow())) switchedAt = Environment.TickCount; }
  public static bool ByHand() {
    if (Idle() > 1500) return false;
    SPOT p; if (GetCursorPos(out p)) { IntPtr h = GetAncestor(WindowFromPoint(p), 2); if (Switcher(h)) return true; }
    return switchedAt != 0 && unchecked(Environment.TickCount - switchedAt) < 1500;
  }
  public static IntPtr Foreground() { return GetForegroundWindow(); }
  public static bool Iconic(IntPtr h) { return IsIconic(h); }
  public static bool Alive(IntPtr h) { return IsWindow(h); }
  public static void HoldFront(bool on) { LockSetForegroundWindow(on ? 1u : 2u); }

  // While the pop-up works, Claude's window is made fully see-through, and clicks pass through it.
  // Its old style is kept on the window itself, so it can always be put right, even by the next run.
  const string Mark = "HeyClaudeOldStyle";
  public static bool Veiled(IntPtr h) { return GetProp(h, Mark) != IntPtr.Zero; }
  public static bool Veil(IntPtr h) {
    if (Veiled(h)) return true;
    int old = GetWindowLong(h, -20);
    if (!SetProp(h, Mark, new IntPtr((old & 0x20) | 0x40000000))) return false;   // never hide what could not be put back
    SetWindowLong(h, -20, old | 0x80000 | 0x20);
    if (SetLayeredWindowAttributes(h, 0, 0, 2)) return true;
    Unveil(h); return false;
  }
  public static void Unveil(IntPtr h) { // solid again; the layer itself stays, as taking it off can leave a black window
    IntPtr p = GetProp(h, Mark); if (p == IntPtr.Zero) return;
    SetLayeredWindowAttributes(h, 0, 255, 2);
    if ((p.ToInt64() & 0x20) == 0) SetWindowLong(h, -20, GetWindowLong(h, -20) & ~0x20);
    RemoveProp(h, Mark); SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x37);
  }

  // Waking a minimized window without showing it or taking the keyboard, and putting it back the way it was.
  static IntPtr big;   // a window that was full size before it was minimized
  static PLACE Place(IntPtr h) { PLACE p = new PLACE(); p.Size = Marshal.SizeOf(typeof(PLACE)); GetWindowPlacement(h, ref p); return p; }
  public static void Unseen(IntPtr h) {
    if (!IsIconic(h)) return;
    big = (Place(h).Flags & 2) != 0 ? h : IntPtr.Zero;
    ShowWindow(h, 4); SetWindowPos(h, new IntPtr(1), 0, 0, 0, 0, 0x13);
  }
  public static void PutAway(IntPtr h) { ShowWindow(h, 0); }   // Claude was closed to the clock: back to that
  public static bool Over(IntPtr h) { SPOT p; return GetCursorPos(out p) && GetAncestor(WindowFromPoint(p), 2) == h; }
  public static void Tuck(IntPtr h) {
    ShowWindow(h, 7);
    if (big == h) { PLACE p = Place(h); p.Flags |= 2; p.Show = 2; IntPtr f = GetForegroundWindow(); SetWindowPlacement(h, ref p); if (f != h && GetForegroundWindow() == h) SetForegroundWindow(f); big = IntPtr.Zero; }
  }
  public static void Reveal(IntPtr h) {
    Unveil(h); if (big == h) { ShowWindow(h, 3); big = IntPtr.Zero; } Front(h);
  }

  [ComImport, Guid("56FDF342-FD6D-11d0-958A-006097C9A090"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ITaskbarList { void HrInit(); void AddTab(IntPtr h); void DeleteTab(IntPtr h); void ActivateTab(IntPtr h); void SetActiveAlt(IntPtr h); }
  static ITaskbarList bar; static IntPtr off;
  // Minimized: take its button off the taskbar. The window itself is left as it is, not hidden, so nothing treats the app as gone.
  public static void TaskbarButton(IntPtr h, bool wanted) {
    if (wanted && off != h) return;   // while minimized, take it off again on every look: Windows sometimes puts it back
    if (bar == null) { bar = (ITaskbarList)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("56FDF344-FD6D-11d0-958A-006097C9A090"))); bar.HrInit(); }
    if (wanted) { bar.AddTab(h); off = IntPtr.Zero; } else { bar.DeleteTab(h); off = h; }
  }
  // Is it really there to be seen? A window that was closed to the clock or minimized is not, and must never be brought back by this helper.
  public static bool Shown(IntPtr h) { return h != IntPtr.Zero && IsWindow(h) && IsWindowVisible(h) && !IsIconic(h) && !Cloaked(h); }
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
  static bool Cloaked(IntPtr h) { int v; try { return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; } catch { return false; } }
  [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
  // Hands the front to the window the person was in. If that one is gone or put away, the next one they can see gets it, or the desktop.
  public static bool Back(IntPtr to, IntPtr claude) {
    if (Shown(to)) return Front(to);
    IntPtr next = IntPtr.Zero;
    EnumWindows(delegate(IntPtr h, IntPtr l) {
      int ex = GetWindowLong(h, -20); if (h == claude || !Shown(h) || Veiled(h) || (ex & 0x08000080) != 0 || Text(h).Length == 0 || Text(h) == "Hey Claude" || h == GetShellWindow()) return true;
      next = h; return false;
    }, IntPtr.Zero);
    if (next != IntPtr.Zero) return Front(next);
    IntPtr desk = GetShellWindow(); return desk != IntPtr.Zero && SetForegroundWindow(desk);
  }
  // How much of a window can be seen right now, 0 to 1: a window the person has open on a second screen stays where it is.
  public static double InView(IntPtr h) {
    RECT r; if (!Shown(h) || Veiled(h) || !GetWindowRect(h, out r)) return 0; int hit = 0;
    for (int i = 0; i < 7; i++) for (int j = 0; j < 7; j++) { SPOT p = new SPOT(); p.X = r.L + (r.R - r.L) * (2 * i + 1) / 14; p.Y = r.T + (r.B - r.T) * (2 * j + 1) / 14; if (GetAncestor(WindowFromPoint(p), 2) == h) hit++; }
    return hit / 49.0;
  }
  // If Claude jumped in front, give the front back.
  public static void KeepBack(IntPtr claude, IntPtr before, bool lower, IntPtr above) {
    if (before == claude || GetForegroundWindow() != claude) return;
    if (lower) SetWindowPos(claude, new IntPtr(1), 0, 0, 0, 0, 0x13); Back(before, claude);
    if (!lower && above != IntPtr.Zero && Shown(above)) SetWindowPos(claude, above, 0, 0, 0, 0, 0x13);
  }
  // The nearest window that lies over this one, so that it can go back to its place among them.
  public static IntPtr Above(IntPtr claude) {
    IntPtr last = IntPtr.Zero; bool found = false;
    EnumWindows(delegate(IntPtr h, IntPtr l) { if (h == claude) { found = true; return false; } if (Shown(h) && (GetWindowLong(h, -20) & 0x08000088) == 0 && Text(h).Length > 0) last = h; return true; }, IntPtr.Zero);
    return found ? last : IntPtr.Zero;
  }
  // A window a person works in, not a part of Windows such as the taskbar or the Start menu.
  public static bool Real(IntPtr h) {
    if (!Shown(h) || Text(h).Length == 0 || (GetWindowLong(h, -20) & 0x08000080) != 0) return false;
    string c = Cls(h); return c != "Shell_TrayWnd" && c != "Shell_SecondaryTrayWnd" && c != "Windows.UI.Core.CoreWindow" && !c.StartsWith("Xaml") && c != "NotifyIconOverflowWindow";
  }
  static string Text(IntPtr h) { StringBuilder b = new StringBuilder(512); GetWindowText(h, b, 512); return b.ToString(); }
  static string Cls(IntPtr h) { StringBuilder b = new StringBuilder(256); GetClassName(h, b, 256); return b.ToString(); }
  public static void HideConsole() { IntPtr c = GetConsoleWindow(); if (c != IntPtr.Zero) ShowWindow(c, 0); }
  public static List<HcWin> Windows() {
    List<HcWin> all = new List<HcWin>();
    EnumWindows(delegate(IntPtr h, IntPtr l) {
      if (Cls(h) != "Chrome_WidgetWin_1") return true;
      if ((GetWindowLong(h, -20) & 0x08000020) != 0 && !Veiled(h)) return true;            // click-through overlays, unless it is the one hidden here
      HcWin w = new HcWin(); uint pid; GetWindowThreadProcessId(h, out pid); RECT r; GetWindowRect(h, out r);
      w.Handle = h; w.Pid = pid; w.Title = Text(h); w.Visible = IsWindowVisible(h); w.Iconic = IsIconic(h);
      w.Area = Math.Max(0, r.R - r.L) * Math.Max(0, r.B - r.T);
      if (w.Title.Length > 0) all.Add(w);
      return true;
    }, IntPtr.Zero);
    return all;
  }
  // Apps built like Claude only describe their buttons once something asks, so ask.
  public static void WakeAccessibility(IntPtr top) {
    EnumChildWindows(top, delegate(IntPtr h, IntPtr l) {
      IntPtr r;
      if (Cls(h) == "Chrome_RenderWidgetHostHWND") SendMessageTimeout(h, 0x3D, IntPtr.Zero, new IntPtr(1), 2, 500, out r);
      return true;
    }, IntPtr.Zero);
  }
  public static string FullScreen() {
    IntPtr f = GetForegroundWindow(); if (f == IntPtr.Zero) return "";
    string c = Cls(f);
    if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return "";
    int s; if (SHQueryUserNotificationState(out s) == 0 && (s == 3 || s == 4)) return Text(f) + " ";
    RECT w; MONITORINFO m = new MONITORINFO(); m.Size = Marshal.SizeOf(typeof(MONITORINFO));
    if (!GetWindowRect(f, out w) || !GetMonitorInfo(MonitorFromWindow(f, 2), ref m)) return "";
    bool covers = w.L <= m.Monitor.L && w.T <= m.Monitor.T && w.R >= m.Monitor.R && w.B >= m.Monitor.B;
    bool caption = (GetWindowLong(f, -16) & 0x00C00000) == 0x00C00000;
    return covers && !caption ? Text(f) + " " : "";
  }
  public static bool Front(IntPtr h) {
    if (!IsWindow(h)) return false;
    if (IsIconic(h)) ShowWindow(h, 9); else if (!IsWindowVisible(h)) ShowWindow(h, 5);
    if (GetForegroundWindow() == h) return true;
    INPUT[] i = new INPUT[1];                               // an empty input event: lets Windows hand over the front
    SendInput(1, i, Marshal.SizeOf(typeof(INPUT)));
    SetForegroundWindow(h); System.Threading.Thread.Sleep(60);
    if (GetForegroundWindow() == h) return true;
    uint pid; uint them = GetWindowThreadProcessId(GetForegroundWindow(), out pid), me = GetCurrentThreadId();
    AttachThreadInput(me, them, true); BringWindowToTop(h); SetForegroundWindow(h); AttachThreadInput(me, them, false);
    System.Threading.Thread.Sleep(60);
    if (GetForegroundWindow() == h) return true;
    keybd_event(0x12, 0, 0, UIntPtr.Zero); SetForegroundWindow(h); keybd_event(0x12, 0, 2, UIntPtr.Zero);
    System.Threading.Thread.Sleep(60);
    return GetForegroundWindow() == h;
  }
}
'@
  [Hc]::HideConsole()
  Add-Type -IgnoreWarnings -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// How loud Claude is right now, from Windows' own level meters, so the app knows when Claude has finished talking. Nothing is recorded.
public static class Sound {
  [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices { }
  [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevices { [PreserveSig] int EnumAudioEndpoints(int flow, uint states, out IDeviceList l); }
  [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDeviceList { [PreserveSig] int GetCount(out uint n); [PreserveSig] int Item(uint i, out IDevice d); }
  [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice { [PreserveSig] int Activate(ref Guid id, uint ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
  [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessions { [PreserveSig] int GetAudioSessionControl(IntPtr g, uint f, out IntPtr c); [PreserveSig] int GetSimpleAudioVolume(IntPtr g, uint f, out IntPtr v); [PreserveSig] int GetSessionEnumerator(out ISessionList l); }
  [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISessionList { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
  [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISession {
    [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName(out IntPtr n); [PreserveSig] int SetDisplayName(IntPtr n, IntPtr c); [PreserveSig] int GetIconPath(out IntPtr p); [PreserveSig] int SetIconPath(IntPtr p, IntPtr c);
    [PreserveSig] int GetGroupingParam(out Guid g); [PreserveSig] int SetGroupingParam(IntPtr g, IntPtr c); [PreserveSig] int RegisterAudioSessionNotification(IntPtr n); [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
    [PreserveSig] int GetSessionIdentifier(out IntPtr s); [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr s); [PreserveSig] int GetProcessId(out uint pid); }
  [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter { [PreserveSig] int GetPeakValue(out float v); }

  static volatile bool on; static volatile float now; static volatile int heardAt; static volatile int[] pids = new int[0]; static Thread run; static readonly object gate = new object();
  public static float Now { get { return on ? now : 0; } }
  public static int QuietFor { get { int h = heardAt; return h == 0 ? -1 : Environment.TickCount - h; } }   // ms since Claude was last heard; -1 if not heard yet
  public static void Follow(int[] who) { lock (gate) { pids = who; heardAt = 0; on = true; if (run == null || !run.IsAlive) { run = new Thread(Run); run.IsBackground = true; run.SetApartmentState(ApartmentState.MTA); run.Start(); } } }
  public static void Rest() { on = false; now = 0; }
  static List<IMeter> Find(int[] who) {
    List<IMeter> all = new List<IMeter>(); IDevices d = (IDevices)new Devices(); IDeviceList l; uint n;
    if (d.EnumAudioEndpoints(0, 1, out l) != 0 || l.GetCount(out n) != 0) return all;
    for (uint i = 0; i < n; i++) {
      IDevice one; object o; Guid id = typeof(ISessions).GUID; ISessionList s; int m;
      if (l.Item(i, out one) != 0 || one.Activate(ref id, 23, IntPtr.Zero, out o) != 0 || ((ISessions)o).GetSessionEnumerator(out s) != 0 || s.GetCount(out m) != 0) continue;
      for (int j = 0; j < m; j++) { object c; uint pid; if (s.GetSession(j, out c) != 0) continue; ISession e = c as ISession; if (e == null || e.GetProcessId(out pid) < 0 || Array.IndexOf(who, (int)pid) < 0) continue; IMeter p = c as IMeter; if (p != null) all.Add(p); }
    }
    return all;
  }
  public static int Streams(int[] who) { try { return Find(who).Count; } catch { return -1; } }
  static void Run() {
    List<IMeter> meters = null; int found = 0;
    while (on) {
      try {
        int t = Environment.TickCount; bool quiet = heardAt == 0 || t - heardAt > 1500;
        if (meters == null || quiet && t - found > 1500) { meters = Find(pids); found = t; }
        float top = 0; bool lost = false; foreach (IMeter m in meters) { float v; if (m.GetPeakValue(out v) < 0) lost = true; else if (v > top) top = v; }
        if (lost && t - found > 300) meters = null;
        now = top; if (top > .008f) heardAt = t == 0 ? 1 : t;
      } catch { meters = null; now = 0; Thread.Sleep(1500); }
      Thread.Sleep(50);
    }
    lock (gate) { if (!on) run = null; }
  }
}

// The small pop-up: a dark bar that never takes the keyboard away from what you are doing, unless you type in it.
public static class Bar {
  static readonly object gate = new object();
  static string you = "", claude = "", state = "listen", hint = ""; static bool guess, want, fromStart; static float level, shownLevel, left = -1;
  static string youBefore = "", claudeBefore = "";   // the last question and answer, while a reply is being typed under them
  static BarForm form; static string clicked = "", typed = "", moved = ""; static IntPtr handle; static bool cancel; static float see = .7f, big = 1f; static bool placedByHand, fromTop; static int spotX, spotY, scroll;
  public const int W = 640;
  static volatile bool light;   // the colours: each one for dark, and for light
  public static void Theme(bool l) { light = l; }
  static Color Tone(int dark, int bright) { return Tone(255, dark, 255, bright); }
  static Color Tone(int darkSolid, int dark, int brightSolid, int bright) { return light ? Color.FromArgb(brightSolid, Color.FromArgb(bright)) : Color.FromArgb(darkSolid, Color.FromArgb(dark)); }
  public static void Look(float solid, float size) { lock (gate) { see = Math.Max(.15f, Math.Min(1, solid)); big = Math.Max(.6f, Math.Min(2, size)); } }
  public static void Spot(bool set, int x, int y, bool top) { lock (gate) { placedByHand = set; spotX = x; spotY = y; fromTop = top; } }
  public static string TakeMove() { lock (gate) { string m = moved; moved = ""; return m; } }
  public static bool Cancelled { get { lock (gate) return cancel; } }
  public static IntPtr Handle { get { return handle; } }

  public static void Start() {
    if (form != null) return;
    ManualResetEvent up = new ManualResetEvent(false);
    Thread t = new Thread(delegate() {
      try { SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch { }
      form = new BarForm(); handle = form.Handle; up.Set(); Application.Run();
    });
    t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); up.WaitOne(8000);
  }
  // state: open (waking Claude), listen, think, answer, ask, missed, note (a message from the app), place (being moved),
  // type (it has the keyboard and waits for Enter), done (the answer is there; typing starts a new question), over (closed, but the mouse is still on it)
  public static void Show() { Start(); lock (gate) { you = claude = hint = youBefore = claudeBefore = ""; state = "listen"; guess = false; want = true; cancel = false; clicked = typed = ""; left = -1; scroll = 0; fromStart = false; } }
  public static void Hide() { lock (gate) { want = false; left = -1; } }
  public static bool Showing { get { lock (gate) return want; } }
  public static string TakeText() { lock (gate) { string t = typed; typed = ""; return t; } }
  static bool Typing(string s) { return s == "type" || s == "done"; }
  // While you are writing something, nothing may close it. SinceKey: how long ago you pressed a key in it, in ms.
  static int keyAt; public static int SinceKey { get { int k = keyAt; if (k == 0) return int.MaxValue; int d = unchecked(Environment.TickCount - k); return d < 0 ? int.MaxValue : d; } }
  public static bool Draft { get { lock (gate) return state == "type" && you.Trim().Length > 0; } }
  public static void Quiet() { Start(); lock (gate) { want = false; cancel = false; clicked = typed = ""; left = -1; } }   // for the modes without the pop-up: forget an X from before
  // The first letter under an answer starts a new question. The old question and answer stay in view until Enter; with every letter taken away again, it is as if nothing was typed.
  static void Key(string add, bool back, bool wordBack) { lock (gate) { keyAt = Environment.TickCount;
    if (state == "done") {
      if (want && claude.Trim().Length > 0) { if (back || wordBack || add.Length == 0) return; youBefore = you; claudeBefore = claude; } else scroll = 0;
      you = claude = hint = ""; state = "type";
    }
    if (state != "type") return;
    if (wordBack) { string t = you.TrimEnd(); int i = t.LastIndexOf(' '); you = i < 0 ? "" : t.Substring(0, i + 1); } else if (back) { if (you.Length > 0) you = you.Substring(0, you.Length - 1); } else if (you.Length < 4000) you += add;
    if (you.Length == 0 && claudeBefore.Length > 0) { you = youBefore; claude = claudeBefore; youBefore = claudeBefore = ""; state = "done"; } } }
  public static void You(string t, bool isGuess) { lock (gate) { you = t; guess = isGuess; claude = youBefore = claudeBefore = ""; scroll = 0; fromStart = false; } }
  public static void Claude(string t) { lock (gate) { if (t == null) t = ""; if (claudeBefore.Length > 0 && t.Trim().Length > 0) claudeBefore = t; else { claude = t; youBefore = claudeBefore = ""; } } }
  public static void FromStart() { lock (gate) fromStart = true; }   // show a long answer from its first line
  public static void State(string s) { lock (gate) { if (s == "done" && claudeBefore.Length > 0) s = "type"; state = s; if (s != "listen" && s != "done") left = -1; } }
  public static void Hint(string t) { lock (gate) hint = t; }
  public static void Left(float v) { lock (gate) left = v; }         // how much of the wait before closing is left, 0 to 1
  public static void Level(float v) { lock (gate) level = v; }
  public static string TakeClick() { lock (gate) { string c = clicked; clicked = ""; return c; } }

  [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref Point pos, ref Size size, IntPtr src, ref Point from, int key, ref BLEND b, int flags);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
  [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }

  // The first of these fonts that this PC has. Strong: the half-bold one.
  static Font Pick(float px, bool strong) {
    foreach (string n in strong ? new string[] { "Segoe UI Variable Text Semibold", "Segoe UI Semibold" } : new string[] { "Segoe UI Variable Text", "Segoe UI", "Inter" }) try { Font f = new Font(n, px, FontStyle.Regular, GraphicsUnit.Pixel); if (f.Name == n) return f; f.Dispose(); } catch (ArgumentException) { }
    if (strong) using (Font f = Pick(px, false)) return new Font(f, FontStyle.Bold);
    return new Font(FontFamily.GenericSansSerif, px, FontStyle.Regular, GraphicsUnit.Pixel);
  }
  // What is the same from one frame to the next: the fonts, made once for each size, and the line breaks of the texts, found once for each text.
  class Kit {
    public float K; public Font Text, Strong, Small, Field; public readonly StringFormat Flow; readonly Bitmap one = new Bitmap(1, 1); readonly Graphics ruler;
    readonly string[] was = new string[3]; readonly Font[] with = new Font[3]; readonly List<string>[] lines = new List<string>[3];
    public Kit() { Flow = new StringFormat(StringFormat.GenericTypographic); Flow.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap; ruler = Graphics.FromImage(one); ruler.TextRenderingHint = TextRenderingHint.AntiAlias; }
    public void Size(float k) {
      if (k == K) return; K = 0; foreach (Font f in new Font[] { Text, Strong, Small, Field }) if (f != null) f.Dispose();
      Text = Pick(18 * k, false); Strong = Pick(18 * k, true); Small = Pick(14 * k, false); Field = Pick(17 * k, false); was[0] = was[1] = was[2] = null; K = k;
    }
    public float Width(string s, Font f) { return s.Length == 0 ? 0 : ruler.MeasureString(s, f, 100000, Flow).Width; }
    // the lines of a text. slot: 0 your words, 1 the answer, 2 the reply field, which shows only the end of a long text
    public List<string> Lines(int slot, string text, Font f, float width) {
      if (was[slot] == null || was[slot] != text || with[slot] != f) { lines[slot] = slot == 2 ? End(text, f, width) : Wrap(text, f, width); was[slot] = text; with[slot] = f; }
      return lines[slot];
    }
    int Fits(string s, Font f, float width) { // how many letters fit on one line, at least one
      int n = Math.Max(1, Math.Min(s.Length, (int)(s.Length * width / Width(s, f))));
      while (n < s.Length && Width(s.Substring(0, n + 1), f) <= width) n++; while (n > 1 && Width(s.Substring(0, n), f) > width) n--;
      return n > 1 && n < s.Length && char.IsHighSurrogate(s[n - 1]) ? n - 1 : n;
    }
    List<string> Wrap(string text, Font f, float width) {
      List<string> all = new List<string>();
      foreach (string para in text.Replace("\r", "").Split('\n')) {
        string line = "";
        foreach (string word in para.Split(' ')) {
          string next = line.Length == 0 ? word : line + " " + word;
          if (line.Length > 0 && Width(next, f) > width) { all.Add(line); line = word; } else line = next;
          while (line.Length > 8 && Width(line, f) > width) { int cut = Fits(line, f, width); all.Add(line.Substring(0, cut)); line = line.Substring(cut); }   // one very long word, such as a web address
        }
        if (line.Length > 0) all.Add(line);
      }
      return all;
    }
    List<string> End(string text, Font f, float width) {
      string s = text.Length > 300 ? text.Substring(text.Length - 300) : text; float w = Width(s, f);
      while (s.Length > 1 && w > width) { s = s.Substring(Math.Max(1, (int)(s.Length * (1 - width / w) / 2))); w = Width(s, f); }
      if (s.Length > 0 && char.IsLowSurrogate(s[0])) s = s.Substring(1);
      return new List<string>(new string[] { s });
    }
  }
  [ThreadStatic] static Kit kit;

  static GraphicsPath Round(float x, float y, float w, float h, float d) {
    d = Math.Min(d, Math.Min(w, h)); GraphicsPath p = new GraphicsPath(); p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90); p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90); p.CloseFigure(); return p;
  }
  static void Fill(Graphics g, Color c, float x, float y, float w, float h, float d) { if (w <= 0 || h <= 0 || d <= 0) return; using (GraphicsPath p = Round(x, y, w, h, d)) using (SolidBrush s = new SolidBrush(c)) g.FillPath(s, p); }
  static Pen Line(Color c, float width) { Pen p = new Pen(c, Math.Max(1, width)); p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; return p; }
  // one line of an icon, on a grid of 24 x 24 with its middle at cx, cy
  static void Icon(Graphics g, Pen p, float cx, float cy, float k, params float[] xy) {
    PointF[] q = new PointF[xy.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new PointF(cx + (xy[2 * i] - 12) * k, cy + (xy[2 * i + 1] - 12) * k); g.DrawLines(p, q);
  }
  // One line of text. top is meant for Segoe UI; in another font the letters stand on the same height, and always on a whole pixel. On a very see-through bar they get a thin rim in the colour of the bar, stronger the more you see through it.
  static void Write(Graphics g, Kit t, string s, Font f, float x, float top, Color ink) {
    if (s.Length == 0) return; FontFamily a = f.FontFamily; float y = (float)Math.Round(top + 1.079f * f.Size) - f.Size * a.GetCellAscent(f.Style) / a.GetEmHeight(f.Style), d = Math.Max(1, t.K);
    int rim = Math.Min(230, 110 + (int)((.6f - see) * 300)); if (see < .6f) using (SolidBrush b = new SolidBrush(Tone(rim, 0x132433, rim, 0xF8FBFD))) { g.DrawString(s, f, b, x - d, y, t.Flow); g.DrawString(s, f, b, x + d, y, t.Flow); g.DrawString(s, f, b, x, y - d, t.Flow); g.DrawString(s, f, b, x, y + d, t.Flow); }
    using (SolidBrush b = new SolidBrush(ink)) g.DrawString(s, f, b, x, y, t.Flow);
  }
  // The blinking line where the next letter comes: 2 wide, 22 high, x is its left side
  static void Caret(Graphics g, float x, float middle, float k) { using (SolidBrush s = new SolidBrush(Tone(0xFFD257, 0xB47B00))) g.FillRectangle(s, (float)Math.Round(x), (float)Math.Round(middle - 11 * k), Math.Max(1, (float)Math.Round(2 * k)), (float)Math.Round(22 * k)); }
  static float Between(double x, float low, float high) { return Math.Max(low, Math.Min(high, (float)x)); }

  // The lamp says whose turn it is: lit yellow means it hears you. Its parts sit on whole pixels, so the bars are equally sharp at any size. Gives back the height of its middle.
  static float Lamp(Graphics g, View v) {
    float k = v.Scale; string s = v.State; bool lit = s == "listen" || s == "missed", busy = s == "open" || s == "think", claude = s == "answer", ask = s == "ask";
    int bar = Math.Max(2, (int)Math.Round(6 * k)), step = Math.Max(bar + 1, (int)Math.Round(11 * k)), all = 2 * step + bar, size = (int)Math.Round(44 * k); if ((size - all) % 2 != 0) size += size < 44 * k ? 1 : -1;
    int x = (int)Math.Round(32 * k - size / 2f); float mid = x + size / 2f;
    if (!lit) Fill(g, claude ? Tone(0xE6F0F7, 0x1F3B52) : ask ? Tone(0xFF8A8A, 0xC2263A) : Tone(0x2F4B62, 0xC7D6E2), x, x, size, size, 24 * k);
    else using (GraphicsPath p = Round(x, x, size, size, 24 * k)) using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(x, x - 1, size, size + 2), Color.FromArgb(0xFF, 0xE0, 0x8A), Color.FromArgb(0xFF, 0xC9, 0x3C), LinearGradientMode.Vertical)) g.FillPath(b, p);
    Color ink = lit ? Color.FromArgb(0x24, 0x1B, 0x05) : busy ? Tone(0xFFD257, 0x8A6000) : claude ? Tone(0x17324A, 0xFFFFFF) : ask ? Tone(0x3A0A0E, 0xFFFFFF) : Tone(0xA9C0D2, 0x4A6175);
    if (ask) { using (Pen p = Line(ink, 5 * k)) g.DrawLine(p, mid, mid - 11 * k, mid, mid + 2 * k); Fill(g, ink, mid - 3 * k, mid + 7 * k, 6 * k, 6 * k, 6 * k); return mid; }
    if (s == "place") {
      using (Pen p = Line(ink, 2 * k)) { Icon(g, p, mid, mid, k, 12, 4, 12, 20); Icon(g, p, mid, mid, k, 4, 12, 20, 12); Icon(g, p, mid, mid, k, 9.5f, 6.5f, 12, 4, 14.5f, 6.5f); Icon(g, p, mid, mid, k, 9.5f, 17.5f, 12, 20, 14.5f, 17.5f); Icon(g, p, mid, mid, k, 6.5f, 9.5f, 4, 12, 6.5f, 14.5f); Icon(g, p, mid, mid, k, 17.5f, 9.5f, 20, 12, 17.5f, 14.5f); }
      return mid;
    }
    for (int i = 0; i < 3; i++) { // they follow your voice while it listens and Claude's voice while it answers, ripple while Claude thinks, and stand still when it is off
      double wave = Math.Sin(2.2 * v.Time - .9 * i), beat = .5 + .5 * Math.Sin(5.5 * v.Time - .9 * i);
      float h = lit || claude ? (i == 1 ? Between(7 + wave + 22 * v.Level, 6, 30) : Between(16 + 2 * wave + 14 * v.Level, 10, 32)) * k : busy ? (float)(i == 1 ? 6 + 12 * beat : 10 + 14 * beat) * k : 2 * (float)Math.Round((i == 1 ? 4 : 11) * k) + size % 2;
      h = Math.Max(bar, h); Fill(g, ink, x + (size - all) / 2 + i * step, mid - h / 2, bar, h, bar);
    }
    return mid;
  }

  // Reply: what is being typed under an answer. Held: it is being dragged. Keys: it has the keyboard. Hover: the mouse is on the X (1) or on the arrow (2).
  public class View { public string You = "", Claude = "", State = "listen", Hint = "", Reply = ""; public bool Guess, FromStart, Held, Keys = true; public float Level, Scale = 1, Left = -1; public double Time; public int Scroll, Room = 9, Hover; public Rectangle Close, Open; public int More; }
  // Draws the whole bar. The numbers are for 100% and get multiplied by k.
  public static Bitmap Draw(View v) {
    if (kit == null) kit = new Kit(); Kit t = kit; float k = v.Scale; t.Size(k); string state = v.State; bool strong = state == "note" || state == "place" || state == "ask" || state == "missed";
    string top = state == "note" ? v.Hint : state == "place" ? "Drag me where you want me, then press X" : state == "ask" ? "Claude needs your OK. Click here to see it" : state == "missed" ? "Claude missed that. Please say it again" : v.You.Length > 0 ? v.You : state == "open" ? "Waking Claude up. Wait for the chime" : state == "listen" ? "Go ahead, I'm listening" : state == "type" ? "Type your message" : "What can I help you with?";
    List<string> a = t.Lines(0, top, strong ? t.Strong : t.Text, (W - 172) * k), b = t.Lines(1, v.Claude, t.Text, (W - 52) * k); int all = b.Count;
    if (a.Count > 3) a = a.GetRange(a.Count - 3, 3); else if (a.Count == 0) a = new List<string>(new string[] { "" });
    int hidden = Math.Max(0, all - v.Room), start = Math.Max(0, Math.Min(hidden, v.FromStart ? v.Scroll : hidden - v.Scroll)); v.More = hidden;
    if (hidden > 0) b = b.GetRange(start, v.Room);
    bool answer = all > 0, field = answer && Typing(state), blink = v.Keys && v.Time % 1.06 < .56;
    string low = state == "note" ? "" : state == "think" && !answer ? "Thinking" : v.Hint.Length > 0 && !(field && v.Hint.StartsWith("Type here", StringComparison.Ordinal)) ? v.Hint : start < hidden ? "Scroll for more" : state == "type" && !field ? "Press Enter to send" : "";
    float hh = (64 + 26 * (a.Count - 1)) * k, end = hh + (14 + 27 * b.Count) * k, h = answer ? end + ((low.Length > 0 ? 24 : 0) + (field ? 50 : 0) + 16) * k : hh + (low.Length > 0 ? 22 * k : 0);
    int wide = (int)Math.Round(W * k), high = (int)Math.Round(h), head = (int)Math.Round(hh);
    Color ink = Tone(0xFFFFFF, 0x10222F), calm = Tone(0xC6D6E2, 0x46596A), yellow = Tone(0xFFD257, 0xB47B00);
    Bitmap bmp = new Bitmap(wide, high, PixelFormat.Format32bppPArgb);
    using (Graphics g = Graphics.FromImage(bmp)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.Clear(Color.Transparent);
      // the panel. Its edge is yellow while the keyboard is in it, and while it is moved
      bool on = v.Held || state == "place" || state == "type" && v.Keys; float e = Math.Max(1, on ? 2 * k : k), d = (on ? 35 : 36) * k;
      using (GraphicsPath p = Round(e / 2, e / 2, wide - e, high - e, d)) using (Pen edge = new Pen(on ? yellow : Tone(140, 0x6F8CA3, 200, 0x8FA6B8), e)) {
        using (SolidBrush s = new SolidBrush(Color.FromArgb((int)(255 * see), Tone(0x132433, 0xF8FBFD)))) g.FillPath(s, p);
        if (answer) using (GraphicsPath q = new GraphicsPath()) using (SolidBrush s = new SolidBrush(Tone(20, 0xFFFFFF, 14, 0x10222F))) { q.AddArc(e / 2, e / 2, d, d, 180, 90); q.AddArc(wide - e / 2 - d, e / 2, d, d, 270, 90); q.AddLine(wide - e / 2, head, e / 2, head); q.CloseFigure(); g.FillPath(s, q); }   // your words stand on a slightly lighter part
        g.DrawPath(edge, p);
      }
      float mid = Lamp(g, v), y = 20 * k;
      // your words, and the answer
      Color said = strong || !answer && v.You.Length > 0 && !v.Guess ? ink : calm; foreach (string l in a) { Write(g, t, l, strong ? t.Strong : t.Text, 68 * k, y, said); y += 26 * k; }
      if (state == "type" && !field && blink) Caret(g, v.You.Length > 0 ? 70 * k + t.Width(a[a.Count - 1], t.Text) : 65 * k, y - 14 * k, k);
      y = hh + 14 * k; foreach (string l in b) { Write(g, t, l, t.Text, 22 * k, y, ink); y += 27 * k; }
      if (low.Length > 0) Write(g, t, low, t.Small, (answer ? 22 : 68) * k, answer ? end + 4 * k : hh - 10 * k, Tone(0xB3C7D7, 0x4F6476));
      if (hidden > 0) { float track = 27 * k * b.Count, thumb = Math.Max(24 * k, track * b.Count / all), bar = Math.Max(2, (float)Math.Round(4 * k)); Fill(g, Tone(95, 0xFFFFFF, 85, 0x10222F), wide - (float)Math.Round(12 * k), hh + 14 * k + (track - thumb) * start / hidden, bar, thumb, bar); }
      if (field) { // the place to type the next question
        float fy = high - (float)Math.Round(54 * k), fh = (float)Math.Round(42 * k), fx = (float)Math.Round(14 * k), fm = fy + fh / 2; Fill(g, Tone(70, 0x000000, 18, 0x10222F), fx, fy, wide - 2 * fx, fh, 24 * k);
        string r = state == "type" ? t.Lines(2, v.Reply, t.Field, (W - 61) * k)[0] : ""; bool none = state != "type" || v.Reply.Length == 0;
        Write(g, t, none ? "Type here to ask more" : r, t.Field, (none ? 30 : 28) * k, fm - 11.3f * k, none ? calm : ink);
        if (blink) Caret(g, none ? 26 * k : 30 * k + t.Width(r, t.Field), fm, k);
      }
      // a thin line that runs out just before it closes
      if (v.Left >= 0 && v.Left < 1 && !Typing(state) && state != "over" && state != "place") { float x = (answer ? 22 : 68) * k, len = (answer ? W - 44 : W - 92) * k * v.Left, thick = Math.Max(1, (float)Math.Round(3 * k)); if (len > 1) Fill(g, yellow, x - thick / 2, high - (float)Math.Floor(8.5f * k), len + thick, thick, thick); }
      // open the full window, and stop
      float cx = wide - (float)Math.Round(32 * k), ox = wide - (float)Math.Round(74 * k); bool arrow = state != "place" && state != "note";
      if (v.Hover == 1 || v.Hover == 2 && arrow) Fill(g, Tone(34, 0xFFFFFF, 22, 0x10222F), (v.Hover == 1 ? cx : ox) - 18 * k, mid - 18 * k, 36 * k, 36 * k, 20 * k);
      using (Pen p = Line(Tone(0xD5E2EC, 0x2F485C), 2 * k)) {
        Icon(g, p, cx, mid, k, 7, 7, 17, 17); Icon(g, p, cx, mid, k, 17, 7, 7, 17);
        if (arrow) { Icon(g, p, ox, mid, k, 7, 17, 17, 7); Icon(g, p, ox, mid, k, 9, 7, 17, 7, 17, 15); }
      }
      int between = (int)(wide - 53 * k), tall = (int)Math.Ceiling(64 * k); v.Close = Rectangle.FromLTRB(between, 0, wide, tall); v.Open = arrow ? Rectangle.FromLTRB((int)(wide - 95 * k), 0, between, tall) : Rectangle.Empty;
    }
    return bmp;
  }

  class BarForm : Form {
    float alpha; Rectangle close, open; bool held; System.Windows.Forms.Timer tick; int began = Environment.TickCount, placed, overSince; Rectangle area; int more;
    public BarForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Location = new Point(-4000, -4000); Size = new Size(1, 1); Text = "Hey Claude bar"; tick = new System.Windows.Forms.Timer(); tick.Interval = 33; tick.Tick += delegate { Step(); }; tick.Start(); }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088; return c; } } // layered, no-activate, tool window, topmost
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void WndProc(ref Message m) {
      if (m.Msg == 0x21) { bool t; lock (gate) t = Typing(state); m.Result = new IntPtr(t ? 1 : 3); return; }  // unless you are typing in it, a click never makes this the active window
      base.WndProc(ref m);
    }
    protected override void OnKeyPress(KeyPressEventArgs e) { if (e.KeyChar >= ' ' && e.KeyChar != 127) Key(e.KeyChar.ToString(), false, false); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) {
      if (e.KeyCode == Keys.Back) Key("", !e.Control, e.Control);
      else if (e.KeyCode == Keys.Escape) Gone();
      else if (e.KeyCode == Keys.Enter) { lock (gate) if (state == "type" && you.Trim().Length > 0) { typed = you.Trim(); you = typed; state = "think"; if (claudeBefore.Length > 0) { youBefore = claudeBefore = ""; scroll = 0; } } }
      else if (e.Control && e.KeyCode == Keys.V) { try { Key(Clipboard.GetText().Replace("\r", "").Replace("\n", " "), false, false); } catch { } }
      else return; e.Handled = true; e.SuppressKeyPress = true;
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong(IntPtr h, int i, int v);
    // closing happens right here, at once, whatever the rest of the app is busy with
    static void Gone() { lock (gate) { clicked = "stop"; want = false; cancel = true; } }
    Point grab, from; bool down, dragging; Point at;
    protected override void OnMouseDown(MouseEventArgs e) { down = true; dragging = false; grab = Cursor.Position; from = at; }
    protected override void OnMouseMove(MouseEventArgs e) {
      Cursor = dragging ? Cursors.SizeAll : Cursors.Hand; if (!down) return; Point p = Cursor.Position;
      if (!dragging && Math.Abs(p.X - grab.X) + Math.Abs(p.Y - grab.Y) < 6) return; dragging = true;
      at = new Point(from.X + p.X - grab.X, from.Y + p.Y - grab.Y); SetWindowPos(Handle, new IntPtr(-1), at.X, at.Y, 0, 0, 0x11);
    }
    protected override void OnMouseUp(MouseEventArgs e) {
      down = false;
      if (dragging) { dragging = false; Rectangle r = Screen.FromPoint(new Point(at.X + last.Width / 2, at.Y + last.Height / 2)).WorkingArea;
        lock (gate) { fromTop = at.Y + last.Height / 2 < r.Y + r.Height / 2; placedByHand = true; spotX = at.X + last.Width / 2; spotY = fromTop ? at.Y : at.Y + last.Height; moved = spotX + " " + spotY + " " + (fromTop ? 1 : 0); } return; }
      if (close.Contains(e.Location)) { Gone(); return; }
      lock (gate) clicked = state == "place" ? "" : open.Contains(e.Location) || state == "ask" ? "open" : "";
    }
    protected override void OnMouseWheel(MouseEventArgs e) { lock (gate) { int s = scroll + (e.Delta > 0 ? 2 : -2) * (fromStart ? -1 : 1); scroll = Math.Max(0, Math.Min(more, s)); } }
    Size last;
    void Step() {
      View v = new View(); bool w; float l; bool hand, top; int sx, sy; float grow; lock (gate) { bool reply = claudeBefore.Length > 0; v.You = reply ? youBefore : you; v.Claude = reply ? claudeBefore : claude; v.Reply = reply ? you : ""; v.State = state; v.Guess = guess; v.Hint = hint; v.Left = left; v.Scroll = scroll; v.FromStart = fromStart; w = want; l = state == "answer" ? Math.Min(1, Sound.Now * 2.2f) : level; hand = placedByHand; top = fromTop; sx = spotX; sy = spotY; grow = big; }
      // it stays while the mouse is on it, so an answer never disappears under your eyes; the X always closes it at once
      Point p = Cursor.Position; bool over = Visible && alpha > 0 && new Rectangle(at, last).Contains(p); if (!over || w) overSince = 0; else if (overSince == 0) overSince = Environment.TickCount;
      bool stay = !w && over && !Cancelled && Environment.TickCount - overSince < 120000 && (v.Claude.Length > 0 || v.State == "over"); if (stay) { v.State = "over"; v.Left = -1; v.Hint = "Move the mouse away to close"; }
      if (!w && !stay && alpha <= 0) { if (Visible) Visible = false; tick.Interval = 60; return; }
      tick.Interval = 33; if (dragging && held) return; held = v.Held = dragging;   // the edge lights up when you take hold of it; from then on the picture only moves
      v.Keys = GetForegroundWindow() == Handle; if (over && !dragging) { p.Offset(-at.X, -at.Y); v.Hover = close.Contains(p) ? 1 : open.Contains(p) ? 2 : 0; }
      if (alpha <= 0 || hand) { area = Screen.FromPoint(hand ? new Point(sx, top ? sy + 1 : sy - 1) : Cursor.Position).WorkingArea; } if (alpha <= 0) { began = Environment.TickCount; }
      alpha = w || stay ? Math.Min(1, alpha + .34f) : Math.Max(0, alpha - .5f); shownLevel += (l - shownLevel) * .45f;
      float k = 1; try { k = Math.Max(1, GetDpiForWindow(Handle) / 96f); } catch { } k *= grow;
      v.Scale = k; v.Level = shownLevel; v.Time = (Environment.TickCount - began) / 1000.0; v.Room = Math.Max(4, Math.Min(14, (int)((area.Height * .55f - 90 * k) / (27 * k))));
      if (!Visible) { int ex = GetWindowLong(Handle, -20); SetWindowLong(Handle, -20, Typing(v.State) ? ex & ~0x08000000 : ex | 0x08000000); Visible = true; if (!IsWindowVisible(Handle)) ShowWindow(Handle, 4); }   // a program started without a window gets its first window hidden too
      using (Bitmap b = Draw(v)) {
        close = v.Close; open = v.Open; more = v.More;
        int x = hand ? sx - b.Width / 2 : area.X + (area.Width - b.Width) / 2, yy = !hand ? area.Bottom - b.Height - (int)(28 * k) : top ? sy : sy - b.Height;
        if (!dragging) at = new Point(Math.Max(area.X, Math.Min(area.Right - b.Width, x)), Math.Max(area.Y, Math.Min(area.Bottom - b.Height, yy))); last = b.Size; Point zero = new Point(0, 0); Size size = b.Size;
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(mem, hb);
        BLEND bl = new BLEND(); bl.Alpha = (byte)(255 * alpha); bl.Format = 1;
        UpdateLayeredWindow(Handle, screen, ref at, ref size, mem, ref zero, 0, ref bl, 2);
        SelectObject(mem, old); DeleteObject(hb); DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
      }
      if (++placed % 30 == 1) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }
  }
}
'@
} catch { $native = $false; $nativeError = $_.Exception.Message }

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$AE = [System.Windows.Automation.AutomationElement]
$CT = [System.Windows.Automation.ControlType]
$TS = [System.Windows.Automation.TreeScope]
$VP = [System.Windows.Automation.ValuePattern]::Pattern
function Cond($type) { New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $type) }
$isButton = Cond $CT::Button
$isDocument = Cond $CT::Document
$isEdit = Cond $CT::Edit
$isText = Cond $CT::Text
$isLink = Cond $CT::Hyperlink
$isPressable = New-Object System.Windows.Automation.OrCondition($isButton, (Cond $CT::Hyperlink))
$isButtonOrGroup = New-Object System.Windows.Automation.OrCondition($isButton, (Cond $CT::Group))

# What Claude's buttons are called, best first. Buttons that end or change something are never pressed to start voice mode.
$voiceNames = '^use voice mode', '^(start|open|enter|turn on) (a )?voice', '^voice mode$', '^talk (to|with) claude$', '^voice$'
$never = 'setting|dictat|record|stop|end|exit|leave|turn off|mute|close|delete'
$mutedNames = '^turn on (the )?(microphone|mic)$', '^unmute( (the )?(microphone|mic))?$'
$stopNames = '^(end|stop|exit|leave|turn off|hang up) (the )?(voice|call|conversation)', '^(end call|hang up|end)$', '^stop$'
$askNames = '^(allow|allow once|always allow|approve|deny|decline|don.t allow)$'
$onNames = '^turn (off|on) (the )?(microphone|mic)$', '^(un)?mute( (the )?(microphone|mic))?$', '^(end|stop|exit|leave) (the )?(voice|call)', '^hang up$'

$clock0 = [Diagnostics.Stopwatch]::StartNew(); function Now { $script:clock0.ElapsedMilliseconds }      # ms since this helper started
function Own-Window { [Hc]::Windows() | Where-Object { $_.Title -match $ownName } | Sort-Object @{e = { - $_.Area } } | Select-Object -First 1 }

# ---- finding things in Claude's window ----
function Claude-Windows {
  $ids = @(Claude-Ids); if ($ids.Count -eq 0) { return @() }
  $w = [Hc]::Windows() | Where-Object { $ids -contains [int]$_.Pid -and $_.Title -notmatch $ownName -and $_.Title -notmatch $otherApp }
  return @($w | Sort-Object @{e = { if ($_.Title -eq 'Claude') { 0 } elseif ($_.Title -like '*Claude') { 1 } else { 2 } } }, @{e = { -not $_.Visible } }, @{e = { - $_.Area } })
}
function Claude-Ids { @(Get-Process -Name 'claude' -ErrorAction SilentlyContinue | ForEach-Object { [int]$_.Id }) }
function Claude-Main { # if the main window is closed to the tray, another small window of Claude's must not be taken for it
  $all = @(Claude-Windows); $named = @($all | Where-Object { $_.Title -match 'Claude$' }); if ($named.Count) { $all = $named }
  $all | Where-Object { $_.Visible } | Select-Object -First 1
}
function Buttons($handle, $what = $isButton) {
  $c = New-Object System.Windows.Automation.CacheRequest
  $c.Add($AE::NameProperty); $c.Add($AE::IsEnabledProperty)
  $on = $c.Activate()
  try { foreach ($b in $AE::FromHandle($handle).FindAll($TS::Descendants, $what)) { New-Object psobject -Property @{ El = $b; Name = (([string]$b.Cached.Name) -replace '\s+', ' ').Trim(); On = $b.Cached.IsEnabled } } } finally { $on.Dispose() }
}
function Pick($buttons, $patterns, $avoid) {
  foreach ($p in $patterns) { foreach ($b in $buttons) { if ($b.Name.Length -le 40 -and $b.Name -match $p -and -not ($avoid -and $b.Name -match $avoid)) { return $b } } }
  return $null
}
function Press($b) {
  $p = $null
  if ($b.El.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$p)) { $p.Invoke(); return }
  if ($b.El.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$p)) { $p.Toggle(); return }
  throw ('The button "' + $b.Name + '" could not be pressed')
}
# Voice mode is on while its microphone button shows, and off while the button that starts it shows.
function Voice-On($b) { [bool]((Pick $b $onNames $null) -and -not (Pick $b $voiceNames[0..1] $never)) }
function Page-Url($handle) {
  try { foreach ($d in $AE::FromHandle($handle).FindAll($TS::Descendants, $isDocument)) { $p = $null; if ($d.TryGetCurrentPattern($VP, [ref]$p)) { $u = ([string]$p.Current.Value) -replace '[?#].*$', '' -replace '/$', ''; if ($u -match '^https://claude\.ai(/[\w/-]*)?$') { return $u } } } } catch { }
  return ''
}
function Is-New($url) { $url -match '^https://claude\.ai(/new)?$' }
function Open-Link($url) { Start-Process ($url -replace '^https://', 'claude://') }
# A chat has an id at the end of its address. Other pages (projects, settings and so on) do not count.
function Is-Chat($u) { $u -match '^https://claude\.ai/(?!(project|artifact|setting|plugin|customi[sz]e|explore|public|share|library|recents|login|admin)|code/artifact)([\w-]+/)+(?=[\w-]*\d)[\w-]{12,}$' }
function Mask($u) { if ($u -match '^https://claude\.ai/(.*?)([\w-]{4})$' -and (Is-Chat $u)) { return (($Matches[1] -replace '/.*$', '') + '..' + $Matches[2]) }; return ($u -replace '^https://claude\.ai', '' -replace '^$', '(no page)') }   # for the report: enough to tell chats apart, not enough to open one
function Page-Title($handle) { # the chat's own name, which its line in the sidebar also has
  try { foreach ($d in $AE::FromHandle($handle).FindAll($TS::Descendants, $isDocument)) { $p = $null; if ($d.TryGetCurrentPattern($VP, [ref]$p) -and ([string]$p.Current.Value) -match '^https://claude\.ai/') { $n = (([string]$d.Current.Name) -replace '\s+', ' ' -replace '\s*[-|\\/\u2013\u2014\u00B7]\s*Claude$', '').Trim(); if ($n -and $n -notmatch '^(Claude|New chat|New)$') { return $n } } } } catch { }
  return ''
}
# A chat in Claude's own sidebar: pressing it changes the page without pulling Claude to the front, as a link from outside does.
function Press-Chat($handle, $url) {
  try {
    if (Is-New $url) { $n = Pick @(Buttons $handle $isPressable) @('^new chat', '^new$') $null; if ($n) { Press $n; return $true }; return $false }
    $id = ($url -split '/')[-1]; if ($id.Length -lt 12) { return $false }
    foreach ($e in $AE::FromHandle($handle).FindAll($TS::Descendants, $isLink)) { $p = $null; if ($e.TryGetCurrentPattern($VP, [ref]$p) -and ([string]$p.Current.Value) -like "*$id*") { Press (New-Object psobject -Property @{ El = $e; Name = 'a chat' }); return $true } }
  } catch { }
  return $false
}
function Press-Title($handle, $title) { # the same line found by its name, for when it does not say where it leads
  if (-not $title -or $title.Length -lt 3) { return $false }
  try { $hits = @(Buttons $handle $isPressable | Where-Object { $_.Name -eq $title }); if ($hits.Count -eq 1) { Press $hits[0]; return $true } } catch { }   # two chats with one name: better not to guess
  return $false
}
$titles = @{}; $owe = $null      # titles: the names of the chats used here. owe: a window whose chat was cut off before its address was known
function Use-Chat($u) { $script:lastChat = $u; Say 'chat' $u; if ($titles[$u]) { Say 'title' $titles[$u] }; Say 'note' ('your chat is now ' + (Mask $u)) }
function Remember($handle) { # the chat this app last used, so it can go back to it. Says whether it knows now.
  $u = Page-Url $handle; if (-not (Is-Chat $u)) { return $false }
  if ($u -ne $script:lastChat) { Use-Chat $u }
  $n = Page-Title $handle; if ($n -and $n -ne $titles[$u]) { $titles[$u] = $n; Say 'title' $n }
  Note-Chat $u; return $true
}
function Keep-Chat($h, $ms) { # right after a message went off, the page can take a moment to become a chat
  $c = [Diagnostics.Stopwatch]::StartNew()
  do { if (Remember $h) { return $true }; if ([Hc]::Urgent) { $script:owe = $h; return $false }; Start-Sleep -Milliseconds 120 } while ($c.ElapsedMilliseconds -lt $ms -and [Hc]::Alive($h))
  Say 'note' ('could not tell which chat that was; page: ' + (Mask (Page-Url $h))); return $false
}
function Settle-Owed { if ($script:owe) { $o = $script:owe; $script:owe = $null; if ([Hc]::Alive($o)) { [void](Keep-Chat $o 2500) } } }
function Names($b) { @($b | ForEach-Object { $_.Name } | Where-Object { $_ -match '\b(voice|mic|microphone|mute|unmute|stop|end|hang up|send|dictate|listening)\b|^new( chat)?$' -and $_.Length -le 40 } | Select-Object -Unique -Last 20) -join ' | ' }

# ---- the message box ----
function Find-Box($handle) {
  $hit = $null; $any = $null
  try { foreach ($e in $AE::FromHandle($handle).FindAll($TS::Descendants, $isEdit)) { if ($e.Current.Name -match 'prompt|message|reply|claude' -and $e.Current.IsEnabled) { $hit = $e } elseif ($e.Current.IsEnabled -and $e.Current.Name -notmatch 'search') { $any = $e } } } catch { }
  if ($hit) { return $hit }; return $any
}
# What is really written in the box, without its grey "Listening... or type a message".
function Words-In($box) {
  $p = $null; if (-not $box -or -not $box.TryGetCurrentPattern($VP, [ref]$p)) { return '' }
  $t = (([string]$p.Current.Value) -replace '\s+', ' ').Trim()
  if ($t -match '^(listening|speaking|thinking|connecting|starting|reply|ask|write|type|how can i help|message)\b.{0,60}(to send\)|a message|to claude|today\??|\.\.\.)$') { return '' }
  return $t
}
function Box-Words($handle) { try { return Words-In (Find-Box $handle) } catch { return '' } }
function Fill-Box($handle, $text) { # puts the words in without needing the keyboard
  $e = Find-Box $handle; if (-not $e) { return $false }; $p = $null
  try { if (-not $e.TryGetCurrentPattern($VP, [ref]$p) -or $p.Current.IsReadOnly) { return $false }; $p.SetValue($text); return $true } catch { return $false }
}
function Focus-Box($handle) { $e = Find-Box $handle; if ($e) { try { $e.SetFocus() } catch { } } }
function Squash($t) { ([string]$t) -replace '\s+', '' }

# ---- the stage: Claude's window while the pop-up works. Out of sight meanwhile, and put back the way it was after ----
$stage = $null; $wasAway = $false
function Stage-On($h, $fore, $opened) { # fore: what was in front before; opened: Claude had to be opened for this, so it is put away again after
  if ($script:stage -and $script:stage.h -ne $h) { Stage-Off $false }
  if (-not $script:stage) {
    if (-not $fore) { $fore = [Hc]::Foreground() }; $view = $(if ($opened) { 0 } else { [Hc]::InView($h) })
    $script:stage = @{ h = $h; keep = $view -ge .25; away = $script:wasAway; iconic = [bool]($opened -or [Hc]::Iconic($h)); front = ($fore -eq $h); held = ($fore -eq $h); before = $fore; home = ''; draft = ''; jumped = 0; jumps = 0; inBar = $false; above = $(if ($view -ge .25) { [Hc]::Above($h) } else { [IntPtr]::Zero }) }
    $script:wasAway = $false; Say 'note' ('Claude''s window: ' + $(if ($script:stage.keep) { 'in view, so it stays there' } elseif ($script:stage.away) { 'closed to the clock' } elseif ($script:stage.iconic) { 'minimized' } else { 'behind other windows' }))
    [Hc]::WakeAccessibility($h)
  }
  if ($script:stage.keep) { return }     # you had it open where you could see it: it stays as it is
  if (-not [Hc]::Veil($h) -and -not $script:veilFail) { $script:veilFail = $true; Say 'note' 'could not make the Claude window see-through' }
  [Hc]::Unseen($h)
}
# Which page the person was on, and anything half typed there. Called just before leaving that page.
function Note-Home {
  $s = $script:stage; if (-not $s -or $s.iconic -or $s.home) { return }
  $u = Page-Url $s.h; if ((Is-Chat $u) -or $u -match '/project/[\w-]+$') { $s.home = $u } elseif (Is-New $u) { $s.home = 'https://claude.ai/new' } else { return }
  $s.draft = Box-Words $s.h; if ((Is-New $s.home) -and -not $s.draft) { $s.home = '' }
}
function Hold-Back { $s = $script:stage; if ($s) { [Hc]::KeepBack($s.h, $(if ($s.inBar) { [Bar]::Handle } else { $s.before }), -not $s.keep, $s.above) } }
function Stage-Off($show) {
  if ($script:owe) { # first find out which chat that was, because its page is left now
    if ($show) { [void](Remember $script:owe); $script:owe = $null } else { Settle-Owed; if ($script:owe) { if (-not [Hc]::Closed) { return }; $script:owe = $null } }
  }
  $s = $script:stage; $script:stage = $null; if (-not $s -or -not [Hc]::Alive($s.h)) { return }
  if ($show) { [Hc]::Reveal($s.h); return }
  # who should have the front afterwards: whatever the person is in by now, or else what they were in before
  $fore = [Hc]::Foreground(); $to = $(if (-not (Ours $fore $s.h)) { $fore } elseif (-not $s.front) { $s.before } else { [IntPtr]::Zero }); if ($to -eq [Bar]::Handle) { $to = [IntPtr]::Zero }
  if ($s.iconic) { Give-Front $s $to; if ($s.away) { [Hc]::PutAway($s.h) } else { [Hc]::Tuck($s.h) }; [Hc]::Unveil($s.h); Give-Front $s $to; return }
  if ($s.home -and (Page-Url $s.h) -ne $s.home) {
    $soft = Press-Chat $s.h $s.home; if (-not $soft) { Open-Link $s.home }
    for ($i = 0; $i -lt 45; $i++) {
      if ($soft -and $i -eq 15) { $soft = $false; Open-Link $s.home }
      Start-Sleep -Milliseconds 100; Give-Front $s $to
      if ([Hc]::Urgent -and -not [Hc]::Closed) { $script:stage = $s; return }       # something new to do first: it goes back afterwards
      $u = Page-Url $s.h; if ($u -eq $s.home -or ((Is-New $u) -and (Is-New $s.home))) { break }
    }
    if ($s.draft) { Start-Sleep -Milliseconds 300; if (-not (Box-Words $s.h)) { [void](Fill-Box $s.h $s.draft) } }
    if ($to -ne [IntPtr]::Zero) { for ($i = 0; $i -lt 5; $i++) { Start-Sleep -Milliseconds 80; Give-Front $s $to } }
  }
  Give-Front $s $to; [Hc]::Unveil($s.h)
  if ($to -eq [IntPtr]::Zero -and $s.front) { [void][Hc]::Front($s.h) }
}
function Ours($f, $h) { $f -eq $h -or $f -eq [Bar]::Handle -or $f -eq [IntPtr]::Zero }
function Give-Front($s, $to) { if ($to -eq [IntPtr]::Zero) { return }; $f = [Hc]::Foreground(); if ($f -eq $s.h) { [Hc]::KeepBack($s.h, $to, -not $s.keep, $s.above) } elseif ((Ours $f $s.h) -and $f -ne $to) { [void][Hc]::Back($to, $s.h) } }
function Let-Go($h) { if ($script:stage) { return }; if ($script:wasAway -and $h) { [Hc]::PutAway($h) }; $script:wasAway = $false; Uncover-All }   # it was made see-through before it came up, but nothing is going to be done with it
function Uncover-All { foreach ($o in [Hc]::Windows()) { if ([Hc]::Veiled($o.Handle)) { [Hc]::Unveil($o.Handle); Say 'note' 'put a hidden Claude window back' } } }
# Claude came to the front: by itself just after something was done to it, or because the person wants to see it?
function Mind-Front($since) {
  [Hc]::Watch()
  $s = $script:stage; if (-not $s) { return }; $f = [Hc]::Foreground(); $n = Now
  if ($f -ne $s.h) { $s.inBar = $f -eq [Bar]::Handle; if (-not $s.inBar -and [Hc]::Real($f)) { $s.before = $f; if ([Hc]::Idle() -lt 1500) { $s.front = $false } } }   # where you are now is where you go back to
  if ($s.keep) { # it was in view already: only the keyboard matters
    if ([Hc]::Iconic($s.h)) { $s.keep = $false; $s.iconic = $true; Say 'note' 'you minimized Claude, it goes on out of sight'; if ([Hc]::Veil($s.h)) { [Hc]::Unseen($s.h) }; return }
    if ($f -ne $s.h) { $s.held = $false } elseif (-not $s.held) { if ($n - $since -gt 1200 -and [Hc]::Idle() -lt 1200 -and ([Hc]::Over($s.h) -or [Hc]::ByHand())) { $s.held = $true; $s.front = $true; $s.home = ''; $s.draft = '' } else { Hold-Back } }
    return
  }
  if ([Hc]::Iconic($s.h)) { Say 'note' 'you clicked Claude on the taskbar'; Stage-Off $true; return }
  if ($f -ne $s.h) { $s.held = $false; return }
  if ($s.held) { return }
  # by itself, unless the mouse is on the taskbar, or it was brought up again and again
  $typing = [Bar]::SinceKey -lt 2500
  if ($s.jumped -and $n - $s.jumped -gt 6000) { $s.jumps = 0 }; if (-not $s.jumped -or $n - $s.jumped -gt 700) { $s.jumps++ }
  if ($n - $since -gt 2500 -and -not $typing -and ([Hc]::ByHand() -or ($s.jumps -ge 4 -and [Hc]::Idle() -lt 1200))) { Say 'note' 'you opened the Claude window'; Stage-Off $true; return }
  if (-not $s.jumped) { Say 'note' 'Claude came up by itself, put it back' }; $s.jumped = $n; Hold-Back
}

# ---- moving around in Claude ----
function Quit { [Bar]::Cancelled }
function Wait-Page($h, $test, $ms) {
  $c = [Diagnostics.Stopwatch]::StartNew()
  while ($c.ElapsedMilliseconds -lt $ms) { Hold-Back; if (Quit) { return $false }; if (& $test (Page-Url $h)) { return $true }; Start-Sleep -Milliseconds 90 }
  return $false
}
function Go-New($h, $b) {
  Settle-Owed; $script:owe = $null
  $isNew = { param($u) Is-New $u }
  if (Is-New (Page-Url $h)) { return $true }
  Note-Home; if (-not $b) { try { $b = @(Buttons $h $isPressable) } catch { $b = @() } }
  $n = Pick $b @('^new chat', '^new$') $null
  if ($n) { try { Press $n } catch { $n = $null } }
  if ($n -and (Wait-Page $h $isNew 2500)) { return $true }
  if (Quit) { return $false }
  Open-Link 'https://claude.ai/new'; return (Wait-Page $h $isNew 6000)
}
function Go-Chat($h) { # back to your last Hey Claude chat, whichever way gets there
  Settle-Owed; $script:owe = $null; $script:lost = $false
  if (-not $script:lastChat) { Say 'note' 'same chat: there is none yet'; return $false }
  $goal = $script:lastChat; $there = { param($u) $u -eq $goal }
  if ((Page-Url $h) -eq $goal) { Say 'note' ('same chat: already in ' + (Mask $goal)); Wait-Loaded $h; return $true }
  Note-Home; $tried = @(); $old = ''; try { $old = (Read-Chat $h).saidKey } catch { }
  foreach ($way in 'sidebar', 'name', 'link') {
    if (Quit) { return $false }; $did = $false
    if ($way -eq 'sidebar') { $did = Press-Chat $h $goal } elseif ($way -eq 'name') { $did = Press-Title $h $titles[$goal] } else { Open-Link $goal; $did = $true }
    if ($did) { $tried += $way; if (Wait-Page $h $there $(if ($way -eq 'link') { 6000 } else { 1800 })) { Say 'note' ('same chat: ' + (Mask $goal) + ' by ' + $way); Wait-Loaded $h $old; return $true } }
  }
  if (-not (Quit)) { $script:lost = $true; Say 'note' ('same chat: could not get to ' + (Mask $goal) + ' by ' + ($tried -join ', ') + '; page: ' + (Mask (Page-Url $h))) }
  return $false
}
$lost = $false
function Wait-Loaded($h, $old) { # its old messages have to be there first, so none of them is taken for the new answer. old: the last message of the page before
  $c = [Diagnostics.Stopwatch]::StartNew()
  while ($c.ElapsedMilliseconds -lt 3000) { if (Quit) { return }; try { $k = (Read-Chat $h).saidKey; if ($k -and ($k -ne $old -or $c.ElapsedMilliseconds -gt 1200)) { break } } catch { }; Hold-Back; Start-Sleep -Milliseconds 120 }
  if ($old -ne $null) { Start-Sleep -Milliseconds 250 }
}
# Its main window, starting Claude first if it is not open. If it was closed to the clock, it is made see-through before it comes up.
function Find-Claude($want) {
  $script:wasAway = $false; $hid = $null; $w = Claude-Main; if ($w) { return $w.Handle }
  $go = $(if ($want -eq 'current' -and $script:lastChat) { $script:lastChat } else { 'https://claude.ai/new' })
  if ($want -and $want -notlike 'full*') { $hid = @(Claude-Windows | Where-Object { -not $_.Visible -and $_.Title -match 'Claude$' -and $_.Area -gt 90000 }) | Select-Object -First 1; if ($hid -and [Hc]::Veil($hid.Handle)) { $script:wasAway = $true } }
  try { Open-Link $go } catch { Uncover-All; return $null }; $c = [Diagnostics.Stopwatch]::StartNew()   # no Claude on this PC
  while ($c.ElapsedMilliseconds -lt 45000) { if (Quit) { Let-Go $(if ($hid) { $hid.Handle }); return $null }; Start-Sleep -Milliseconds 120; $w = Claude-Main; if ($w) { if ($hid -and $hid.Handle -ne $w.Handle) { [Hc]::Unveil($hid.Handle); $script:wasAway = $false }; return $w.Handle } }
  $script:wasAway = $false; Uncover-All; return $null
}

# ---- voice: starting it, and hanging up for real ----
function Start-Voice($h, $ms) { # presses the voice button and waits until Claude's microphone is on. Says how it went.
  $c = [Diagnostics.Stopwatch]::StartNew(); $presses = 0; $at = 0; $b = @()
  while ($c.ElapsedMilliseconds -lt $ms) {
    Hold-Back; if (Quit) { return @{ how = 'quit'; names = '' } }
    try { $b = @(Buttons $h $isPressable) } catch { Start-Sleep -Milliseconds 200; continue }
    $m = Pick $b $mutedNames $null; if ($m -and (Voice-On $b)) { Press $m; Start-Sleep -Milliseconds 300; continue }
    if (Voice-On $b) { return @{ how = 'on'; names = (Names $b) } }
    $v = Pick $b $voiceNames $never
    if ($v -and $v.On -and $presses -lt 3 -and ($presses -eq 0 -or $c.ElapsedMilliseconds - $at -gt 3000)) { try { Press $v; $presses++; $at = $c.ElapsedMilliseconds } catch { } }
    Start-Sleep -Milliseconds 70
  }
  return @{ how = $(if ($presses) { 'pressed' } elseif ($b.Count) { 'nobutton' } else { 'nowindow' }); names = (Names $b) }
}
# Pressing Stop once is not proof. This looks whether voice mode is really over, and tries the other ways if it is not.
function Hang-Up($h) {
  $did = @(); $b = @(); if (-not [Hc]::Alive($h)) { return $true }
  for ($try = 0; $try -lt 5; $try++) {
    try { $b = @(Buttons $h) } catch { $b = @() }
    if ($b.Count -and -not (Voice-On $b)) { Say 'note' ('hung up' + $(if ($did.Count) { ' by ' + ($did -join ', then ') } else { ': it was off already' })); return $true }
    if ($try -lt 2) {
      $x = Pick $b $stopNames 'response|generat|shar'
      if ($x) { try { Press $x; $did += ('pressing "' + $x.Name + '"') } catch { $did += 'a press that failed' } } else { $did += 'no Stop button' }
    } elseif ($try -eq 2) { # Esc in the message box ends it too
      $f = [Hc]::Foreground(); if ([Hc]::Front($h)) { Focus-Box $h; Start-Sleep -Milliseconds 120; [void][Hc]::PressKey($h, 0x1B); $did += 'Esc' }; if ($f -ne $h) { $s = $script:stage; [Hc]::KeepBack($h, $f, -not ($s -and $s.keep), $(if ($s) { $s.above } else { [IntPtr]::Zero })) }
    } elseif ($try -eq 3) { Note-Home; Open-Link 'https://claude.ai/new'; $did += 'leaving the chat' }   # better than leaving the microphone open
    for ($i = 0; $i -lt 12; $i++) { Start-Sleep -Milliseconds 110; Hold-Back; try { $b = @(Buttons $h) } catch { $b = @() }; if ($b.Count -and -not (Voice-On $b)) { break } }
  }
  Say 'nostop' (($did -join ', then ') + '; buttons: ' + (Names $b)); return $false
}

# ---- reading the conversation ----
$whenLabel = '^(\d{1,2}:\d{2}( ?[AP]M)?|just now|now|yesterday|a moment ago|(an?|\d+) (second|minute|hour|day|week|month|year)s? ago)$'
$opening = '([' + [char]0x201C
function Join-Text($texts, $live) { # puts the pieces of a message back together, with its lines
  $sb = New-Object Text.StringBuilder; $bottom = $null; $tall = 0
  foreach ($e in $texts) {
    $n = ([string]$e.Cached.Name).Trim(); if (-not $n -or $n -match $whenLabel) { continue }
    $r = $e.Cached.BoundingRectangle; $known = -not $r.IsEmpty -and $r.Height -gt 0
    if ($sb.Length) {
      $gap = if ($known -and $bottom -ne $null) { $r.Top - $bottom } else { -999 }
      if ($gap -ge $(if ($live) { [Math]::Max(9, .55 * [Math]::Min($tall, $r.Height)) } else { -3 })) { [void]$sb.Append("`n") }
      elseif ($n -notmatch '^[.,;:!?%)\]\u2019\u201D]' -and -not $opening.Contains($sb.ToString($sb.Length - 1, 1))) { [void]$sb.Append(' ') }
    }
    [void]$sb.Append($n); if ($known) { $bottom = $r.Bottom; $tall = $r.Height }
  }
  return $sb.ToString()
}
function Read-Chat($handle) {
  $c = New-Object System.Windows.Automation.CacheRequest
  $c.Add($AE::NameProperty); $c.Add($AE::ControlTypeProperty); $c.Add($AE::IsEnabledProperty); $c.Add($AE::BoundingRectangleProperty)
  $r = @{ on = $false; off = $false; ask = $false; streaming = $false; said = ''; saidKey = ''; reply = ''; how = 0 }
  $msgs = New-Object Collections.ArrayList
  $use = $c.Activate()
  try {
    foreach ($e in $AE::FromHandle($handle).FindAll($TS::Descendants, $isButtonOrGroup)) {
      $n = ([string]$e.Cached.Name).Trim(); if (-not $n) { continue }
      if ($e.Cached.ControlType -eq $CT::Button) {
        if ($n.Length -gt 40) { continue }
        foreach ($p in $onNames) { if ($n -match $p) { $r.on = $true } }
        if ($n -match $voiceNames[0]) { $r.off = $true }
        if ($n -match $askNames) { $r.ask = $true }
      } elseif ($n -match '^Message \d+' -or $n -eq 'Currently streaming message') { [void]$msgs.Add($e) }
    }
    for ($i = $msgs.Count - 1; $i -ge 0 -and $i -ge $msgs.Count - 4 -and -not ($r.said -and $r.reply); $i--) {
      $live = $msgs[$i].Cached.Name -match 'streaming'
      $t = @($msgs[$i].FindAll($TS::Descendants, $isText)); $first = ''
      foreach ($x in $t) { $first = ([string]$x.Cached.Name).Trim(); if ($first) { break } }
      if (-not $first) { if ($live) { $r.streaming = $true }; continue }
      $mine = -not $live -and $first -like 'You said: *'
      if ($live) { $r.streaming = $true } else {
        $rest = @($t | Where-Object { ([string]$_.Cached.Name) -notmatch '^\s*(You said|Claude responded): ' })
        if (@($rest | Where-Object { ([string]$_.Cached.Name).Trim() -and ([string]$_.Cached.Name).Trim() -notmatch $whenLabel }).Count) { $t = $rest }
      }
      $text = (Join-Text $t $live) -replace '^(You said|Claude responded): ', ''
      if ($mine) { if (-not $r.said) { $r.said = $text -replace '\s+', ' '; $r.saidKey = ($msgs[$i].Cached.Name -replace ' of \d+.*$', '') + '|' + $r.said } } elseif (-not $r.reply -and -not $r.said) { $r.reply = $text }
    }
    $r.how = $msgs.Count
    if ($msgs.Count -eq 0) { # messages are not grouped the usual way: go by the hidden "You said" and "Claude responded" labels instead
      $t = @($AE::FromHandle($handle).FindAll($TS::Descendants, $isText) | ForEach-Object { ([string]$_.Cached.Name).Trim() } | Where-Object { $_ })
      $u = -1; for ($i = $t.Count - 1; $i -ge 0; $i--) { if ($t[$i] -like 'You said: *') { $u = $i; break } }
      if ($u -ge 0) {
        $r.said = $t[$u].Substring(10); $r.saidKey = "$(@($t | Where-Object { $_ -like 'You said: *' }).Count)|" + $r.said; $r.how = -1
        $skip = '^(Claude is AI.*|Claude can make mistakes.*|Listening.*|Thinking.*|Speaking.*|Reply.*|Write your prompt.*|How can I help.*)$'
        $after = @(for ($i = $u + 1; $i -lt $t.Count; $i++) { $t[$i] }) | Where-Object { $_ -notmatch $skip -and $_ -notmatch $whenLabel -and -not $r.said.Contains($_) }
        $lab = $after | Where-Object { $_ -like 'Claude responded: *' } | Select-Object -Last 1
        if ($lab) { $r.reply = $lab.Substring(18) } else { $r.reply = (($after | Select-Object -Unique) -join ' ') -replace '\s+', ' ' }
      }
    }
  } finally { $use.Dispose() }
  return $r
}

# ---- out of Claude for now? Looks for Claude's own notice, never inside the messages of a chat ----
$limitWords = '((5-hour|five-hour|session|weekly|daily|usage|message|messages) limit reached|you.ve (hit|reached) (your|the)[^.?!]{0,60}limit)([^?]{0,140})'
function Limit-Seen($h) {
  try {
    $root = $AE::FromHandle($h); $c = New-Object System.Windows.Automation.CacheRequest; $c.Add($AE::NameProperty); $use = $c.Activate(); $said = @{}
    try {
      foreach ($g in $root.FindAll($TS::Descendants, $isButtonOrGroup)) { if ($g.Cached.Name -match '^Message \d+' -or $g.Cached.Name -eq 'Currently streaming message') { foreach ($x in $g.FindAll($TS::Descendants, $isText)) { $said[[string]$x.Cached.Name] = 1 } } }
      $rest = @($root.FindAll($TS::Descendants, $isText) | ForEach-Object { [string]$_.Cached.Name } | Where-Object { $_.Trim() -and -not $said.ContainsKey($_) }) -join ' '
    } finally { $use.Dispose() }
    if ($rest -match $limitWords) { $m = $Matches[0]; if ($m -notmatch '(now |you.re )using (extra usage|usage credits|credits)') { return $m } }
  } catch { }
  return ''
}
function Limited($text) { Say 'limit' $text }
# While Claude should be answering but is not: is that why?
function Mind-Limit($t, $now) {
  if ($t.reply -or $now - $t.saidAt -lt 1500 -or $now - $t.limAt -lt 3000) { return $false }
  $t.limAt = $now; $m = Limit-Seen $t.h; if (-not $m -or ($t.lim0 -and $now - $t.saidAt -lt 12000)) { return $false }
  End-Talk 'out of usage'; Limited $m; return $true
}

# ---- a conversation: spoken in the pop-up, in the background or in the full window, or typed in the pop-up ----
$talk = $null; $lone = 0      # lone: until when a short message from the app stays up
function Message($text, $ms) { [Bar]::Show(); [Bar]::Hint($text); [Bar]::State('note'); $script:lone = (Now) + $ms }
function Log-Talk { $t = $script:talk; if ($t.said -and $t.reply) { $sep = [string][char]31; Say 'talk' ($t.said + $sep + ($t.reply -replace "`n", [string][char]30) + $sep + (Page-Url $t.h)) } }
function End-Talk($why, $again) {
  $t = $script:talk; if (-not $t) { return }; $script:talk = $null; $ok = $true
  if (-not $again) { [Bar]::Hide() }; [Bar]::Left(-1); [Sound]::Rest()
  $used = [bool]$(if ($t.typed) { $t.sent } else { $t.said }); if ($used -and -not $t.kept) { $t.kept = Remember $t.h }
  if (-not $t.typed) { Say 'note' ('messages found: ' + $t.how + '; answers shown: ' + $t.shown + '; heard Claude: ' + $t.heard); $ok = Hang-Up $t.h }
  Say 'ended' $why
  if ($used -and -not $t.kept) { if ($again) { $script:owe = $t.h } else { [void](Keep-Chat $t.h 4000) } }   # closed quickly? The chat still counts as your last one
  if (-not $ok) { Stage-Off $true; Message 'I could not hang up. Press Stop in Claude.' 9000 }      # never leave a live microphone out of sight
  elseif (-not $again) { Stage-Off $false }
}
function New-Talk($h, $view) {
  $k = ''; $p = ''; $w = ''; try { $r = Read-Chat $h; $k = $r.saidKey; $p = $r.reply; $w = Box-Words $h } catch { }
  $n = Now
  return @{ h = $h; view = $view; typed = $false; key = $k; reply = $p; said = ''; live = $w; at = $n; real = $n; ready = $n; busy = $false; saidAt = 0; first = 0; streamed = 0; sawStream = $false; heard = $false
    miss = 0; gone = 0; bye = $false; ask = $false; how = 0; shown = 0; box = $false; spoke = 0; began = 0; grey = 0; long = $false; guessFrom = 0; opening = $true; turns = 0; left = 0; kept = $false; keptAt = 0; limAt = 0; lim0 = [bool](Limit-Seen $h) }
}
function Left-It($t) { # Claude is in view and you went to another chat in it: what is said there is not part of this conversation
  $s = $script:stage; if (-not $t.kept -or -not $s -or -not $s.keep -or (-not $s.held -and -not $t.left)) { return $false }
  if ((Page-Url $t.h) -eq $script:lastChat) { $t.left = 0; return $false }; if (-not $t.left) { $t.left = Now }; return $true
}
function Mind-Chat($t, $now) { if (-not $t.kept -and $now - $t.keptAt -gt 500) { $t.keptAt = $now; $t.kept = Remember $t.h } }   # as soon as there is a chat, not only at the end
function Begin-Voice($mode, $view, $skipFull, $pad) {
  if ($skipFull) { $f = [Hc]::FullScreen(); if ($f) { Say 'skip' $f.Trim(); return } }
  Say 'go' ''; $c = [Diagnostics.Stopwatch]::StartNew(); $full = $view -eq 'full'
  if ($view -eq 'bar') { [Bar]::Show(); [Bar]::State('open') } else { [Bar]::Quiet() }
  $fore = [Hc]::Foreground(); $w = Claude-Main; $h = $(if ($w) { $w.Handle } else { $null }); $b = @(); $opened = -not $h
  if ($h) {
    # Already in a voice chat of your own? Then leave it alone: changing the page or ending it here would cut you off.
    [Hc]::WakeAccessibility($h); try { $b = @(Buttons $h $isPressable) } catch { }
    if (Voice-On $b) {
      $m = Pick $b $mutedNames $null; if ($m) { try { Press $m } catch { } }
      Say 'already' ''; if ($full) { [void][Hc]::Front($h) } elseif ($view -eq 'bar') { Message 'You are already in a voice chat with Claude. Press Stop there first.' 5000 }; return
    }
  } else { $h = Find-Claude $(if ($full) { 'full' } else { $mode }); if (-not $h) { [Bar]::Hide(); if (Quit) { Say 'ended' 'closed before it started' } else { Say 'nowindow' ''; Message 'I could not find Claude. Open the Claude app and sign in, then try again.' 7000 }; return }; [Hc]::WakeAccessibility($h); $b = @() }
  if ($full) { if ($script:stage) { Stage-Off $true }; [void][Hc]::Front($h) } else {
    Stage-On $h $fore $opened
    if ($stage.held -and $view -eq 'bar' -and -not $stage.keep) { $stage.before = [Bar]::Handle; [void][Hc]::Front([Bar]::Handle); $stage.held = [Hc]::Foreground() -eq $h }   # Claude was in front: the pop-up takes the keyboard, so nothing lands in a hidden window
  }
  [Hc]::HoldFront($true)
  try {
    $there = $false
    if ($mode -ne 'new') { $there = Go-Chat $h }
    if (-not $there -and -not (Quit)) { $there = Go-New $h $b }
    $got = Start-Voice $h 14000
  } finally { [Hc]::HoldFront($false); Hold-Back }
  if ($got.how -eq 'on' -or $got.how -eq 'pressed') { $script:hot = $true }
  if (Quit) { [void][Bar]::TakeClick(); [void](Hang-Up $h); Say 'ended' 'closed before it started'; Stage-Off $false; return }
  if ($got.how -ne 'on') { $m = Limit-Seen $h; [Bar]::Hide(); Stage-Off $false; if ($m) { Limited $m } else { Say $got.how $got.names }; return }
  if (-not $full) { Start-Sleep -Milliseconds $pad }                # the button changes before Claude really hears anything
  $script:talk = New-Talk $h $view; [Sound]::Follow(@(Claude-Ids)); [Bar]::State('listen'); if ($mode -ne 'new' -and $script:lost) { [Bar]::Hint('I could not open your last chat, so this is a new one') }
  Say 'ok' ([string]$c.ElapsedMilliseconds + ' ms'); Say 'note' ('voice buttons: ' + $got.names)
}
# What the person can say instead of pressing something. Only a whole sentence counts, so "thank you for the tip about pipes" does not.
$lead = "((ok(ay)?|oh|ah|aw|alright|all right|great|perfect|good|cool|nice|no|yeah|yes|well|so|and|um|hey|please|claude|cloud|clod)\W+)*"
$tail = "(\W+(for now|for today|for that|for (your|the|all your) help|now|so much|very much|a lot|again|please|then|thanks|thank you|claude|cloud|clod|clause|bye))*\W*$"
$stopWords = "(end|close|stop|leave|exit|finish|disconnect|hang up)( (of|on))?( (the|this|our))? ?(chat|call|conversation|voice( chat| mode)?|now|claude)?\W*$|\b(end|close|stop|leave|exit|finish) (of |on )?(the |this |our )?(chat|call|conversation|voice)|\b(end|finish|close) (it|this)\b|hang up|disconnect|stop listening"
$byeWords = "^\W*" + $lead + "((" + (@(
  "(that is|that's|thats|that will be|that'll be) (all|it|everything)", "(i'm|i am|we're|we are) (all )?(done|finished|good)", "all done", "nothing else",
  "(it's |this is )?(the )?end (of )?(the |this |our )?(chat|call|conversation|voice( chat| mode)?)", "((you|we) (can|could|may) |let's |please )?(now )?(end|close|stop|leave|exit|finish|hang up)( on)? (the |this |our )?(chat|call|conversation|voice( chat| mode)?)", "hang up", "disconnect", "(end|finish|close) (it|this)( here| now)?", "(you|we) (can|could|may) (hang up|stop|leave|go)( now)?",
  "(thanks?|thank you)( (so|very) much| a lot)?", "(i )?(really |do )?appreciate( (it|that|you|your help|this))?", "good ?bye", "bye( bye)?", "see you( later)?", "talk to you later", "stop listening", "never ?mind") -join "|") + ")" + $tail.Replace("*\W*$", "*") + "\W*)+$"
$anewWords = "^\W*" + $lead + "((can|could) (you|we) |let's |i want to )?(start|open|begin|make|create|starting|go to)?( up)?( |^)?(a |an |the )?(brand )?(new|another|fresh|different) (chat|conversation|one)(\W+((and|or) )?(start|open|begin) (a |an )?(new|another|fresh) (chat|conversation|one))*" + $tail
$backWords = "^\W*" + $lead + "((can|could) (you|we) |let's |i want to )?(go|take me|bring me|get|switch|return|come)? ?(back )?(to )?(the |my |our )?(last|previous|earlier|old|other) (chat|conversation|one)" + $tail
function Like($t, $p) { try { [regex]::IsMatch($t, $p, [Text.RegularExpressions.RegexOptions]::None, [TimeSpan]::FromMilliseconds(250)) } catch { $false } }
function Order-In($text) { # which order this is, if it is one: new, back, end (hang up at once) or bye (let Claude answer, then hang up)
  $t = ([string]$text).Trim().ToLowerInvariant() -replace [string][char]0x2019, "'"; if (-not $t -or $t.Length -gt 140) { return '' }
  if ($t -match 'new|another|fresh|different' -and (Like $t $anewWords)) { return 'new' }
  if ($t -match 'back|last|previous|earlier' -and (Like $t $backWords)) { return 'back' }
  if (Like $t $byeWords) { if ($t -match $stopWords) { return 'end' }; return 'bye' }
  return ''
}
# "Go back to the last conversation": the newest chat used here before the one on screen
$chats = New-Object Collections.ArrayList
function Note-Chat($u) { if (Is-Chat $u) { $chats.Remove($u); $chats.Insert(0, $u); while ($chats.Count -gt 12) { $chats.RemoveAt($chats.Count - 1) } } }
function Chat-Before($now) { foreach ($u in $chats) { if ($u -ne $now) { return $u } }; return '' }
function Follow-Voice {
  $t = $script:talk; $h = $t.h; $bar = $t.view -eq 'bar'
  if ([Bar]::Cancelled -and $t.view -ne 'full') { [void][Bar]::TakeClick(); End-Talk 'closed'; return }
  $click = [Bar]::TakeClick()
  if ($click -eq 'open') { Say 'note' 'opened in full'; $t.view = 'full'; [Bar]::Hide(); if ($script:stage) { Stage-Off $true } else { [void][Hc]::Front($h) }; $bar = $false }   # still watched, so it is hung up when you are done
  Mind-Front $t.ready
  if (Left-It $t) { if ((Now) - $t.left -gt 2500) { End-Talk 'you went to another chat in Claude' }; return }
  try { $r = Read-Chat $h } catch { $r = @{ on = $false; off = $false } }
  $now = Now
  if (-not $r.on -or $r.off) { # a flicker of the buttons is not the end: only the button that starts voice mode proves it is off
    $t.miss++; if (-not $t.gone) { $t.gone = $now }
    if ($r.off -and $t.miss -ge 6 -and $now - $t.gone -gt 1200 -and -not $t.lim0) { $m = Limit-Seen $h; if ($m) { End-Talk 'out of usage'; Limited $m; return } }
    if ($r.off -and $t.miss -ge 6 -and $now - $t.gone -gt 1200) { End-Talk ('voice mode closed in Claude, ' + $(if ([Hc]::Idle() -lt 3000) { 'with the mouse or keyboard in use' } else { 'by itself' })) } elseif ($now - $t.gone -gt 15000) { $n = ''; try { $n = Names @(Buttons $h) } catch { }; Say 'note' ('lost sight of voice mode; buttons: ' + $n); End-Talk 'lost sight of voice mode' }
    return
  }
  $t.miss = 0; $t.gone = 0; $t.how = $r.how
  $quiet = [Sound]::QuietFor; $loud = $quiet -ge 0 -and $quiet -lt 900; if ($loud) { $t.heard = $true }
  if ($loud -and -not $(if ($t.first) { $now - $t.first -lt 9000 + $t.reply.Length * 110 } else { $now - $t.saidAt -lt 30000 })) { $loud = $false; $quiet = 9999 }   # some other sound of Claude's: only trust it while an answer could still be going
  $live = Box-Words $h; if ($r.streaming) { $t.sawStream = $true; $t.streamed = $now }

  if ($r.ask -ne $t.ask) { # Claude is waiting for a yes: only the person can give it, so point them to it
    $t.ask = $r.ask; $t.at = $now; if ($r.ask) { if ($t.view -ne 'full') { if (-not $bar) { [Bar]::Show() }; [Bar]::State('ask'); Say 'ask' '' } } elseif (-not $bar) { [Bar]::Hide() } else { [Bar]::State($(if ($t.busy) { 'think' } else { 'listen' })) }
  }
  $show = -not $t.ask
  # what you are saying right now, as Claude hears it
  if ($live -ne $t.live) {
    $t.live = $live
    if ($live) { $t.at = $t.real = $now; $t.box = $true; $t.guessFrom = 0; $t.spoke = 0; if ($t.busy -and -not $loud) { $t.busy = $false }; if (-not $t.busy) { [Bar]::Hint(''); [Bar]::You($live, $true); if ($show) { [Bar]::State('listen') } } }
  }
  # what you said, once you are done
  if ($r.saidKey -and $r.saidKey -ne $t.key) {
    $t.key = $r.saidKey; $t.said = $r.said; $t.reply = ''; $t.first = 0; $t.at = $t.real = $t.saidAt = $now; $t.busy = $true; $t.guessFrom = 0; Say 'said' ''
    if ($t.opening) { $t.opening = $false; if ($t.began) { $n = @($r.said -split ' ').Count; $early = $t.began - $t.ready   # were the first words cut off? This is how the app learns how long Claude needs
      Say 'note' ('you started ' + $early + ' ms after ready; Claude wrote ' + $n + ' of about ' + $t.grey + ' words')
      if ($t.grey -ge 4 -and $n -lt $t.grey * 0.6) { Say 'pace' 'slower' } elseif ($early -lt 900) { Say 'pace' 'faster' } } }
    $t.spoke = 0; [Bar]::Hint(''); [Bar]::You($r.said, $false); if ($show) { [Bar]::State('think') }
    $order = Order-In $r.said
    if ($order -eq 'new') { $script:anew = 'new', $t.view; End-Talk 'you asked for a new chat' $true; return }
    if ($order -eq 'back') { [void](Remember $h); $to = Chat-Before (Page-Url $h); if ($to) { Use-Chat $to; $t.kept = $true; $script:anew = 'current', $t.view; End-Talk 'you asked for the last chat' $true; return }; Say 'note' 'no earlier chat to go back to' }
    if ($order -eq 'end') { End-Talk 'you ended the conversation'; return }
    $t.bye = $order -eq 'bye'
  }
  if ($t.said) { Mind-Chat $t $now }
  # what Claude answers
  if ($r.reply -and $r.reply -ne $t.reply -and ($r.saidKey -eq $t.key)) {
    if (-not $t.busy -and ($r.streaming -or $loud) -and -not $live) { $t.busy = $true; $t.saidAt = $now; $t.first = 0; Say 'said' '' }     # Claude goes on by itself
    $t.reply = $r.reply; if ($t.busy -and -not $t.first) { $t.first = $now; $t.shown++ }
    if ($t.said) { [Bar]::Claude($r.reply); if ($t.busy -and $show) { [Bar]::State('answer') } elseif (-not $t.busy) { Log-Talk } }
    if ($t.busy) { $t.real = $now }
  }
  if ($t.bye -and -not $t.reply -and -not $loud -and -not $r.streaming -and $now - $t.saidAt -gt 8000) { End-Talk 'you said goodbye'; return }   # no answer to a goodbye: do not wait for one
  if ($t.busy -and (Mind-Limit $t $now)) { return }
  if ($t.busy) {
    # Is Claude done? Best sign: its sound has stopped. Next best: the answer is no longer being written out. Last: how long it takes to say.
    if ($r.streaming -or $loud) { $t.at = $t.real = $now }
    $since = $quiet -ge 0 -and ($now - $quiet) -gt ($t.saidAt + 250); $done = $false
    if ($r.streaming -and $now - $t.saidAt -lt 180000 -and -not ($since -and $quiet -gt 25000)) { }
    elseif ($loud) { }
    elseif ($t.reply) { $done = $(if ($since) { $quiet -gt 1100 } elseif ($t.sawStream) { $now - $t.streamed -gt 1800 } else { $now -gt $t.first + 700 + $t.reply.Length * 62 }) }
    elseif ($since) { $done = $quiet -gt 4000 }
    elseif ($now - $t.saidAt -gt 120000) { $done = $true }
    if ($done) {
      $t.busy = $false; $t.at = $t.real = $now; $t.guessFrom = 0; $t.turns++; Log-Talk; if (-not $t.kept -or (Page-Url $h) -eq $script:lastChat) { [void](Remember $h) }
      if ($t.bye) { End-Talk 'you said goodbye'; return }
      if ($show) { [Bar]::State('listen'); [Bar]::Hint('Still listening. Stay quiet and it hangs up') }; Say 'turn' ''
    }
    return
  }
  if ($t.ask) { return }
  # you spoke, but Claude never wrote it down
  if ($t.spoke -and $t.long -and -not $t.live -and $now - $t.spoke -gt 4500) {
    Say 'note' ('missed: you started ' + ($t.began - $t.ready) + ' ms after ready'); if ($t.opening) { Say 'pace' 'slower' }; $t.spoke = 0; $t.guessFrom = 0; $t.at = $now
    [Bar]::Hint(''); [Bar]::You('', $false); [Bar]::State('missed'); Say 'missed' ''; return
  }
  # nothing going on: the line runs out, then it hangs up
  $limit = $hangAfter; if (-not $t.turns -and $limit -lt 9000) { $limit = 9000 }; $idle = $now - $t.at
  [Bar]::Left($(if ($idle -gt 1000) { 1 - ($idle - 1000) / [Math]::Max(1, $limit - 1000) } else { -1 }))
  if ($idle -gt $limit) { End-Talk 'nothing going on' } elseif ($now - $t.real -gt 150000) { End-Talk 'only noise for a while' }
}
# The app's own quick guess at your words. It shows them at once; whether you are still talking is decided by what Claude hears.
function Guess-Words($text) {
  $t = $script:talk; if (-not $t -or $t.typed -or $t.busy -or $t.ask -or -not $text) { return }
  $n = Now; $words = @($text -split ' ').Count; if (-not $t.began) { $t.began = $n }; $t.grey = $words; $t.long = $text.Length -ge 6
  if ($words -ge 2 -or $t.long) { if (-not $t.guessFrom) { $t.guessFrom = $n }; if (-not $t.box -or $n - $t.guessFrom -lt 4000) { $t.at = $n }; if (-not $t.live) { $t.spoke = $n } }
  if (-not $t.live) { [Bar]::Hint(''); [Bar]::You($text, $true); [Bar]::State('listen') }
}

# ---- typing instead of talking ----
function Begin-Typing($mode, $view, $skipFull) {
  if ($skipFull) { $f = [Hc]::FullScreen(); if ($f) { Say 'skip' $f.Trim(); return } }
  Say 'go' ''; $before = [Hc]::Foreground()
  if ($view -eq 'full') { # the whole window, cursor in the message box
    [Bar]::Quiet(); $h = Find-Claude 'full'; if (-not $h) { Say 'nowindow' ''; return }
    if ($script:stage) { Stage-Off $true }; [Hc]::WakeAccessibility($h); [void][Hc]::Front($h); if ($mode -eq 'new' -or -not (Go-Chat $h)) { [void](Go-New $h) }; [void][Hc]::Front($h); Focus-Box $h; Say 'opened' ''
    if (Is-New (Page-Url $h)) { $script:watch = @{ h = $h; until = (Now) + 900000; next = Now } }; return     # you write in Claude itself: the chat that comes of it is your last one
  }
  [Bar]::Show(); [Bar]::State('type'); Start-Sleep -Milliseconds 160; [void][Hc]::Front([Bar]::Handle)
  $script:talk = @{ h = [IntPtr]::Zero; view = 'bar'; typed = $true; before = $before; mode = $mode; at = (Now); sent = 0; busy = $false; key = ''; reply = ''; said = ''; oldKey = ''; oldReply = ''; ask = $false; miss = 0; streamed = 0; saidAt = 0; left = 0; kept = $false; keptAt = 0; limAt = 0; lim0 = $false }
  Say 'typing' ''
}
function Send-Typed($text) {
  $t = $script:talk; $order = $(if ($text.Length -le 60) { Order-In $text } else { '' })
  if ($order -eq 'new') { $t.mode = 'new'; $t.sent = 0; $t.busy = $false; $t.at = Now; [Bar]::You('', $false); [Bar]::Hint('New chat'); [Bar]::State('type'); return }
  if ($order -eq 'back') { Settle-Owed; $script:owe = $null; if ($t.sent -and -not $t.kept) { $t.kept = Keep-Chat $t.h 1500; $script:owe = $null }; $to = $(if ($t.mode -eq 'new' -and -not $t.sent) { $script:lastChat } else { Chat-Before $script:lastChat }); if ($to) { Use-Chat $to; $t.kept = $true; $t.mode = 'current'; $t.busy = $false; $t.at = Now; [Bar]::You('', $false); [Bar]::Claude('You are back in your last chat.'); [Bar]::State('done'); return } }
  if ($order -eq 'end' -or $order -eq 'bye' -and $text -match 'bye|that.?s all') { End-Talk 'you ended the conversation'; return }
  $t.said = $text; $why = 'no window'; $opened = -not (Claude-Main); $h = Find-Claude $t.mode; $script:lost = $false
  if (Quit) { Let-Go $h; End-Talk 'closed'; return }
  if ($h) {
    $t.h = $h; [Hc]::WakeAccessibility($h); $b = @(); try { $b = @(Buttons $h $isPressable) } catch { }
    if (Voice-On $b) { $script:wasAway = $false; Uncover-All; [Bar]::Claude('You are in a voice chat with Claude. Press Stop there first, then send this again.'); [Bar]::State('done'); $t.at = Now; Say 'note' 'typed during a voice chat'; return }
    $mineInFront = $t.before -eq $h -or $t.before -eq [IntPtr]::Zero -or -not [Hc]::Shown($t.before)
    Stage-On $h $t.before $opened; if ($t.before -eq $h) { $stage.front = $true }
    $stage.before = $(if ($mineInFront) { [Bar]::Handle } else { $t.before }); if ([Hc]::Foreground() -ne $stage.before) { [void][Hc]::Back($stage.before, $h) }; $stage.held = [Hc]::Foreground() -eq $h; $stage.inBar = $mineInFront
    $why = 'no chat to send to'; $ready = $false
    if ($t.sent -and -not $t.kept) { $t.kept = Keep-Chat $h 3000 }                       # the next message belongs in this same chat
    if ($t.mode -ne 'new' -or $t.sent) { $ready = Go-Chat $h }
    if (-not $ready -and -not (Quit)) { $ready = Go-New $h $b }
    if (Quit) { End-Talk 'closed'; return }
    if ($ready -and $t.mode -ne 'new') { # cut off in the middle of an answer? Stop that one first, so this one can go
      for ($i = 0; $i -lt 60; $i++) { $b = @(); try { if (-not (Read-Chat $h).streaming) { break }; $b = @(Buttons $h) } catch { }; if ($i % 12 -eq 0) { $x = Pick $b @('^stop( response| generating| claude)?$') $null; if ($x) { try { Press $x } catch { } } }; if (Quit) { break }; Hold-Back; Start-Sleep -Milliseconds 150 }
    }
    if ($ready) {
      $t.lim0 = [bool](Limit-Seen $h); $page = Page-Url $h; $old = Read-Chat $h; $t.oldKey = $old.saidKey; $t.oldReply = $old.reply; $want = Squash $text; $had = Box-Words $h
      foreach ($way in 'quiet', 'typing') {
        if ($way -eq 'quiet') { if (-not (Fill-Box $h $text)) { continue } }
        else {
          [void](Fill-Box $h ''); $why = 'could not reach the message box'; if (-not [Hc]::Front($h)) { continue }
          Focus-Box $h; Start-Sleep -Milliseconds 200; $why = 'typing was interrupted'; if (-not [Hc]::TypeText($h, $text)) { Hold-Back; continue }
        }
        $why = "no send button ($way)"
        for ($i = 0; $i -lt 14; $i++) {
          if (Quit) { [void](Fill-Box $h $had); Hold-Back; End-Talk 'closed'; return }
          Start-Sleep -Milliseconds 110; $has = Squash (Box-Words $h)
          if ($has -and $has -ne $want) { $why = "the box held something else too ($way)"; continue }   # an old draft, perhaps: never send that along
          if ($has -and (Page-Url $h) -eq $page) {
            $go = Pick @(Buttons $h) @('^send( message)?$') $null
            if ($go -and $go.On) {
              Press $go; $t.key = ''; $t.reply = ''; $t.busy = $true; $t.at = $t.sent = $t.saidAt = Now; $t.streamed = 0; Say 'sent' $way; $t.kept = $false; if ($script:lost) { $script:lost = $false; [Bar]::Hint('I could not open your last chat, so this is a new one') }
              if ($way -eq 'typing') { Start-Sleep -Milliseconds 200 }; Hold-Back; return
            }
          }
        }
      }
      Hold-Back
    }
  }
  if ($h) { $m = Limit-Seen $h; if ($m) { End-Talk 'out of usage'; Limited $m; return } }
  $names = ''; $page = ''; $in = $false
  if ($h) { $page = (Page-Url $h) -replace '[0-9a-f-]{16,}', '(id)'; $in = (Squash (Box-Words $h)) -eq (Squash $text); try { $names = Names @(Buttons $h $isPressable) } catch { } }
  Say 'nosend' ("$why; box found: $([bool]$(if ($h) { Find-Box $h })); page: $page; words in box: $in; buttons: $names")
  $t.busy = $false; $t.at = Now; [Bar]::Claude('That did not send. Press the arrow to open Claude, or type it again.'); [Bar]::State('done')   # stays in the pop-up
}
function Follow-Typed {
  $t = $script:talk; $click = [Bar]::TakeClick(); $now = Now
  if ($click -eq 'stop') { End-Talk 'closed'; return }
  if ($click -eq 'open') { $h = $t.h; $script:talk = $null; if ($t.sent -and -not $t.kept) { $script:watch = @{ h = $h; until = (Now) + 20000; next = Now } }; [Bar]::Hide(); Say 'ended' 'opened in full'; if ($script:stage) { Stage-Off $true } elseif ($h -ne [IntPtr]::Zero) { [void][Hc]::Front($h) } else { Begin-Typing $t.mode 'full' $false }; return }
  $text = [Bar]::TakeText(); if ($text) { Send-Typed $text; return }
  if ($t.h -eq [IntPtr]::Zero -or -not $t.sent) { return }
  Mind-Front $t.sent
  if (Left-It $t) { if ((Now) - $t.left -gt 4000 -and -not [Bar]::Draft) { End-Talk 'you went to another chat in Claude' }; return }
  try { $r = Read-Chat $t.h } catch { if (++$t.miss -gt 10 -and -not [Bar]::Draft) { End-Talk 'Claude closed' }; return }
  $t.miss = 0; $now = Now; if ($r.streaming) { $t.streamed = $now }
  if ($r.ask -ne $t.ask) { $t.ask = $r.ask; if ($r.ask) { [Bar]::State('ask'); Say 'ask' '' } else { [Bar]::State($(if ($t.busy) { 'think' } else { 'done' })) }; $t.at = $now }
  if ($t.busy -and (Mind-Limit $t $now)) { return }
  Mind-Chat $t $now
  if ($t.busy) {
    # the answer from before still shows until the new message lands: do not mistake it for this one
    if (-not $t.reply -and $r.saidKey -eq $t.oldKey -and $r.reply -eq $t.oldReply -and $t.oldReply) { if ($now - $t.sent -gt 120000) { $t.busy = $false; $t.at = $now }; return }
    if ($r.reply -and $r.reply -ne $t.reply) { $t.reply = $r.reply; $t.at = $now; [Bar]::Claude($r.reply); if (-not $t.ask) { [Bar]::State('answer') } }
    elseif ($t.reply -and -not $r.streaming -and $now - $t.at -gt 1200) { $t.busy = $false; $t.at = $now; [Bar]::FromStart(); [Bar]::Hint('Type here to keep going'); [Bar]::State('done'); if (-not $t.kept -or (Page-Url $t.h) -eq $script:lastChat) { [void](Remember $t.h) }; Log-Talk }
    elseif (-not $t.reply -and $now - $t.sent -gt 180000) { $t.busy = $false; $t.at = $now }
    return
  }
  if ($t.ask) { return }
  # you are writing: nothing closes it, however long you take
  if ([Bar]::Draft) { $t.at = $now; [Bar]::Left(-1); return }; $k = [Bar]::SinceKey; if ($k -lt $now - $t.at) { $t.at = $now - $k }
  # time to read it, then it goes away; the mouse on it keeps it there
  $limit = [Math]::Min(75000, 7000 + $hangAfter + $t.reply.Length * 45); $idle = $now - $t.at; [Bar]::Left($(if ($idle -gt 1500) { 1 - $idle / $limit } else { -1 }))
  if ($idle -gt $limit) { End-Talk 'nothing going on' }
}

# ---- one press to try every part of it, without sending anything ----
function Check-All {
  function Tell($name, $ok, $more) { Say 'check' ($name + '|' + $(if ($ok) { 'ok' } else { 'bad' }) + '|' + $more) }
  [Bar]::Quiet(); $c = [Diagnostics.Stopwatch]::StartNew(); $h = Find-Claude 'new'; Tell 'window' ([bool]$h) ''; if (-not $h) { Say 'checked' ''; return }
  [Hc]::WakeAccessibility($h); $b = @(); for ($i = 0; $i -lt 12 -and $b.Count -lt 3; $i++) { try { $b = @(Buttons $h $isPressable) } catch { }; if ($b.Count -lt 3) { Start-Sleep -Milliseconds 250 } }
  Tell 'read' ($b.Count -ge 3) ("$($b.Count) buttons"); if ($b.Count -lt 3) { Let-Go $h; Say 'checked' ''; return }
  if (Voice-On $b) { Tell 'idle' $false 'a voice chat is on'; $script:wasAway = $false; Uncover-All; Say 'checked' ''; return }
  $home0 = Page-Url $h; $ic = [Hc]::Iconic($h)
  try {
    Stage-On $h; Start-Sleep -Milliseconds 250; Tell 'hide' ($stage.keep -or ([Hc]::Veiled($h) -and -not [Hc]::Iconic($h))) $(if ($stage.keep) { 'it was in view, so it stays' } else { '' })
    $new = Go-New $h $b; Tell 'newchat' $new ($c.ElapsedMilliseconds.ToString() + ' ms')
    $probe = 'checking, not sent'; $ok = Fill-Box $h $probe; $sent = $null; for ($i = 0; $i -lt 12 -and $ok; $i++) { Start-Sleep -Milliseconds 100; if ((Box-Words $h) -eq $probe) { $sent = Pick @(Buttons $h) @('^send( message)?$') $null; if ($sent -and $sent.On) { break } } }
    Tell 'write' ([bool]($sent -and $sent.On)) $(if (-not $ok) { 'the box could not be filled directly; typing is used instead' } else { '' })
    [void](Fill-Box $h ''); Start-Sleep -Milliseconds 300
    [Sound]::Follow(@(Claude-Ids)); $c.Restart(); $got = Start-Voice $h 12000; Tell 'voice' ($got.how -eq 'on') ($got.how + ', ' + $c.ElapsedMilliseconds + ' ms; ' + $got.names)
    if ($got.how -eq 'on' -or $got.how -eq 'pressed') { Start-Sleep -Milliseconds 500; $c.Restart(); $off = Hang-Up $h; Tell 'hangup' $off ($c.ElapsedMilliseconds.ToString() + ' ms') }
    Tell 'sound' $true ([string][Sound]::Streams(@(Claude-Ids)) + ' sound streams')
  } catch { Tell 'error' $false $_.Exception.Message } finally { [Sound]::Rest(); Stage-Off $false }
  Start-Sleep -Milliseconds 300; Tell 'back' (-not [Hc]::Veiled($h) -and [Hc]::Iconic($h) -eq $ic -and ($ic -or (Page-Url $h) -eq $home0 -or (Is-New $home0))) ''
  Say 'checked' ''
}

# ---- starting with Windows ----
$startup = [Environment]::GetFolderPath('Startup')
$mine = Join-Path $startup 'Hey Claude listener.lnk'
function Find-Shortcut {
  $places = [Environment]::GetFolderPath('Programs'), [Environment]::GetFolderPath('DesktopDirectory'), [Environment]::GetFolderPath('CommonPrograms')
  foreach ($p in $places) {
    if (-not $p -or -not (Test-Path -LiteralPath $p)) { continue }
    $f = Get-ChildItem -LiteralPath $p -Recurse -Filter '*.lnk' -ErrorAction SilentlyContinue |
      Where-Object { $_.BaseName -like ($AppTitle + '*') -and $_.DirectoryName -ne $startup } | Select-Object -First 1
    if ($f) { return $f.FullName }
  }
  return $null
}
function Startup-Set($want) {
  if ($want -eq 'on') {
    $s = Find-Shortcut
    if (-not $s) { Say 'startup' 'missing'; return }
    Copy-Item -LiteralPath $s -Destination $mine -Force
  } elseif ($want -eq 'off' -and (Test-Path -LiteralPath $mine)) { Remove-Item -LiteralPath $mine -Force }
  if (Test-Path -LiteralPath $mine) { Say 'startup' 'on' } else { Say 'startup' 'off' }
}
function Signed-In-Ago {
  try { $e = Get-Process -Name explorer | Sort-Object StartTime | Select-Object -First 1; return [int]((Get-Date) - $e.StartTime).TotalSeconds } catch { return -1 }
}

# ---- orders from the app ----
function Obey($line) {
  $a = $line.Trim().Split(' ')
  switch ($a[0]) {
    'wake' { # wake <new|current> <skipfull|no> <bar|quiet|full> <type|talk> <pad>
      $script:lastWake = $a; $script:lone = 0
      if ($script:talk) { $b4 = $script:talk.before; $own = $script:talk.h; End-Talk 'cut off' $true; if ($b4 -and $b4 -ne $own -and $b4 -ne [Bar]::Handle -and [Hc]::Shown($b4)) { [void][Hc]::Front($b4) } }
      if ($a[4] -eq 'type') { Begin-Typing $a[1] $a[3] ($a[2] -eq 'skipfull') }
      else { $pad = 700; if ($a.Count -gt 5) { $pad = [Math]::Max(200, [Math]::Min(2000, [int]$a[5])) }; Begin-Voice $a[1] $a[3] ($a[2] -eq 'skipfull') $pad }
    }
    'words' { Guess-Words $line.Substring(5).Trim() }
    'lv' { [Bar]::Level([float]$a[1]) }
    'stop' { if ($script:talk) { End-Talk 'stopped by hand' } }
    'hang' { $script:hangAfter = [Math]::Max(3000, [Math]::Min(60000, [int]([float]$a[1] * 1000))) }
    'startup' { Startup-Set $a[1] }
    'look' { [Bar]::Theme($a.Count -gt 3 -and $a[3] -eq 'light'); [Bar]::Look([float]$a[1], [float]$a[2]) }
    'spot' { if ($a[1] -eq 'none') { [Bar]::Spot($false, 0, 0, $false) } else { [Bar]::Spot($true, [int]$a[1], [int]$a[2], $a[3] -eq '1') } }
    'place' { if (-not $script:talk) { $script:lone = 0; [Bar]::Show(); [Bar]::State('place') } }
    'chat' { if (Is-Chat $a[1]) { $script:lastChat = $a[1]; Note-Chat $a[1]; if ($a.Count -gt 2) { $titles[$a[1]] = ($a[2..($a.Count - 1)] -join ' ') } } }
    'knows' { if ((Is-Chat $a[1]) -and -not $chats.Contains($a[1])) { [void]$chats.Add($a[1]) } }
    'open' { if ((Is-Chat $a[1]) -and -not $script:talk) { $h = Find-Claude 'full'; if ($h) { [void][Hc]::Front($h); if ((Page-Url $h) -ne $a[1] -and -not (Press-Chat $h $a[1])) { Open-Link $a[1] } } } }
    'say' { if (-not $script:talk) { Message $line.Substring(4).Trim() 5000 } }
    'guard' { $script:guard = $(if ($a[1] -eq 'off') { '' } else { $line.Substring(6).Trim() }) }
    'tray' { $script:trayOnly = $a[1] -eq 'on' }
    'me' { $o = Own-Window; if ($o) { if ($a[1] -eq 'hide') { [Hc]::Tuck($o.Handle) } else { [void][Hc]::Front($o.Handle) } } }
    'check' { if (-not $script:talk) { Check-All } }
    'front' { # the app's own window was just put away, and Windows leaves the keyboard with it: hand it to the window behind
      $o = Own-Window; $f = [Hc]::Foreground(); if ($f -eq [IntPtr]::Zero -or ($o -and $f -eq $o.Handle -and -not [Hc]::Shown($f))) { [void][Hc]::Back([IntPtr]::Zero, $(if ($script:stage) { $script:stage.h } else { [IntPtr]::Zero })) }
    }
  }
}
if (-not $native) { Say 'broken' $nativeError; return }
# In case the last run was cut off in the middle: show Claude's window again, and hang up the voice chat it was in.
$left = @([Hc]::Windows() | Where-Object { [Hc]::Veiled($_.Handle) }); Uncover-All
Say 'ready' ('' + (Signed-In-Ago)); [Hc]::Listen()
foreach ($o in $left) { try { [Hc]::WakeAccessibility($o.Handle); if (Voice-On @(Buttons $o.Handle)) { [void](Hang-Up $o.Handle) } } catch { } }
while (-not [Hc]::Closed) {
  $line = [Hc]::Next($(if ($talk) { if ($talk.typed -and -not $talk.sent) { 60 } else { 150 } } elseif ([Bar]::Showing) { 150 } else { 700 }))
  try {
    while ($line) { Obey $line; $line = [Hc]::Next(0) }
    if ($talk) { if ($talk.typed) { Follow-Typed } else { Follow-Voice } }
    else {
      if ($stage) { Stage-Off $false }
      $k = [Bar]::TakeClick(); if ($k -eq 'open' -and $lastChat) { [Bar]::Hide(); $h = Find-Claude 'full'; if ($h) { [void][Hc]::Front($h); if ((Page-Url $h) -ne $lastChat) { Open-Link $lastChat } } }
      if ($watch) { $n = Now; if ($n - $watch.until -gt 0 -or -not [Hc]::Alive($watch.h)) { $watch = $null } elseif ($n - $watch.next -gt 0) { $watch.next = $n + 2500
          try { if ((Is-Chat (Page-Url $watch.h)) -and (Read-Chat $watch.h).how -in 1, 2, 3) { [void](Remember $watch.h); $watch = $null } } catch { } } }
      if ($lone -and (Now) - $lone -gt 0) { $lone = 0; [Bar]::Hide() }
    }
    if ($anew) { $how, $view = $anew; $anew = $null; $w = $lastWake; Begin-Voice $how $view $false $(if ($w.Count -gt 5) { [int]$w[5] } else { 700 }); if ($talk) { [Bar]::You('', $false); [Bar]::Hint($(if ($how -eq 'new') { 'New chat. Go ahead' } else { 'Back in your last chat. Go ahead' })) } }
    $m = [Bar]::TakeMove(); if ($m) { Say 'moved' $m }
    foreach ($o in [Hc]::Windows()) { if (-not $talk -and -not $stage -and [Hc]::Veiled($o.Handle)) { Let-Go $o.Handle }
      if ($o.Visible -and $o.Title -match $ownName) { $gone = [bool]($trayOnly -and $o.Iconic)
      try { [Hc]::TaskbarButton($o.Handle, -not $gone); if ($gone -ne $wasGone) { $wasGone = $gone; Say 'note' $(if ($gone) { 'taskbar button removed' } else { 'taskbar button back' }) } }
      catch { if (-not $tabFail) { $tabFail = $true; Say 'taskbar' $_.Exception.Message } } } }
  } catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber); if ($talk) { try { End-Talk 'error' } catch { $talk = $null } }; try { Uncover-All } catch { } }
}
# the app is closing: hang up and put everything back first
try { if ($talk) { End-Talk 'the app closed' } elseif ($stage) { Stage-Off $false } } catch { }
Uncover-All
# the app stopped without a goodbye: bring it back, listening, out of sight. Not when it only just started, so it can never go round in circles
if ($guard -and $since.Elapsed.TotalSeconds -gt 90 -and (Test-Path -LiteralPath $guard)) { Start-Sleep -Milliseconds 1500; Start-Process -FilePath $guard -ArgumentList '--hidden', '--back' }
