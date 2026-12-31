# Rebalances everyone from the numbers in sim\start: learns what each change does (15 minutes), then corrects until the win rates are even.
param([int]$learn = 20000, [int]$rounds = 12)
. "$PSScriptRoot\env.ps1"
$out = "$root\build\simrun"
dotnet build "$root\sim" -c Release -v q --nologo -o $out; if ($LASTEXITCODE) { exit 1 }
$exe = Get-ChildItem $out -Filter '*im.exe' | Select-Object -First 1
& $exe.FullName tune 1 $learn slopes
& $exe.FullName polish $rounds 1200
exit $LASTEXITCODE
