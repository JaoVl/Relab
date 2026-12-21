param([string]$Ksp='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program',[switch]$Test)
$m="$Ksp\KSP_x64_Data\Managed"; $h=$PSScriptRoot
$refs=Get-ChildItem $m -Filter *.dll | Where-Object { $_.Name -match '^(Assembly-CSharp|Assembly-CSharp-firstpass|UnityEngine.*|mscorlib|System|System\.Core|netstandard)\.dll$' } | ForEach-Object { "/r:$($_.FullName)" }
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /warn:3 "/out:$h\GameData\LabRelay\Plugins\LabRelay.dll" $refs "$h\src\*.cs"
if($Test){ & $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ "/out:$h\test\LabRelayTest.dll" $refs "/r:$h\GameData\LabRelay\Plugins\LabRelay.dll" "$h\test\*.cs" }
