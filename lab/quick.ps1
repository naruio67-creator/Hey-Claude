$ErrorActionPreference = 'Continue'
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public class W { [DllImport("user32.dll")] static extern bool EnumWindows(D d, IntPtr l); delegate bool D(IntPtr h, IntPtr l); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i); [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); struct R { public int a, b, c, d; }
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr p, int w);
 public static int Gdi(IntPtr p) { return GetGuiResources(p, 0); }
 public static List<string> Of(int pid) { var o = new List<string>(); EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == pid && IsWindowVisible(h)) { var s = new StringBuilder(200); GetWindowText(h, s, 200); R r; GetWindowRect(h, out r); int x = GetWindowLong(h, -20); o.Add("'" + s + "' " + r.a + "," + r.b + " " + (r.c - r.a) + "x" + (r.d - r.b) + ((x & 8) != 0 ? " top" : "") + ((x & 0x08000000) != 0 ? " noactivate" : "") + ((x & 0x80) != 0 ? " tool" : "") + (GetForegroundWindow() == h ? " IN FRONT" : "")); } return true; }, IntPtr.Zero); return o; } }
'@
[void][W]::SetProcessDPIAware(); Add-Type -AssemblyName System.Drawing, System.Windows.Forms
$exe = (Resolve-Path app\meter\HeyClaudeMeter.exe).Path; $fake = 'C:\fakeclaude'; mkdir $fake -Force | Out-Null
$a = [DateTime]::UtcNow.AddMinutes(190).ToString('o'); $b = [DateTime]::UtcNow.AddHours(80).ToString('o')
Set-Content $fake\answer.txt ('{"type":"system"}' + "`n" + '{"type":"x","usage_report":{"rate_limits":{"limits":[{"kind":"session","percent":34,"resets_at":"' + $a + '"},{"kind":"weekly_all","percent":61,"resets_at":"' + $b + '"}]}}}') -Encoding ascii
Set-Content $fake\claude.cmd "@type C:\fakeclaude\answer.txt" -Encoding ascii
$env:PATH = "$fake;$env:PATH"
'old: ' + (& cmd /c "`"$exe`" --old"); 'retire: ' + (& cmd /c "`"$exe`" --retire")
$si = New-Object Diagnostics.ProcessStartInfo $exe, '--host'; $si.UseShellExecute = $false; $si.RedirectStandardInput = $si.RedirectStandardOutput = $true; $si.StandardOutputEncoding = [Text.Encoding]::UTF8
$p = [Diagnostics.Process]::Start($si); $q = New-Object Collections.Concurrent.ConcurrentQueue[string]
$job = Register-ObjectEvent $p OutputDataReceived -MessageData $q -Action { if ($EventArgs.Data) { $Event.MessageData.Enqueue($EventArgs.Data) } }; $p.BeginOutputReadLine()
function Heard { Start-Sleep -Milliseconds 100; $l = ''; while ($q.TryDequeue([ref]$l)) { '   says: ' + $l.Substring(0, [Math]::Min(300, $l.Length)) } }
function Show($what) { "== $what"; Heard; foreach ($w in [W]::Of($p.Id)) { '   window: ' + $w } }
function Tell($x, $s = 1.2) { $p.StandardInput.WriteLine($x); $p.StandardInput.Flush(); Start-Sleep -Seconds $s; Show $x }
function Cpu($name, $sec = 20) { $p.Refresh(); $t = $p.TotalProcessorTime; Start-Sleep -Seconds $sec; $p.Refresh(); "== processor, $name" + ': ' + [Math]::Round(($p.TotalProcessorTime - $t).TotalMilliseconds / $sec / 10, 1) + ' % of a core, memory ' + [int]($p.WorkingSet64 / 1MB) + ' MB, GDI ' + [W]::Gdi($p.Handle) }
function Colors($name) { $r = [W]::Of($p.Id) | Select-Object -First 1; if ($r -match "' (-?\d+),(-?\d+) (\d+)x(\d+)") { $x, $y, $w, $h = [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], [int]$Matches[4]; $bm = New-Object Drawing.Bitmap $w, $h; $g = [Drawing.Graphics]::FromImage($bm); $g.CopyFromScreen($x, $y, 0, 0, $bm.Size); $c = @{}; for ($i = 4; $i -lt $w; $i += 7) { for ($j = 4; $j -lt $h; $j += 5) { $c[$bm.GetPixel($i, $j).Name] += 1 } }; "== colours, $name" + ': ' + $c.Count + ' kinds, most: ' + (($c.GetEnumerator() | Sort-Object Value -Descending | Select-Object -First 5 | ForEach-Object { $_.Key + ' x' + $_.Value }) -join ', ') } }
Start-Sleep 4; Show 'started'; Colors 'bar'; Cpu 'at rest, purple'
$e = [Diagnostics.Stopwatch]::StartNew(); $p.Refresh(); $t = $p.TotalProcessorTime; while ($e.Elapsed.TotalSeconds -lt 15) { $p.StandardInput.WriteLine('level ' + ([Math]::Abs([Math]::Sin($e.Elapsed.TotalSeconds * 3))).ToString('0.00')); $p.StandardInput.Flush(); Start-Sleep -Milliseconds 90 }; $p.Refresh(); '== processor, while someone talks: ' + [Math]::Round(($p.TotalProcessorTime - $t).TotalMilliseconds / 150, 1) + ' % of a core'; $p.StandardInput.WriteLine('level 0')
Tell 'show small'; Colors 'small'; Tell 'show strip'; Colors 'strip'; Tell 'show none'; Tell 'show bar'; Tell 'used on'; Tell 'used off'
foreach ($n in 'themes', 'clear', 'alerts', 'projects', 'setup') { Tell "open $n" 2; if ($n -eq 'themes') { Cpu 'theme window open' 8 }; [Windows.Forms.SendKeys]::SendWait('{ESC}'); Start-Sleep 1; Show "after Esc" }
Tell 'say One two three' 2
try { $v = New-Object -ComObject SAPI.SpVoice; '== voices: ' + $v.GetVoices().Count + ', sound devices: ' + $v.GetAudioOutputs().Count; $f = New-Object -ComObject SAPI.SpFileStream; $f.Open('C:\say.wav', 3); $v.AudioOutputStream = $f; [void]$v.Speak('You have 66 percent of this session left.', 16); $f.Close(); '   into a file: ' + (Get-Item C:\say.wav).Length + ' bytes' } catch { '   voice: ' + $_.Exception.Message }
foreach ($n in 'Imperium', 'Anime') { }
$names = [regex]::Matches((Get-Content meter\themes.txt -Raw), '[^\r\n]+') | ForEach-Object Value; foreach ($n in $names | Where-Object { $_ -in 'Hey Claude', 'Hey Claude Light', 'Imperium', 'Space Wolves', 'Necrons', 'Straw Hat', 'Demon Slayer', 'Cursed Energy' }) { $p.StandardInput.WriteLine("theme $n"); $p.StandardInput.Flush(); Start-Sleep 2; Heard; Cpu $n 6 }
$p.StandardInput.Close(); $ok = $p.WaitForExit(5000); "== pipe closed: ended $ok, code " + $(if ($ok) { $p.ExitCode })
Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Level = 2 } -MaxEvents 5 -ErrorAction SilentlyContinue | ForEach-Object { '   event: ' + $_.Message.Substring(0, [Math]::Min(700, $_.Message.Length)) }
Get-ChildItem $env:APPDATA\ClaudeMeter -ErrorAction SilentlyContinue | ForEach-Object { '   file: ' + $_.Name + ' ' + $_.Length }; Get-Content $env:APPDATA\ClaudeMeter\settings.json -ErrorAction SilentlyContinue
'== the old one, for comparison'
foreach ($n in 'Imperium', 'Space Wolves', 'Necrons', 'Straw Hat', 'Demon Slayer', 'Cursed Energy') {
  Set-Content "$env:APPDATA\ClaudeMeter\settings.json" ('{"Theme":"' + $n + '","CheckUpdates":false}') -Encoding ascii; $o = Start-Process lab\old.exe -PassThru; Start-Sleep 5; $o.Refresh(); $t = $o.TotalProcessorTime; Start-Sleep 8; $o.Refresh()
  '   old, ' + $n + ': ' + [Math]::Round(($o.TotalProcessorTime - $t).TotalMilliseconds / 80, 1) + ' % of a core, memory ' + [int]($o.WorkingSet64 / 1MB) + ' MB; ' + ([W]::Of($o.Id) -join ' ; '); Stop-Process -Id $o.Id -Force; Start-Sleep 1
}
'== the meter''s own tests'; if (Test-Path lab\tests.exe) { mkdir C:\pics -Force | Out-Null; & lab\tests.exe C:\pics 2>&1 | Where-Object { $_ -notmatch '^ok' } | Select-Object -Last 40; (Get-ChildItem C:\pics).Count.ToString() + ' pictures' }
exit 0
