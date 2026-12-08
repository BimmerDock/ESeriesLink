# Generates app.ico (and PNG previews) for ESeries Link, in the family look of E-Series Studio and ESeriesSwitch:
# orange "E" in the top-left half, the app's own colour (violet) and sign (radar waves) in the bottom-right half.
# Usage (Windows PowerShell, STA):  powershell -STA -File make-icon.ps1 -OutDir .\Assets
param([string]$OutDir)
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
$ErrorActionPreference = 'Stop'

function New-Brush($c1, $c2) {
    $b = New-Object System.Windows.Media.LinearGradientBrush
    $b.StartPoint = New-Object System.Windows.Point(0, 0)
    $b.EndPoint = New-Object System.Windows.Point(1, 1)
    $b.GradientStops.Add((New-Object System.Windows.Media.GradientStop([System.Windows.Media.ColorConverter]::ConvertFromString($c1), 0)))
    $b.GradientStops.Add((New-Object System.Windows.Media.GradientStop([System.Windows.Media.ColorConverter]::ConvertFromString($c2), 1)))
    $b.Freeze(); $b
}

function P($x, $y) { New-Object System.Windows.Point($x, $y) }

# A circular arc around (cx, cy) from angle a0 to a1 (degrees, clockwise, 0 = right)
function Add-Arc($dc, $cx, $cy, $r, $a0, $a1, $pen) {
    $rad0 = $a0 * [Math]::PI / 180; $rad1 = $a1 * [Math]::PI / 180
    $start = P ($cx + $r * [Math]::Cos($rad0)) ($cy + $r * [Math]::Sin($rad0))
    $end = P ($cx + $r * [Math]::Cos($rad1)) ($cy + $r * [Math]::Sin($rad1))
    $g = New-Object System.Windows.Media.StreamGeometry
    $ctx = $g.Open()
    $ctx.BeginFigure($start, $false, $false)
    $ctx.ArcTo($end, (New-Object System.Windows.Size($r, $r)), 0, $false, [System.Windows.Media.SweepDirection]::Clockwise, $true, $false)
    $ctx.Close()
    $dc.DrawGeometry($null, $pen, $g)
}

function Render([int]$size) {
    $dv = New-Object System.Windows.Media.DrawingVisual
    $dc = $dv.RenderOpen()
    $s = $size / 256.0
    $dc.PushTransform((New-Object System.Windows.Media.ScaleTransform($s, $s)))

    $small = $size -lt 48
    $margin = if ($small) { 4 } else { 10 }
    $side = 256 - 2 * $margin
    $rect = [System.Windows.Rect]::new($margin, $margin, $side, $side)
    $clip = New-Object System.Windows.Media.RectangleGeometry($rect, 52, 52)
    $dc.PushClip($clip)

    $orange = New-Brush '#FF8A3D' '#D9480F'
    $violet = New-Brush '#A78BFA' '#6D28D9'
    $white = [System.Windows.Media.Brushes]::White

    # Split along the diagonal: top-left orange (E-series), bottom-right violet (Link)
    $dc.DrawRectangle($violet, $null, $rect)
    $tri = New-Object System.Windows.Media.StreamGeometry
    $tc = $tri.Open()
    $tc.BeginFigure((P 0 0), $true, $true)
    $tc.LineTo((P 256 0), $true, $false)
    $tc.LineTo((P 0 256), $true, $false)
    $tc.Close()
    $dc.DrawGeometry($orange, $null, $tri)
    $dc.Pop()

    $typeface = New-Object System.Windows.Media.Typeface(
        (New-Object System.Windows.Media.FontFamily('Segoe UI')),
        [System.Windows.FontStyles]::Normal, [System.Windows.FontWeights]::Black, [System.Windows.FontStretches]::Normal)

    function Draw-Text($text, $em, $cx, $cy) {
        $ft = New-Object System.Windows.Media.FormattedText($text, [Globalization.CultureInfo]::InvariantCulture,
            [System.Windows.FlowDirection]::LeftToRight, $typeface, $em, $white, 1.0)
        $geo = $ft.BuildGeometry((P 0 0))
        $bb = $geo.Bounds
        $geo.Transform = New-Object System.Windows.Media.TranslateTransform(($cx - $bb.X - $bb.Width / 2), ($cy - $bb.Y - $bb.Height / 2))
        $dc.DrawGeometry($white, $null, $geo)
    }

    # Radar waves: a dot in the bottom-right corner area with arcs opening towards the top-left
    if ($small) {
        Draw-Text 'E' 150 88 88
        $cx = 214; $cy = 214
        $dc.DrawEllipse($white, $null, (P $cx $cy), 20, 20)
        $pen = New-Object System.Windows.Media.Pen($white, 22); $pen.StartLineCap = 'Round'; $pen.EndLineCap = 'Round'
        Add-Arc $dc $cx $cy 72 190 260 $pen
    }
    else {
        Draw-Text 'E' 100 68 66
        $cx = 196; $cy = 196
        $dc.DrawEllipse($white, $null, (P $cx $cy), 14, 14)
        $pen = New-Object System.Windows.Media.Pen($white, 13); $pen.StartLineCap = 'Round'; $pen.EndLineCap = 'Round'
        Add-Arc $dc $cx $cy 42 192 258 $pen
        Add-Arc $dc $cx $cy 72 192 258 $pen
        Add-Arc $dc $cx $cy 102 196 254 $pen
    }

    $dc.Pop()
    $dc.Close()
    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap($size, $size, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($dv)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $ms = New-Object System.IO.MemoryStream
    $enc.Save($ms)
    , $ms.ToArray()
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = @{}
foreach ($sz in $sizes) { $pngs[$sz] = Render $sz }
# Only the previews the app uses are kept as PNG files
foreach ($sz in 64, 256) { [IO.File]::WriteAllBytes((Join-Path $OutDir "icon_$sz.png"), $pngs[$sz]) }

# Build the ICO from PNG entries
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
foreach ($sz in $sizes) {
    $d = if ($sz -ge 256) { 0 } else { $sz }
    $bw.Write([byte]$d); $bw.Write([byte]$d); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$sz].Length); $bw.Write([UInt32]$offset)
    $offset += $pngs[$sz].Length
}
foreach ($sz in $sizes) { $bw.Write($pngs[$sz]) }
$bw.Flush()
[IO.File]::WriteAllBytes((Join-Path $OutDir 'app.ico'), $ms.ToArray())
"ok"
