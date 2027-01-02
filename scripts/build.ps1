# Tests the rules, then makes the playable Windows build in .\build\StanleyCup
. "$PSScriptRoot\env.ps1"
# No compiler is left running afterwards, because the export would wait for it
$env:UseSharedCompilation = "false"; $env:MSBUILDDISABLENODEREUSE = "1"
& "$PSScriptRoot\check.ps1"; if ($LASTEXITCODE) { exit 1 }
# The rule tests run beside the export, from their own finished build.
dotnet build tests -c Release -v q; if ($LASTEXITCODE) { exit 1 }
$tests = Start-Process "$root\tests\bin\Release\net10.0\StanleyCup.Tests.exe" -ArgumentList 'data' -NoNewWindow -PassThru -RedirectStandardOutput "$root\build\tests.txt"
$null = $tests.Handle
$out = "$root\build\StanleyCup"
New-Item -ItemType Directory -Force $out | Out-Null
& "$PSScriptRoot\faces.ps1"; if ($LASTEXITCODE) { exit 1 }
& $godot --headless --path $root --import | Out-Null
& $godot --headless --path $root --export-release Windows "$out\StanleyCup.exe"
if ($LASTEXITCODE -or -not (Test-Path "$out\StanleyCup.exe")) { Write-Host 'Export failed'; exit 1 }
# The data files sit next to the .exe so they can be edited. Saved presets in .\saves are left alone.
if (Test-Path "$out\data") { Remove-Item "$out\data" -Recurse -Force }
Copy-Item "$root\data" "$out\data" -Recurse
$notes = Get-ChildItem "$root\docs\PLAYTEST-M*.md" | Sort-Object LastWriteTime | Select-Object -Last 1
Copy-Item $notes.FullName "$out\WHAT TO TRY.txt"
Set-Content "$out\TRY THE NEW LOOK.bat" "@echo off`r`nstart `"`" `"%~dp0StanleyCup.exe`" -- --new-look" -Encoding ascii
$tests.WaitForExit(); Get-Content "$root\build\tests.txt" | Select-Object -Last 3
if ($tests.ExitCode) { Select-String "$root\build\tests.txt" -Pattern 'FAIL'; Write-Host 'Tests failed'; exit 1 }
Write-Host "Built $out\StanleyCup.exe"
