# Draws assets/icon.ico and assets/icon.png: an orange play button with red, green and blue animation curves (X, Y, Z).
# Only needed when changing the icon. Every size Windows asks for at 100% to 250% display scaling is drawn on its own, so none is stretched.
Add-Type -AssemblyName System.Drawing
function Get-Color($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }
function New-IconImage([int]$s) {
  $over = [Math]::Max(1, [Math]::Min(8, [Math]::Floor(2048 / $s))); $big = $s * $over
  $b = New-Object Drawing.Bitmap $big, $big; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.ScaleTransform($big / 64.0, $big / 64.0)
  $small = $s -le 24; $mid = $s -le 48
  $tile = New-Object Drawing.Drawing2D.GraphicsPath; $r = 28
  $tile.AddArc(0, 0, $r, $r, 180, 90); $tile.AddArc(64 - $r, 0, $r, $r, 270, 90); $tile.AddArc(64 - $r, 64 - $r, $r, $r, 0, 90); $tile.AddArc(0, 64 - $r, $r, $r, 90, 90); $tile.CloseFigure()
  $g.FillPath((New-Object Drawing.SolidBrush (Get-Color '#1f2122')), $tile)
  if (-not $mid) { $grid = New-Object Drawing.Pen (Get-Color '#34383a'), 0.6; foreach ($i in 16, 32, 48) { $g.DrawLine($grid, $i, 0, $i, 64); $g.DrawLine($grid, 0, $i, 64, $i) } }
  $play = [Drawing.PointF[]]@((New-Object Drawing.PointF 21.5, 9), (New-Object Drawing.PointF 48.5, 23), (New-Object Drawing.PointF 21.5, 37))
  $orange = Get-Color '#d97757'; $edge = New-Object Drawing.Pen $orange, 6; $edge.LineJoin = 'Round'
  $g.FillPolygon((New-Object Drawing.SolidBrush $orange), $play); $g.DrawPolygon($edge, $play)
  # Each curve: start, two handles, end
  $curves = @(@('#2f8dff', 8, 44, 34, 42, 30, 59, 56, 57.5), @('#2fd157', 8, 51, 22, 38, 42, 64, 56, 51), @('#ff3b30', 8, 57.5, 34, 59, 30, 42, 56, 44))
  $w = if ($small) { 3.2 } elseif ($mid) { 2.5 } else { 2 }; $gap = if ($small) { 0 } elseif ($mid) { 0.5 } else { 0.9 }
  foreach ($c in $curves) {
    $under = New-Object Drawing.Pen (Get-Color '#1f2122'), ($w + $gap); $line = New-Object Drawing.Pen (Get-Color $c[0]), $w
    foreach ($p in $under, $line) { $p.StartCap = 'Round'; $p.EndCap = 'Round'; $g.DrawBezier($p, $c[1], $c[2], $c[3], $c[4], $c[5], $c[6], $c[7], $c[8]) }
    if (-not $mid) { foreach ($k in 1, 7) { $g.FillEllipse((New-Object Drawing.SolidBrush (Get-Color $c[0])), $c[$k] - 2.1, $c[$k + 1] - 2.1, 4.2, 4.2) } }
  }
  $g.Dispose()
  $o = New-Object Drawing.Bitmap $s, $s; $g = [Drawing.Graphics]::FromImage($o); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingMode = 'SourceCopy'
  $a = New-Object Drawing.Imaging.ImageAttributes; $a.SetWrapMode('TileFlipXY')
  $g.DrawImage($b, (New-Object Drawing.Rectangle 0, 0, $s, $s), 0, 0, $big, $big, 'Pixel', $a); $g.Dispose(); $b.Dispose()
  $m = New-Object IO.MemoryStream; $o.Save($m, [Drawing.Imaging.ImageFormat]::Png); $o.Dispose(); , $m.ToArray()
}
$sizes = 256, 128, 96, 80, 72, 64, 60, 48, 40, 36, 32, 30, 24, 20, 16
$images = foreach ($s in $sizes) { , (New-IconImage $s) }
$o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) { $d = $sizes[$i] % 256; $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$at); $at += $images[$i].Length }
foreach ($d in $images) { $w.Write([byte[]]$d) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'icon.ico'), $o.ToArray())
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'icon.png'), [byte[]](New-IconImage 1024))
