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
Add-Type -ReferencedAssemblies Accessibility -TypeDefinition @'
using System; using System.Runtime.InteropServices; using Accessibility; using System.Text;
public static class Old { // the accessibility of before UI Automation: does it leave the front alone?
  [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr h, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object acc);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Proc p, IntPtr l); delegate bool Proc(IntPtr h, IntPtr l); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  static IntPtr Page(IntPtr top) { IntPtr r = IntPtr.Zero; EnumChildWindows(top, delegate(IntPtr h, IntPtr l) { StringBuilder b = new StringBuilder(99); GetClassName(h, b, 99); if (b.ToString() == "Chrome_RenderWidgetHostHWND") { r = h; return false; } return true; }, IntPtr.Zero); return r; }
  [DllImport("oleacc.dll")] static extern int AccessibleChildren(IAccessible a, int from, int n, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] object[] kids, out int got);
  public static int Looked; public static long Took;
  static IAccessible Walk(IAccessible a, string name, int role, int deep) { Looked++; string n = null; object r = null; try { n = a.get_accName(0); r = a.get_accRole(0); } catch { } if (r is int && (int)r == role && n == name) return a; if (deep > 60) return null; int count = 0; try { count = a.accChildCount; } catch { } if (count <= 0) return null; object[] kids = new object[count]; int got; if (AccessibleChildren(a, 0, count, kids, out got) < 0) return null; for (int i = 0; i < got; i++) { IAccessible k = kids[i] as IAccessible; if (k == null) continue; IAccessible f = Walk(k, name, role, deep + 1); if (f != null) return f; } return null; }
  public static string What = ""; public static int Role;
  public static IAccessible Find(IntPtr top, int[] id) { IntPtr p = Page(top); object o; Guid g = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71"); int hr = AccessibleObjectFromWindow(p, 0xFFFFFFFC, ref g, out o); if (hr != 0 || o == null) throw new Exception("no root 0x" + hr.ToString("X") + " window " + p); Looked = 0; System.Diagnostics.Stopwatch c = System.Diagnostics.Stopwatch.StartNew(); IAccessible f = Walk((IAccessible)o, What, Role, 0); Took = c.ElapsedMilliseconds; if (f == null) throw new Exception("not found after " + Looked + ": " + What); return f; }
  public static string Name(IntPtr top, int[] id) { IAccessible a = Find(top, id); return a.get_accName(0) + " / " + a.get_accRole(0) + " / " + a.get_accDefaultAction(0); }
  public static void Press(IntPtr top, int[] id) { Find(top, id).accDoDefaultAction(0); }
  public static void Write(IntPtr top, int[] id, string t) { Find(top, id).set_accValue(0, t); }
}
'@
$a = $src.IndexOf('Add-Type -AssemblyName UIAutomationClient'); $b = $src.IndexOf('# ---- orders from the app'); . ([scriptblock]::Create($src.Substring($a, $b - $a)))
$w = Claude-Main; if (-not $w) { Say 'no' 'window'; return }; $h = $w.Handle; [Hc]::WakeAccessibility($h); [Bar]::Show(); [Bar]::State('type'); Start-Sleep -Milliseconds 400; $bar = [Bar]::Handle; [void][Hc]::Front($bar); [void][Hc]::Veil($h); [Hc]::Unseen($h); Start-Sleep -Milliseconds 400; $me = [uint32]$PID
Say 'start' ('front is the pop-up: ' + ([Hc]::Foreground() -eq $bar))
try { $x = Pick @(Buttons $h) @('^dictate$') $null; $e = Find-Box $h; Say 'ids' (($x.El.GetRuntimeId() -join ',') + ' and ' + ($e.GetRuntimeId() -join ',')); $btn = [string]$x.El.Cached.Name; $bx = [string]$e.Current.Name; [Old]::What = $btn; [Old]::Role = 43; Say 'old names' ([Old]::Name($h, $null) + ' (' + [Old]::Looked + ' looked at in ' + [Old]::Took + ' ms)'); [Old]::What = $bx; [Old]::Role = 42; Say 'old names' ([Old]::Name($h, $null) + ' (' + [Old]::Looked + ' looked at in ' + [Old]::Took + ' ms)') } catch { Say 'old' $_.Exception.Message }
foreach ($way in 'as it is', 'quietly', 'the old way', 'the old way, locked', 'lock before', 'give back') {
  foreach ($what in 'press', 'fill') {
    $sum = 0; $all = @(); $did = 0
    for ($i = 0; $i -lt 6; $i++) {
      if ([Hc]::Foreground() -ne $bar) { [void][Hc]::Front($bar) }; Start-Sleep -Milliseconds 250; $x = Pick @(Buttons $h) @('^dictate$') $null; $e = Find-Box $h; $p = $e.GetCurrentPattern($VP)
      if ($way -eq 'allow me before and after') { [void][Eye]::AllowSetForegroundWindow($me) }; $lock = ''; if ($way -match 'lock') { $lock = [Eye]::LockSetForegroundWindow(1) }; if ($way -eq 'not to be activated') { [Eye]::NoActivate($h, $true) }; if ($way -eq 'switched off') { [void][Eye]::EnableWindow($h, $false) }
      [Eye]::Begin($h, $bar, $(if ($way -eq 'give back') { 1 } elseif ($way -like '*give back*') { 2 } else { 0 }))
      try { if ($way -like 'the old way*') { if ($what -eq 'press') { [Old]::What = $btn; [Old]::Role = 43; [Old]::Press($h, $null) } else { [Old]::What = $bx; [Old]::Role = 42; [Old]::Write($h, $null, "words $i") } } elseif ($way -eq 'quietly') { $q = $(if ($what -eq 'press') { [Quiet]::Press($h, 50000, $x.El.GetRuntimeId()) } else { [Quiet]::Write($h, $e.GetRuntimeId(), "words $i") }); if ($q -ne 0) { throw "said $q $([Quiet]::Why)" } } elseif ($what -eq 'press') { Press $x $true } else { $p.SetValue("words $i") }; $did++ } catch { $all += ' FAILED ' + $_.Exception.Message }
      if ($way -like 'allow me*') { $ok = [Eye]::AllowSetForegroundWindow($me) }
      Start-Sleep -Milliseconds 350; $all += [Eye]::End(); $sum += [Eye]::Total
      if ($way -match 'lock') { $lock2 = [Eye]::LockSetForegroundWindow(2) }; if ($what -eq 'fill') { $all += ' (box: ' + (Box-Words $h) + ')' }; if ($way -eq 'not to be activated') { [Eye]::NoActivate($h, $false) }; if ($way -eq 'switched off') { [void][Eye]::EnableWindow($h, $true) }
    }
    Say "$way, $what :" ("Claude had it " + [Math]::Round($sum / 6, 1) + " ms on average, done $did times;" + ($all -join ' |') + $(if ($way -match 'lock') { " lock said $lock $lock2" }))
  }
}
$p = (Find-Box $h).GetCurrentPattern($VP); $p.SetValue(''); [Hc]::Unveil($h, [IntPtr]::Zero); [Bar]::Hide()
} catch { Say 'error' ($_.Exception.Message + ' at line ' + $_.InvocationInfo.ScriptLineNumber) }
Say 'end' ''
