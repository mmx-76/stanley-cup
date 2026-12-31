# Plays the built game by itself with simulated keys, silently, and saves screenshots and reports to .\build\shots
$root = Split-Path $PSScriptRoot -Parent
$out = "$root\build\shots"
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out -File | Remove-Item
function Start-Part($part, $extra) {
  Start-Process "$root\build\StanleyCup\StanleyCup.exe" -ArgumentList (@('--audio-driver', 'Dummy', '--log-file', "$out\log_$part.txt") + $extra + @('--', '--selftest', $out, $part)) -PassThru
}
function Wait-Part($p) { if (-not $p.WaitForExit(120000)) { $p.Kill(); Write-Host 'Timed out' } }
# The two input runs share the screen in windows. Speed is measured afterwards, alone and full screen.
$a = Start-Part 'moves' @('--windowed', '--resolution', '1280x720', '--position', '20,60')
$b = Start-Part 'rest' @('--windowed', '--resolution', '1280x720', '--position', '1260,60')
Wait-Part $a; Wait-Part $b
Wait-Part (Start-Part 'speed' @())
Get-Content "$out\report_*.txt"
Select-String -Path "$out\log_*.txt" -Pattern 'ERROR|Exception' | Select-Object -First 12 | ForEach-Object { $_.Line }
