# restore.ps1 <helper.ps1> <where to write>: Claude's window comes back from minimized, out of sight. How often does it take the keyboard for a moment, and is there a way without that?
param([string]$helper, [string]$out)
$ErrorActionPreference = 'Stop'; $AppTitle = 'Hey Claude'; $ownName = '(^|\W )Hey Claude$'; $otherApp = '^Claude [' + [char]0xB7 + [char]0x2022 + '] '; $lastChat = ''; $talk = $null; $stage = $null
function Say($tag, $text) { Add-Content -Path $out -Value "$tag $text" }
try {
$src = [IO.File]::ReadAllText($helper); $m = [regex]::Matches($src, "(?s)-TypeDefinition @'\r?\n(.*?)\r?\n'@")
Add-Type -IgnoreWarnings -TypeDefinition $m[0].Groups[1].Value; Add-Type -IgnoreWarnings -ReferencedAssemblies System.Windows.Forms, System.Drawing, Accessibility -TypeDefinition $m[1].Groups[1].Value
Add-Type -TypeDefinition @'
using System; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Threading;
public static class Eye {
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f); [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(uint pid); [DllImport("user32.dll")] public static extern bool LockSetForegroundWindow(uint c); [DllImport("user32.dll")] public static extern bool EnableWindow(IntPtr h, bool on);
  [DllImport("user32.dll")] static extern uint SendInput(uint n, byte[] i, int size); [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms); [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr h, int i); [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong(IntPtr h, int i, int v);
  static volatile bool on; static Thread t; static string log; static long total;
  public static void NoActivate(IntPtr h, bool set) { int ex = GetWindowLong(h, -20); SetWindowLong(h, -20, set ? ex | 0x08000000 : ex & ~0x08000000); }
  public static void Begin(IntPtr claude, IntPtr bar, int give) { timeBeginPeriod(1); on = true; log = ""; total = 0; Stopwatch c = Stopwatch.StartNew(); t = new Thread(delegate() { long since = -1; while (on) { IntPtr f = GetForegroundWindow(); bool his = f == claude || f != IntPtr.Zero && GetAncestor(f, 2) == claude; long n = c.ElapsedTicks * 10000 / Stopwatch.Frequency;
      if (his && since < 0) since = n; if (!his && since >= 0) { log += " at " + since / 10.0 + " for " + (n - since) / 10.0 + ","; total += n - since; since = -1; }
      if (his && give > 0) { if (give > 1) SendInput(1, new byte[40], 40); SetForegroundWindow(bar); } Thread.Sleep(1); } if (since >= 0) { long n = c.ElapsedTicks * 10000 / Stopwatch.Frequency; log += " at " + since / 10.0 + " STILL,"; total += n - since; } }); t.Priority = ThreadPriority.Highest; t.IsBackground = true; t.Start(); }
  public static string End() { on = false; t.Join(); return log == "" ? " never" : log; } public static double Total { get { return total / 10.0; } }
}
'@
$a = $src.IndexOf('Add-Type -AssemblyName UIAutomationClient'); $b = $src.IndexOf('# ---- orders from the app'); . ([scriptblock]::Create($src.Substring($a, $b - $a)))
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices;
public static class Wake {
  [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n); [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h, int n); [DllImport("user32.dll")] static extern bool LockSetForegroundWindow(uint c); [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int t, uint f);
  [StructLayout(LayoutKind.Sequential)] struct PLACE { public int Size, Flags, Show, A, B, C, D, E, F, G, H; } [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref PLACE p); [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref PLACE p);
  static void Top(IntPtr h) { SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
  public static void Now(IntPtr h) { ShowWindow(h, 4); Top(h); }
  public static void Place(IntPtr h) { PLACE p = new PLACE(); p.Size = 44; GetWindowPlacement(h, ref p); p.Show = 4; SetWindowPlacement(h, ref p); Top(h); }
  public static void Later(IntPtr h) { ShowWindowAsync(h, 4); System.Threading.Thread.Sleep(30); Top(h); }
  public static void Locked(IntPtr h) { LockSetForegroundWindow(1); ShowWindow(h, 4); Top(h); LockSetForegroundWindow(2); }
}
'@
$w = Claude-Main; if (-not $w) { Say 'no' 'window'; return }; $h = $w.Handle; [Hc]::WakeAccessibility($h); [void](Buttons $h); $mine = [Hc]::Foreground(); Say 'start' ('front: window ' + $mine + ', Claude is window ' + $h + ', minimized: ' + [Hc]::Iconic($h))
try {
foreach ($way in 'as now', 'placement', 'later', 'locked', 'as now', 'placement', 'later', 'locked') {
  $up = @(); $down = @(); $n = 0
  for ($i = 0; $i -lt 20; $i++) {
    if ([Hc]::Foreground() -ne $mine) { [void][Hc]::Front($mine); Start-Sleep -Milliseconds 120 }; if (-not [Hc]::Iconic($h)) { [Hc]::Tuck($h); Start-Sleep -Milliseconds 200 }
    [void][Hc]::Veil($h); Start-Sleep -Milliseconds 40; [Eye]::Begin($h, $mine, 1)
    if ($way -eq 'as now') { [Wake]::Now($h) } elseif ($way -eq 'placement') { [Wake]::Place($h) } elseif ($way -eq 'later') { [Wake]::Later($h) } else { [Wake]::Locked($h) }
    if ($i % 2) { [void](Buttons $h) }; Start-Sleep -Milliseconds 200; $r = [Eye]::End(); if ($r -ne ' never') { $up += "$i$r" }; if (-not [Hc]::Iconic($h)) { $n++ }
    [Eye]::Begin($h, $mine, 1); [Hc]::Tuck($h); Start-Sleep -Milliseconds 120; [Hc]::Unveil($h, [IntPtr]::Zero); Start-Sleep -Milliseconds 80; $r = [Eye]::End(); if ($r -ne ' never') { $down += "$i$r" }
  }
  Say "$way :" ("came back $n of 20 times; front while it came back: " + $(if ($up) { $up -join ' / ' } else { 'never' }) + '; while it went: ' + $(if ($down) { $down -join ' / ' } else { 'never' }))
}
} catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber) }
Say 'end' ''
} catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber) }
