# film.ps1 <person> <plan> : films it in Godot, off the screen
param($who, $plan)
if (Get-Process deadlock, project8 -ErrorAction SilentlyContinue) { Write-Output "ERROR a game is running: not filming, its window would take the screen"; exit 3 }
$lab = $PSScriptRoot; $main = (Resolve-Path "$lab\..\..\..").Path
. "$main\scripts\env.ps1"
$out = "$lab\film_$plan"; if (Test-Path $out) { Get-ChildItem $out -Filter *.jpg | Remove-Item }
& $godot --path "$lab\show" --quit-after 4000 -- "$lab\out\$who\${who}_human.glb" "$lab\show\$plan.json" $out
