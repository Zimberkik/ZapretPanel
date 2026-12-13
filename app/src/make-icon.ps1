# make-icon.ps1 - рисует app.ico (тёмный квадрат + молния)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$icoPath = Join-Path $root 'app.ico'

$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

# фон - скруглённый квадрат с градиентом
$pad = 8
$rect = New-Object System.Drawing.Rectangle($pad, $pad, ($size - 2 * $pad), ($size - 2 * $pad))
$r = 54
$d = $r * 2
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$path.AddArc($rect.X, $rect.Y, $d, $d, 180, 90)
$path.AddArc(($rect.Right - $d), $rect.Y, $d, $d, 270, 90)
$path.AddArc(($rect.Right - $d), ($rect.Bottom - $d), $d, $d, 0, 90)
$path.AddArc($rect.X, ($rect.Bottom - $d), $d, $d, 90, 90)
$path.CloseFigure()

$c1 = [System.Drawing.Color]::FromArgb(255, 26, 30, 40)
$c2 = [System.Drawing.Color]::FromArgb(255, 11, 13, 18)
$gradRect = New-Object System.Drawing.Rectangle($rect.X, $rect.Y, $rect.Width, ($rect.Height + 1))
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($gradRect, $c1, $c2, 90)
$g.FillPath($brush, $path)
$brush.Dispose()

# акцентная кромка
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(80, 91, 140, 255), 3)
$g.DrawPath($pen, $path)
$pen.Dispose()

# молния
$accent1 = [System.Drawing.Color]::FromArgb(255, 48, 227, 180)
$accent2 = [System.Drawing.Color]::FromArgb(255, 91, 140, 255)
$boltRect = New-Object System.Drawing.RectangleF(64, 44, 128, 168)
$gb = New-Object System.Drawing.Drawing2D.LinearGradientBrush($boltRect, $accent1, $accent2, 60)
$pts = @(
    (New-Object System.Drawing.PointF(150, 46)),
    (New-Object System.Drawing.PointF(92, 140)),
    (New-Object System.Drawing.PointF(130, 140)),
    (New-Object System.Drawing.PointF(112, 210)),
    (New-Object System.Drawing.PointF(176, 108)),
    (New-Object System.Drawing.PointF(136, 108))
)
$g.FillPolygon($gb, $pts)
$gb.Dispose()

$g.Dispose()

# PNG -> ICO
$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$png = $ms.ToArray()
$ms.Dispose()
$bmp.Dispose()

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)        # reserved
$bw.Write([UInt16]1)        # type = icon
$bw.Write([UInt16]1)        # count
$bw.Write([Byte]0)          # width 256
$bw.Write([Byte]0)          # height 256
$bw.Write([Byte]0)          # colors
$bw.Write([Byte]0)          # reserved
$bw.Write([UInt16]1)        # planes
$bw.Write([UInt16]32)       # bpp
$bw.Write([UInt32]$png.Length)
$bw.Write([UInt32]22)       # offset
$bw.Write($png)
$bw.Flush(); $bw.Close(); $fs.Close()

Write-Host "иконка: $icoPath"
