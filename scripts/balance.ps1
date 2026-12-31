# Thousands of computer matches, then docs\BALANCE.md. Usage: scripts\balance.ps1 [matches per pairing]
param([int]$matches = 1000)
. "$PSScriptRoot\env.ps1"
dotnet run --project sim -c Release -- balance $matches
exit $LASTEXITCODE
