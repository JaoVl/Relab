$d='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program - ReStockPBR'; $s=Get-Date
if(Get-Process KSP_x64 -ErrorAction SilentlyContinue){'KSP ja aberto';exit 1}
$p=Start-Process "$d\KSP_x64.exe" -WorkingDirectory $d -ArgumentList '-popupwindow','-screen-fullscreen','0','-screen-width','1280','-screen-height','720' -PassThru
while(!$p.HasExited -and ((Get-Date)-$s).TotalSeconds -lt 1000){ Start-Sleep 3; $l=Get-Item "$d\KSP.log" -ErrorAction SilentlyContinue; if($l -and $l.LastWriteTime -gt $s -and (Select-String -LiteralPath $l.FullName -Pattern 'LWTEST\] FIM' -Quiet)){ Start-Sleep 5; break } }
if(!$p.HasExited){ Stop-Process -Id $p.Id -Force }
"total $([int]((Get-Date)-$s).TotalSeconds)s"
Select-String -LiteralPath "$d\KSP.log" -Pattern 'LWTEST|\[LabRelay\]|^\[EXC' | ForEach-Object { $_.Line.Substring(0,[math]::Min(420,$_.Line.Length)) } | Select-Object -Last 60
Get-ChildItem "$d\LabRelayTeste" -ErrorAction SilentlyContinue | ForEach-Object Name
