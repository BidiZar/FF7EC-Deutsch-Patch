# Erzeugt die Retro-Bilder fuer den Installer (eigene Grafik, keine Spielgrafik).
#   installer\wizard.bmp (164x314)  installer\wizard_small.bmp (55x58)  + 2x-Varianten
Add-Type -AssemblyName System.Drawing
$dir = Join-Path (Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)) 'installer'

function Draw-Orb($g, [float]$cx, [float]$cy, [float]$r) {
  # Leuchten
  for ($i = 6; $i -ge 1; $i--) {
    $a = [int](18 + (6 - $i) * 6); $rr = $r + $i * ($r / 5)
    $b = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb($a, 60, 255, 140)); $g.FillEllipse($b, $cx - $rr, $cy - $rr, 2 * $rr, 2 * $rr); $b.Dispose()
  }
  $rect = New-Object Drawing.RectangleF ($cx - $r), ($cy - $r), (2 * $r), (2 * $r)
  $path = New-Object Drawing.Drawing2D.GraphicsPath; $path.AddEllipse($rect)
  $pb = New-Object Drawing.Drawing2D.PathGradientBrush $path
  $pb.CenterPoint = New-Object Drawing.PointF ($cx - $r * 0.35), ($cy - $r * 0.35)
  $pb.CenterColor = [Drawing.Color]::FromArgb(255, 210, 255, 220)
  $pb.SurroundColors = @([Drawing.Color]::FromArgb(255, 0, 90, 40))
  $g.FillEllipse($pb, $rect)
  $hl = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(200, 255, 255, 255))
  $g.FillEllipse($hl, $cx - $r * 0.55, $cy - $r * 0.6, $r * 0.45, $r * 0.3)
  $pen = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(255, 0, 40, 20)), ([Math]::Max(1, $r / 14)); $g.DrawEllipse($pen, $rect)
}

function New-Wizard([int]$s) {
  $w = 164 * $s; $h = 314 * $s
  $bmp = New-Object Drawing.Bitmap $w, $h, ([Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $g = [Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
  $bg = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 0, $h), ([Drawing.Color]::FromArgb(0, 0, 128)), ([Drawing.Color]::FromArgb(0, 0, 0))
  $g.FillRectangle($bg, 0, 0, $w, $h)
  # Sterne
  $rnd = New-Object Random 7
  for ($i = 0; $i -lt 70; $i++) { $c = $rnd.Next(120, 256); $b = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb($c, $c, 255)); $sz = $s * ($rnd.Next(1, 3)); $g.FillRectangle($b, $rnd.Next(0, $w), $rnd.Next(0, $h), $sz, $sz); $b.Dispose() }
  # Raster-Linien unten (Retro-Horizont)
  $pen = New-Object Drawing.Pen ([Drawing.Color]::FromArgb(110, 0, 255, 255)), $s
  $hz = [int]($h * 0.78)
  for ($y = 0; $y -lt 8; $y++) { $yy = $hz + [int]([Math]::Pow($y, 1.6) * 3 * $s); if ($yy -lt $h) { $g.DrawLine($pen, 0, $yy, $w, $yy) } }
  for ($x = -8; $x -le 8; $x++) { $g.DrawLine($pen, [int]($w / 2 + $x * 6 * $s), $hz, [int]($w / 2 + $x * 40 * $s), $h) }
  Draw-Orb $g ($w / 2) ($h * 0.36) (30 * $s)
  $f1 = New-Object Drawing.Font 'Arial Black', (13 * $s), ([Drawing.FontStyle]::Bold), ([Drawing.GraphicsUnit]::Pixel)
  $f2 = New-Object Drawing.Font 'Arial', (11 * $s), ([Drawing.FontStyle]::Bold), ([Drawing.GraphicsUnit]::Pixel)
  $f3 = New-Object Drawing.Font 'Arial', (9 * $s), ([Drawing.FontStyle]::Regular), ([Drawing.GraphicsUnit]::Pixel)
  $sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'
  $shadow = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(0, 0, 0)); $white = [Drawing.Brushes]::White
  $yel = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255, 230, 90))
  $t = [float]($h * 0.07)
  foreach ($ln in @(@('EVER CRISIS', $f1, $white, 0), @('DEUTSCH', $f1, $yel, 20), @('PATCH', $f2, $white, 42))) {
    $r = New-Object Drawing.RectangleF 0, ($t + $ln[3] * $s), $w, (30 * $s)
    $r2 = New-Object Drawing.RectangleF $s, ($t + $ln[3] * $s + $s), $w, (30 * $s)
    $g.DrawString($ln[0], $ln[1], $shadow, $r2, $sf); $g.DrawString($ln[0], $ln[1], $ln[2], $r, $sf)
  }
  $g.DrawString(('Fan-' + [char]0xDC + 'bersetzung'), $f3, $white, (New-Object Drawing.RectangleF 0, ($h * 0.52), $w, (20 * $s)), $sf)
  $g.Dispose(); $bmp
}

function New-Small([int]$s) {
  $w = 55 * $s; $h = 58 * $s
  $bmp = New-Object Drawing.Bitmap $w, $h, ([Drawing.Imaging.PixelFormat]::Format24bppRgb)
  $g = [Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'
  $g.Clear([Drawing.Color]::White)
  Draw-Orb $g ($w / 2) ($h / 2) (17 * $s)
  $g.Dispose(); $bmp
}

foreach ($s in 1, 2) {
  $sfx = if ($s -eq 1) { '' } else { '_2x' }
  (New-Wizard $s).Save((Join-Path $dir "wizard$sfx.bmp"), [Drawing.Imaging.ImageFormat]::Bmp)
  (New-Small $s).Save((Join-Path $dir "wizard_small$sfx.bmp"), [Drawing.Imaging.ImageFormat]::Bmp)
}
'Bilder erstellt.'
