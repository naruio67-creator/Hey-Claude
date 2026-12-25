# try.ps1 <helper.ps1> <where to write>: who has the keyboard, and for how long, while something is done to the stand-in's window through UI Automation. Several ways, six times each
param([string]$helper, [string]$out)
$ErrorActionPreference = 'Stop'; $AppTitle = 'Hey Claude'; $ownName = '(^|\W )Hey Claude$'; $otherApp = '^Claude [' + [char]0xB7 + [char]0x2022 + '] '; $lastChat = ''; $talk = $null; $stage = $null
function Say($tag, $text) { Add-Content -Path $out -Value "$tag $text" }
try {
$src = [IO.File]::ReadAllText($helper); $m = [regex]::Matches($src, "(?s)-TypeDefinition @'\r?\n(.*?)\r?\n'@")
Add-Type -IgnoreWarnings -TypeDefinition $m[0].Groups[1].Value; Add-Type -IgnoreWarnings -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition $m[1].Groups[1].Value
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
$w = Claude-Main; if (-not $w) { Say 'no' 'window'; return }; $h = $w.Handle; [Hc]::WakeAccessibility($h); [Bar]::Show(); [Bar]::State('type'); Start-Sleep -Milliseconds 400; $bar = [Bar]::Handle; [void][Hc]::Front($bar); [void][Hc]::Veil($h); [Hc]::Unseen($h); Start-Sleep -Milliseconds 400; $me = [uint32]$PID
Say 'start' ('front is the pop-up: ' + ([Hc]::Foreground() -eq $bar))
foreach ($way in 'as it is', 'quietly', 'allow me right after', 'allow me before and after', 'lock before', 'not to be activated', 'switched off', 'give back', 'give back with an input', 'allow me and give back') {
  foreach ($what in 'press', 'fill') {
    $sum = 0; $all = @(); $did = 0
    for ($i = 0; $i -lt 6; $i++) {
      if ([Hc]::Foreground() -ne $bar) { [void][Hc]::Front($bar) }; Start-Sleep -Milliseconds 250; $x = Pick @(Buttons $h) @('^dictate$') $null; $e = Find-Box $h; $p = $e.GetCurrentPattern($VP)
      if ($way -eq 'allow me before and after') { [void][Eye]::AllowSetForegroundWindow($me) }; $lock = ''; if ($way -eq 'lock before') { $lock = [Eye]::LockSetForegroundWindow(1) }; if ($way -eq 'not to be activated') { [Eye]::NoActivate($h, $true) }; if ($way -eq 'switched off') { [void][Eye]::EnableWindow($h, $false) }
      [Eye]::Begin($h, $bar, $(if ($way -eq 'give back') { 1 } elseif ($way -like '*give back*') { 2 } else { 0 }))
      try { if ($way -eq 'quietly') { $q = $(if ($what -eq 'press') { [Quiet]::Press($h, 50000, $x.El.GetRuntimeId()) } else { [Quiet]::Write($h, $e.GetRuntimeId(), "words $i") }); if ($q -ne 0) { throw "said $q $([Quiet]::Why)" } } elseif ($what -eq 'press') { Press $x $true } else { $p.SetValue("words $i") }; $did++ } catch { $all += ' FAILED ' + $_.Exception.Message }
      if ($way -like 'allow me*') { $ok = [Eye]::AllowSetForegroundWindow($me) }
      Start-Sleep -Milliseconds 350; $all += [Eye]::End(); $sum += [Eye]::Total
      if ($way -eq 'lock before') { $lock2 = [Eye]::LockSetForegroundWindow(2) }; if ($way -eq 'not to be activated') { [Eye]::NoActivate($h, $false) }; if ($way -eq 'switched off') { [void][Eye]::EnableWindow($h, $true) }
    }
    Say "$way, $what :" ("Claude had it " + [Math]::Round($sum / 6, 1) + " ms on average, done $did times;" + ($all -join ' |') + $(if ($way -eq 'lock before') { " lock said $lock $lock2" }))
  }
}
$p = (Find-Box $h).GetCurrentPattern($VP); $p.SetValue(''); [Hc]::Unveil($h, [IntPtr]::Zero); [Bar]::Hide()
} catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber) }
Say 'end' ''
