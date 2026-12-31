. "$PSScriptRoot\env.ps1"
if (-not (Test-Path StanleyCup.sln)) { dotnet new sln --format sln -n StanleyCup | Out-Null; dotnet sln StanleyCup.sln add StanleyCup.csproj core/StanleyCup.Core.csproj | Out-Null }
dotnet build StanleyCup.csproj -c Debug -v q
