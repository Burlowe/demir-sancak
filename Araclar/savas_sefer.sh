#!/bin/bash
# Sefer koprusu testleri (paralel, grafiksiz): her savas turu, takviye, cekilme, oyuncunun dusup devralmasi, karisik kultur, hava.
cd "$(dirname "${BASH_SOURCE[0]}")/.."; export SN=${SN:-560}; T=${T:-1}
o(){ local ad=$1; shift; bash Araclar/oyna.sh "sf_$ad" "$@" > "Loglar/sefer_$ad.txt" 2>&1; }
o meydan sefer_meydan -asker 50 -sure 900 -tohum $T &
o orman sefer_orman -asker 50 -sure 900 -hava 3 -saat 21 -tohum $((T+1)) &
o karisik sefer_karisik -asker 60 -sure 900 -hava 4 -tohum $((T+2)) &
o takviye sefer_meydan -asker 160 -azami 60 -sure 900 -tohum $((T+3)) &
o kale sefer_kale -asker 60 -sure 640 -tohum $((T+4)) &
o kalesavun sefer_kalesavun -asker 60 -sure 640 -tohum $((T+5)) &
o kaletakviye sefer_kale -asker 150 -azami 70 -sure 640 -tohum $((T+6)) &
o kamp sefer_kamp -asker 30 -sure 900 -tohum $((T+7)) &
o koy sefer_koy -asker 30 -sure 900 -tohum $((T+8)) &
o tur0 sefer_turnuva -tur 1 -rakipno 1 -sure 200 -tohum $((T+9)) &
o tur1 sefer_turnuva -tur 2 -rakipno 5 -sure 200 -tohum $((T+10)) &
o tur2 sefer_turnuva -tur 3 -rakipno 9 -sure 200 -tohum $((T+11)) &
o cekil sefer_meydan -asker 50 -cekil 95 -sure 900 -tohum $((T+12)) &
o dusus sefer_meydan -asker 50 -dusur 40 -devral 1 -sure 900 -tohum $((T+13)) &
o az sefer_kamp -asker 12 -sure 900 -tohum $((T+14)) &
wait
for a in meydan orman karisik takviye kale kalesavun kaletakviye kamp koy tur0 tur1 tur2 cekil dusus az; do echo "== $a: $(grep -a 'TEST SONUC' Loglar/sefer_$a.txt | cut -c12-150) | $(grep -a 'TEST SEFER' Loglar/sefer_$a.txt)"; grep -aE "KALDI|TEST HATA|Exception" Loglar/sefer_$a.txt | cut -c1-300; [ "$AYRINTI" = 1 ] && grep -a GECTI Loglar/sefer_$a.txt | cut -c1-200; done
