# Runs the match simulator. See the top of sim\Program.cs for what it can do.
. "$PSScriptRoot\env.ps1"
dotnet build "$root\sim" -c Release -v q --nologo; if ($LASTEXITCODE) { exit 1 }
dotnet run --no-build --project "$root\sim" -c Release -- @args
exit $LASTEXITCODE
