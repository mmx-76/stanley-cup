# Draws the fighters' faces once, in both looks, so the game does not have to do it when Champion Selection opens.
# The window sits off the screen and never takes the keyboard. Not kept in Git: build.ps1 makes them again every time.
. "$PSScriptRoot\env.ps1"
$own = "$root\override.cfg"; if (Test-Path $own) { Write-Host "$own is in the way"; exit 1 }
$bad = 0
try {
    Set-Content $own "[display]`nwindow/size/no_focus=true`nwindow/size/initial_position_type=0`nwindow/size/initial_position=Vector2i(6000, 200)`nwindow/size/mode=0" -Encoding ascii
    $runs = foreach ($look in 'old', 'new') {
        $to = "$root\build\faces\$look"; New-Item -ItemType Directory -Force $to | Out-Null; Get-ChildItem $to -Filter *.png | Remove-Item
        $more = if ($look -eq 'new') { ' --new-look' } else { '' }
        $p = Start-Process $godot -ArgumentList "--path `"$root`" --audio-driver Dummy --windowed --resolution 640x360 --position 6000,200 -- --selftest `"$to`" faces$more" -PassThru -WindowStyle Hidden -RedirectStandardOutput "$root\build\faces\$look.txt" -RedirectStandardError "$root\build\faces\$look.err.txt"
        $null = $p.Handle; [pscustomobject]@{ Look = $look; To = $to; P = $p }
    }
    foreach ($r in $runs) { if (-not $r.P.WaitForExit(120000)) { $r.P.Kill(); $bad = 1 } elseif ($r.P.ExitCode) { $bad = 1 } }
}
finally { Remove-Item $own -ErrorAction SilentlyContinue }
if ($bad) { Write-Host 'The faces could not be drawn'; Get-ChildItem "$root\build\faces\*\report_faces.txt" | Select-String FAIL; exit 1 }
foreach ($r in $runs) { New-Item -ItemType Directory -Force "$root\faces\$($r.Look)" | Out-Null; Copy-Item "$($r.To)\*.png" "$root\faces\$($r.Look)" -Force }
Write-Host "Drew $((Get-ChildItem "$root\faces" -Recurse -Filter *.png).Count) faces"
exit 0
