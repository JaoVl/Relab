P="/c/Program Files (x86)/Steam/steamapps/common/Kerbal Space Program - ReStockPBR"
mkdir -p shots; rm -rf "$P/saves/RelabTeste" "$P/RelabTeste" shots/*
mkdir -p "$P/GameData/RelabTest"; cp -r GameData/Relab "$P/GameData/" && cp test/RelabTest.dll test/RelabTest.cfg "$P/GameData/RelabTest/"
# "en" = textos do Relab em ingles, mesmo com o jogo em outra lingua
[ "$1" = en ] && for l in pt-br; do sed "s/^\([[:space:]]*\)en-us/\1$l/" GameData/Relab/Localization/en-us.cfg > "$P/GameData/Relab/Localization/$l.cfg"; done
powershell -NoProfile -ExecutionPolicy Bypass -File test/run.ps1 > test/out.txt 2>&1
grep -E 'LWTEST\] |\[Relab\] ' "$P/KSP.log" | grep -v Applying | cut -c1-1600; cp "$P/RelabTeste/"*.png shots/; ls shots; head -1 test/out.txt; grep "^.EXC" "$P/KSP.log" | cut -c1-200
