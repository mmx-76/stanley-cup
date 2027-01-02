if (Get-Process deadlock, project8 -ErrorAction SilentlyContinue) { Write-Output "ERROR a game is running: not filming, its window would take the screen"; exit 3 }
# lineup.ps1 : films the line-up in Godot, off the screen
$lab = $PSScriptRoot; $main = (Resolve-Path "$lab\..\..\..").Path
. "$main\scripts\env.ps1"
$out = "$lab\film_lineup"; if (Test-Path $out) { Get-ChildItem $out -Filter *.jpg | Remove-Item }
& $godot --path "$lab\show" "res://lineup.tscn" --quit-after 4000 -- "$lab\show\lineup.json" $out
