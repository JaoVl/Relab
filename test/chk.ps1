$k='C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program'; Add-Type -Path "$k\KSP_x64_Data\Managed\Mono.Cecil.dll"
Get-ChildItem "$k\GameData" -Recurse -Include ClickThroughBlocker.dll,ToolbarControl.dll,AutomaticLabHousekeeper.dll | % { $_.Name; [Mono.Cecil.AssemblyDefinition]::ReadAssembly($_.FullName).MainModule.Types | ? { $_.BaseType -and $_.BaseType.Name -match 'MonoBehaviour|GameParameters|CustomParam' } | % { "  $($_.FullName)" } }
$a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$k\KSP_x64_Data\Managed\Assembly-CSharp.dll").MainModule
$a.GetType('DialogGUIBase').Fields | % { "F $($_.FieldType.Name) $($_.Name)" }
($a.GetType('DialogGUISlider').Methods | ? Name -eq 'Create').Body.Instructions | ? { $_.OpCode.Name -match 'call|fld|str' } | % { "$($_.Operand)" }
