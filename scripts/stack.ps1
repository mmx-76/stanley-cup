# Puts several pictures into one, shrunk, for a quick look
param([string]$out, [int]$w = 1200, [string]$files)
Add-Type -AssemblyName System.Drawing
$list = $files -split ',' | ForEach-Object { [System.Drawing.Image]::FromFile((Resolve-Path $_)) }
$hs = $list | ForEach-Object { [int]($_.Height * $w / $_.Width) }
$bmp = New-Object System.Drawing.Bitmap $w, (($hs | Measure-Object -Sum).Sum)
$g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'; $y = 0
for ($i = 0; $i -lt $list.Count; $i++) { $g.DrawImage($list[$i], 0, $y, $w, $hs[$i]); $y += $hs[$i]; $list[$i].Dispose() }
$bmp.Save($out); $g.Dispose(); $bmp.Dispose()
