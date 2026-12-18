# Draws the MSIX / Microsoft Store logos (same artwork as TrackpadPlus.ico) into store\Assets.
param([string]$OutDir = "$PSScriptRoot\..\store\Assets")
$OutDir = [IO.Path]::GetFullPath($OutDir)
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force $OutDir | Out-Null

function Draw-Pad($g, [double]$size, [double]$ox, [double]$oy) {
    $k = $size / 16.0
    $x = $ox + 0.5 * $k; $y = $oy + 2 * $k; $w = 15 * $k; $h = 11.5 * $k; $d = 3.5 * $k
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($x, $y, $d, $d, 180, 90); $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0xE5, 0xE7, 0xEB))), $path)
    $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0x6B, 0x72, 0x80)), ([Math]::Max(1, $k))), $path)
    $r = 1.3 * $k
    $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x3B, 0x82, 0xF6))
    foreach ($cx in 5.2, 8, 10.8) { $g.FillEllipse($blue, ($ox + $cx * $k - $r), ($oy + 7.2 * $k - $r), 2 * $r, 2 * $r) }
    $g.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x10, 0xB9, 0x81))), $x, $oy + 13.5 * $k, $w, 2.5 * $k)
}

# name, width, height, fraction of the shorter side the artwork fills
function Save-Logo([string]$name, [int]$w, [int]$h, [double]$fill) {
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $s = [Math]::Min($w, $h) * $fill
    Draw-Pad $g $s (($w - $s) / 2) (($h - $s) / 2)
    $g.Dispose()
    # via a stream: GDI+ cannot write to paths longer than 260 characters
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    [IO.File]::WriteAllBytes("\\?\" + (Join-Path $OutDir $name), $ms.ToArray())
}

foreach ($scale in 100, 125, 150, 200, 400) {
    $f = $scale / 100.0
    Save-Logo "Square44x44Logo.scale-$scale.png" ([int](44 * $f)) ([int](44 * $f)) 1.0
    Save-Logo "Square150x150Logo.scale-$scale.png" ([int](150 * $f)) ([int](150 * $f)) 0.6
    Save-Logo "Wide310x150Logo.scale-$scale.png" ([int](310 * $f)) ([int](150 * $f)) 0.6
    Save-Logo "StoreLogo.scale-$scale.png" ([int](50 * $f)) ([int](50 * $f)) 1.0
}
foreach ($t in 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256) {
    Save-Logo "Square44x44Logo.targetsize-$t.png" $t $t 1.0
    Save-Logo "Square44x44Logo.targetsize-${t}_altform-unplated.png" $t $t 1.0
    Save-Logo "Square44x44Logo.targetsize-${t}_altform-lightunplated.png" $t $t 1.0
}
Write-Host "store assets in $OutDir"
