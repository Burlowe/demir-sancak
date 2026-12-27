#!/bin/bash
# Savas gorevinin butun otomatik testleri (paralel, grafiksiz). Kullanim: bash Araclar/savas_testler.sh [hizli|tam]
# hizli: mekanik, birim, girdi, birer savas. tam: sefer koprusu, denge matrisi, uzun kosular da.
cd "$(dirname "${BASH_SOURCE[0]}")/.."; mkdir -p Loglar; export SN=${SN:-420}; T=${T:-1}
o(){ bash Araclar/oyna.sh "$@" > "Loglar/test_$1.txt" 2>&1; }
o birim birim -asker 30 &
o mekanik mekanik -asker 30 -tohum 2 &
o girdi girdi -asker 40 -tohum 3 &
o girdikus kusatma_girdi -asker 30 -tohum 3 &
o girdikar kartopu_girdi -asker 12 -tohum 3 &
o ova meydan -asker 50 -sure 700 -tohum $T &
o ova2 meydan -asker 50 -sure 700 -k0 1 -k1 2 -tohum $((T+1)) &
o gecit gecit -asker 50 -sure 700 -tohum $((T+2)) &
o yuz meydan -asker 100 -sure 700 -tohum $((T+3)) &
o kus kusatma -asker 60 -sure 640 -tohum $T &
o kss kusatma_savun -asker 60 -sure 640 -tohum $T &
o due duello -sure 200 -tohum $T &
o duy duello -sure 200 -binek yok -tohum $T &
o kar kartopu -asker 20 -sure 200 -tohum $T &
wait
grep -hE "KALDI|TEST (BIRIM|MEKANIK|GIRDI|SEFER) |HATA|Exception" Loglar/test_{birim,mekanik,girdi,girdikus,girdikar}.txt | cut -c1-260
for a in ova ova2 gecit yuz kus kss due duy kar; do echo "== $a"; grep -aE "SONUC|TOPLAM betik|sikisan toplam|TEST dusen|TEST HATA|Exception|bellek ayirma" Loglar/test_$a.txt | cut -c1-240; done
