P="/c/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program - ReStockPBR"
rm -rf "$P/saves/RelabTeste" "$P/RelabTeste" shots/*
mkdir -p "$P/GameData/RelabTest"; cp -r GameData/Relab "$P/GameData/" && cp test/RelabTest.dll test/RelabTest.cfg "$P/GameData/RelabTest/"
powershell -NoProfile -ExecutionPolicy Bypass -File test/run.ps1 > test/out.txt 2>&1
grep -E 'LWTEST\] |\[Relab\] ' "$P/KSP.log" | grep -v Applying | cut -c1-320; cp "$P/RelabTeste/"*.png shots/; ls shots; head -1 test/out.txt; grep "^.EXC" "$P/KSP.log" | cut -c1-200
