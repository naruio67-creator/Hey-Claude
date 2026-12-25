# Does the app know the question "how much do I have left?" when it hears it, and nothing else?
# Takes the real lines out of app/helper.ps1 and asks them about every sentence in asks-left.txt. Runs in Windows PowerShell 5.1 and in newer ones.
#   pwsh lab/asks-left.ps1                     the misses and the wrong hits, and how long the slowest answer took
#   pwsh lab/asks-left.ps1 -Ask "sentence"     only this one
param([string]$Helper = (Join-Path $PSScriptRoot '../app/helper.ps1'), [string]$List = (Join-Path $PSScriptRoot 'asks-left.txt'), [string]$Ask = '', [switch]$Short)
$lines = [IO.File]::ReadAllLines((Resolve-Path $Helper).Path); $from = -1; $to = -1
for ($i = 0; $i -lt $lines.Count; $i++) { if ($from -lt 0 -and $lines[$i].StartsWith('$lead = ')) { $from = $i }; if ($lines[$i].StartsWith('function Like(')) { $to = $i } }
if ($from -lt 0 -or $to -lt $from) { 'The lines were not found in ' + $Helper; exit 2 }
. ([scriptblock]::Create(($lines[$from..$to] -join "`n"))); $script:leftText = 'You have used 40 percent.'
if ($Ask) { 'first sentence: ' + (Asks-Left $Ask $true) + ', in the middle: ' + (Asks-Left $Ask $false); exit 0 }
$first = $false; $middle = $false; $odd = $false; $group = ''; $wrong = 0; $slow = 0.0; $slowest = ''; $clock = New-Object Diagnostics.Stopwatch; $sum = [ordered]@{}
[void](Asks-Left 'how much usage do i have left' $true)
function Timed($s, $f) { $clock.Restart(); $r = [bool](Asks-Left $s $f); $ms = $clock.Elapsed.TotalMilliseconds; if ($ms -gt $script:slow) { $script:slow = $ms; $script:slowest = $s }; return $r }
foreach ($l in [IO.File]::ReadAllLines((Resolve-Path $List).Path)) {
  if (-not $l.Trim() -or $l.StartsWith('#')) { continue }
  if ($l.StartsWith('== ')) { $group = $l.Substring(3); $w = @(($group -replace '^typed ', '') -split '[ ,]'); $first = $w[0] -eq 'yes'; $middle = $w[1] -eq 'yes'; $odd = $group -match 'odd'; $sum[$group] = @(0, 0, 0); continue }
  $a = Timed $l $true; $b = Timed $l $false; $sum[$group][0]++
  if ($a -ne $first) { $sum[$group][1]++; if (-not $Short) { $(if ($first) { 'miss,  first    ' } else { 'WRONG, first    ' }) + $l }; if (-not $odd) { $wrong++ } }
  if ($b -ne $middle) { $sum[$group][2]++; if (-not $Short) { $(if ($middle) { 'miss,  middle   ' } else { 'WRONG, middle   ' }) + $l }; if (-not $odd) { $wrong++ } }
}
''; foreach ($k in $sum.Keys) { '{0,4} sentences, {1} not right as the first one, {2} not right in the middle: {3}' -f $sum[$k][0], $sum[$k][1], $sum[$k][2], $k }
# Long and odd ones: no answer may take long, because it is asked again and again while you talk
$long = @(); foreach ($p in 'how much ', 'claude ', 'my claude usage ', 'usage ', 'and ', 'okay so ', 'how much do i have left ', 'how much usage do i have left and ', 'left ', 'for this week ', 'do i have any ', 'can you tell me ', '. ', 'a', ' ', "what's my ", 'when does my usage reset and ', 'please please ', 'how much of my claude weekly session plan usage ', '? ! ', "'", 'reset it ') { foreach ($n in 40, 109, 110, 400, 5000) { $s = ($p * [Math]::Ceiling($n / $p.Length)).Substring(0, $n); $long += $s; $long += $s.TrimEnd() + ' left'; $long += 'usage ' + $s; $long += $s.Substring(0, [Math]::Max(0, $n - 7)) + ' usage!' } }
$slow = 0.0; foreach ($s in $long) { [void](Timed $s $true) }
'Slowest of {0} long ones: {1:0.0} ms ({2}...)' -f $long.Count, $slow, $slowest.Substring(0, [Math]::Min(40, $slowest.Length))
if ($wrong) { "$wrong not right"; exit 1 }; 'All right'
