$d='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program - ReStockPBR'; $s=Get-Date
if(Get-Process KSP_x64 -ErrorAction SilentlyContinue){'KSP ja aberto';exit 1}
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class Janela {
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow(); [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h,int n);
 [DllImport("user32.dll")] static extern void keybd_event(byte k,byte s,uint f,UIntPtr e); [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint f);
 public static bool Frente(IntPtr h){ if(GetForegroundWindow()==h) return true; keybd_event(0x12,0,0,UIntPtr.Zero); ShowWindow(h,5); SetForegroundWindow(h); keybd_event(0x12,0,2,UIntPtr.Zero); return GetForegroundWindow()==h; } }
"@
[void][Janela]::SetThreadExecutionState([uint32]2147483651) # tela acesa so enquanto o teste roda
$p=Start-Process "$d\KSP_x64.exe" -WorkingDirectory $d -ArgumentList '-popupwindow','-screen-fullscreen','0','-screen-width','1920','-screen-height','1080' -PassThru
$menu=$false; $frente=$null
while(!$p.HasExited -and ((Get-Date)-$s).TotalSeconds -lt 1250){ Start-Sleep 2; $p.Refresh()
 if(!$menu -and $p.MainWindowHandle -ne 0){ $frente=[Janela]::Frente($p.MainWindowHandle) }
 $l=Get-Item "$d\KSP.log" -ErrorAction SilentlyContinue
 if($l -and $l.LastWriteTime -gt $s){ if(!$menu -and $frente -and (Select-String -LiteralPath $l.FullName -Pattern 'LWTEST\]' -Quiet)){ $menu=$true }; if(Select-String -LiteralPath $l.FullName -Pattern 'LWTEST\] FIM\s*$' -Quiet){ Start-Sleep 5; break } } }
if(!$p.HasExited){ Stop-Process -Id $p.Id -Force }
"total $([int]((Get-Date)-$s).TotalSeconds)s em primeiro plano: $frente"
