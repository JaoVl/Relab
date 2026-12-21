P="/c/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program - ReStockPBR"
rm -rf "$P/saves/LabRelayTeste" "$P/LabRelayTeste" shots/*
mkdir -p "$P/GameData/LabRelayTest"; cp -r GameData/LabRelay "$P/GameData/" && cp test/LabRelayTest.dll test/LabRelayTest.cfg "$P/GameData/LabRelayTest/"
powershell -NoProfile -ExecutionPolicy Bypass -File test/run.ps1 > test/out.txt 2>&1
grep -E 'LWTEST\] |\[LabRelay\] ' "$P/KSP.log" | grep -v Applying | cut -c1-320; cp "$P/LabRelayTeste/"*.png shots/; ls shots; head -1 test/out.txt; grep "^.EXC" "$P/KSP.log" | cut -c1-200
