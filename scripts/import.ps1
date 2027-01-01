# Takes in new pictures, models and sounds. Always start Godot through a script that loads env.ps1: without it Godot can't find .NET and puts a message on the screen.
. "$PSScriptRoot\env.ps1"
$p = Start-Process $godot -ArgumentList "--headless --path `"$root`" --import" -PassThru -WindowStyle Hidden -RedirectStandardOutput "$root\build\import.txt" -RedirectStandardError "$root\build\import.err.txt"
$null = $p.Handle; if (-not $p.WaitForExit(300000)) { $p.Kill(); Write-Host 'The import took too long'; exit 1 }
Get-Content "$root\build\import.err.txt" | Select-String 'ERROR' | Select-Object -First 8
exit $p.ExitCode
