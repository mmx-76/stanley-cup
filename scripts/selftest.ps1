# Plays the built game by itself with simulated keys, silently, and saves screenshots and reports to .\build\shots
# Give part names to run only those: menus keys stages extras sound night training poses0 poses1 poses2 poses3 poses4 skis select shield speed
param([string[]]$parts = @('menus', 'keys', 'stages', 'extras', 'sound', 'night', 'training', 'poses0', 'poses1', 'poses2', 'poses3', 'poses4', 'skis', 'select', 'shield', 'speed'))
$parts = @($parts -split ',')
$root = Split-Path $PSScriptRoot -Parent
$out = "$root\build\shots"
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -File | Remove-Item
# Nobody should see these windows: they open far off the screen, never take the keyboard, and are drawn all the same
$quiet = "$root\build\StanleyCup\override.cfg"
Set-Content $quiet "[display]`nwindow/size/no_focus=true`nwindow/size/initial_position_type=0`nwindow/size/initial_position=Vector2i(6000, 200)`nwindow/size/mode=1" -Encoding ascii
try {
function Start-Part($part, $extra) {
  $p = Start-Process "$root\build\StanleyCup\StanleyCup.exe" -ArgumentList (@('--audio-driver', 'Dummy', '--log-file', "$out\log_$part.txt") + $extra + @('--', '--selftest', $out, $part)) -PassThru -WindowStyle Hidden
  $null = $p.Handle; $p
}
function Wait-Part($p) { if (-not $p.WaitForExit(170000)) { $p.Kill(); Write-Host 'Timed out' } }
# Speed is measured afterwards, alone and at full size.
$run = foreach ($p in $parts | Where-Object { $_ -ne 'speed' }) { Start-Part $p @('--resolution', '1280x720') }
$run | ForEach-Object { Wait-Part $_ }
# Opens the game again on the saves that 'night' left behind
if ($parts -contains 'night') { Wait-Part (Start-Part 'reopen' @('--resolution', '1280x720')) }
if ($parts -contains 'speed') { Wait-Part (Start-Part 'speed' @('--resolution', '2560x1440')) }
}
finally { Remove-Item $quiet -ErrorAction SilentlyContinue }
Get-Content "$out\report_*.txt" | Where-Object { $_ -match 'FAIL|failures|FPS' }
Select-String -Path "$out\log_*.txt" -Pattern 'ERROR|Exception' | Select-Object -First 12 | ForEach-Object { $_.Line }
