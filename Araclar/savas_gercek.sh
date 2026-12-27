#!/bin/bash
# Gercek sefer motoruyla kopru testleri ve OtoSavas karsilastirmasi. Kullanim: bash Araclar/savas_gercek.sh [tekrar]
cd "$(dirname "${BASH_SOURCE[0]}")/.."; N=${1:-6}; export SN=580
o(){ local ad=$1; shift; bash Araclar/oyna.sh "g_$ad" "$@" > "Loglar/gercek_$ad.txt" 2>&1; echo "== $ad: $(grep -a 'TEST SEFER' Loglar/gercek_$ad.txt)"; grep -aE "KARSILASTIRMA|KALDI|TEST HATA|Exception|TEST SONUC" "Loglar/gercek_$ad.txt" | cut -c1-330; }
o grup_esit gercek_grup -asker 30 -oran1 1 -tekrar $N -sure 900 -tohum 1 &
o grup_guclu gercek_grup -asker 30 -oran1 1.4 -tekrar $N -sure 900 -tohum 2 &
o grup_zayif gercek_grup -asker 12 -oran1 .7 -tekrar $N -sure 900 -tohum 3 &
o kamp gercek_kamp -asker 24 -tekrar $N -sure 900 -tohum 4 &
o kusatma gercek_kusatma -asker 70 -tekrar $N -sure 640 -k1 1 -tohum 5 &
o kusatma2 gercek_kusatma -asker 90 -asama 2 -tekrar $N -sure 640 -k1 2 -tohum 6 &
o turnuva gercek_turnuva -sure 200 -tohum 7 &
wait
