# long.ps1 <helper.ps1> <where to write>: reads an answer while it is written, piece by piece and in one go. Which one misses parts?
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

$w = Claude-Main; $h = $w.Handle; [Hc]::WakeAccessibility($h); [void][Hc]::Veil($h); [Hc]::Unseen($h); $doc = $null; $TP = [Windows.Automation.TextPattern]::Pattern
$grp = New-Object System.Windows.Automation.PropertyCondition($AE::NameProperty, 'Currently streaming message')
$c = [Diagnostics.Stopwatch]::StartNew(); $last = ''; $n = 0
while ($c.Elapsed.TotalSeconds -lt 40) {
  [Hc]::Afloat($h); $a = -1; $am = 0; $b = -1; $bm = 0; $why = ''
  $s0 = $c.ElapsedMilliseconds; try { $r = Read-Chat $h; $a = $r.reply.Length } catch { $why += ' A:' + $_.Exception.Message }; $am = $c.ElapsedMilliseconds - $s0
  $s0 = $c.ElapsedMilliseconds
  try { $m = $AE::FromHandle($h).FindFirst($TS::Descendants, $grp)
    if ($m) { if (-not $doc) { $x = $m; $walk = [Windows.Automation.TreeWalker]::RawViewWalker; while ($x) { $p = $null; if ($x.TryGetCurrentPattern($TP, [ref]$p) -and $x.Current.ControlType -eq $CT::Document) { $doc = $p; break }; $x = $walk.GetParent($x) }; Say 'doc' ([string][bool]$doc) }
      if ($doc) { $t = $doc.RangeFromChild($m).GetText(-1); $b = $t.Length; if ($b -gt $last.Length) { $last = $t; $piece = $r.reply } } } } catch { $why += ' B:' + $_.Exception.Message; $doc = $null }
  $bm = $c.ElapsedMilliseconds - $s0
  if ($m -and ($n++ % 6 -eq 0 -or $why)) { Say ([DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()) "pieces $a in $am ms, one go $b in $bm ms$why" }; Start-Sleep -Milliseconds 100
}
Say 'onego' ($last.Substring(0, [Math]::Min(420, $last.Length)) -replace "`r", '\r' -replace "`n", '\n'); Say 'pieces' (([string]$piece).Substring(0, [Math]::Min(420, ([string]$piece).Length)) -replace "`n", '\n'); [Hc]::Unveil($h, [IntPtr]::Zero); Say 'end' ''
} catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber) }
