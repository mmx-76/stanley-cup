# Points .NET and Godot at the copies in .\tools and keeps their caches there too.
$root = Split-Path $PSScriptRoot -Parent
$env:DOTNET_ROOT = "$root\tools\dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_CLI_HOME = "$root\tools\home"
$env:NUGET_PACKAGES = "$root\tools\nuget"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_UI_LANGUAGE = 'en'
$godot = "$root\tools\godot\Godot_v4.8-stable_mono_win64_console.exe"
Set-Location $root
