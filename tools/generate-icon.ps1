# Generates the K681 Studio app icon (PNG + multi-size ICO) with GDI+.
# Usage: powershell -ExecutionPolicy Bypass -File tools/generate-icon.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot -Parent
$assets = Join-Path $root "src\K681Studio.App\Assets"
New-Item -ItemType Directory -Force -Path $assets | Out-Null

function New-RoundedPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$size = 1024
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.Clear([System.Drawing.Color]::Transparent)

# Outer rounded square with a dark vertical gradient.
$outer = New-RoundedPath 32 32 960 960 210
$bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    [System.Drawing.RectangleF]::new(32, 32, 960, 960),
    [System.Drawing.Color]::FromArgb(255, 30, 35, 46),
    [System.Drawing.Color]::FromArgb(255, 6, 7, 10),
    [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
$g.FillPath($bgBrush, $outer)
$borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 55, 62, 78), 10)
$g.DrawPath($borderPen, $outer)

# Top inner highlight.
$hl = New-RoundedPath 52 52 920 920 195
$hlPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(40, 255, 255, 255), 4)
$g.DrawPath($hlPen, $hl)

# Red glow behind the keycap.
$glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$glowPath.AddEllipse(150, 130, 724, 724)
$glow = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
$glow.CenterColor = [System.Drawing.Color]::FromArgb(110, 225, 6, 0)
$glow.SurroundColors = [System.Drawing.Color[]]@([System.Drawing.Color]::FromArgb(0, 225, 6, 0))
$g.FillPath($glow, $glowPath)

# Mechanical keycap.
$cap = New-RoundedPath 236 210 552 552 92
$capBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    [System.Drawing.RectangleF]::new(236, 210, 552, 552),
    [System.Drawing.Color]::FromArgb(255, 44, 50, 64),
    [System.Drawing.Color]::FromArgb(255, 14, 16, 22),
    [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
$g.FillPath($capBrush, $cap)
$capPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 225, 6, 0), 14)
$g.DrawPath($capPen, $cap)

# Keycap inner edge.
$innerCap = New-RoundedPath 268 242 488 488 70
$innerPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(80, 255, 255, 255), 4)
$g.DrawPath($innerPen, $innerCap)

# Shadow and K monogram.
$font = New-Object System.Drawing.Font("Arial Black", 390, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$sf = New-Object System.Drawing.StringFormat
$sf.Alignment = [System.Drawing.StringAlignment]::Center
$sf.LineAlignment = [System.Drawing.StringAlignment]::Center
$rectK = [System.Drawing.RectangleF]::new(196, 200, 632, 570)
$shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(120, 0, 0, 0))
$g.DrawString("K", $font, $shadowBrush, [System.Drawing.RectangleF]::new(206, 226, 632, 500), $sf)
$kBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    [System.Drawing.RectangleF]::new(236, 240, 552, 460),
    [System.Drawing.Color]::FromArgb(255, 255, 60, 45),
    [System.Drawing.Color]::FromArgb(255, 190, 0, 0),
    [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
$g.DrawString("K", $font, $kBrush, $rectK, $sf)


# Rotary knob accent at the upper-right.
$knobOuter = New-Object System.Drawing.RectangleF(830, 150, 130, 130)
$knobPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 225, 6, 0), 18)
$g.DrawEllipse($knobPen, $knobOuter)
$knobInner = New-Object System.Drawing.RectangleF(855, 175, 80, 80)
$knobInnerPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 70, 78, 94), 8)
$g.DrawEllipse($knobInnerPen, $knobInner)
$notchPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 225, 6, 0), 10)
$g.DrawLine($notchPen, 895, 187, 895, 217)


$pngPath = Join-Path $assets "app-icon.png"
$bmp.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)

# Build a multi-resolution ICO from the PNG.
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngBytes = @()
foreach ($s in $sizes) {
    $resized = New-Object System.Drawing.Bitmap($s, $s)
    $rg = [System.Drawing.Graphics]::FromImage($resized)
    $rg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $rg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $rg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $rg.DrawImage($bmp, 0, 0, $s, $s)
    $ms = New-Object System.IO.MemoryStream
    $resized.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBytes += ,$ms.ToArray()
    $rg.Dispose()
    $resized.Dispose()
    $ms.Dispose()
}

$icoPath = Join-Path $assets "app.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $bw.Write([byte]($(if ($s -eq 256) { 0 } else { $s })))
    $bw.Write([byte]($(if ($s -eq 256) { 0 } else { $s })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngBytes[$i].Length)
    $bw.Write([UInt32]$offset)
    $offset += $pngBytes[$i].Length
}
foreach ($bytes in $pngBytes) { $bw.Write($bytes) }
$bw.Close()
$fs.Close()

$g.Dispose()
$bmp.Dispose()
Write-Host "Wrote $pngPath and $icoPath"
