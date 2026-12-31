# Runs every fight-rule test without opening the game.
. "$PSScriptRoot\env.ps1"
dotnet run --project tests -c Release -- data
exit $LASTEXITCODE
