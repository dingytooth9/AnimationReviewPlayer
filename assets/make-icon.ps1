# Draws assets/icon.ico (play triangle with a drawn stroke). Only needed when changing the icon.
Add-Type -AssemblyName System.Drawing
$sizes = 256, 64, 48, 32, 16
$images = foreach ($s in $sizes) {
  $b = New-Object Drawing.Bitmap $s, $s; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $k = $s / 64.0; $g.ScaleTransform($k, $k)
  $p = New-Object Drawing.Drawing2D.GraphicsPath; $r = 28
  $p.AddArc(0, 0, $r, $r, 180, 90); $p.AddArc(64 - $r, 0, $r, $r, 270, 90); $p.AddArc(64 - $r, 64 - $r, $r, $r, 0, 90); $p.AddArc(0, 64 - $r, $r, $r, 90, 90); $p.CloseFigure()
  $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#1f2122'))), $p)
  $g.FillPolygon((New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#ffb43b'))), [Drawing.PointF[]]@((New-Object Drawing.PointF 20, 14), (New-Object Drawing.PointF 50, 32), (New-Object Drawing.PointF 20, 50)))
  $pen = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#5cc8ff')), 5; $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
  $g.DrawBezier($pen, 11, 53, 24, 42, 36, 58, 53, 46); $g.Dispose()
  $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); , $m.ToArray()
}
$o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) { $d = $sizes[$i] % 256; $w.Write([byte]$d); $w.Write([byte]$d); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$at); $at += $images[$i].Length }
foreach ($d in $images) { $w.Write($d) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'icon.ico'), $o.ToArray())
