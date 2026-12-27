#!/bin/bash
# butun otomatik testler (paralel). GORSEL=1: ekran goruntusu de alir
cd "$(dirname "${BASH_SOURCE[0]}")/.."; D="$(pwd -W)/Loglar/resim"; mkdir -p Loglar/resim; export SN=${SN:-95}
o(){ bash Araclar/oyna.sh "$@" > Loglar/test_$1.txt 2>&1; }
o birim birim -asker 30 & o ova meydan -asker 50 -sure 500 -tohum ${T:-1} & o ova2 meydan -asker 50 -sure 500 -k0 1 -k1 0 -tohum $((${T:-1}+1)) & o gecit gecit -asker 50 -sure 500 -tohum $((${T:-1}+2)) & o yuz meydan -asker 100 -sure 500 -tohum $((${T:-1}+3)) & o kus kusatma -asker 60 -sure 640 & o kss kusatma_savun -asker 60 -sure 640 & o due duello -sure 150 & o duy duello -sure 150 -binek yok &
if [ "$GORSEL" = "1" ]; then rm -f Loglar/resim/*.png; (GFX=1 o girdi girdi -asker 40 -kare $D) & (GFX=1 o gova meydan -asker 60 -sure 75 -kare $D -kareara 8 -kamera ${KAM:-orta} -tohum 5) & fi
wait; grep -hE "KALDI|BIRIM|GIRDI|HATA" Loglar/test_birim.txt Loglar/test_girdi.txt 2>/dev/null | cut -c1-220
for a in ova ova2 gecit yuz kus kss due duy gova; do echo "== $a"; grep -aE "SONUC|kare:|TEST HATA|TEST t=[0-9]*0 " Loglar/test_$a.txt 2>/dev/null | awk 'NR%3==0 || /SONUC|kare|HATA/' | cut -c1-225; done
