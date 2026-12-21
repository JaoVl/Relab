Add-Type -AssemblyName System.Drawing
$b=New-Object Drawing.Bitmap 38,38; $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'
$w=New-Object Drawing.Pen ([Drawing.Color]::White),2.6; $w.LineJoin='Round'; $w.StartCap='Round'; $w.EndCap='Round'
$pt={param($x,$y) New-Object Drawing.PointF $x,$y}
$fl=[Drawing.PointF[]]@((&$pt 10 6),(&$pt 10 15),(&$pt 3.5 29),(&$pt 5.5 32),(&$pt 21.5 32),(&$pt 23.5 29),(&$pt 17 15),(&$pt 17 6))
$g.DrawLines($w,$fl); $g.DrawLine($w,7.5,6,19.5,6)
$liq=[Drawing.PointF[]]@((&$pt 8.6 22),(&$pt 18.4 22),(&$pt 21.3 29),(&$pt 20.5 30),(&$pt 6.5 30),(&$pt 5.7 29))
$g.FillPolygon((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(255,120,220,120))),$liq)
$wb=[Drawing.Brushes]::White
foreach($x in 22,29){ $g.FillPolygon($wb,[Drawing.PointF[]]@((&$pt $x 8),(&$pt ($x+7) 13.5),(&$pt $x 19))) }
$b.Save("$PSScriptRoot\GameData\LabRelay\Icons\icon.png"); $g.Dispose(); $b.Dispose()
