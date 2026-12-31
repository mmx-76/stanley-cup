# Downloads the exact toolchain into .\tools (nothing is installed system-wide).
# Files come from the official Godot and Microsoft servers and are checked against pinned hashes.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root 'tools'
$dl = Join-Path $tools 'dl'
New-Item -ItemType Directory -Force $dl | Out-Null

$gh = 'https://github.com/godotengine/godot/releases/download/4.8-stable'
$files = @(
  @{ name = 'Godot_v4.8-stable_mono_win64.zip'; url = "$gh/Godot_v4.8-stable_mono_win64.zip"; alg = 'SHA256'; hash = 'b541d52f0da14d4e568d1bea2a60f3d3d35fd3598d9ccf18c831ba5b276dadf6' },
  @{ name = 'dotnet-sdk-10.0.405-win-x64.zip'; url = 'https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.zip'; alg = 'SHA512'; hash = '0f6f74b00a3a610520f722ae54ef00fdd5039df797eae23f42ed705a0d7d156759ca4aedbf888f5039d60d75e9a547e330e03e3f73a567a06c519fb09237c282' },
  @{ name = 'Godot_v4.8-stable_mono_export_templates.tpz'; url = "$gh/Godot_v4.8-stable_mono_export_templates.tpz"; alg = 'SHA256'; hash = 'f2c760514f465d963bd50a213e3f13c8eac1dd225cd2ed1985f854e80ff79cfd' }
)
foreach ($f in $files) {
  $path = Join-Path $dl $f.name
  if (-not (Test-Path $path)) {
    Write-Host "Downloading $($f.name)"
    & curl.exe -L --fail --silent --show-error --retry 4 -o $path $f.url
    if ($LASTEXITCODE -ne 0) { throw "Download failed: $($f.name)" }
  }
  $h = (Get-FileHash $path -Algorithm $f.alg).Hash.ToLower()
  if ($h -ne $f.hash) { throw "Hash mismatch for $($f.name): $h" }
  Write-Host "Verified $($f.name)"
}

if (-not (Test-Path "$tools\dotnet\dotnet.exe")) {
  New-Item -ItemType Directory -Force "$tools\dotnet" | Out-Null
  & tar.exe -xf "$dl\dotnet-sdk-10.0.405-win-x64.zip" -C "$tools\dotnet"
}
$godot = "$tools\godot"
if (-not (Test-Path $godot)) {
  New-Item -ItemType Directory -Force "$tools\gtmp" | Out-Null
  & tar.exe -xf "$dl\Godot_v4.8-stable_mono_win64.zip" -C "$tools\gtmp"
  Move-Item (Get-ChildItem "$tools\gtmp" -Directory | Select-Object -First 1).FullName $godot
  Remove-Item "$tools\gtmp" -Recurse -Force
  New-Item -ItemType File "$godot\_sc_" | Out-Null   # self-contained: settings and templates stay in tools
}
$tpl = "$godot\editor_data\export_templates\4.8.stable.mono"
if (-not (Test-Path "$tpl\windows_release_x86_64.exe")) {
  New-Item -ItemType Directory -Force $tpl | Out-Null
  # Only the Windows templates are needed.
  & tar.exe -xf "$dl\Godot_v4.8-stable_mono_export_templates.tpz" -C $tpl --strip-components 1 'templates/version.txt' 'templates/windows_*x86_64*'
}
Get-ChildItem $tpl | Select-Object Name, Length
& "$tools\dotnet\dotnet.exe" --version
Write-Host 'Toolchain ready.'
