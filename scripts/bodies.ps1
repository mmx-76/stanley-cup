# Measures every fighter's skeleton in every pose and writes data/bodies. Run it after changing a model, a pose or a move's timing.
# One or more fighters: scripts/bodies.ps1 luc,cal
param([string]$who = "")
. "$PSScriptRoot\env.ps1"
Set-Content "$root\override.cfg" "[display]`nwindow/size/no_focus=true`nwindow/size/initial_position_type=0`nwindow/size/initial_position=Vector2i(6000, 200)`nwindow/size/mode=1" -Encoding ascii
# The old measurements go first, so that an out-of-date file can never stop the game from starting here
if (-not $who) { Remove-Item "$root\data\bodies\*.json" -ErrorAction SilentlyContinue }
try {
    $p = Start-Process $godot -ArgumentList "--path `"$root`" --audio-driver Dummy --resolution 640x360 -- --selftest `"$root\build\bodies`" bodies$(if ($who) { ":$who" }) --new-look" -PassThru -WindowStyle Hidden -RedirectStandardOutput "$root\build\bodies.txt" -RedirectStandardError "$root\build\bodies_errors.txt"
    $null = $p.Handle; $p.WaitForExit()
} finally { Remove-Item "$root\override.cfg" -ErrorAction SilentlyContinue }
Select-String -Path "$root\build\bodies.txt" -Pattern "written|FAIL|failures" | ForEach-Object Line
