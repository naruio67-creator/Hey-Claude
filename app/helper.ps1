#  [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);Hey Claude helper. The app starts this in the background; it waits for one-line orders and answers in one line.
# What it does: open Claude, start and stop Claude's voice mode, send what you type in the pop-up, show the conversation
# there, keep Claude's window out of sight meanwhile and put it back after, and add or remove this app from the Windows
# start-up folder. It never presses Allow, and it never sends anything you did not say or type.
$ErrorActionPreference = 'Stop'
$AppTitle = '%%TITLE%%'
$ownName = '(^|\W )' + [regex]::Escape($AppTitle) + '( \(Artifact\))?$'      # this app's own window, "Claude . Hey Claude": never the one to press
$otherApp = '^Claude [' + [char]0xB7 + [char]0x2022 + [char]0x22C5 + '] '     # other small apps that run inside Claude
$pipe = New-Object IO.StreamWriter([Console]::OpenStandardOutput(), (New-Object Text.UTF8Encoding($false))); $pipe.AutoFlush = $true; $pipe = [IO.TextWriter]::Synchronized($pipe)      # two parts of this helper write to it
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
    System.Threading.Thread t = new System.Threading.Thread(delegate() { for (;;) { string l = Console.In.ReadLine(); lock (lines) { if (l == null) closed = true; else if (l.StartsWith("words ")) { words = l.Substring(6).Trim(); wordsAt = Environment.TickCount; wordsNew = true; wordsGood = false; } else if (l.StartsWith("words= ")) { words = l.Substring(7).Trim(); wordsNew = wordsGood = true; } else { if (l.StartsWith("wake") || l.StartsWith("only")) { words = ""; wordsNew = wordsGood = false; } lines.Enqueue(l); } System.Threading.Monitor.PulseAll(lines); } if (l == null) return; } });
    t.IsBackground = true; t.Start();
  }
  // What the app itself made of your words since "Hey Claude", or since Claude's last answer. Kept apart from the orders, so nothing you say while Claude gets ready is lost.
  static string words = ""; static int wordsAt; static bool wordsNew, wordsGood; public static bool WordsGood { get { lock (lines) return wordsGood; } }   // good: written down carefully, not only guessed along
  public static string TakeWords() { lock (lines) { if (!wordsNew) return null; wordsNew = false; return words; } }
  public static string Words { get { lock (lines) return words; } }
  public static int WordsAgo { get { lock (lines) return words.Length == 0 ? 1000000000 : Environment.TickCount - wordsAt; } }
  public static void NoWords() { lock (lines) { words = ""; wordsNew = false; } }
  public static string Next(int ms) { lock (lines) { if (lines.Count == 0 && !closed && !wordsNew) System.Threading.Monitor.Wait(lines, ms); return lines.Count > 0 ? lines.Dequeue() : null; } }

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
  // The window in front. Sometimes it is not Claude's window itself that Windows names, but the part inside it that holds the page.
  public static IntPtr Foreground() {
    IntPtr f = GetForegroundWindow(); if (f == IntPtr.Zero || Cls(f) != "Chrome_RenderWidgetHostHWND") return f;
    IntPtr top = GetAncestor(f, 2); return top != IntPtr.Zero ? top : f;
  }
  public static bool Iconic(IntPtr h) { return IsIconic(h); }
  public static bool Alive(IntPtr h) { return IsWindow(h); }
  public static void HoldFront(bool on) { LockSetForegroundWindow(on ? 1u : 2u); }

  // While the pop-up works, Claude's window is made fully see-through, and clicks pass through it.
  // Its old style is kept on the window itself, so it can always be put right, even by the next run.
  const string Mark = "HeyClaudeOldStyle";
  [DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowPos")] static extern bool Pos(IntPtr h, IntPtr a, int x, int y, int w, int t, uint f);
  static string One(IntPtr h, string n, bool ok) { int e = Marshal.GetLastWin32Error(); System.Threading.Thread.Sleep(120); int ex = GetWindowLong(h, -20); return n + ": " + ok + " err " + e + " ex " + ex.ToString("X") + "; "; }
  public static string TryTop(IntPtr h) { IntPtr T = new IntPtr(-1); string r = "start " + GetWindowLong(h, -20).ToString("X") + "; ";
    r += One(h, "waiting", Pos(h, T, 0, 0, 0, 0, 0x13)); if ((GetWindowLong(h, -20) & 8) != 0) return r;
    r += One(h, "noownerz", Pos(h, T, 0, 0, 0, 0, 0x213)); if ((GetWindowLong(h, -20) & 8) != 0) return r;
    r += One(h, "nosendchanging", Pos(h, T, 0, 0, 0, 0, 0x413)); if ((GetWindowLong(h, -20) & 8) != 0) return r;
    r += One(h, "nottop first", Pos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13)); r += One(h, "then top", Pos(h, T, 0, 0, 0, 0, 0x13)); if ((GetWindowLong(h, -20) & 8) != 0) return r;
    INPUT[] i = new INPUT[1]; SendInput(1, i, Marshal.SizeOf(typeof(INPUT))); r += One(h, "after input", Pos(h, T, 0, 0, 0, 0, 0x13)); if ((GetWindowLong(h, -20) & 8) != 0) return r;
    r += One(h, "with move", Pos(h, T, 0, 0, 0, 0, 0x10 | 1 | 2 | 0x20)); return r; }
  [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
  public static uint Easy;      // 0x4000: in the middle of an answer Windows is only asked to move the window, without waiting for Claude. Else each can end up waiting for the other, for ever
  public static bool Veiled(IntPtr h) { return GetProp(h, Mark) != IntPtr.Zero; }
  public static int Was(IntPtr h) { return (int)((GetProp(h, Mark).ToInt64() >> 24) & 3); }   // how it was before: 1 minimized, 2 closed to the clock
  public static bool Veil(IntPtr h) {
    if (Veiled(h)) { SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13 | Easy); return true; }
    int old = GetWindowLong(h, -20);
    if (!SetProp(h, Mark, new IntPtr((old & 0x20) | 0x40000000 | (IsIconic(h) ? 0x01000000 : IsWindowVisible(h) ? 0 : 0x02000000)))) return false;   // never hide what could not be put back
    SetWindowLong(h, -20, old | 0x80000 | 0x20);
    if (SetLayeredWindowAttributes(h, 0, 0, 2)) { SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13 | Easy); return true; }   // over everything, where nobody sees it: Claude's page stands still while other windows cover it
    Unveil(h, IntPtr.Zero); return false;
  }
  // Solid again, after going back to its place: under the window it was under before, or else under all of them. The layer itself stays, as taking it off can leave a black window.
  public static void Unveil(IntPtr h, IntPtr under) {
    if (!Veiled(h)) return; SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13 | Easy);
    SetWindowPos(h, under != IntPtr.Zero && under != h && Shown(under) && (GetWindowLong(under, -20) & 8) == 0 ? under : new IntPtr(1), 0, 0, 0, 0, 0x13 | Easy); Solid(h);
  }
  static void Solid(IntPtr h) {
    IntPtr p = GetProp(h, Mark); if (p == IntPtr.Zero) return;
    SetLayeredWindowAttributes(h, 0, 255, 2);
    if ((p.ToInt64() & 0x20) == 0) SetWindowLong(h, -20, GetWindowLong(h, -20) & ~0x20);
    RemoveProp(h, Mark); SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x37 | Easy);
  }

  // Waking a minimized window without showing it or taking the keyboard, and putting it back the way it was.
  static IntPtr big;   // a window that was full size before it was minimized
  static PLACE Place(IntPtr h) { PLACE p = new PLACE(); p.Size = Marshal.SizeOf(typeof(PLACE)); GetWindowPlacement(h, ref p); return p; }
  // A see-through window lies over everything. Claude's page stands still while it is covered, and does not notice by itself that it no longer is: so it is told to look again.
  [DllImport("user32.dll")] static extern void NotifyWinEvent(uint what, IntPtr h, int part, int child);
  static int toldAt;
  public static void Afloat(IntPtr h) {
    if (!Veiled(h) || IsIconic(h)) return; bool sunk = (GetWindowLong(h, -20) & 8) == 0; if (sunk) SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13 | Easy);
    int ago = unchecked(Environment.TickCount - toldAt); if (sunk || ago < 0 || ago > 900) { toldAt = Environment.TickCount; NotifyWinEvent(0x17, h, 0, 0); }
  }
  public static void Unseen(IntPtr h) {
    if (!IsIconic(h)) return;
    big = (Place(h).Flags & 2) != 0 ? h : IntPtr.Zero;
    ShowWindow(h, 4); SetWindowPos(h, new IntPtr(Veiled(h) ? -1 : 1), 0, 0, 0, 0, 0x13);
  }
  public static void PutAway(IntPtr h) { ShowWindow(h, 0); }   // Claude was closed to the clock: back to that
  public static bool Over(IntPtr h) { SPOT p; return GetCursorPos(out p) && GetAncestor(WindowFromPoint(p), 2) == h; }
  public static void Tuck(IntPtr h) {
    ShowWindow(h, 7);
    if (big == h) { PLACE p = Place(h); p.Flags |= 2; p.Show = 2; IntPtr f = GetForegroundWindow(); SetWindowPlacement(h, ref p); if (f != h && GetForegroundWindow() == h) SetForegroundWindow(f); big = IntPtr.Zero; }
  }
  public static void Reveal(IntPtr h) {
    if (Veiled(h)) { SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13); Solid(h); } if (big == h) { ShowWindow(h, 3); big = IntPtr.Zero; } Front(h);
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
    if (before == claude || Foreground() != claude) return;
    bool veiled = Veiled(claude); if (lower && !veiled) SetWindowPos(claude, new IntPtr(1), 0, 0, 0, 0, 0x13); Back(before, claude); if (veiled) { Afloat(claude); return; }
    if (!lower && above != IntPtr.Zero && Shown(above)) SetWindowPos(claude, above, 0, 0, 0, 0, 0x13);
  }
  // Each time something is done to Claude's window, it jumps in front for a moment, and a key pressed just then lands in it. While this guard is on, the window that had the keyboard gets it back within a few milliseconds.
  static IntPtr watched, owner, over; static bool sink; static System.Threading.Thread guard; static readonly object post = new object();
  static IntPtr asked; static bool his;      // watched is -1 while Claude is still being opened: then it is any window of Claude's
  static bool Claudes(IntPtr h) { if (h == asked) return his; asked = h; his = false; try { uint pid; GetWindowThreadProcessId(h, out pid); his = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName.ToLowerInvariant() == "claude"; } catch { } return his; }
  public static void Guard(IntPtr claude, IntPtr home, bool lower, IntPtr above) {
    lock (post) { watched = claude; owner = home; sink = lower; over = above; if (claude != IntPtr.Zero && (guard == null || !guard.IsAlive)) { guard = new System.Threading.Thread(Stand); guard.IsBackground = true; guard.Priority = System.Threading.ThreadPriority.AboveNormal; guard.Start(); } }
  }
  [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
  [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
  static void Stand() {
    timeBeginPeriod(1); try { Look(); } finally { timeEndPeriod(1); }      // without this a sleep of 1 ms takes up to 16, and each of them can cost a letter
  }
  static void Look() {
    for (;;) {
      IntPtr c, to, up; bool low; lock (post) { c = watched; to = owner; up = over; low = sink; if (c == IntPtr.Zero) { guard = null; return; } }
      IntPtr f = Foreground(); if (f == c || c == new IntPtr(-1) && f != to && f != IntPtr.Zero && Claudes(f)) { if (to != c && Shown(to)) { INPUT[] i = new INPUT[1]; SendInput(1, i, Marshal.SizeOf(typeof(INPUT))); SetForegroundWindow(to); if (!low && up != IntPtr.Zero && Shown(up)) SetWindowPos(c, up, 0, 0, 0, 0, 0x13); } }
      else if (f != IntPtr.Zero && f != to) lock (post) if (watched == c) owner = f;      // you went to another window: from now on that one
      System.Threading.Thread.Sleep(1);
    }
  }
  // The nearest window that lies over this one, so that it can go back to its place among them.
  public static IntPtr Above(IntPtr claude) {
    IntPtr last = IntPtr.Zero; bool found = false;
    EnumWindows(delegate(IntPtr h, IntPtr l) { if (h == claude) { found = true; return false; } if (Shown(h) && (GetWindowLong(h, -20) & 0x08000088) == 0 && Text(h).Length > 0) last = h; return true; }, IntPtr.Zero);
    return found ? last : IntPtr.Zero;
  }
  // Every window that lies over this one, the nearest last.
  public static IntPtr[] AllAbove(IntPtr claude) {
    System.Collections.Generic.List<IntPtr> l = new System.Collections.Generic.List<IntPtr>();
    EnumWindows(delegate(IntPtr h, IntPtr p) { if (h == claude) return false; if (Shown(h) && (GetWindowLong(h, -20) & 0x08000088) == 0 && Text(h).Length > 0) l.Add(h); return true; }, IntPtr.Zero); return l.ToArray();
  }
  // What lies over its place on the screen, as one line to compare. Clicks go through a see-through window, so it does not count itself. Neither do things that float over everything, such as the pop-up.
  public static string Cover(IntPtr h) {
    RECT r; if (!GetWindowRect(h, out r)) return ""; System.Text.StringBuilder b = new System.Text.StringBuilder();
    for (int i = 0; i < 7; i++) for (int j = 0; j < 7; j++) { SPOT p = new SPOT(); p.X = r.L + (r.R - r.L) * (2 * i + 1) / 14; p.Y = r.T + (r.B - r.T) * (2 * j + 1) / 14; IntPtr t = GetAncestor(WindowFromPoint(p), 2); if ((GetWindowLong(t, -20) & 0x08000088) == 0) b.Append(i * 7 + j).Append(':').Append(t).Append(' '); }
    return b.ToString();
  }
  // Back to its own place after it was see-through for a while: right under the nearest of the windows that were over it and still are there, or on top when none is.
  public static void Surface(IntPtr h, IntPtr[] over) {
    IntPtr up = IntPtr.Zero; foreach (IntPtr o in over) if (Shown(o) && !IsIconic(o)) up = o; Unveil(h, up); if (up == IntPtr.Zero) SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x13 | Easy);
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
    if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || Text(f) == "Hey Claude") return "";   // this app itself, in full screen, is no game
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
    if (Foreground() == h) return true;
    INPUT[] i = new INPUT[1];                               // an empty input event: lets Windows hand over the front
    SendInput(1, i, Marshal.SizeOf(typeof(INPUT)));
    SetForegroundWindow(h); System.Threading.Thread.Sleep(60);
    if (Foreground() == h) return true;
    uint pid; uint them = GetWindowThreadProcessId(GetForegroundWindow(), out pid), me = GetCurrentThreadId();
    AttachThreadInput(me, them, true); BringWindowToTop(h); SetForegroundWindow(h); AttachThreadInput(me, them, false);
    System.Threading.Thread.Sleep(60);
    if (Foreground() == h) return true;
    keybd_event(0x12, 0, 0, UIntPtr.Zero); SetForegroundWindow(h); keybd_event(0x12, 0, 2, UIntPtr.Zero);
    System.Threading.Thread.Sleep(60);
    return Foreground() == h;
  }
}
'@
  [Hc]::HideConsole()
  Add-Type -IgnoreWarnings -ReferencedAssemblies System.Windows.Forms, System.Drawing, Accessibility -TypeDefinition @'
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
    [PreserveSig] int GetSessionIdentifier(out IntPtr s); [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr s); [PreserveSig] int GetProcessId(out uint pid); [PreserveSig] int IsSystemSounds(); [PreserveSig] int SetDuckingPreference(int optOut); }
  [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMeter { [PreserveSig] int GetPeakValue(out float v); }

  static volatile bool on; static volatile float now; static volatile int heardAt; static volatile int[] pids = new int[0]; static Thread run; static readonly object gate = new object();
  public static float Now { get { return on ? now : 0; } }
  public static int QuietFor { get { int h = heardAt; return h == 0 ? -1 : Environment.TickCount - h; } }   // ms since Claude was last heard; -1 if not heard yet
  public static void Follow(int[] who) { lock (gate) { pids = who; heardAt = 0; on = true; if (run == null || !run.IsAlive) { run = new Thread(Run); run.IsBackground = true; run.SetApartmentState(ApartmentState.MTA); run.Start(); } } }
  public static void Rest() { on = false; now = 0; }
  public static volatile bool Seen; public static System.IO.TextWriter Pipe; static int beat;      // the app's window is open: then it is told how loud Claude is, for its waves
  static volatile int first, mark; public static void Mark() { first = 0; mark = Environment.TickCount; } public static int First { get { return first == 0 ? -1 : first - mark; } }   // for the report: Claude's first sound after its voice button was pressed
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
  // Windows turns other sounds down while someone talks, and this app's own chimes with them. This asks it to leave them alone. Says how many it could set, and the last answer.
  public static string Loud(int[] who) {
    int set = 0, last = 0;
    try {
      IDevices d = (IDevices)new Devices(); IDeviceList l; uint n; if (d.EnumAudioEndpoints(0, 1, out l) != 0 || l.GetCount(out n) != 0) return "no list";
      for (uint i = 0; i < n; i++) {
        IDevice one; object o; Guid id = typeof(ISessions).GUID; ISessionList s; int m;
        if (l.Item(i, out one) != 0 || one.Activate(ref id, 23, IntPtr.Zero, out o) != 0 || ((ISessions)o).GetSessionEnumerator(out s) != 0 || s.GetCount(out m) != 0) continue;
        for (int j = 0; j < m; j++) { object c; uint pid; if (s.GetSession(j, out c) != 0) continue; ISession e = c as ISession; if (e == null || e.GetProcessId(out pid) < 0 || Array.IndexOf(who, (int)pid) < 0) continue; last = e.SetDuckingPreference(1); if (last == 0) set++; }
      }
    } catch (Exception x) { return x.GetType().Name; }
    return set + ", 0x" + last.ToString("X");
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
        now = top; if (top > .008f) { heardAt = t == 0 ? 1 : t; if (first == 0) first = heardAt; }
        if (Seen && ++beat % 2 == 0) { System.IO.TextWriter p = Pipe; if (p != null) p.WriteLine("cl\t" + top.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); }
      } catch { meters = null; now = 0; Thread.Sleep(1500); }
      Thread.Sleep(50);
    }
    lock (gate) { if (!on) run = null; }
  }
}

// Pressing a button and writing in a box without taking the keyboard. UI Automation gives a button the keyboard before it presses it, and with it the button's window comes to the front for a moment: a letter typed just then is lost,
// and a window you have open flickers (its AutoSetFocus does not change that for a program like Claude). The accessibility from before UI Automation leaves the front alone. The same button is found there by its place on the screen, and checked by its name.
public static class Quiet {
  [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr h, uint what, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object acc);
  delegate bool Each(IntPtr h, IntPtr l); [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Each p, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; } [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
  static string Tidy(string s) { return System.Text.RegularExpressions.Regex.Replace(s ?? "", "\\s+", " ").Trim(); }
  static int Role(Accessibility.IAccessible a) { try { object r = a.get_accRole(0); return r is int ? (int)r : 0; } catch { return 0; } }
  static Accessibility.IAccessible At(IntPtr top, int x, int y, string name, bool box) {
    List<IntPtr> pages = new List<IntPtr>(); name = Tidy(name); if (name.Length == 0) return null;
    EnumChildWindows(top, delegate(IntPtr h, IntPtr l) { System.Text.StringBuilder b = new System.Text.StringBuilder(64); GetClassName(h, b, 64); RECT r; if (b.ToString() == "Chrome_RenderWidgetHostHWND" && GetWindowRect(h, out r) && x >= r.L && x < r.R && y >= r.T && y < r.B) pages.Add(h); return true; }, IntPtr.Zero);
    foreach (IntPtr h in pages) {
      object o; Guid g = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71"); if (AccessibleObjectFromWindow(h, 0xFFFFFFFC, ref g, out o) != 0) continue; Accessibility.IAccessible a = o as Accessibility.IAccessible;
      for (int i = 0; i < 20 && a != null; i++) { Accessibility.IAccessible b = null; try { b = a.accHitTest(x, y) as Accessibility.IAccessible; } catch { } if (b == null || b == a) break; a = b; }      // down to the innermost thing at this place
      for (int i = 0; i < 8 && a != null; i++) { // and up again to the button or the box itself
        int role = Role(a); string n = null; try { n = a.get_accName(0); } catch { } if ((box ? role == 42 : role != 41 && role != 0) && Tidy(n) == name) return a; try { a = a.accParent as Accessibility.IAccessible; } catch { a = null; }
      }
    }
    return null;
  }
  // false: it is not to be found this way, so nothing was done
  public static bool Press(IntPtr top, double x, double y, string name) { Accessibility.IAccessible a = At(top, (int)x, (int)y, name, false); if (a == null) return false; string does = null; try { does = a.get_accDefaultAction(0); } catch { } if (string.IsNullOrEmpty(does)) return false; a.accDoDefaultAction(0); return true; }
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  // Enter for the box while another window has the keyboard: the box is chosen first, which only counts inside its own window, and then the key is put into that window's post
  public static bool Enter(IntPtr top, double x, double y, string name) {
    Accessibility.IAccessible a = At(top, (int)x, (int)y, name, true); if (a == null) return false; a.accSelect(1, 0); Thread.Sleep(20);
    return PostMessage(top, 0x100, new IntPtr(13), new IntPtr(0x1C0001)) && PostMessage(top, 0x101, new IntPtr(13), new IntPtr(unchecked((int)0xC01C0001)));
  }
  public static bool Write(IntPtr top, double x, double y, string name, string text) { Accessibility.IAccessible a = At(top, (int)x, (int)y, name, true); if (a == null) return false; a.set_accValue(0, text); return true; }
}

// The small pop-up: a dark bar that never takes the keyboard away from what you are doing, unless you type in it.
public static class Bar {
  static readonly object gate = new object();
  static string you = "", claude = "", state = "listen", hint = ""; static bool guess, want, fromStart;
  static float level, shownLevel, left = -1;
  static BarForm form; static string clicked = "", moved = ""; static IntPtr handle; static bool cancel, opened; static float see = .7f, big = 1f; static bool placedByHand, fromTop; static int spotX, spotY, scroll;
  public const int W = 640;
  static volatile bool light;   // the colours: each one for dark, and for light
  public static void Theme(bool l) { light = l; }
  // A theme brings its own colours, each in the place of one of the app's: background, edge, sound bars, letters, two quiet ones, line, answer, icons, bright, the box with and without the keyboard and its edge, selected, cursor, two for hints, the sign on the round button, and that button at rest. The last one is what the background fades into.
  static readonly int[] places = { 0x2C1C42, 0x6D5489, 0xCDA3F5, 0xFFFFFF, 0xD2C2E2, 0xC6B5D8, 0x573F72, 0xEBE0F0, 0xD8C9E6, 0xC79BFF, 0x3A2459, 0x2A1A3F, 0x5F4879, 0x76589A, 0xEBD9FF, 0xBBA8CF, 0x9C86B4, 0x24143A, 0x8D6FB5 };
  static volatile int[] paint;
  public static void Paint(string[] hex) { int[] p = null; if (hex != null && hex.Length == places.Length + 1) { p = new int[hex.Length]; for (int i = 0; i < p.Length; i++) if (!int.TryParse(hex[i], System.Globalization.NumberStyles.HexNumber, null, out p[i])) return; } paint = p; }
  static Color Tone(int dark, int bright) { int[] p = paint; int c = light ? bright : dark, i = p == null ? -1 : Array.IndexOf(places, dark); return Color.FromArgb(unchecked((int)0xFF000000) | (i < 0 ? c : p[i])); }
  static Color Low() { int[] p = paint; return p == null ? Tone(0x2C1C42, 0xFDFAFE) : Color.FromArgb(unchecked((int)0xFF000000) | p[places.Length]); }
  // What moves behind the words in a theme: the same petals, stars and rain as in the window, fewer of them and faint. A picture depends only on the time.
  class Layer { public string Kind = "", Shape = ""; public float N = 1, Z0 = 2, Z1 = 2, VX, VY, W, H = .2f, R, F, E, A = .5f, P = 5, G = 90, L0 = 8, L1 = 8, T = 1; public Color[] Tones; public GraphicsPath Form; }
  static volatile Layer[] drift;
  static float Num(string s) { return float.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
  static GraphicsPath Form(string d) {
    GraphicsPath p = new GraphicsPath(FillMode.Winding); float x = 0, y = 0;
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(d, "([MLCZ])([^MLCZ]*)")) {
      float[] n = Array.ConvertAll<string, float>(m.Groups[2].Value.Split(new char[] { '_' }, StringSplitOptions.RemoveEmptyEntries), Num); char c = m.Groups[1].Value[0];
      if (c == 'M') { p.StartFigure(); x = n[0]; y = n[1]; } else if (c == 'L') { p.AddLine(x, y, n[0], n[1]); x = n[0]; y = n[1]; } else if (c == 'C') { p.AddBezier(x, y, n[0], n[1], n[2], n[3], n[4], n[5]); x = n[4]; y = n[5]; } else p.CloseFigure();
    }
    return p;
  }
  // "none", or the theme's colours, then "fall s=petal n=12 ...;twinkle ...", and after a # the outline of each shape in it
  public static void Drift(string line) {
    List<Layer> all = new List<Layer>();
    try {
      string[] half = line.Split('#'); int cut = half[0].IndexOf(' '); if (line != "none" && cut > 0) {
        string[] ink = half[0].Substring(0, cut).Split(','); Dictionary<string, string> forms = new Dictionary<string, string>();
        if (half.Length > 1) foreach (string f in half[1].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) forms[f.Substring(0, f.IndexOf(':'))] = f.Substring(f.IndexOf(':') + 1);
        foreach (string l in half[0].Substring(cut).Split(';')) {
          string[] q = l.Trim().Split(' '); Layer o = new Layer(); o.Kind = q[0]; string tones = "1", d;
          for (int i = 1; i < q.Length; i++) {
            int e = q[i].IndexOf('='); string v = q[i].Substring(e + 1); string[] two = v.Split('-'), pair = v.Split(',');
            switch (q[i].Substring(0, e)) {
              case "s": o.Shape = v; break; case "c": tones = v; break; case "n": o.N = Num(v); break; case "z": o.Z0 = Num(two[0]); o.Z1 = Num(two[two.Length - 1]); break; case "l": o.L0 = Num(two[0]); o.L1 = Num(two[two.Length - 1]); break;
              case "v": o.VX = Num(pair[0]); o.VY = pair.Length > 1 ? Num(pair[1]) : 0; break; case "w": o.W = Num(v); break; case "h": o.H = Num(v); break; case "r": o.R = Num(v); break; case "f": o.F = Num(v); break; case "e": o.E = Num(v); break;
              case "a": o.A = Num(v); break; case "p": o.P = Num(v); break; case "g": o.G = Num(v); break; case "t": o.T = Num(v); break;
            }
          }
          o.Tones = new Color[tones.Length]; for (int i = 0; i < tones.Length; i++) o.Tones[i] = Color.FromArgb(unchecked((int)0xFF000000) | int.Parse(ink[Math.Min(ink.Length - 1, tones[i] - '0')], System.Globalization.NumberStyles.HexNumber));
          if (forms.TryGetValue(o.Shape, out d)) o.Form = Form(d); all.Add(o);
        }
      }
    } catch { all.Clear(); }
    drift = all.Count == 0 ? null : all.ToArray();
  }
  static double Chance(double a, double b) { double x = Math.Sin(a * 127.1 + b * 311.7 + 17.31) * 43758.5453; return x - Math.Floor(x); }
  static double Within(double a, double b) { return a - Math.Floor(a / b) * b; }
  static void Stamp(Graphics g, Layer o, Color c, double x, double y, double r, double turn, double wide, double strong) {
    int a = (int)(150 * Math.Max(0, Math.Min(1, strong))); if (a < 4 || r < .1) return;
    if (o.Form == null) { // a soft dot
      float q = (float)(r * 2.1), i = (float)(r * .85); using (SolidBrush s = new SolidBrush(Color.FromArgb(a / 4, c))) g.FillEllipse(s, (float)x - q, (float)y - q, 2 * q, 2 * q); using (SolidBrush s = new SolidBrush(Color.FromArgb(a, c))) g.FillEllipse(s, (float)x - i, (float)y - i, 2 * i, 2 * i); return;
    }
    using (Matrix had = g.Transform) { g.TranslateTransform((float)x, (float)y); if (turn != 0) g.RotateTransform((float)(turn * 180 / Math.PI)); g.ScaleTransform((float)(r / 10 * (Math.Abs(wide) < .12 ? .12 : wide)), (float)(r / 10)); using (SolidBrush s = new SolidBrush(Color.FromArgb(a, c))) g.FillPath(s, o.Form); g.Transform = had; }
  }
  static void Moving(Graphics g, Layer[] all, float w, float h, float u, double t) { // u: how many pixels one step of the drawing has
    double W = w / u, H = h / u, turn = 2 * Math.PI; g.ScaleTransform(u, u);
    for (int j = 0; j < all.Length; j++) {
      Layer o = all[j]; int n = Math.Min(16, (int)Math.Ceiling(o.N * .75)); double m = o.Z1 * 2 + o.W; bool turns = "leaf petal gem shard confetti bleaf maple".IndexOf(o.Shape) >= 0 && o.Shape.Length > 2;
      for (int i = 0; i < n; i++) {
        double a = Chance(i, j), b = Chance(i, j + 9), c = Chance(i, j + 18), d = Chance(i, j + 27), s = .7 + .6 * c; Color tone = o.Tones[i % o.Tones.Length];
        if (o.Kind == "streak") {
          double dx = Math.Cos(o.G * Math.PI / 180), dy = Math.Sin(o.G * Math.PI / 180), len = o.L0 + (o.L1 - o.L0) * c, x, y;
          if (Math.Abs(dx) > .7) { double R = W + 2 * len; x = Within(a * R + o.VX * s * t, R) - len; y = b * H + (x - W / 2) * dy / dx; } else { double R = H + 2 * len; y = Within(a * R + o.VX * s * t, R) - len; x = b * (W + H * .3) - H * .15 + (y - H / 2) * dx / dy; }
          using (Pen p = new Pen(Color.FromArgb((int)(130 * o.A * (.6 + .4 * b)), tone), o.T)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, (float)x, (float)y, (float)(x - dx * len), (float)(y - dy * len)); }
        } else if (o.Kind == "twinkle") {
          double lit = Math.Pow(Math.Sin(Math.PI * Within(t / (o.P * s) + a * 7, 1)), 2); Stamp(g, o, tone, a * W + o.W * Math.Sin(t * .5 + b * 9), b * H + o.W * .6 * Math.Cos(t * .4 + a * 9), (o.Z0 + (o.Z1 - o.Z0) * c) * (o.Form == null ? 1 : .55 + .45 * lit), 0, 1, o.A * (o.Form == null ? .25 + .75 * lit : lit));
        } else { // it falls, or rises
          double X = W + 2 * m, Y = H + 2 * m, along = Within(b * Y + o.VY * s * t, Y), x = Within(a * X + o.VX * s * t, X) - m + o.W * .5 * Math.Cos(t * o.H * turn * .7 + d * 9), y = along - m + o.W * Math.Sin(t * o.H * turn + d * turn);
          Stamp(g, o, tone, x, y, o.Z0 + (o.Z1 - o.Z0) * d, o.R != 0 ? t * o.R * (c > .5 ? 1 : -1) * s + a * turn : turns ? a * turn : 0, o.F > 0 ? Math.Cos(t * (1.1 + 1.3 * c) + a * turn) : 1, o.A * (.6 + .4 * b) * (o.E > 0 ? Math.Pow(Math.Sin(Math.PI * along / Y), .7) : 1));
        }
      }
    }
  }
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
  // type (nothing sent yet), done (the answer is there), over (closed, but the mouse is still on it). When it is for typing, the box is there in every one of them
  public static void Show() { Start(); lock (gate) { NoBox(); you = claude = hint = ""; state = "listen"; guess = false; want = true; cancel = opened = false; clicked = ""; left = -1; scroll = 0; fromStart = false; } }
  public static void Hide() { lock (gate) { want = false; left = -1; } }
  public static bool Showing { get { lock (gate) return want; } }
  static bool Typing(string s) { return s == "type" || s == "done"; }
  // ---- the box you type in. It is there as long as the pop-up is for typing, whatever Claude is doing, and what stands in it is kept apart from the conversation (you, claude) ----
  static bool box; static string text = ""; static int pos, mark, blinkAt, haltAt;      // pos: where the cursor is; mark: the other end of what is selected; haltAt: when the stop button was pressed
  static readonly List<string> outbox = new List<string>();                             // sent with Enter and not taken by the helper yet: each one waits its turn
  static bool Late { get { return box && outbox.Count > 0; } }                          // you sent something else since: what the helper says now is about the message before
  static void NoBox() { box = false; text = ""; pos = mark = haltAt = 0; outbox.Clear(); }
  static void Touch() { keyAt = blinkAt = Environment.TickCount | 1; }                  // the cursor always shows right after a key or a click
  public static string TakeText() { lock (gate) { if (outbox.Count == 0) return ""; string t = outbox[0]; outbox.RemoveAt(0); return t; } }
  public static string Written { get { lock (gate) return text; } }
  public static void GiveBack(string t) { lock (gate) { if (box && text.Trim().Length == 0) { text = t; pos = mark = t.Length; } } }      // it could not be sent, so it is not lost
  static void Send() { lock (gate) { string t = text.Trim(); if (!box || !want || t.Length == 0) return; Touch(); outbox.Add(t); text = ""; pos = mark = haltAt = 0; if (clicked == "halt") clicked = ""; you = t; claude = hint = ""; guess = fromStart = false; scroll = 0; left = -1; state = "think"; } }
  static void Put(string add) { lock (gate) { int a = Math.Min(pos, mark), b = Math.Max(pos, mark); if (!box || !want || add.Length == 0) return; Touch(); if (text.Length - (b - a) >= 4000) return; text = text.Substring(0, a) + add + text.Substring(b); pos = mark = a + add.Length; } }
  static void Erase(int way, bool word) { lock (gate) { if (!box || !want) return; Touch(); if (mark == pos) mark = word ? Word(pos, way) : Beside(pos, way); int a = Math.Min(pos, mark), b = Math.Max(pos, mark); text = text.Remove(a, b - a); pos = mark = a; } }
  static void Caret(int to, bool select) { lock (gate) { if (!box || !want) return; Touch(); pos = Math.Max(0, Math.Min(text.Length, to)); if (!select) mark = pos; } }
  static int Beside(int i, int way) { int n = Math.Max(0, Math.Min(text.Length, i + way)); if (n > 0 && n < text.Length && char.IsLowSurrogate(text[n]) && char.IsHighSurrogate(text[n - 1])) n += way; return n; }      // one character on; a picture character counts as one
  static int Word(int i, int way) { if (way < 0) { while (i > 0 && text[i - 1] == ' ') i--; while (i > 0 && text[i - 1] != ' ') i--; } else { while (i < text.Length && text[i] != ' ') i++; while (i < text.Length && text[i] == ' ') i++; } return i; }
  // While you are writing something, nothing may close it. SinceKey: how long ago you pressed a key in it, or clicked in it, in ms.
  static int keyAt; public static int SinceKey { get { int k = keyAt; if (k == 0) return int.MaxValue; int d = unchecked(Environment.TickCount - k); return d == -1 ? 0 : d < 0 ? int.MaxValue : d; } }      // -1: this very moment, because Touch rounds up by one; that must not look like "never", or it closes while you type
  static IntPtr home; public static IntPtr Home { set { home = value; } }      // the window you came from. When the pop-up closes with the keyboard in it, that one gets it at once, before Windows gives it to whatever lies on top
  public static volatile bool Under;      // the mouse is on an answer in the typing pop-up: it is being read, or you are about to type again
  public static bool Draft { get { lock (gate) return text.Trim().Length > 0 || outbox.Count > 0; } }
  public static void Quiet() { Start(); lock (gate) { NoBox(); want = false; cancel = false; clicked = ""; left = -1; } }   // for the modes without the pop-up: forget an X from before
  public static void You(string t, bool isGuess) { lock (gate) { if (Late) return; you = t; guess = isGuess; claude = ""; scroll = 0; fromStart = false; } }
  public static void Claude(string t) { lock (gate) if (!Late) claude = t; }
  public static void FromStart() { lock (gate) if (!Late && !fromStart) { fromStart = fromDone = true; scroll = 0; } }
  static bool fromDone;      // it was not you who scrolled there
  public static void Follow() { lock (gate) if (!Late && fromDone) { fromDone = fromStart = false; scroll = 0; } }   // show a long answer from its first line
  public static void State(string s) { lock (gate) { if (Late) return; if (s == "type") box = true; if (s != "answer" && s != "think") haltAt = 0; state = s; if (s != "listen" && s != "done") left = -1; } }
  public static void Hint(string t) { lock (gate) if (!Late) hint = t; }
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

  static Font Pick(float px, FontStyle s) {
    foreach (string n in new string[] { "Segoe UI Variable Text", "Segoe UI", "Inter" }) { Font f = new Font(n, px, s, GraphicsUnit.Pixel); if (f.Name == n) return f; f.Dispose(); }
    return new Font(FontFamily.GenericSansSerif, px, s, GraphicsUnit.Pixel);
  }
  static GraphicsPath Round(RectangleF r, float d) {
    GraphicsPath p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p;
  }
  static List<string> Wrap(Graphics g, string text, Font f, float width, StringFormat sf) {
    List<string> lines = new List<string>();
    foreach (string para in text.Replace("\r", "").Split('\n')) {
      string line = "";
      foreach (string word in para.Split(' ')) {
        string w = word;
        string next = line.Length == 0 ? w : line + " " + w;
        if (line.Length > 0 && g.MeasureString(next, f, 100000, sf).Width > width) { lines.Add(line); line = w; } else line = next;
        while (line.Length > 8 && g.MeasureString(line, f, 100000, sf).Width > width) { int cut = Math.Max(1, (int)(line.Length * width / g.MeasureString(line, f, 100000, sf).Width)); lines.Add(line.Substring(0, cut)); line = line.Substring(cut); }   // one very long word, such as a web address
      }
      if (line.Length > 0) lines.Add(line);
    }
    return lines;
  }
  // Wrapping a long answer anew for every picture would make typing slow, so each paragraph is kept as it was wrapped.
  static readonly Dictionary<string, List<string>> folds = new Dictionary<string, List<string>>();
  static List<string> Fold(Graphics g, string text, Font f, float width, StringFormat sf) {
    List<string> all = new List<string>(); string size = f.Size + " " + width + " "; if (folds.Count > 500) folds.Clear();
    foreach (string para in text.Replace("\r", "").Split('\n')) { List<string> l; if (!folds.TryGetValue(size + para, out l)) folds[size + para] = l = Wrap(g, para, f, width, sf); all.AddRange(l); }
    return all;
  }
  // The box: where each of its lines begins, how far along a line a place in it is, and the box itself.
  static string rowsOf; static float rowsIn; static List<int> rowsAt;
  static List<int> Rows(Graphics g, string t, Font f, float width, StringFormat sf) {
    if (rowsOf == t && rowsIn == width) return rowsAt; List<int> at = new List<int>(); int from = 0; at.Add(0);
    for (;;) {
      int fits = 1, most = Math.Min(t.Length - from, 400); if (g.MeasureString(t.Substring(from, Math.Max(0, most)), f, 100000, sf).Width <= width && most == t.Length - from) break;
      while (fits < most) { int half = (fits + most + 1) / 2; if (g.MeasureString(t.Substring(from, half), f, 100000, sf).Width <= width) fits = half; else most = half - 1; }
      int cut = t.LastIndexOf(' ', Math.Min(t.Length - 1, from + fits), Math.Min(t.Length - 1, from + fits) - from + 1); from = cut > from ? cut + 1 : from + fits; if (from >= t.Length) break; at.Add(from);
    }
    rowsOf = t; rowsIn = width; return rowsAt = at;
  }
  static bool Leftward(char c) { return c >= 0x590 && c <= 0x8FF || c >= 0xFB1D && c <= 0xFDFF || c >= 0xFE70 && c <= 0xFEFC; }      // Arabic and Hebrew run from right to left
  static float Along(Graphics g, string line, int i, Font f, StringFormat sf) {
    if (line.Length == 0) return 0; bool other = false; foreach (char c in line) if (Leftward(c)) { other = true; break; }
    if (!other) return i == 0 ? 0 : g.MeasureString(line.Substring(0, i), f, 100000, sf).Width;
    StringFormat one = new StringFormat(sf); one.SetMeasurableCharacterRanges(new CharacterRange[] { new CharacterRange(i == 0 ? 0 : i - 1, 1) }); RectangleF r = g.MeasureCharacterRanges(line, f, new RectangleF(0, 0, 100000, 1000), one)[0].GetBounds(g);
    return i == 0 != Leftward(line[i == 0 ? 0 : i - 1]) ? r.Left : r.Right;
  }
  static string Row(View v, int i) { int from = v.Rows[i]; return v.Text.Substring(from, (i + 1 < v.Rows.Count ? v.Rows[i + 1] : v.Text.Length) - from); }
  const int Most = 4;                // so many lines of the box show at once
  static void Field(Graphics g, View v, Font f, Font small, StringFormat sf, float y0, float x1) {
    float k = v.Scale, lh = 25 * k, x0 = 52 * k, tx = 62 * k, y = y0 + 18.5f * k; int rows = Math.Min(Most, v.Rows.Count); bool busy = v.State == "think" || v.State == "answer", some = v.Text.Trim().Length > 0;
    Color bright = Tone(0xC79BFF, 0x8E3FD6); RectangleF r = new RectangleF(x0, y0 + 10 * k, x1 - x0, 40 * k + (rows - 1) * lh);
    using (GraphicsPath p = Round(r, 24 * k)) {
      using (SolidBrush s = new SolidBrush(Color.FromArgb((int)(255 * Math.Max(see, .5f)), v.Here ? Tone(0x3A2459, 0xFFFFFF) : Tone(0x2A1A3F, 0xF6F0F9)))) g.FillPath(s, p);
      if (v.Here) using (Pen glow = new Pen(Color.FromArgb(light ? 46 : 70, bright), 6.5f * k)) g.DrawPath(glow, p);
      using (Pen edge = new Pen(v.Here ? bright : Tone(0x5F4879, 0xD6C7DF), (v.Here ? 2.2f : 1f) * k)) g.DrawPath(edge, p);
    }
    int a = Math.Min(v.Pos, v.Mark), b = Math.Max(v.Pos, v.Mark); Color quiet = Tone(0xC6B5D8, 0x75607F); float used = 0;
    using (SolidBrush ink = new SolidBrush(v.Here ? Tone(0xFFFFFF, 0x2A1833) : quiet)) using (SolidBrush mark = new SolidBrush(Tone(0x76589A, 0xDCC8E6))) for (int i = v.First; i < v.First + rows; i++) {
      string line = Row(v, i); int from = v.Rows[i], to = from + line.Length; float ly = y + (i - v.First) * lh;
      if (b > a && a < to && b > from) { float l = Along(g, line, Math.Max(a, from) - from, f, sf), e = Along(g, line, Math.Min(b, to) - from, f, sf); g.FillRectangle(mark, tx + Math.Min(l, e) - 2 * k, ly - k, Math.Abs(e - l) + 4 * k, lh); }
      g.DrawString(line, f, ink, tx, ly, sf); if (i == v.Rows.Count - 1) used = Along(g, line, line.Length, f, sf);
      if (v.Here && v.Blink && v.Pos >= from && (v.Pos < to || i == v.Rows.Count - 1)) { float cx = tx + (v.Text.Length == 0 ? -2 * k : Math.Min(Along(g, line, v.Pos - from, f, sf) + k, x1 - 44 * k - tx)); using (Pen p = new Pen(Tone(0xEBD9FF, 0x7A2FC0), 2.2f * k)) g.DrawLine(p, cx, ly, cx, ly + 23 * k); }
    }
    string grey = !v.Here ? "Click here to type" : v.Text.Length > 0 ? "" : busy ? "You can type now. Enter cuts in" : v.Hint.StartsWith("Type here") ? v.Hint : v.You.Length + v.Claude.Length > 0 ? "Type here to keep going" : "Type your message, then press Enter";
    if (v.Text.Length == 0) using (SolidBrush s = new SolidBrush(v.Here ? Tone(0xBBA8CF, 0x7F6A8B) : quiet)) g.DrawString(grey, f, s, tx + (v.Here ? 3 * k : 0), y, sf);
    else if (!v.Here && tx + used + 16 * k + g.MeasureString(grey, small, 100000, sf).Width < x1 - 44 * k) using (SolidBrush s = new SolidBrush(Tone(0x9C86B4, 0x9A86A6))) g.DrawString(grey, small, s, tx + used + 14 * k, y + (rows - 1) * lh + 2.5f * k, sf);
    v.Go = Rectangle.Empty; v.Field = Rectangle.Round(r); v.At = new PointF(tx, y);
    if (some || busy) { // the round button: sends what is written, or stops the answer while nothing is
      float cx = x1 - 21 * k, cy = y0 + 30 * k + (rows - 1) * lh, d = 13.5f * k; v.Go = new Rectangle((int)(cx - 20 * k), (int)(cy - 20 * k), (int)(40 * k), (int)(40 * k));
      using (SolidBrush s = new SolidBrush(Color.FromArgb(!some && v.Held ? 110 : 255, v.Here ? bright : Tone(0x8D6FB5, 0xB48CD0)))) g.FillEllipse(s, cx - d, cy - d, 2 * d, 2 * d); Color sign = Tone(0x24143A, 0xFFFFFF);
      if (some) using (Pen p = new Pen(sign, 2.3f * k)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawLine(p, cx, cy + 5.5f * k, cx, cy - 5.5f * k); g.DrawLines(p, new PointF[] { new PointF(cx - 5 * k, cy - .8f * k), new PointF(cx, cy - 5.8f * k), new PointF(cx + 5 * k, cy - .8f * k) }); }
      else using (GraphicsPath p = Round(new RectangleF(cx - 4.6f * k, cy - 4.6f * k, 9.2f * k, 9.2f * k), 3 * k)) using (SolidBrush s = new SolidBrush(sign)) g.FillPath(s, p);
    }
  }
  public class View { public string You = "", Claude = "", State = "listen", Hint = ""; public bool Guess, FromStart; public float Level, Scale = 1, Left = -1; public double Time; public int Scroll, Room = 9; public Rectangle Close, Open; public int More;
    // the box. Here: the keyboard is in it; Blink: the cursor shows just now; Top: the pop-up hangs from the top of the screen, so the box is its first line; Held: the stop button was just pressed
    public bool Box, Here, Blink, Top, Held; public string Text = ""; public int Pos, Mark, First; public List<int> Rows; public Rectangle Field, Go; public PointF At; }
  // Draws the whole bar.
  public static Bitmap Draw(View v) {
    float k = v.Scale, w = W * k, pad = 20 * k, leftPad = 62 * k, right = 92 * k, lh = 25 * k; string state = v.State;
    StringFormat sf = new StringFormat(StringFormat.GenericTypographic); sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
    using (Font f = Pick(17 * k, FontStyle.Regular)) using (Font small = Pick(14 * k, FontStyle.Regular)) using (Bitmap one = new Bitmap(1, 1)) using (Graphics m = Graphics.FromImage(one)) {
      m.TextRenderingHint = TextRenderingHint.AntiAlias;
      string top = state == "note" ? v.Hint : state == "place" ? "Drag me where you want me, then press X" : state == "ask" ? "Claude needs your OK. Click here to see it" : v.You.Length > 0 ? v.You : v.Box ? v.Claude : state == "open" ? "Waking Claude up. Wait for the chime" : state == "missed" ? "Claude missed that. Please say it again" : "What can I help you with?";
      List<string> a = Fold(m, top, f, w - leftPad - right, sf), b = v.Claude.Length > 0 && !(v.Box && v.You.Length == 0) ? Fold(m, v.Claude, f, w - leftPad - pad, sf) : new List<string>();
      if (v.Box && a.Count > 2) { a = a.GetRange(0, 2); a[1] = a[1].Substring(0, Math.Max(0, a[1].Length - 2)) + "\u2026"; }
      bool alone = v.Box && a.Count + b.Count == 0 && v.Hint.Length == 0; float edgeAt = w - (alone || v.Top ? 86 : 18) * k; int room = v.Room;      // alone: nothing but the box
      if (v.Box) { v.Rows = Rows(m, v.Text, f, edgeAt - leftPad - 44 * k, sf); int at = 0; while (at + 1 < v.Rows.Count && v.Rows[at + 1] <= v.Pos) at++; v.First = Math.Max(0, Math.Min(v.Rows.Count, at + 1) - Most); room = Math.Max(3, room - 1 - Math.Min(Most, v.Rows.Count)); }
      if (a.Count > 3) a = a.GetRange(a.Count - 3, 3);
      int hidden = Math.Max(0, b.Count - room), start = Math.Max(0, Math.Min(hidden, v.FromStart ? v.Scroll : hidden - v.Scroll)); v.More = hidden;
      if (hidden > 0) b = b.GetRange(start, room);
      string low = state == "note" ? "" : state == "think" && b.Count == 0 ? "Thinking" : v.Hint.Length > 0 && !(v.Box && v.Hint.StartsWith("Type here")) ? v.Hint : hidden > 0 && start < hidden ? "Scroll for more" : "";
      float h = 60 * k + (a.Count - 1) * lh + (b.Count > 0 ? 14 * k + b.Count * lh : 0) + (low.Length > 0 ? lh : 0), field = 0, talk = 0;
      if (v.Box) { field = 60 * k + (Math.Min(Most, v.Rows.Count) - 1) * lh; talk = alone ? 0 : h - 8 * k; h = talk + field; }
      Bitmap bmp = new Bitmap((int)Math.Ceiling(w), (int)Math.Ceiling(h), PixelFormat.Format32bppPArgb);
      using (Graphics g = Graphics.FromImage(bmp)) {
        g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.Clear(Color.Transparent);
        using (GraphicsPath p = Round(new RectangleF(.5f * k, .5f * k, w - 1 * k, h - 1 * k), 28 * k)) using (LinearGradientBrush back = new LinearGradientBrush(new RectangleF(0, -1, w, h + 2), Color.FromArgb((int)(255 * see), Tone(0x2C1C42, 0xFDFAFE)), Color.FromArgb((int)(255 * see), Low()), 90f)) using (Pen edge = new Pen(Tone(0x6D5489, 0xCDBBD5), k)) {
          g.FillPath(back, p); Layer[] moves = drift; if (moves != null) { GraphicsState had = g.Save(); try { g.SetClip(p); Moving(g, moves, w, h, 1.2f * k, v.Time + 40); } catch { drift = null; } g.Restore(had); } g.DrawPath(edge, p); }
        // three sound bars: they follow your voice while it listens and Claude's voice while it answers, and ripple while Claude thinks
        if (v.Box && v.Top && !alone) g.TranslateTransform(0, field - 8 * k);
        Color rose = Tone(0xCDA3F5, 0x7A3FA8); bool still = Typing(state) || state == "note" || state == "over" || state == "place";
        for (int i = 0; i < 3; i++) {
          double beat = .5 + .5 * Math.Sin(v.Time * (state == "listen" ? 2.2 : 5.5) - i * .9); float loud = v.Level * (i == 1 ? 1.7f : 1f);
          float full = i == 1 ? 12 * k : 26 * k, e = still ? .5f : state == "listen" ? .45f + .1f * (float)beat + .5f * loud : state == "answer" && v.Level > .02f ? .35f + .15f * (float)beat + .6f * loud : .35f + .6f * (float)beat, bh = Math.Max(6 * k, full * Math.Min(1.5f, e));
          using (GraphicsPath p = Round(new RectangleF(22 * k + i * 8 * k, 30 * k - bh / 2, 5 * k, bh), 5 * k)) using (SolidBrush s = new SolidBrush(rose)) g.FillPath(s, p);
        }
        float y = 30 * k - 11.5f * k; Color ink = state == "ask" || state == "note" ? Tone(0xFFFFFF, 0x2A1833) : v.You.Length == 0 ? Tone(0xD2C2E2, 0x6B5676) : v.Guess ? Tone(0xC6B5D8, 0x75607F) : Tone(0xFFFFFF, 0x2A1833);
        using (SolidBrush s = new SolidBrush(ink)) foreach (string l in a) { g.DrawString(l, f, s, leftPad, y, sf); y += lh; }
        if (b.Count > 0) {
          y += 5 * k; using (Pen p = new Pen(Tone(0x573F72, 0xE0D2E6), k)) g.DrawLine(p, leftPad, y, w - pad, y); y += 9 * k;
          using (SolidBrush s = new SolidBrush(Tone(0xEBE0F0, 0x3B2646))) foreach (string l in b) { g.DrawString(l, f, s, leftPad, y, sf); y += lh; }
        }
        if (low.Length > 0) using (SolidBrush s = new SolidBrush(Tone(0xC6B5D8, 0x75607F))) g.DrawString(low, low == "Thinking" ? f : small, s, leftPad, y + (low == "Thinking" ? 0 : 2 * k), sf);
        g.ResetTransform(); if (v.Box) Field(g, v, f, small, sf, v.Top ? 0 : talk, edgeAt);
        // a thin line that runs out just before it closes
        if (v.Left >= 0 && v.Left < 1) using (Pen p = new Pen(Color.FromArgb(170, rose), 2 * k)) { p.StartCap = p.EndCap = LineCap.Round; float len = (w - leftPad - pad) * v.Left; if (len > 1) g.DrawLine(p, leftPad, h - 6 * k, leftPad + len, h - 6 * k); }
        // open the full window, and stop
        float cy = 30 * k, r = 5.5f * k; using (Pen p = new Pen(Tone(0xD8C9E6, 0x5A4665), 1.8f * k)) {
          p.StartCap = p.EndCap = LineCap.Round; float cx = w - 30 * k; g.DrawLine(p, cx - r, cy - r, cx + r, cy + r); g.DrawLine(p, cx + r, cy - r, cx - r, cy + r);
          if (state != "place" && state != "note") { cx = w - 64 * k; r = 6 * k; g.DrawLine(p, cx - r, cy + r, cx + r, cy - r); g.DrawLines(p, new PointF[] { new PointF(cx, cy - r), new PointF(cx + r, cy - r), new PointF(cx + r, cy) }); }
        }
      }
      v.Close = new Rectangle((int)(w - 47 * k), 0, (int)(47 * k), (int)(60 * k)); v.Open = state == "place" || state == "note" ? Rectangle.Empty : new Rectangle((int)(w - 81 * k), 0, (int)(34 * k), (int)(60 * k));
      return bmp;
    }
  }

  class BarForm : Form {
    float alpha; Rectangle close, open; System.Windows.Forms.Timer tick; int began = Environment.TickCount, placed, overSince; Rectangle area; int more;
    public BarForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Location = new Point(-4000, -4000); Size = new Size(1, 1); Text = "Hey Claude bar"; tick = new System.Windows.Forms.Timer(); tick.Interval = 33; tick.Tick += delegate { Step(); }; tick.Start(); }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08080088; return c; } } // layered, no-activate, tool window, topmost
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void WndProc(ref Message m) {
      if (m.Msg == 0x21) { bool t; lock (gate) t = box && want; m.Result = new IntPtr(t ? 1 : 3); return; }  // unless you are typing in it, a click never makes this the active window
      base.WndProc(ref m);
    }
    protected override bool IsInputKey(Keys k) { return true; }
    protected override void OnKeyPress(KeyPressEventArgs e) { if (e.KeyChar >= ' ' && e.KeyChar != 127) Put(e.KeyChar.ToString()); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e) {
      bool ctrl = e.Control && !e.Alt; int p, n; string t; lock (gate) { p = pos; n = text.Length; t = text.Substring(Math.Min(pos, mark), Math.Abs(pos - mark)); }
      if (e.KeyCode == Keys.Back) Erase(-1, ctrl);
      else if (e.KeyCode == Keys.Delete) Erase(1, ctrl);
      else if (ctrl && e.KeyCode == Keys.A) { Caret(0, false); Caret(n, true); }
      else if (ctrl && (e.KeyCode == Keys.C || e.KeyCode == Keys.X)) { if (t.Length > 0) { try { Clipboard.SetText(t); if (e.KeyCode == Keys.X) Erase(-1, false); } catch { } } }
      else if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right) lock (gate) { int way = e.KeyCode == Keys.Left ? -1 : 1; Caret(pos != mark && !e.Shift ? (way < 0 ? Math.Min(pos, mark) : Math.Max(pos, mark)) : ctrl ? Word(pos, way) : Beside(pos, way), e.Shift); }
      else if (e.KeyCode == Keys.Home || e.KeyCode == Keys.End) Caret(e.KeyCode == Keys.Home ? 0 : n, e.Shift);
      else if (e.KeyCode == Keys.Escape) Gone();
      else if (e.KeyCode == Keys.Enter) Send();
      else if (ctrl && e.KeyCode == Keys.V) { try { Put(Clipboard.GetText().Replace("\r", "").Replace("\n", " ")); } catch { } }
      else return; e.Handled = true; e.SuppressKeyPress = true;
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    View seen; bool here; int shownAt, overAt;
    // Where in the text the mouse is; next to it: its end.
    int Pointed(Point p) {
      View v = seen; if (v == null || v.Rows == null || !v.Field.Contains(p) || v.Text.Length == 0) return int.MaxValue; float k = v.Scale, x = p.X - v.At.X, near = float.MaxValue; int best = 0;
      int row = Math.Max(v.First, Math.Min(Math.Min(v.First + Most, v.Rows.Count) - 1, v.First + (int)Math.Floor((p.Y - v.At.Y) / (25 * k)))); string line = Row(v, row); StringFormat sf = new StringFormat(StringFormat.GenericTypographic); sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
      using (Font f = Pick(17 * k, FontStyle.Regular)) using (Bitmap one = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(one)) { g.TextRenderingHint = TextRenderingHint.AntiAlias; for (int i = 0; i <= line.Length; i++) { float d = Math.Abs(Along(g, line, i, f, sf) - x); if (d < near) { near = d; best = i; } } }
      return v.Rows[row] + (best == line.Length && row < v.Rows.Count - 1 ? Math.Max(0, best - 1) : best);      // the end of a line that goes on belongs to the next one
    }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong(IntPtr h, int i, int v);
    protected override void OnFormClosing(FormClosingEventArgs e) { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Gone(); } }      // Alt+F4 puts it away like the X, and it can come back
    // closing happens right here, at once, whatever the rest of the app is busy with
    static void Gone() { lock (gate) { clicked = "stop"; want = false; cancel = true; } }
    Point grab, from; bool down, dragging; Point at;
    protected override void OnMouseDown(MouseEventArgs e) { bool t; lock (gate) { t = box && want; if (t) Touch(); } if (t && GetForegroundWindow() != Handle) SetForegroundWindow(Handle); down = true; dragging = false; grab = Cursor.Position; from = at; }
    protected override void OnMouseMove(MouseEventArgs e) {
      Cursor = dragging ? Cursors.SizeAll : box && seen != null && seen.Field.Contains(e.Location) && !seen.Go.Contains(e.Location) ? Cursors.IBeam : Cursors.Hand; if (!down) return; Point p = Cursor.Position;
      if (!dragging && Math.Abs(p.X - grab.X) + Math.Abs(p.Y - grab.Y) < 6) return; dragging = true;
      at = new Point(from.X + p.X - grab.X, from.Y + p.Y - grab.Y); SetWindowPos(Handle, new IntPtr(-1), at.X, at.Y, 0, 0, 0x11);
    }
    protected override void OnMouseUp(MouseEventArgs e) {
      down = false;
      if (dragging) { dragging = false; Rectangle r = Screen.FromPoint(new Point(at.X + last.Width / 2, at.Y + last.Height / 2)).WorkingArea;
        lock (gate) { fromTop = at.Y + last.Height / 2 < r.Y + r.Height / 2; placedByHand = true; spotX = at.X + last.Width / 2; spotY = fromTop ? at.Y : at.Y + last.Height; moved = spotX + " " + spotY + " " + (fromTop ? 1 : 0); } return; }
      if (close.Contains(e.Location)) { Gone(); return; }
      if (box && want && seen != null) { // a button, or else the cursor goes into the box: where you clicked in the text, or at its end
        bool some = seen.Text.Trim().Length > 0; if (seen.Go.Contains(e.Location)) { if (some) Send(); else lock (gate) { clicked = "halt"; haltAt = Environment.TickCount | 1; } return; }
        if (!open.Contains(e.Location) && (seen.State != "ask" || seen.Field.Contains(e.Location))) { Caret(Pointed(e.Location), false); return; }
      }
      lock (gate) { clicked = state == "place" ? "" : open.Contains(e.Location) || state == "ask" ? "open" : ""; opened = clicked == "open"; }      // you go to Claude itself: then it goes at once, also with the mouse on it
    }
    protected override void OnMouseWheel(MouseEventArgs e) { if (more > 0) lock (gate) { fromDone = false; int s = (fromStart ? scroll : more - scroll) + (e.Delta > 0 ? -2 : 2); fromStart = s < more; scroll = fromStart ? Math.Max(0, s) : 0; } }      // scrolled up, it stays at that line while the answer grows; at the end it follows again
    Size last; int asideX, asideY;      // how far it steps aside, so that it does not lie on the meter
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string kind, string title);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out EDGES r); struct EDGES { public int L, T, R, B; }
    void Aside(float k) {
      asideX = asideY = 0; IntPtr m = FindWindow(null, "Meter"); EDGES r; if (m == IntPtr.Zero || !IsWindowVisible(m) || !GetWindowRect(m, out r) || r.R - r.L < 60) return;
      int w = (int)Math.Ceiling(W * k), gap = (int)(10 * k), x = area.X + (area.Width - w) / 2, low = area.Bottom - (int)(28 * k); if (r.T >= low || r.B <= low - (int)(200 * k) || r.L >= x + w + gap || r.R <= x - gap) return;
      int to = r.L + r.R >= 2 * x + w ? r.L - gap - w : r.R + gap; if (to >= area.X + gap && to + w <= area.Right - gap) asideX = to - x; else asideY = low - r.T + gap;      // beside it, or if there is no room for that, above it
    }
    void Step() {
      View v = new View(); bool w; float l; bool hand, top; int sx, sy; float grow; lock (gate) { v.You = you; v.Claude = claude; v.State = state; v.Guess = guess; v.Hint = hint; v.Left = left; v.Scroll = scroll; v.FromStart = fromStart; v.Box = box; v.Text = text; v.Pos = pos; v.Mark = mark; v.Held = haltAt != 0 && Environment.TickCount - haltAt < 4000; w = want; l = state == "answer" ? Math.Min(1, Sound.Now * 2.2f) : level; hand = placedByHand; top = fromTop; sx = spotX; sy = spotY; grow = big; }
      // it stays while the mouse is on it, so an answer never disappears under your eyes; the X always closes it at once
      bool over = Visible && alpha > 0 && new Rectangle(at, last).Contains(Cursor.Position); if (!over || w) overSince = 0; else if (overSince == 0) overSince = Environment.TickCount;
      bool stay = !w && over && !Cancelled && !opened && Environment.TickCount - overSince < 120000 && (v.Claude.Length > 0 || v.State == "over"); if (stay) { v.State = "over"; v.Left = -1; v.Hint = "Move the mouse away to close"; v.Box = false; }
      if (!over || !v.Box || v.Claude.Length == 0) overAt = 0; else if (overAt == 0) overAt = Environment.TickCount; Under = overAt != 0 && Environment.TickCount - overAt < 120000;
      if (!w && !stay && alpha <= 0) { if (Visible) Visible = false; here = Under = false; tick.Interval = 60; return; }
      tick.Interval = 33; if (dragging) return;
      bool first = alpha <= 0; if (alpha <= 0 || hand) { area = Screen.FromPoint(hand ? new Point(sx, top ? sy + 1 : sy - 1) : Cursor.Position).WorkingArea; } if (alpha <= 0) { began = Environment.TickCount; shownAt = began; }
      if (!w && GetForegroundWindow() == Handle && home != Handle && IsWindowVisible(home) && !IsIconic(home)) SetForegroundWindow(home);
      bool front = GetForegroundWindow() == Handle || Environment.TickCount - shownAt < 450 && w; if (front && !here) blinkAt = Environment.TickCount; here = front; v.Here = here && w; v.Blink = (Environment.TickCount - blinkAt) % 1060 < 560; v.Top = hand && top;      // it gets the keyboard a moment after it shows
      alpha = w || stay ? Math.Min(1, alpha + .34f) : Math.Max(0, alpha - .5f); shownLevel += (l - shownLevel) * .45f;
      float k = 1; try { k = Math.Max(1, GetDpiForWindow(Handle) / 96f); } catch { } k *= grow; if (first && !hand) Aside(k);
      v.Scale = k; v.Level = shownLevel; v.Time = (Environment.TickCount - began) / 1000.0; v.Room = Math.Max(4, Math.Min(14, (int)((area.Height * .55f - 90 * k) / (25 * k))));
      int ex = GetWindowLong(Handle, -20), wish = v.Box ? ex & ~0x08000000 : ex | 0x08000000; if (ex != wish) SetWindowLong(Handle, -20, wish);      // only the box may take the keyboard
      if (!Visible) { Visible = true; if (!IsWindowVisible(Handle)) ShowWindow(Handle, 4); }   // a program started without a window gets its first window hidden too
      using (Bitmap b = Draw(v)) {
        close = v.Close; open = v.Open; more = v.More; seen = v;
        int x = hand ? sx - b.Width / 2 : area.X + (area.Width - b.Width) / 2 + asideX, yy = !hand ? area.Bottom - b.Height - (int)(28 * k) - asideY : top ? sy : sy - b.Height;
        at = new Point(Math.Max(area.X, Math.Min(area.Right - b.Width, x)), Math.Max(area.Y, Math.Min(area.Bottom - b.Height, yy))); last = b.Size; Point zero = new Point(0, 0); Size size = b.Size;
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
$sideNames = '^new( chat| session| task)?$', '^(open|close|show|hide|toggle|collapse|expand) (the )?sidebar$'
$liveNames = '^turn off (the )?(microphone|mic)$', '^mute( (the )?(microphone|mic))?$'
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
  try { foreach ($b in $AE::FromHandle($handle).FindAll($TS::Descendants, $what)) { New-Object psobject -Property @{ El = $b; Win = $handle; Name = (([string]$b.Cached.Name) -replace '\s+', ' ').Trim(); On = $b.Cached.IsEnabled } } } finally { $on.Dispose() }
}
function Pick($buttons, $patterns, $avoid) {
  foreach ($p in $patterns) { foreach ($b in $buttons) { if ($b.Name.Length -le 40 -and $b.Name -match $p -and -not ($avoid -and $b.Name -match $avoid)) { return $b } } }
  return $null
}
# Presses without bringing Claude's window to the front (see Quiet). $front: the usual way, which does: for a second try after a press that did nothing, and for voice mode if it turned out that Claude's microphone only opens in front.
$hushed = $false; $needFront = $false; $quietOk = $false; $lent = 0      # hushed: the last press or the last writing was a quiet one. needFront: found out that Claude's microphone wants its window in front. quietOk: found out that it does not. lent: how often it opened right after the window got the front
function Lend-Front($h) { [Hc]::HoldFront($false); [void][Hc]::Front($h); [Hc]::HoldFront($true) }      # for a moment: the next Hold-Back gives it back. Much faster than a press through UI Automation, which can wait two seconds for the front and makes the taskbar flash
function Press($b, $front) {
  $p = $null; $script:hushed = $false
  if (-not $front -and $b.Win) {
    $r = $b.El.Current.BoundingRectangle; if (-not $r.IsEmpty -and $r.Width -gt 1 -and [Quiet]::Press($b.Win, $r.X + $r.Width / 2, $r.Y + $r.Height / 2, $b.El.Current.Name)) { $script:hushed = $true; return }
  }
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
function Press-Chat($handle, $url, $front) {
  try {
    if (Is-New $url) { $n = Pick @(Buttons $handle $isPressable) @('^new chat', '^new$') $null; if ($n) { Press $n $front; return $true }; return $false }
    $id = ($url -split '/')[-1]; if ($id.Length -lt 12) { return $false }
    foreach ($e in $AE::FromHandle($handle).FindAll($TS::Descendants, $isLink)) { $p = $null; if ($e.TryGetCurrentPattern($VP, [ref]$p) -and ([string]$p.Current.Value) -like "*$id*") { Press (New-Object psobject -Property @{ El = $e; Win = $handle; Name = 'a chat' }) $front; return $true } }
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
  if ($t -match '^(listening|speaking|thinking|connecting|starting|reply|ask|write|type|how can i help|message|microphone|mic|muted|paused)\b.{0,60}(to send\)|a message|to claude|today\??|\.\.\.|\u2026)$' -or $t -match 'type a message \(enter to send\)$') { return '' }
  return $t
}
function Box-Raw($handle) { $p = $null; try { $e = Find-Box $handle; if ($e -and $e.TryGetCurrentPattern($VP, [ref]$p)) { return (([string]$p.Current.Value) -replace '\s+', ' ').Trim() } } catch { }; return '' }      # with the grey words: "Connecting...", "Listening... or type a message"
function Box-Words($handle) { try { return Words-In (Find-Box $handle) } catch { return '' } }
function Fill-Box($handle, $text, $front) { # puts the words in without needing the keyboard. $front: the usual way, for when the quiet one did nothing
  $e = Find-Box $handle; if (-not $e) { return $false }; $p = $null; $script:hushed = $false
  try { if (-not $e.TryGetCurrentPattern($VP, [ref]$p) -or $p.Current.IsReadOnly) { return $false }; if (-not $front) { $r = $e.Current.BoundingRectangle; if (-not $r.IsEmpty -and $r.Width -gt 1 -and [Quiet]::Write($handle, $r.X + $r.Width / 2, $r.Y + $r.Height / 2, $e.Current.Name, $text)) { $script:hushed = $true; return $true } }; $p.SetValue($text); return $true } catch { return $false }
}
function Quiet-Enter($handle) { try { $e = Find-Box $handle; $r = $e.Current.BoundingRectangle; return (-not $r.IsEmpty -and [Quiet]::Enter($handle, $r.X + $r.Width / 2, $r.Y + $r.Height / 2, $e.Current.Name)) } catch { return $false } }
function Focus-Box($handle) { $e = Find-Box $handle; if ($e) { try { $e.SetFocus() } catch { } } }
function Squash($t) { ([string]$t) -replace '\s+', '' }

# ---- the stage: Claude's window while the pop-up works. Out of sight meanwhile, and put back the way it was after ----
$stage = $null; $wasAway = $false
function Stage-On($h, $fore, $opened) { # fore: what was in front before; opened: Claude had to be opened for this, so it is put away again after
  if ($script:stage -and $script:stage.h -ne $h) { Stage-Off $false }
  if (-not $script:stage) {
    if (-not $fore) { $fore = [Hc]::Foreground() }; $view = $(if ($opened) { 0 } else { [Hc]::InView($h) })
    $script:stage = @{ h = $h; keep = $view -ge .25; away = $script:wasAway; iconic = [bool]($opened -or [Hc]::Iconic($h)); front = ($fore -eq $h); held = ($fore -eq $h); before = $fore; home = ''; draft = ''; jumped = 0; jumps = 0; inBar = $false; above = $(if ($opened -or [Hc]::Iconic($h)) { [IntPtr]::Zero } else { [Hc]::Above($h) }) }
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
function Hold-Back { $s = $script:stage; if ($s) { [Hc]::KeepBack($s.h, $(if ($s.inBar) { [Bar]::Handle } else { $s.before }), -not $s.keep, $s.above); if (-not $s.keep) { [Hc]::Afloat($s.h) } } }
function Stage-Off($show) {
  [Hc]::Guard([IntPtr]::Zero, [IntPtr]::Zero, $false, [IntPtr]::Zero)      # from here on Claude may come to the front again
  if ($script:owe) { # first find out which chat that was, because its page is left now
    if ($show) { [void](Remember $script:owe); $script:owe = $null } else { Settle-Owed; if ($script:owe) { if (-not [Hc]::Closed) { return }; $script:owe = $null } }
  }
  [Hc]::Easy = 0
  $s = $script:stage; $script:stage = $null; if (-not $s -or -not [Hc]::Alive($s.h)) { return }
  if ($show) { [Hc]::Reveal($s.h); return }
  # who should have the front afterwards: whatever the person is in by now, or else what they were in before
  $fore = [Hc]::Foreground(); $to = $(if (-not (Ours $fore $s.h)) { $fore } elseif (-not $s.front) { $s.before } else { [IntPtr]::Zero }); if ($to -eq [Bar]::Handle) { $to = [IntPtr]::Zero }
  if ($s.iconic) { Give-Front $s $to; if ($s.away) { [Hc]::PutAway($s.h) } else { [Hc]::Tuck($s.h) }; [Hc]::Unveil($s.h, $s.above); Give-Front $s $to; return }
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
  Give-Front $s $to; [Hc]::Unveil($s.h, $s.above)
  if ($to -eq [IntPtr]::Zero -and $s.front) { [void][Hc]::Front($s.h) }
}
function Ours($f, $h) { $f -eq $h -or $f -eq [Bar]::Handle -or $f -eq [IntPtr]::Zero }
function Give-Front($s, $to) {
  if ($to -eq [IntPtr]::Zero) { if (-not $s.front) { [Hc]::KeepBack($s.h, $to, -not $s.keep, $s.above) }; return }      # nowhere to go back to: the next window, never Claude
  $f = [Hc]::Foreground(); if ($f -eq $s.h) { [Hc]::KeepBack($s.h, $to, -not $s.keep, $s.above) } elseif ((Ours $f $s.h) -and $f -ne $to) { [void][Hc]::Back($to, $s.h) } }
function Let-Go($h) { if ($script:stage) { return }; if ($script:wasAway -and $h) { $f = [Hc]::Foreground(); [Hc]::PutAway($h); if ($f -eq $h) { [void][Hc]::Back([IntPtr]::Zero, $h) } }; $script:wasAway = $false; Uncover-All }   # it was made see-through before it came up, but nothing is going to be done with it
function Uncover-All { foreach ($o in [Hc]::Windows()) { if ([Hc]::Veiled($o.Handle)) { [Hc]::Unveil($o.Handle, [IntPtr]::Zero); Say 'note' 'put a hidden Claude window back' } } }
# Claude came to the front: by itself just after something was done to it, or because the person wants to see it?
function T9($x) { [IO.File]::AppendAllText([IO.Path]::GetTempPath() + 'lab-steps.txt', ([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()).ToString() + ' ' + $x + "`n") }
function Mind-Front($since) {
  [Hc]::Watch()
  $s = $script:stage; if (-not $s) { return }; $f = [Hc]::Foreground(); $n = Now
  if ($f -ne $s.h) { $s.inBar = $f -eq [Bar]::Handle; if (-not $s.inBar -and [Hc]::Real($f)) { $s.before = $f; if ([Hc]::Idle() -lt 1500) { $s.front = $false } } }   # where you are now is where you go back to
  if ($s.keep) { # it was in view already: only the keyboard matters
    if ([Hc]::Iconic($s.h)) { $s.keep = $false; $s.iconic = $true; Say 'note' 'you minimized Claude, it goes on out of sight'; if ([Hc]::Veil($s.h)) { [Hc]::Unseen($s.h) }; return }
    if ($f -ne $s.h) { $s.held = $false } elseif (-not $s.held) { if ($n - $since -gt 1200 -and [Hc]::Idle() -lt 1200 -and ([Hc]::Over($s.h) -or [Hc]::ByHand())) { $s.held = $true; $s.front = $true; $s.home = ''; $s.draft = '' } else { Hold-Back } }
    # another window lies right over it now: Claude's page would stand still, and the answer with it. So it goes on see-through, until what covers it changes
    if ($f -ne $s.h -and $n - [double]$s.looked -gt 500) { $s.looked = $n; if ([Hc]::InView($s.h) -gt 0) { $s.under = 0 } elseif (++$s.under -ge 2) { $s.under = 0; $s.over = [Hc]::AllAbove($s.h); $s.above = [Hc]::Above($s.h); T9 ('covered, over: ' + $s.over.Count); [Hc]::Easy = 0x4000; if ($s.over.Count -and [Hc]::Veil($s.h)) { T9 ('veiled ' + [Hc]::TryTop($s.h)); $s.keep = $false; $s.sunk = [Hc]::Cover($s.h); T9 ('cover ' + $s.sunk.Length); $script:steps = 60 } } }
    return
  }
  if ($s.sunk -and $f -ne $s.h -and $n - [double]$s.looked -gt 500) { $s.looked = $n; if ([Hc]::Cover($s.h) -ne $s.sunk) { [Hc]::Easy = 0x4000; [Hc]::Surface($s.h, $s.over); $s.keep = $true; $s.sunk = ''; return } }
  if ([Hc]::Iconic($s.h)) { Say 'note' 'you clicked Claude on the taskbar'; Stage-Off $true; return }
  if ($script:steps) { T9 'afloat' }; [Hc]::Afloat($s.h); if ($script:steps) { T9 'afloat done' }
  if ($f -ne $s.h) { $s.held = $false; return }
  if ($s.held) { return }
  # by itself, unless the mouse is on the taskbar, or it was brought up again and again
  $typing = [Bar]::SinceKey -lt 2500
  if ($s.jumped -and $n - $s.jumped -gt 6000) { $s.jumps = 0 }; if (-not $s.jumped -or $n - $s.jumped -gt 700) { $s.jumps++ }
  if ($n - $since -gt 2500 -and -not $typing -and ([Hc]::ByHand() -or ($s.jumps -ge 4 -and [Hc]::Idle() -lt 1200))) { Say 'note' 'you opened the Claude window'; Stage-Off $true; return }
  if (-not $s.jumped) { Say 'note' 'Claude came up by itself, put it back' }; $s.jumped = $n; Hold-Back
}

# ---- moving around in Claude ----
function Quit { [Bar]::Cancelled -or $script:asked -or ($script:starting -and $script:leftText -and (Asked-Already)) }
$looked = ''; $askedIn = 'bar'; $starting = $false; function Asked-Already { # the question about how much is left, while Claude is still getting ready
  if (-not [Hc]::Words -or [Hc]::WordsAgo -lt $(if ([Hc]::WordsGood) { 550 } else { 1600 })) { return $false }
  $w = [Hc]::Words; if ($w -eq $script:looked) { return $false }; $script:looked = $w; $script:asked = Asks-Left $w $true; if ($script:asked) { Show-Left $script:askedIn $w }; return $script:asked
}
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
  if ($n -and $script:hushed) { if (Wait-Page $h $isNew 1100) { return $true }; if (Quit) { return $false }; Say 'note' 'new chat: a quiet press did nothing'; try { Press $n $true } catch { $n = $null } }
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
  foreach ($way in 'sidebar', 'sidebar again', 'name', 'link') {
    if (Quit) { return $false }; $did = $false; if ($way -eq 'sidebar again' -and -not ($tried.Count -and $script:hushed)) { continue }
    if ($way -like 'sidebar*') { $did = Press-Chat $h $goal ($way -ne 'sidebar') } elseif ($way -eq 'name') { $did = Press-Title $h $titles[$goal] } else { Open-Link $goal; $did = $true }
    if ($did) { $tried += $way; if (Wait-Page $h $there $(if ($way -eq 'link') { 6000 } elseif ($script:hushed) { 1200 } else { 1800 })) { Say 'note' ('same chat: ' + (Mask $goal) + ' by ' + $way); Wait-Loaded $h $old; return $true } }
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
  while ($c.ElapsedMilliseconds -lt 45000) { if (Quit) { # it is still coming up: wait for it, so it can be put away again before anyone sees it
      if ($hid) { while ($c.ElapsedMilliseconds -lt 8000 -and -not [Hc]::Urgent -and -not (Claude-Main)) { Start-Sleep -Milliseconds 100 }; Start-Sleep -Milliseconds 300; Let-Go $hid.Handle }
      else { $f = [Hc]::Foreground(); while ($c.ElapsedMilliseconds -lt 15000 -and -not [Hc]::Urgent) { $w = Claude-Main; if ($w) { [Hc]::Tuck($w.Handle); if ([Hc]::Foreground() -ne $f) { [void][Hc]::Back($f, $w.Handle) }; Start-Sleep -Milliseconds 400; $w = Claude-Main; if ($w -and -not [Hc]::Iconic($w.Handle)) { [Hc]::Tuck($w.Handle) }; break }; Start-Sleep -Milliseconds 50 } }
      return $null }
    Start-Sleep -Milliseconds 120; $w = Claude-Main; if ($w) { if ($hid -and $hid.Handle -ne $w.Handle) { [Hc]::Unveil($hid.Handle, [IntPtr]::Zero); $script:wasAway = $false }; return $w.Handle } }
  $script:wasAway = $false; Uncover-All; return $null
}

# ---- voice: starting it, and hanging up for real ----
# Its microphone button shows right after the press, but Claude only hears you once its Stop button and "Listening" are there. Words said in between are lost, so only then is it ready.
$unsure = 0
function Start-Voice($h, $ms) { # presses the voice button and waits until Claude listens. Says how it went.
  $c = [Diagnostics.Stopwatch]::StartNew(); $presses = 0; $at = 0; $b = @(); $mic = 0; $stop = 0; $listen = 0; $mute = $false; $muteAt = 0; $again = 0; $known = @{}; $menu = $false; $hidden = 0; $quiet = $false; $nudged = 0; $ons = 0; $late = $(if ($script:unsure) { 1500 } else { 3500 }); [Sound]::Follow(@(Claude-Ids)); [Sound]::Mark()
  while ($c.ElapsedMilliseconds -lt $ms) {
    Hold-Back; if (Quit) { # pressed, but not showing yet? It is about to come on: wait for that, so that it can be hung up. Otherwise Claude's microphone stays on out of sight
      if ($presses -and -not $mic) { for ($i = 0; $i -lt 28; $i++) { Hold-Back; try { if (Voice-On @(Buttons $h)) { break } } catch { }; Start-Sleep -Milliseconds 100 } }
      return @{ how = 'quit'; names = ''; mute = $mute }
    }
    try { $b = @(Buttons $h $isPressable) } catch { Start-Sleep -Milliseconds 200; continue }
    if (Voice-On $b) {
      $n = $c.ElapsedMilliseconds; if (-not $mic) { $mic = $n }
      if (-not $mute) { # off from before? on it goes. You are talking already? Then off, until you are done: half a sentence is worse than none, and the app passes on the whole one
        $m = Pick $b $mutedNames $null; if ($m) { if ($script:needFront) { Lend-Front $h }; Press $m ($ons -gt 0); $ons++; Start-Sleep -Milliseconds 300; continue }
        if (Said-Enough ([Hc]::Words)) { $m = Pick $b $liveNames $null; if ($m -and $m.On) { try { Press $m; $mute = $true; $muteAt = $c.ElapsedMilliseconds; $again = 0 } catch { } } }
      } elseif ($again -lt 2 -and $c.ElapsedMilliseconds - $muteAt -gt 350) { $m = Pick $b $liveNames $null; if ($m -and $m.On) { $again++; $muteAt = $c.ElapsedMilliseconds; try { Press $m $true } catch { } } }   # that press did not count
      $raw = Box-Raw $h; $busy = $raw -match '^(connecting|starting|loading|getting ready|one moment)' -or [bool](Pick $b @('^(connecting|starting|loading)') $null)
      if (-not $stop -and (Pick $b $stopNames 'response|generat|shar')) { $stop = $n }; if (-not $listen -and $raw -match '^listening') { $listen = $n }
      $sure = -not $busy -and ($stop -or $listen)
      if ($quiet -and -not $sure -and -not $nudged -and $n - $mic -gt $(if ($script:quietOk) { 5000 } else { 2000 })) { $nudged = $n; Say 'note' 'voice mode was started quietly and takes long, so its window gets the front for a moment'; Lend-Front $h; Start-Sleep -Milliseconds 60; continue }
      if ($sure -and $quiet) { if (-not $nudged) { $script:quietOk = $true } elseif ($n - $nudged -lt 900) { $script:lent++; if ($script:lent -eq 2) { $script:needFront = $true; Say 'note' 'that was it, twice: from now on voice mode is started in front' } } }
      if ($sure -or (-not $busy -and $n - $mic -gt $late)) {
        if (-not $sure) { $script:unsure++ }
        $when = 'button pressed ' + $at + ', microphone ' + $mic + ', Stop ' + $(if ($stop) { $stop } else { 'not seen' }) + ', Listening ' + $(if ($listen) { $listen } else { 'not seen' }) + $(if ($mute) { ', microphone off ' + $muteAt }) + $(if (-not $sure) { '; not sure, so waited; box: ' + $(if ($raw.Length -gt 60) { $raw.Length } else { $raw }) + '; buttons: ' + (@($b | Select-Object -Last 8 | ForEach-Object { $_.Name } | Where-Object { $_.Length -le 24 }) -join ' | ') })
        return @{ how = 'on'; names = (Names $b); sure = $sure; mute = $mute; when = $when }
      }
      Start-Sleep -Milliseconds 40; continue
    }
    $v = Pick $b $voiceNames $never; if ($v -and $mic) { Say 'note' ('voice mode went off again after ' + ($c.ElapsedMilliseconds - $mic) + ' ms, so once more'); $mic = 0; $stop = 0; $listen = 0; $mute = $false; $at = -3000 }      # the page changed under it, for example
    if (-not $presses) { $known = @{}; foreach ($x in $b) { $known[$x.Name] = 1 }; $menu = [bool](Pick $b $sideNames $null) }
    elseif (-not $v -and $menu -and $b.Count -and -not (Pick $b $sideNames $null) -and $b.Count -lt $known.Count) { # neither its own buttons nor the voice button are left: something lies over them
      $n = $c.ElapsedMilliseconds; if (-not $hidden) { $hidden = $n } elseif ($n - $hidden -gt 1300) { return @{ how = 'asks'; mute = $mute; names = ((@($b | ForEach-Object { $_.Name } | Where-Object { $_ -and $_.Length -le 24 -and -not $known.ContainsKey($_) } | Select-Object -Unique -First 6) -join ' | ') -replace '[^\x20-\x7e]', '') } }
    } else { $hidden = 0 }
    if ($v -and $v.On -and $presses -lt 3 -and ($presses -eq 0 -or $c.ElapsedMilliseconds - $at -gt $(if ($quiet) { 900 } else { 3000 }))) { if ($quiet) { Say 'note' 'a quiet press did not start voice mode, so the usual way' }; try { [Sound]::Mark(); if ($script:needFront) { Lend-Front $h }; Press $v ($presses -gt 0); $quiet = $script:hushed -and -not $script:needFront; $presses++; $at = $c.ElapsedMilliseconds } catch { } }
    Start-Sleep -Milliseconds 60
  }
  return @{ how = $(if ($presses) { 'pressed' } elseif ($b.Count) { 'nobutton' } else { 'nowindow' }); names = (Names $b); mute = $mute }
}
# Enough to pass on: two words, or one real one. Not a mumble, and not "Hey Claude" said once more, unless Claude should have heard it.
function Said-Enough($w, $late) {
  $w = (([string]$w) -replace '[^\w'' ]+', ' ' -replace '\s+', ' ').Trim(); if (-not $late -and $w -match '^((hey|hay|hi|hello|ok|okay)? ?(cl[a-z]{2,6}|cords?|quad) ?)+$') { return $false }
  if ($w -match ' ') { return $w.Length -ge 5 }; return $w.Length -ge 4 -and $w -notmatch '^(okay|yeah|well|like|just|that|this|then|them|from|with|have|they|claude|cloud|hmmm*)$'
}
# What you said while Claude could not hear you yet, or what it never wrote down: put in its message box and sent, as if you had typed it. Says how, or '' when it did not go.
function Pass-On($h, $text) {
  $text = $text.Trim(); if ($text.Length -gt 900) { $text = $text.Substring(0, 900) }; $text = $text.Substring(0, 1).ToUpperInvariant() + $text.Substring(1); $want = Squash $text
  $before = ''; try { $before = (Read-Chat $h).saidKey } catch { }
  for ($try = 0; $try -lt 2; $try++) {
    $way = ''; $sentAt = 0; $enter = 0; $c = [Diagnostics.Stopwatch]::StartNew(); if (-not (Fill-Box $h $text)) { Say 'note' 'could not write in the message box'; return '' }
    while ($c.ElapsedMilliseconds -lt 4500) {
      Hold-Back; Start-Sleep -Milliseconds 50; if (Quit) { [void](Fill-Box $h ''); return '' }
      $has = Squash (Box-Words $h); $n = $c.ElapsedMilliseconds
      if ($way) { # it only counts once it is in the chat
        $k = ''; try { $k = (Read-Chat $h).saidKey } catch { }; if ($k -and $k -ne $before) { if ($has -eq $want) { [void](Fill-Box $h '') }; return $way }
        if ($has -ne $want) { if ($n - $sentAt -gt 2000) { break }; continue }; if ($n - $sentAt -lt $(if ($way -eq 'a quiet Enter') { 350 } else { 500 })) { continue }
      }
      if ($has -ne $want) { if (-not $has -and $script:hushed -and $n -gt 500) { [void](Fill-Box $h $text $true) }; continue }
      $go = $null; try { $go = Pick @(Buttons $h) @('^send( message)?$') $null } catch { }
      if ($go -and $go.On -and $way -ne 'the button') { Press $go; $way = 'the button'; $sentAt = $n }
      elseif ($n -gt 180 -and $enter -eq 0) { # in voice mode Stop sits where the send button would be: then Enter sends it, first without giving Claude the keyboard
        $enter++; if (Quiet-Enter $h) { $way = 'a quiet Enter'; $sentAt = $c.ElapsedMilliseconds }
      } elseif ($n -gt 180 -and $enter -lt 3) { # that did nothing: then Claude gets the keyboard for a moment. The first press after coming to the front often goes nowhere, so look and press again while it is still there
        $enter++; if ([Hc]::Front($h)) { for ($k = 0; $k -lt 4; $k++) { Focus-Box $h; Start-Sleep -Milliseconds 70; if (-not [Hc]::PressKey($h, 0x0D)) { break }; $way = 'Enter'; $sentAt = $c.ElapsedMilliseconds; Start-Sleep -Milliseconds 90; if ((Squash (Box-Words $h)) -ne $want) { break } } }; Hold-Back
      }
    }
    [void](Fill-Box $h ''); Say 'note' ('passing it on did not work' + $(if ($way) { ' with ' + $way }) + '; buttons: ' + (Names @(Buttons $h)))
  }
  return ''
}
# Pressing Stop once is not proof. This looks whether voice mode is really over, and tries the other ways if it is not.
function Hang-Up($h) {
  $did = @(); $b = @(); $once = $false; if (-not [Hc]::Alive($h)) { return $true }
  for ($try = 0; $try -lt 5; $try++) {
    try { $b = @(Buttons $h) } catch { $b = @() }
    if ($b.Count -and -not (Voice-On $b)) { Say 'note' ('hung up' + $(if ($did.Count) { ' by ' + ($did -join ', then ') } else { ': it was off already' })); return $true }
    if ($try -lt 2) {
      $x = Pick $b $stopNames 'response|generat|shar'
      if ($x) { try { Press $x $once; $once = $true; $did += ('pressing "' + $x.Name + '"') } catch { $did += 'a press that failed' } } else { $did += 'no Stop button' }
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
# An answer that is being written changes faster than it can be walked through word by word, and a long one then breaks off somewhere. The page hands out its text in one go, too: whole every time, and ten times as fast.
$liveDoc = $null; $liveOk = 0; $grouped = $false      # liveOk: 1 its text starts like the pieces do, so it can be trusted for this answer; -1 it does not
function One-Go($m) {
  try {
    if (-not $script:liveDoc) {
      $walk = [Windows.Automation.TreeWalker]::RawViewWalker; $x = $m
      while ($x) { $p = $null; if ($x.TryGetCurrentPattern([Windows.Automation.TextPattern]::Pattern, [ref]$p) -and $x.Current.ControlType -eq $CT::Document) { $script:liveDoc = $p; break }; $x = $walk.GetParent($x) }
    }
    if (-not $script:liveDoc) { return '' }
    $lines = $script:liveDoc.RangeFromChild($m).GetText(-1) -split '[\r\n]+' | ForEach-Object { ($_ -replace '[\uFFFC\u200B]', '').Trim() } | Where-Object { $_ -and $_ -notmatch $whenLabel }
    return ($lines -join "`n")
  } catch { $script:liveDoc = $null; return '' }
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
      $live = $msgs[$i].Cached.Name -match 'streaming'; $go = ''
      if ($live) {
        $go = One-Go $msgs[$i]; if ($go -and $script:liveOk -eq 1) { $r.streaming = $true; if (-not $r.reply -and -not $r.said) { $r.reply = $go }; continue }
      } elseif ($i -eq $msgs.Count - 1) { $script:liveOk = 0; $script:liveDoc = $null }
      $t = @($msgs[$i].FindAll($TS::Descendants, $isText)); $first = ''
      foreach ($x in $t) { $first = ([string]$x.Cached.Name).Trim(); if ($first) { break } }
      if (-not $first) { if ($live) { $r.streaming = $true }; continue }
      $mine = -not $live -and $first -like 'You said: *'
      if ($live) { $r.streaming = $true } else {
        $rest = @($t | Where-Object { ([string]$_.Cached.Name) -notmatch '^\s*(You said|Claude responded): ' })
        if (@($rest | Where-Object { ([string]$_.Cached.Name).Trim() -and ([string]$_.Cached.Name).Trim() -notmatch $whenLabel }).Count) { $t = $rest }
      }
      $text = (Join-Text $t $live) -replace '^(You said|Claude responded): ', ''
      if ($live -and $go -and $script:liveOk -eq 0 -and $text.Length -ge 12) { $few = Squash $text; $few = $few.Substring(0, [Math]::Min(24, $few.Length)); $script:liveOk = $(if ((Squash $go).StartsWith($few)) { 1 } else { -1 }); if ($script:liveOk -lt 0) { Say 'note' 'the answer in one go starts another way, so it is read in pieces' } }
      if ($mine) { if (-not $r.said) { $r.said = $text -replace '\s+', ' '; $r.saidKey = ($msgs[$i].Cached.Name -replace ' of \d+.*$', '') + '|' + $r.said } } elseif (-not $r.reply -and -not $r.said) { $r.reply = $text }
    }
    $r.how = $msgs.Count; if ($msgs.Count) { $script:grouped = $true }
    if ($msgs.Count -eq 0 -and -not $script:grouped) { # messages are not grouped the usual way: go by the hidden "You said" and "Claude responded" labels instead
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
  if (-not $t.typed) { Say 'note' ('messages found: ' + $t.how + '; answers shown: ' + $t.shown + '; heard Claude: ' + $t.heard + '; its first sound: ' + [Sound]::First + ' ms after the press'); $ok = Hang-Up $t.h }
  $script:hungUp = $ok; Say 'ended' $why
  if ($used -and -not $t.kept) { if ($again) { $script:owe = $t.h } else { [void](Keep-Chat $t.h 4000) } }   # closed quickly? The chat still counts as your last one
  if (-not $ok) { Stage-Off $true; Message 'I could not hang up. Press Stop in Claude.' 9000 }      # never leave a live microphone out of sight
  elseif (-not $again) { Stage-Off $false }
}
function New-Talk($h, $view) {
  $k = ''; $p = ''; $w = ''; try { $r = Read-Chat $h; $k = $r.saidKey; $p = $r.reply; $w = Box-Words $h } catch { }
  $n = Now
  return @{ h = $h; view = $view; typed = $false; key = $k; reply = $p; said = ''; live = $w; at = $n; real = $n; ready = $n; busy = $false; saidAt = 0; first = 0; streamed = 0; sawStream = $false; heard = $false
    miss = 0; gone = 0; bye = $false; ask = $false; how = 0; shown = 0; box = $false; spoke = 0; began = 0; grey = 0; long = $false; guessFrom = 0; opening = $true; turns = 0; left = 0; kept = $false; keptAt = 0; limAt = 0; lim0 = [bool](Limit-Seen $h); early = $false; mute = $false; muteAt = 0; ons = 0; sure = $true; passed = 0; tries = 0; first1 = $true }
}
function Left-It($t) { # Claude is in view and you went to another chat in it: what is said there is not part of this conversation
  $s = $script:stage; if (-not $t.kept -or -not $s -or -not $s.keep -or (-not $s.held -and -not $t.left)) { return $false }
  if ((Page-Url $t.h) -eq $script:lastChat) { $t.left = 0; return $false }; if (-not $t.left) { $t.left = Now; $s.home = ''; $s.draft = '' }; return $true
}
function Mind-Chat($t, $now) { if (-not $t.kept -and $now - $t.keptAt -gt 500) { $t.keptAt = $now; $t.kept = Remember $t.h } }   # as soon as there is a chat, not only at the end
$loud = ''; function Keep-Loud { try { $r = [Sound]::Loud(@(Get-Process -Name 'Hey Claude' -ErrorAction SilentlyContinue | ForEach-Object { [int]$_.Id })) } catch { $r = 'failed' }; if ($r -ne $script:loud) { $script:loud = $r; Say 'note' ('chimes kept at full volume: ' + $r) } }
function Begin-Voice($mode, $view, $skipFull, $pad) {
  if ($skipFull) { $f = [Hc]::FullScreen(); if ($f) { Say 'skip' $f.Trim(); return } }
  $script:asked = $false; $script:looked = ''; $script:askedIn = $view; $script:starting = $true; Say 'go' ''; $c = [Diagnostics.Stopwatch]::StartNew(); $full = $view -eq 'full'
  if ($view -eq 'bar') { [Bar]::Show(); [Bar]::State('open') } else { [Bar]::Quiet() }
  $fore = [Hc]::Foreground(); $w = Claude-Main; $h = $(if ($w) { $w.Handle } else { $null }); $b = @(); $opened = -not $h
  if ($h) {
    # Already in a voice chat of your own? Then leave it alone: changing the page or ending it here would cut you off.
    [Hc]::WakeAccessibility($h); try { $b = @(Buttons $h $isPressable) } catch { }
    if (Voice-On $b) {
      $m = Pick $b $mutedNames $null; if ($m) { try { Press $m $true } catch { } }
      Say 'already' ''; if ($full) { [void][Hc]::Front($h) } elseif ($view -eq 'bar') { Message 'You are already in a voice chat with Claude. Press Stop there first.' 5000 }; return
    }
  } else { $h = Find-Claude $(if ($full) { 'full' } else { $mode }); if (-not $h) { if ($script:asked) { $script:asked = $false; [Hc]::NoWords(); Say 'ended' 'you asked how much is left'; return }; [Bar]::Hide(); if (Quit) { Say 'ended' 'closed before it started' } else { Say 'nowindow' ''; Message 'I could not find Claude. Open the Claude app and sign in, then try again.' 7000 }; return }; [Hc]::WakeAccessibility($h); $b = @() }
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
  $cut = Quit   # looked at once: the question can be understood in this very moment
  if ($script:asked) { $script:asked = $false; [Hc]::NoWords(); $ok = Hang-Up $h; Say 'ended' 'you asked how much is left'; if ($ok) { Stage-Off $false } else { Stage-Off $true; Message 'I could not hang up. Press Stop in Claude.' 9000 }; return }
  if ($cut) { [void][Bar]::TakeClick(); [void](Hang-Up $h); Say 'ended' 'closed before it started'; Stage-Off $false; return }
  if ($got.how -ne 'on') { if ($got.how -eq 'pressed') { [void](Hang-Up $h) }; $m = Limit-Seen $h; if ($got.how -eq 'asks' -and -not $m) { Say 'asks' $got.names; Stage-Off $false; [Bar]::Show(); [Bar]::State('ask'); $script:lone = (Now) + 15000; $script:needs = $h; return }; [Bar]::Hide(); Stage-Off $false; if ($m) { Limited $m } else { Say $got.how $got.names }; return }
  $early = $got.mute -or (Said-Enough ([Hc]::Words)); if (-not $early) { Keep-Loud; Start-Sleep -Milliseconds $(if ($got.sure) { 120 } else { [Math]::Max(500, $pad) }); $early = Said-Enough ([Hc]::Words) }
  $script:starting = $false; $script:talk = New-Talk $h $view; $script:talk.early = $early; $script:talk.mute = $got.mute; $script:talk.sure = $got.sure; [Bar]::State('listen'); if ($early) { [Bar]::You(([Hc]::Words), $true) }; if ($mode -ne 'new' -and $script:lost) { [Bar]::Hint('I could not open your last chat, so this is a new one') }
  if (-not $early -and [Hc]::Words) { Guess-Words ([Hc]::Words) }
  Say 'ok' ([string]$c.ElapsedMilliseconds + ' ms' + $(if ($early) { ', you were talking already' })); Say 'note' ('voice: ' + $got.when + ' ms'); if ($early) { Keep-Loud }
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
# "How much do I have left?": the app answers that itself while its meter is on, and Claude is not used for it. In the middle of a conversation the question can be about something else ("how much paint do I have left?"), so there only a sentence that names Claude's usage counts; as the first thing after "Hey Claude" the short forms count too.
# lab/asks-left.txt holds the sentences this was made with, lab/asks-left.ps1 tries them. The text is made plain first: small letters, one space between words, no signs, common typing slips put right.
$leftText = ''; $asked = $false; $only = 0; $onlyIn = 'bar'      # only: until when it listens for just this question, while Claude is used up
$slips = [ordered]@{ "\b(whats|wats|wat's|waht's|what s)\b" = "what's"; '\b(waht|wat|whta)\b' = 'what'; '\bhows\b' = "how's"; '\bwhens\b' = "when's"; '\bive\b' = "i've"; '\b(hwo|hw|hoe)\b' = 'how'; '\bhowmuch\b' = 'how much'; '\b(mcuh|mutch|muhc|muc|mush)\b' = 'much'; '\bihave\b' = 'i have'; '\b(hav|ahve|haev|hve)\b' = 'have'; '\b(lef|letf|leftt|lft)\b' = 'left'; '\b(usgae|useage|usege|ussage|usag|usuage)\b' = 'usage'; '\b(remaning|remaing|remainig)\b' = 'remaining'; '\b(limt|limmit)\b' = 'limit'; '\b(dose|dos)\b' = 'does'; '\b(chekc|chek)\b' = 'check'; '\b(runing|runnin)\b' = 'running'; '\bu\b' = 'you'; "\b(claude's|claud|clod|clawed|cloud|cluade)\b" = 'claude' }
$askWith = @{ # the parts the forms below are made of
  lead = "((ok|okay|oh|ah|uh|um|hm|hmm|er|hey|hey there|hi|hello|good (morning|afternoon|evening)|yo|alright|all right|right|great|good|cool|nice|perfect|thanks|no|yeah|yes|well|so|and|but|now|wait|sorry|actually|listen|look|just|please|man|bro|buddy|dude|my friend|claude|by the way|quick question|one question|one more thing|(for )?(today|this week|the week|this session)|(can|could|would|will) you|can i|do you know|(do you have )?any idea|tell|tell me|tell me about|let me know|know|say|i (want|need|wanna|would like) to know|i wanna know|i'd like to know|i was wondering|i wonder|i'm wondering|check|check on|see|show|show me|give me|read me|get me|look at|look up|pull up|find out) )*"
  tail = "( (and )?(please|plz|pls|thanks|thank you|thx|man|bro|buddy|dude|my friend|claude|now|then|again|exactly|roughly|real quick|quickly|if you can|for me|though|anyway|currently|ok|okay|eh))*"
  when = "( (and )?((for|in|on|of|with|until|till|before|by|at) )?(today|tonight|now|right now|the moment|here|you|the day|this week|the week|my week|the rest of (the|this|my) (day|week|session)|(this|the|my) (current )?session|my (claude |max |pro )*(plan|subscription)|it resets|it renews|the (next )?reset|i hit (my|the) limit|so far|already|yet|total|overall|up|claude|to use))*"
  my = "((my|the|your|our) )?"; mod = "((claude|session|weekly|daily|plan|current|remaining|five hour|5 hour|hourly|total|overall|max|pro|whole) )*"; left = "(left|remaining|remains)"
  have = "((do|did) (i|we|you) (still )?(have|got)( still)?|have (i|we|you)( still)?( got)?( still)?|(i|we|you) (still )?(have|got)( got)?( still)?|(i've|we've|you've)( still)?( got)?( still)?|(is|are)( there)?( still)?)"
  got = "((do|did) (i|we) (still )?(have|got)( still)?|have (i|we) (still )?got|(i|we) (still )?(have|got)|(i've|we've) (still )?got)"
  used = "((have|did|do) (i|we) (already )?used?|(i|we)( have)? (already )?used|(i've|we've) (already )?used|(is|has been) (already )?used)( up)?"
  like = "( (left|remaining|at|like|look like|looking|looking like|doing|status|level))*"; what = "((what's|what is|what are|what|how's|how is|how are|where's|where is|where are|what about|how about) )?"
  reset = "((going to|gonna|about to|already) )?(reset|resets|resetting|rest|rests|renew|renews|refresh|refreshes)( again| soon)?"; does = "( does| do| will| is| are|'s)?"; how = "(how (much|many)|what|which)"; wait = "(how long|how much (longer|time)|how many (hours|minutes|days))( (is it|is there|is|do (i|we) have))?( left)? (until|till|before)"
  near = "(how (close|far) (am|are) (i|we)|(am|are|did|have|will) (i|we) ((getting|almost|nearly|about to|going to|gonna|already) )*(close|near|at|over|hit|reach|reached)) ((to|from) )?"; gone = "((almost|nearly|all|already) )*(done|up|out|gone|finished|over|used up|full|low|reached)"
}
$leftSure = @( # these name Claude's usage
  "<how> (more )?((percent|percentage) )?((of )?<my><mod>)?usage (limits? |time )?(<have> )?<left>", "<how> (<mod>usage <left>|<mod>remaining <mod>usage) <got>", "how much (more )?(of )?<my><mod>claude <mod>(usage |limits? |time )?((<have> )?<left>|<got>|<used>)", "how much ((is|are) )?(my|our) <mod>(usage limits?|claude <mod>(usage|limits?))( (is|are))?( <left>)?",
  "how much (<have> )?<left> (of|in|on|from|with) <my><mod>(usage|claude <mod>(usage|limits?|plan|subscription)|claude)", "(what's|what is|what do (i|we) have)( still)? <left> of <my><mod>usage",
  "<what>(my|our) <mod>(claude <mod>(usage|limits?|usage limits?)|usage limits?|remaining <mod>usage|usage <left>)<like>", "(check|check on|show|show me|give me|tell me|read me|pull up|look at) (the )?claude <mod>(usage|limits?|usage limits?)<like>", "what (my|our) <mod>(claude <mod>(usage|limits?)|usage limits?) (is|are)",
  "(when|what time|what day)<does> <my><mod>(usage|usage limits?|claude( usage| limits?| session| week| plan)*) (<reset>|((come|comes|coming|be) )?back|starts? over)", "(does|do|will|is|did) <my><mod>(usage|usage limits?|claude( usage| limits?)*) <reset>", "<wait> <my><mod>(usage|usage limits?|claude( usage| limits?| session)*) <reset>", "when<does> (i|we) get (my )?(more )?<mod>usage( back| again)?",
  "(am|are) (i|we) ((running|getting|almost|nearly|really|about to run|going to run) )*(low on|out of|short on) <my><mod>(usage|claude)", "((do|did) (i|we) (still )?have|have (i|we) (still )?got|is there( still)?) ((any|enough|much|some|more|a lot of) )*(of )?<my><mod>usage <left>", "(got )?(any|enough|much) (more )?<mod>usage <left>", "(do|did) (i|we) (still )?have (any|enough|much|some) (more )?<mod>usage", "(do|did) (i|we) still have <mod>usage",
  "<near><my><mod>(usage|claude) (usage )?limits?", "(is|are) (my|our) <mod>(usage|usage limits?|claude <mod>(usage|limits?)) <gone>", "(did|have) (i|we) (already |almost )?used? (up )?(all )?(of )?(my|our) <mod>usage", "(<what>(my|the) (usage|claude) meter<like>|what (does|is) (my|the) (usage|claude) meter (say|saying|show|showing|at))")
$leftFirst = @( # these are short, and only clear as the first thing you say
  "how much (more )?((of )?<my><mod>(usage|limits?|quota|session|weekly|time|percent|claude|five hours|5 hours) )?(<have> )?<left>", "how much (more )?<left> <got>", "how much (more )?(of )?my <mod>plan (<have> )?<left>", "how many (more )?(of )?<my><mod>(percent|tokens|credits|messages|prompts) (<have> )?<left>", "how many (more )?(messages|prompts) can (i|we) (still )?(send|ask)", "(what|which) (percent|percentage) (<have> )?<left>", "(what|how many|how much) (percent|percentage) (am i at|<used>)",
  "how much (more )?<got>", "how much (more |longer )?can (i|we) (still )?use( you| claude)?", "how much (of (my|the) <mod>(usage|limits?|session|plan) )?<used>", "how much (<have> )?<left> (on|in|of|for) (my|the) <mod>(limits?|session|weekly|five hours|5 hours)",
  "(what's|what is|what do (i|we) have|what have (i|we) got|what (i|we) have)( still)? <left>( (of|in|on) (my|this|the) <mod>(session|limits?|weekly))?(?! (for (me|you|claude)|((for|on|in|of) )?(today|tonight|the day|this week|the week|my week)))", "<what><my><mod>usage<like>", "how much (<mod>(usage|claude)|((is|are) )?my <mod>(usage|limits?)|is <mod>usage)( (is|are))?( <left>)?", "<what>(my|our) <mod>limits?<like>", "<what>my (weekly|session|five hour|5 hour)<like>", "what('s)? (my|the) <mod>(usage|limits?) (is|are)",
  "(when|what time|what day)<does> (it|this|<my><mod>(limits?|session|week|weekly|five hours?|5 hours?)) <reset>", "(does|do|will|is|did) (it|<my><mod>(limits?|session|week|weekly)) <reset>", "(when|what time|what day)('s| is) (my|the) (next )?((usage|limit|session|weekly) )?reset", "((my|the) )?(next reset|reset (time|day|date))", "<wait> ((it|<my><mod>(limits?|session|week|weekly)) <reset>|(my|the) (next )?reset)", "when<does> (i|we) get more (messages|tokens|claude)", "when (can|will) (i|we) (be able to )?use (you|claude) again",
  "(am|are) (i|we) ((running|getting|almost|nearly|really|about to run|going to run) )*(low|out|maxed|maxed out)", "((do|did) (i|we) (still )?have|have (i|we) (still )?got|is there|got)( still)? (any|enough|much|some|a lot)( more)?( (messages|tokens|credits))? <left>", "(any|much) <left>",
  "<near>(my|the) <mod>limits?", "how (much|long|far) (until|till|to) (my|the) <mod>limits?", "(is|are) (my|our) <mod>(limits?|session) <gone>", "(did|have) (i|we) (already |almost )?used? (up )?(all )?(of )?(my|the) <mod>(limits?|session|messages|credits|tokens)", "(how|where) (am|are|do) (i|we) ((doing|at|standing|stand) )?(on|with|for|in) <my><mod>(usage|limits?)", "(<what>(my|the) meter<like>|what (does|is) (my|the) meter (say|saying|show|showing|at))")
function Left-Forms($forms) { $p = '^<lead>(' + ($forms -join '|') + ')<when><tail>$'; for ($i = 0; $i -lt 3; $i++) { foreach ($k in $askWith.Keys) { $p = $p.Replace('<' + $k + '>', $askWith[$k]) } }; return $p }
$leftSure = Left-Forms $leftSure; $leftFirst = Left-Forms $leftFirst
function Asks-Left($text, $first) {
  if (-not $script:leftText) { return $false }; $t = [string]$text; if ($t.Length -lt 5 -or $t.Length -gt 140) { return $false }
  $t = $t.ToLowerInvariant() -replace [string][char]0x2019, "'" -replace '[.?!;]+\s+(?=\w)', ' and ' -replace "[^a-z0-9' ]+", ' ' -replace ' +', ' '; $t = $t.Trim(); foreach ($k in $script:slips.Keys) { $t = $t -replace $k, $script:slips[$k] }
  if ((Like $t $script:leftSure) -or ($first -and (Like $t $script:leftFirst))) { return $true }
  $i = $t.IndexOf(' and '); $n = 0   # two questions in one: "how much usage do I have left, and when does it reset?" In the middle one of the two has to name the usage
  while ($i -gt 0 -and $n -lt 4) {
    $a = $t.Substring(0, $i); $b = $t.Substring($i + 5); $x = Like $a $script:leftSure; $y = Like $b $script:leftSure; $n++
    if (($first -or $x -or $y) -and ($x -or (Like $a $script:leftFirst)) -and ($y -or (Like $b $script:leftFirst))) { return $true }; $i = $t.IndexOf(' and ', $i + 5)
  }
  return $false
}
function Show-Left($view, $question) { # the numbers in the pop-up for a moment; in the background they are only said out loud
  Say 'left' $view; if ($view -eq 'quiet') { return }
  [Bar]::Show(); [Bar]::You($question, $false); [Bar]::Hint(''); [Bar]::Claude($script:leftText); [Bar]::State('done'); $script:lone = (Now) + 10000
}
# Your own words for these, typed in on the page "What you can say". Like the built-in ones, they only count as a whole sentence.
$own = @{ end = @(); new = @(); back = @() }
function Own-Order($t) { foreach ($k in 'end', 'new', 'back') { foreach ($p in $own[$k]) { if (Like $t ('^\W*' + $lead + $p + $tail)) { return $k } } }; return '' }
function Like($t, $p) { try { [regex]::IsMatch($t, $p, [Text.RegularExpressions.RegexOptions]::None, [TimeSpan]::FromMilliseconds(250)) } catch { $false } }
function Order-In($text) { # which order this is, if it is one: new, back, end (hang up at once) or bye (let Claude answer, then hang up)
  $t = ([string]$text).Trim().ToLowerInvariant() -replace [string][char]0x2019, "'"; if (-not $t -or $t.Length -gt 140) { return '' }
  $mine = Own-Order $t; if ($mine) { return $mine }
  if ($t -match 'new|another|fresh|different' -and (Like $t $anewWords)) { return 'new' }
  if ($t -match 'back|last|previous|earlier' -and (Like $t $backWords)) { return 'back' }
  if (Like $t $byeWords) { if ($t -match $stopWords) { return 'end' }; return 'bye' }
  return ''
}
# "Go back to the last conversation": the newest chat used here before the one on screen
$chats = New-Object Collections.ArrayList; $hungUp = $true; $needs = $null
function Note-Chat($u) { if (Is-Chat $u) { $chats.Remove($u); $chats.Insert(0, $u); while ($chats.Count -gt 12) { $chats.RemoveAt($chats.Count - 1) } } }
function Chat-Before($now) { foreach ($u in $chats) { if ($u -ne $now) { return $u } }; return '' }
# You are done, and the careful version is there. If that one does not come, the rough one has to do.
$ears = $false
function Said-All { $a = [Hc]::WordsAgo; return $a -ge $(if ([Hc]::WordsGood) { 900 } elseif ($script:ears) { 3000 } else { 900 }) }
function Do-Order($t, $text) { # true when that was it for this conversation
  $first = $t.first1; $t.first1 = $false; if (Asks-Left $text $first) { [Hc]::NoWords(); Show-Left $t.view $text; End-Talk 'you asked how much is left' $true; if ($script:hungUp) { Stage-Off $false }; return $true }
  $order = Order-In $text; $t.bye = $order -eq 'bye'
  if ($order) { [Hc]::NoWords() }
  if ($order -eq 'new') { $script:anew = 'new', $t.view; End-Talk 'you asked for a new chat' $true; return $true }
  if ($order -eq 'back') { [void](Remember $t.h); $to = Chat-Before (Page-Url $t.h); if ($to) { Use-Chat $to; $t.kept = $true; $script:anew = 'current', $t.view; End-Talk 'you asked for the last chat' $true; return $true }; Say 'note' 'no earlier chat to go back to' }
  if ($order -eq 'end') { End-Talk 'you ended the conversation'; return $true }
  return $false
}
# Passes on what the app heard itself. True when there is nothing more to do in this round.
function Hand-Over($t, $now, $why) {
  $text = [Hc]::Words; $good = [Hc]::WordsGood; $ago = [Hc]::WordsAgo; $n = @($text -split ' ').Count; $wasEarly = $t.early; $t.early = $false; $t.tries++
  if (-not (Said-Enough $text (-not $wasEarly))) { return $false }; if (Do-Order $t $text) { return $true }; if ($t.bye) { End-Talk 'you said goodbye'; return $true }
  [Bar]::Hint(''); [Bar]::You($text, $false); [Bar]::State('think'); $way = Pass-On $t.h $text; $t.spoke = 0; $t.guessFrom = 0; $t.at = $t.real = Now
  if ($way) { [Hc]::NoWords(); $t.passed = Now; $t.opening = $false; Say 'passed' ("$n words by $way, $why; $ago ms after the last one" + $(if ($good) { '' } else { ', the rough version' })) } else { [Bar]::You('', $false); [Bar]::State('missed'); Say 'missed' '' }
  return $true
}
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
  if ($t.mute -and -not $t.early -and $now - $t.muteAt -gt 500) { # its microphone was off while you finished your sentence: on again
    $b = @(); try { $b = @(Buttons $h) } catch { }; $m = Pick $b $mutedNames $null; if ($m) { $t.muteAt = $now; try { if ($script:needFront) { Note-Place; Lend-Front $h; [Hc]::HoldFront($false) }; Press $m ($t.ons -gt 0) } catch { }; $t.ons++; if ($script:needFront) { Hold-Back } } elseif (Pick $b $liveNames $null) { $t.mute = $false; Say 'note' 'microphone on again' }
  }
  if ($t.early) { if (-not (Said-All) -and $now - $t.ready -lt 40000) { $t.at = $t.real = $now; return }; if (Hand-Over $t $now 'said before Claude was ready') { return } }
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
      if ($t.sure) { } elseif ($t.grey -ge 3 -and $n -lt $t.grey * 0.75) { Say 'pace' 'slower' } elseif ($early -lt 900 -and $n -ge $t.grey) { Say 'pace' 'faster' } } }
    $t.spoke = 0; [Bar]::Hint(''); [Bar]::You($r.said, $false); if ($show) { [Bar]::State('think') }
    if (Do-Order $t $r.said) { return }
  }
  if ($t.said) { Mind-Chat $t $now }
  # what Claude answers
  if ($r.reply -and $r.saidKey -eq $t.key) { $r.reply = Whole-Reply $t $r }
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
      if ($t.passed) { Say 'note' ('the answer to it: ' + $t.reply.Length + ' characters, ' + $(if ($since) { 'out loud' } else { 'without a sound' })); if (-not $since -and $t.reply -and $t.view -eq 'quiet') { $t.view = 'bar'; $bar = $true; [Bar]::Show(); [Bar]::You($t.said, $false); [Bar]::Claude($t.reply) }; $t.passed = 0 }
      $t.busy = $false; $t.at = $t.real = $now; $t.guessFrom = 0; $t.turns++; Log-Talk; if (-not $t.kept -or (Page-Url $h) -eq $script:lastChat) { [void](Remember $h) }
      if ($t.bye) { End-Talk 'you said goodbye'; return }
      if ($show) { [Bar]::State('listen'); [Bar]::Hint('Still listening. Stay quiet and it hangs up') }; Say 'turn' ''
    }
    return
  }
  if ($t.ask) { return }
  # you spoke, but Claude never wrote it down: the app passes on what it heard itself
  if ($t.spoke -and -not $t.live -and $now - $t.spoke -gt 2600 -and (Said-All) -and (Said-Enough ([Hc]::Words) $true)) {
    Say 'note' ('missed: you started ' + ($t.began - $t.ready) + ' ms after ready'); if ($t.opening -and -not $t.sure) { Say 'pace' 'slower' }; if (Hand-Over $t $now 'Claude had not written them down') { return }
  }
  # nothing going on: the line runs out, then it hangs up
  $limit = $hangAfter; if (-not $t.turns -and $limit -lt 9000) { $limit = 9000 }; $idle = $now - $t.at
  [Bar]::Left($(if ($idle -gt 1000) { 1 - ($idle - 1000) / [Math]::Max(1, $limit - 1000) } else { -1 }))
  if ($idle -gt $limit) { End-Talk 'nothing going on' } elseif ($now - $t.real -gt 150000) { End-Talk 'only noise for a while' }
}
# The app's own quick guess at your words. It shows them at once; whether you are still talking is decided by what Claude hears.
function Guess-Words($text, $good) {
  if ($script:only -and -not $script:talk) { if ($good -and (Asks-Left $text $true)) { $script:only = 0; [Hc]::NoWords(); Show-Left $script:onlyIn $text; Say 'ended' 'you asked how much is left' }; return }
  if ($good) { $t = $script:talk; if (-not $t -or $t.typed -or $t.busy) { return }; if (Asks-Left $text $t.first1) { [void](Do-Order $t $text); return }; if (-not $t.live) { [Bar]::You($text, $true) }; return }
  $t = $script:talk; if (-not $t -or $t.typed -or $t.busy -or $t.ask -or -not $text) { return }
  $n = Now; $words = @($text -split ' ').Count; if (-not $t.began) { $t.began = $n }; $t.grey = $words; $t.long = $text.Length -ge 6
  if ($words -ge 2 -or $t.long -or $text.Length -ge 4) { if (-not $t.guessFrom) { $t.guessFrom = $n }; if (-not $t.box -or $n - $t.guessFrom -lt 4000) { $t.at = $n }; if (-not $t.live) { $t.spoke = $n } }
  if (-not $t.live) { [Bar]::Hint(''); [Bar]::You($text, $true); [Bar]::State('listen') }
}

# ---- typing instead of talking ----
# Where are you: in the pop-up, or in some other window? Looked at just before something is done to Claude's window, because the keyboard goes back there right after.
function Note-Place { $s = $script:stage; if (-not $s) { return }; $f = [Hc]::Foreground(); if ($f -eq $s.h) { return }; $s.inBar = $f -eq [Bar]::Handle; if (-not $s.inBar -and [Hc]::Real($f)) { $s.before = $f; if ([Hc]::Idle() -lt 1500) { $s.front = $false } } }
function Guard-On { $s = $script:stage; if ($s) { [Hc]::Guard($s.h, $(if ($s.inBar) { [Bar]::Handle } else { $s.before }), -not $s.keep, $s.above) } else { [Hc]::Guard([IntPtr](-1), [Hc]::Foreground(), $true, [IntPtr]::Zero) } }
function Guard-Off { Start-Sleep -Milliseconds 120; [Hc]::Guard([IntPtr]::Zero, [IntPtr]::Zero, $false, [IntPtr]::Zero); Note-Place; Hold-Back }      # the last press can still bring it up a moment later
# Claude is still busy with an answer: presses its Stop button until nothing is being written any more. Right after a message went off its button is not there yet ($wait: how long to look out for it, in ms).
function Cut-Off($h, $wait) {
  $c = [Diagnostics.Stopwatch]::StartNew(); $at = -9999; $did = 0; $seen = $false
  while ($c.ElapsedMilliseconds -lt 9000) {
    $x = $null; $live = $true; try { $x = Pick @(Buttons $h) @('^stop( response| generating| answering| claude)?$') $null; $live = $x -or (Read-Chat $h).streaming } catch { }
    if ($live) { $seen = $true } elseif ($seen -or $c.ElapsedMilliseconds -ge $wait) { if ($did) { Say 'note' ('answer cut off after ' + $c.ElapsedMilliseconds + ' ms, Stop pressed ' + $did + ' times') }; return $true }
    if ($x -and $x.On -and $c.ElapsedMilliseconds - $at -gt 1500) { Note-Place; try { Press $x ($did -gt 0); $did++; $at = $c.ElapsedMilliseconds } catch { }; Hold-Back }
    if (Quit) { return $false }; Start-Sleep -Milliseconds 60; Hold-Back
  }
  Say 'note' ('the answer did not stop; Stop pressed ' + $did + ' times; buttons: ' + (Names @(Buttons $h))); return $false
}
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
  [Bar]::Home = $before; Say 'typing' ''
}
function Send-Typed($text) {
  $t = $script:talk; $order = $(if ($text.Length -le 60) { Order-In $text } else { '' })
  if ($order -eq 'new') { $t.mode = 'new'; $t.sent = 0; $t.busy = $false; $t.at = Now; [Bar]::You('', $false); [Bar]::Hint('New chat'); [Bar]::State('type'); return }
  if ($order -eq 'back') { Settle-Owed; $script:owe = $null; if ($t.sent -and -not $t.kept) { $t.kept = Keep-Chat $t.h 1500; $script:owe = $null }; $to = $(if ($t.mode -eq 'new' -and -not $t.sent) { $script:lastChat } else { Chat-Before $script:lastChat }); if ($to) { Use-Chat $to; $t.kept = $true; $t.mode = 'current'; $t.busy = $false; $t.at = Now; [Bar]::You('', $false); [Bar]::Claude('You are back in your last chat.'); [Bar]::State('done'); return } }
  if ($order -eq 'end' -or ($order -eq 'bye' -and $text -match 'bye|that.?s all')) { End-Talk 'you ended the conversation'; return }
  if (Asks-Left $text (-not $t.sent)) { $t.busy = $false; $t.at = Now; [Bar]::Hint('Type here to keep going'); [Bar]::Claude($script:leftText); [Bar]::State('done'); Say 'left' 'type'; return }
  $t.said = $text; $why = 'no window'; $opened = -not (Claude-Main); if ($opened) { Guard-On }; $h = Find-Claude $t.mode; $script:lost = $false
  if (Quit) { Let-Go $h; End-Talk 'closed'; return }
  if ($h) {
    $t.h = $h; [Hc]::WakeAccessibility($h); $b = @(); try { $b = @(Buttons $h $isPressable) } catch { }
    if (Voice-On $b) { $script:wasAway = $false; Uncover-All; [Bar]::Claude('You are in a voice chat with Claude. Press Stop there first, then send this again.'); [Bar]::State('done'); [Bar]::GiveBack($text); $t.at = Now; Say 'note' 'typed during a voice chat'; return }
    if ($t.sent -and $script:stage -and $script:stage.before -ne [Bar]::Handle -and [Hc]::Shown($script:stage.before)) { $t.before = $script:stage.before }      # you moved to another window since the first message
    $mineInFront = $t.before -eq $h -or $t.before -eq [IntPtr]::Zero -or -not [Hc]::Shown($t.before)
    Stage-On $h $t.before $opened; if ($t.before -eq $h) { $stage.front = $true }
    $stage.before = $(if ($mineInFront) { [Bar]::Handle } else { $t.before }); $f = [Hc]::Foreground(); $stage.inBar = Ours $f $h      # you go on typing in the pop-up, or you have gone to another window: either way the keyboard stays there
    if (-not $stage.inBar) { Note-Place } elseif ($f -ne [Bar]::Handle) { [void][Hc]::Front([Bar]::Handle) }; $stage.held = [Hc]::Foreground() -eq $h; Guard-On
    $why = 'no chat to send to'; $ready = $false
    if ($t.sent -and -not $t.kept) { $t.kept = Keep-Chat $h 3000 }                       # the next message belongs in this same chat
    if ($t.sent -and (-not $t.kept -or (Page-Url $h) -eq $script:lastChat)) { $ready = -not (Quit) }      # it is the page Claude shows. Not a chat yet? Then it is all the more the right one
    elseif ($t.mode -ne 'new' -or $t.sent) { $ready = Go-Chat $h }
    if (-not $ready -and -not (Quit)) { $ready = Go-New $h $b }
    if (Quit) { End-Talk 'closed'; return }
    if ($ready -and ($t.mode -ne 'new' -or $t.sent)) { # in the middle of an answer, or before its first word? Stop that one first, so this one can go
      [void](Cut-Off $h $(if ($t.busy -and -not $t.reply) { 1500 } else { 0 })); if (Quit) { End-Talk 'closed'; return }
    }
    if ($ready) {
      $t.lim0 = [bool](Limit-Seen $h); $page = Page-Url $h; $old = Read-Chat $h; $t.oldKey = $old.saidKey; $t.oldReply = $old.reply; $want = Squash $text; $had = Box-Words $h
      foreach ($way in 'quiet', 'typing') {
        if ($way -eq 'quiet') { if (-not (Fill-Box $h $text)) { continue } }
        else {
          Guard-Off; [void](Fill-Box $h ''); $why = 'could not reach the message box'; if (-not [Hc]::Front($h)) { continue }
          Focus-Box $h; Start-Sleep -Milliseconds 200; $why = 'typing was interrupted'; if (-not [Hc]::TypeText($h, $text)) { Hold-Back; continue }
        }
        $why = "no send button ($way)"
        for ($i = 0; $i -lt 14; $i++) {
          if (Quit) { [void](Fill-Box $h $had); Hold-Back; End-Talk 'closed'; return }
          Start-Sleep -Milliseconds $(if ($i) { 110 } else { 60 }); $has = Squash (Box-Words $h)
          if (-not $has -and $i -eq 4 -and $script:hushed) { Say 'note' 'writing quietly did nothing'; Note-Place; [void](Fill-Box $h $text $true); Hold-Back }
          if ($has -and $has -ne $want) { $why = "the box held something else too ($way)"; if ($i % 4 -eq 3) { Note-Place; [void](Fill-Box $h $text); Hold-Back }; continue }   # an old draft, perhaps, or a key that landed there: never send that along
          $u = Page-Url $h; if ($t.sent -and (Is-New $page) -and (Is-Chat $u)) { $page = $u }      # the first message has just made it a chat
          if ($has -and $u -eq $page) {
            $go = Pick @(Buttons $h) @('^send( message)?$') $null
            if ($go -and $go.On) {
              Note-Place; Press $go; if ($script:hushed) { for ($j = 0; $j -lt 14 -and (Squash (Box-Words $h)) -eq $want; $j++) { Start-Sleep -Milliseconds 50 }; if ($j -eq 14) { $go = Pick @(Buttons $h) @('^send( message)?$') $null; Say 'note' ('a quiet press did not send it' + $(if ($go) { ', so the usual way' })); if ($go) { Press $go $true } } }
              $t.key = ''; $t.reply = ''; $t.busy = $true; $t.at = $t.sent = $t.saidAt = Now; $t.streamed = 0; Say 'sent' $way; $t.kept = $false; if ($script:lost) { $script:lost = $false; [Bar]::Hint('I could not open your last chat, so this is a new one') }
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
  $t.busy = $false; $t.at = Now; [Bar]::Claude('That did not send. Press Enter to try again, or the arrow to open Claude.'); [Bar]::State('done'); [Bar]::GiveBack($text)   # stays in the pop-up
}
# Nothing on the way from Claude, and no key pressed for a while: the pop-up closes, empty or with half a sentence in it. The line runs out over the last part.
$typeWait = 15000      # the app's setting; 0: it never closes by itself
function Idle-Typing($t) {
  if (-not $typeWait) { [Bar]::Left(-1); return $false }
  $idle = [Math]::Min([double][Bar]::SinceKey, (Now) - $t.at); $from = [Math]::Min(12000, $typeWait * .4); [Bar]::Left($(if ($idle -gt $from) { 1 - ($idle - $from) / ($typeWait - $from) } else { -1 }))
  if ($idle -gt $typeWait) { End-Talk 'nothing typed for a while'; return $true }; return $false
}
# The round stop button: Claude stops, what came so far stays to be read, and you can type on.
function Stop-Here($t) {
  Guard-On; try { $ok = Cut-Off $t.h $(if ($t.reply) { 0 } else { 2500 }) } finally { Guard-Off }; if (Quit) { return }
  if (-not $ok) { [Bar]::State($(if ($t.reply) { 'answer' } else { 'think' })); return }
  try { $r = Read-Chat $t.h; if ($r.reply -and ($r.saidKey -ne $t.oldKey -or $r.reply -ne $t.oldReply)) { $t.reply = $r.reply; [Bar]::Claude($r.reply) } } catch { }
  $t.busy = $false; $t.at = Now; [Bar]::Hint('Stopped'); [Bar]::State('done'); [void](Remember $t.h); if ($t.reply) { Log-Talk }
}
function Take-Along($half) { $w = Claude-Main; if ($w -and -not (Box-Words $w.Handle)) { [void](Fill-Box $w.Handle $half); Focus-Box $w.Handle } }      # you open Claude with half a message in the pop-up: it goes along into Claude's own box
# The page is sometimes read just while it is drawn anew, and then only a piece of the answer is there. An answer does not get shorter while it is written: keep the longer one, unless it stays short.
function Whole-Reply($t, $r) {
  $was = [string]$t.reply; $new = [string]$r.reply
  if (-not $was -or -not $new -or $new.Length -ge $was.Length -or (-not $r.streaming -and $new.Length -gt $was.Length * .9)) { $t.short = 0; return $new }
  if (-not $t.short) { $t.short = Now }; if ((Now) - $t.short -lt 2500) { return $was }; $t.short = 0; return $new
}
function Follow-Typed {
  $t = $script:talk; $click = [Bar]::TakeClick(); $now = Now
  if ($click -eq 'stop') { End-Talk 'closed'; return }
  [Bar]::Home = $(if (-not $script:stage) { $t.before } elseif ($script:stage.front) { [IntPtr]::Zero } else { $script:stage.before })
  if ($click -eq 'open') { $half = [Bar]::Written.Trim(); $h = $t.h; $script:talk = $null; if ($t.sent -and -not $t.kept) { $script:watch = @{ h = $h; until = (Now) + 20000; next = Now } }; [Bar]::Hide(); Say 'ended' 'opened in full'; if ($script:stage) { Stage-Off $true } elseif ($h -ne [IntPtr]::Zero) { [void][Hc]::Front($h) } else { Begin-Typing $t.mode 'full' $false }; if ($half) { Take-Along $half }; return }
  if ($click -eq 'halt' -and $t.sent -and $t.busy) { Stop-Here $t; return }
  $text = [Bar]::TakeText(); if ($text) { if ($t.busy -and $t.reply) { Log-Talk }; try { Send-Typed $text } finally { Guard-Off }; return }
  if ($t.h -eq [IntPtr]::Zero -or -not $t.sent) { if ($script:stage) { Mind-Front $t.at }; [void](Idle-Typing $t); return }
  Mind-Front $t.sent
  if (Left-It $t) { if ((Now) - $t.left -gt 4000 -and -not [Bar]::Draft) { End-Talk 'you went to another chat in Claude' }; return }
  if ($script:steps) { T9 'reading' }; try { $r = Read-Chat $t.h; if ($script:steps) { $script:steps--; T9 ('read ' + $r.reply.Length + ' live ' + $r.streaming) } } catch { T9 ('error ' + $_.Exception.Message); if (++$t.miss -gt 10 -and -not [Bar]::Draft) { End-Talk 'Claude closed' }; return }
  $t.miss = 0; $now = Now; if ($r.streaming) { $t.streamed = $now }
  if ($t.reply) { $r.reply = Whole-Reply $t $r }
  if ($r.ask -ne $t.ask) { $t.ask = $r.ask; if ($r.ask) { [Bar]::State('ask'); Say 'ask' '' } else { [Bar]::State($(if ($t.busy) { 'think' } else { 'done' })) }; $t.at = $now }
  if ($t.busy -and (Mind-Limit $t $now)) { return }
  Mind-Chat $t $now
  if ($t.busy) {
    # the answer from before still shows until the new message lands: do not mistake it for this one
    if (-not $t.reply -and $r.saidKey -eq $t.oldKey -and $r.reply -eq $t.oldReply -and $t.oldReply) { if ($now - $t.sent -gt 120000) { $t.busy = $false; $t.at = $now }; return }
    if ($r.reply -and $r.reply -ne $t.reply) { $t.reply = $r.reply; $t.at = $now; [Bar]::Claude($r.reply); if (-not $t.ask) { [Bar]::State('answer') } }
    elseif ($t.reply -and -not $r.streaming -and $now - $t.at -gt 1200) { $t.busy = $false; $t.at = $now; [Bar]::FromStart(); [Bar]::State('done'); if (-not $t.kept -or (Page-Url $t.h) -eq $script:lastChat) { [void](Remember $t.h) }; Log-Talk }
    elseif (-not $t.reply -and $now - $t.sent -gt 180000) { $t.busy = $false; $t.at = $now }
    return
  }
  if ($t.ask) { return }
  # Claude only took a break, to look something up for example, and goes on writing
  if ($t.reply -and $r.reply.Length -gt $t.reply.Length + 8 -and $r.saidKey -ne $t.oldKey) { $t.reply = $r.reply; $t.busy = $true; $t.at = $now; [Bar]::Follow(); [Bar]::Claude($r.reply); [Bar]::State('answer'); return }
  # half a reply: it waits for you, but not for ever
  $k = [Bar]::SinceKey; if ([Bar]::Draft -and $k -lt $now - $t.at) { [void](Idle-Typing $t); return }; if ($k -lt $now - $t.at) { $t.at = $now - $k }
  # time to read it, then it goes away; the mouse on it keeps it there
  if (-not $typeWait) { [Bar]::Left(-1); return }; $limit = [Math]::Min(75000, $typeWait + $t.reply.Length * 45)
  if ([Bar]::Under) { $t.at = [Math]::Max($t.at, $now - $limit + $typeWait) }      # you are reading, or about to type: it does not close under the mouse, and not right after it either
  $idle = $now - $t.at; [Bar]::Left($(if ($idle -gt 1500) { 1 - $idle / $limit } else { -1 }))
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
  $a = $line.Trim().Split(' '); $script:starting = $false
  switch ($a[0]) {
    'wake' { # wake <new|current> <skipfull|no> <bar|quiet|full> <type|talk> <pad>
      $script:lastWake = $a; $script:lone = 0; $script:only = 0; $script:needs = $null
      if ($script:talk) { $b4 = $script:talk.before; $own = $script:talk.h; End-Talk 'cut off' $true; if ($b4 -and $b4 -ne $own -and $b4 -ne [Bar]::Handle -and [Hc]::Shown($b4)) { [void][Hc]::Front($b4) } }
      if ($a[4] -eq 'type') { Begin-Typing $a[1] $a[3] ($a[2] -eq 'skipfull') }
      else { $pad = 700; if ($a.Count -gt 5) { $pad = [Math]::Max(200, [Math]::Min(2000, [int]$a[5])) }; Begin-Voice $a[1] $a[3] ($a[2] -eq 'skipfull') $pad }
    }
    'lv' { [Bar]::Level([float]$a[1]) }
    'stop' { if ($script:talk) { End-Talk 'stopped by hand' } }
    'hang' { $script:hangAfter = [Math]::Max(3000, [Math]::Min(60000, [int]([float]$a[1] * 1000))) }
    'own' { # own clear, or own <end|new|back> <the words>
      if ($a[1] -eq 'clear') { $script:own = @{ end = @(); new = @(); back = @() } }
      elseif ($a.Count -gt 2 -and $own.ContainsKey($a[1])) { $w = [regex]::Unescape(($a[2..($a.Count - 1)] -join ' ')).ToLowerInvariant() -replace [string][char]0x2019, "'"; $w = @($w -split '[^\w'']+' | Where-Object { $_ } | ForEach-Object { [regex]::Escape($_) }) -join '\W+'; if ($w) { $own[$a[1]] += $w } }
    }
    'seen' { [Sound]::Seen = $a[1] -eq 'on' }
    'only' { $script:onlyIn = $a[1]; $script:only = (Now) + 9000 }
    'left' { $script:leftText = $(if ($line.Length -gt 6) { $line.Substring(5).Trim() -replace [string][char]31, "`n" } else { '' }) }      # what to answer to "how much do I have left?"; nothing while the meter is off
    'ears' { $script:ears = $a[1] -eq 'on' }
    'idle' { $script:typeWait = $(if ([float]$a[1] -le 0) { 0 } else { [Math]::Max(3000, [Math]::Min(600000, [int]([float]$a[1] * 1000))) }) }
    'startup' { Startup-Set $a[1] }
    'drift' { [Bar]::Drift($line.Trim().Substring(6)) }
    'paint' { [Bar]::Paint($(if ($a.Count -eq 21) { [string[]]$a[1..20] } else { $null })) }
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
# In case the last run was cut off in the middle: hang up the voice chat Claude was left in, still out of sight, and put its window back the way it was.
$left = @([Hc]::Windows() | Where-Object { [Hc]::Veiled($_.Handle) })
[Sound]::Pipe = $pipe; Say 'ready' ('' + (Signed-In-Ago)); [Hc]::Listen()
foreach ($o in $left) {
  try {
    $was = [Hc]::Was($o.Handle); $f = [Hc]::Foreground(); if ($f -eq $o.Handle) { $f = [IntPtr]::Zero }
    $stage = @{ h = $o.Handle; keep = $false; away = $was -eq 2; iconic = $was -ne 0; front = $false; held = $false; before = $f; home = ''; draft = ''; jumped = 0; jumps = 0; inBar = $false; above = [IntPtr]::Zero }
    [Hc]::WakeAccessibility($o.Handle); if (Voice-On @(Buttons $o.Handle)) { [void](Hang-Up $o.Handle) }; Stage-Off $false; Say 'note' 'put a hidden Claude window back'
  } catch { }
}
$stage = $null; $cover = ''; Uncover-All
while (-not [Hc]::Closed) {
  $line = [Hc]::Next($(if ($talk) { if ($talk.typed -and -not $talk.sent) { 60 } else { 150 } } elseif ([Bar]::Showing -or $only) { 150 } else { 700 }))
  try {
    while ($line) { Obey $line; $line = [Hc]::Next(0) }
    $said = [Hc]::TakeWords(); if ($said) { Guess-Words $said ([Hc]::WordsGood) }
    if ($talk) { if ($talk.typed) { Follow-Typed } else { Follow-Voice } }
    else {
      if ($stage) { Stage-Off $false }
      $k = [Bar]::TakeClick(); if ($k -eq 'open' -and $needs) { [Bar]::Hide(); [void][Hc]::Front($needs); $needs = $null } elseif ($k -eq 'open' -and $lastChat) { [Bar]::Hide(); $h = Find-Claude 'full'; if ($h) { [void][Hc]::Front($h); if ((Page-Url $h) -ne $lastChat) { Open-Link $lastChat } } }
      if ($watch) { $n = Now; if ($n - $watch.until -gt 0 -or -not [Hc]::Alive($watch.h)) { $watch = $null } elseif ($n - $watch.next -gt 0) { $watch.next = $n + 2500
          try { if ((Is-Chat (Page-Url $watch.h)) -and (Read-Chat $watch.h).how -in 1, 2, 3) { [void](Remember $watch.h); $watch = $null } } catch { } } }
      if ($lone -and (Now) - $lone -gt 0) { $lone = 0; $needs = $null; [Bar]::Hide() }
      if ($only -and (Now) - $only -gt 0) { $only = 0; Say 'ended' 'nothing asked' }
    }
    if ($anew) { $how, $view = $anew; $anew = $null; $w = $lastWake; Begin-Voice $how $view $false $(if ($w.Count -gt 5) { [int]$w[5] } else { 700 }); if ($talk) { [Bar]::You('', $false); [Bar]::Hint($(if ($how -eq 'new') { 'New chat. Go ahead' } else { 'Back in your last chat. Go ahead' })) } }
    $m = [Bar]::TakeMove(); if ($m) { Say 'moved' $m }
    $cv = ''; foreach ($o in [Hc]::Windows()) { if (-not $talk -and -not $stage -and [Hc]::Veiled($o.Handle)) { Let-Go $o.Handle }
      if ($o.Visible -and $o.Title -match $ownName) { $gone = [bool]($trayOnly -and $o.Iconic); if (-not $o.Iconic) { if ([Hc]::InView($o.Handle) -gt 0) { $cv = 'no' } elseif (-not $cv) { $cv = 'yes' } }
      try { [Hc]::TaskbarButton($o.Handle, -not $gone); if ($gone -ne $wasGone) { $wasGone = $gone; Say 'note' $(if ($gone) { 'taskbar button removed' } else { 'taskbar button back' }) } }
      catch { if (-not $tabFail) { $tabFail = $true; Say 'taskbar' $_.Exception.Message } } } }
    if ($cv -and $cv -ne $cover) { $cover = $cv; Say 'covered' $cv }      # another window lies right over the app's: then it need not draw its waves
  } catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber); if ($talk) { try { End-Talk 'error' } catch { $talk = $null } }; try { Uncover-All } catch { } }
}
# the app is closing: hang up and put everything back first
try { if ($talk) { End-Talk 'the app closed' } elseif ($stage) { Stage-Off $false } } catch { }
Uncover-All
# the app stopped without a goodbye: bring it back, listening, out of sight. Not when it only just started, so it can never go round in circles
$setup = Join-Path ([IO.Path]::GetTempPath()) 'hey-claude-setup.txt'      # there while the setup file is at work: then it was the setup that ended the app
if ($guard -and $since.Elapsed.TotalSeconds -gt 90 -and (Test-Path -LiteralPath $guard) -and -not ((Test-Path -LiteralPath $setup) -and ((Get-Date) - (Get-Item -LiteralPath $setup).LastWriteTime).TotalMinutes -lt 10)) { Start-Sleep -Milliseconds 1500; Start-Process -FilePath $guard -ArgumentList '--hidden', '--back' }
