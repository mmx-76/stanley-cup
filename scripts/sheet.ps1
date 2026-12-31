# Joins self-test screenshots into contact sheets, for a quick look
param([int]$cols = 3, [int]$w = 640, [int]$per = 9)
Add-Type -AssemblyName System.Drawing
$dir = Join-Path (Split-Path $PSScriptRoot -Parent) 'build\shots'
Get-ChildItem $dir -Filter 'sheet*.png' | Remove-Item
$files = @(Get-ChildItem $dir -Filter '*.png' | Sort-Object Name)
$h = [int]($w * 9 / 16); $font = New-Object System.Drawing.Font 'Segoe UI', 14
for ($s = 0; $s * $per -lt $files.Count; $s++) {
  $part = $files[($s * $per)..([Math]::Min($files.Count, ($s + 1) * $per) - 1)]
  $rows = [Math]::Ceiling($part.Count / $cols)
  $bmp = New-Object System.Drawing.Bitmap ($cols * $w), ([int]$rows * $h)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'
  for ($i = 0; $i -lt $part.Count; $i++) {
    $img = [System.Drawing.Image]::FromFile($part[$i].FullName)
    $x = ($i % $cols) * $w; $y = [Math]::Floor($i / $cols) * $h
    $g.DrawImage($img, $x, $y, $w, $h); $img.Dispose()
    $g.DrawString($part[$i].BaseName, $font, [System.Drawing.Brushes]::Black, $x + 5, $y + $h - 30)
  }
  $bmp.Save("$dir\sheet$s.png"); $g.Dispose(); $bmp.Dispose()
}
