P="/c/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program - ReStockPBR"
rm -rf "$P/saves/LabWarpTeste" "$P/LabWarpTeste" shots/*
mkdir -p "$P/GameData/LabWarpTest"; cp -r GameData/LabWarp "$P/GameData/" && cp test/LabWarpTest.dll test/LabWarpTest.cfg "$P/GameData/LabWarpTest/"
powershell -NoProfile -ExecutionPolicy Bypass -File test/run.ps1 > test/out.txt 2>&1
grep -E 'LWTEST\] |\[LabWarp\] ' "$P/KSP.log" | grep -v Applying | cut -c1-320; cp "$P/LabWarpTeste/"*.png shots/; ls shots; head -1 test/out.txt; grep "^.EXC" "$P/KSP.log" | cut -c1-200
