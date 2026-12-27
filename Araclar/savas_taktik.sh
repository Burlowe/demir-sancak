#!/bin/bash
# Taktik, simetri, kademe ve doktrin olcumleri. Kullanim: bash Araclar/savas_taktik.sh [tekrar]
cd "$(dirname "${BASH_SOURCE[0]}")/.."; N=${1:-8}; export SN=580
o(){ local ad=$1; shift; bash Araclar/oyna.sh "t_$ad" "$@" > "Loglar/taktik_$ad.txt" 2>&1; echo "$ad | $(grep -a 'TEST OZET' "Loglar/taktik_$ad.txt" | sed 's/TEST OZET //')"; }
Y=${Y:-"esit esitb taktik kanat kademe kademe2 d0 d1 d2 d3 d4 d5 d6"}
for y in $Y; do case $y in
  esit) o esit_Aldermark meydan -asker 50 -k0 0 -k1 0 -onderyok 1 -duz0 1 -duz1 1 -tekrar $((N*2)) -sure 600 -tohum 11 & ;;
  esitb) o esit_kulturler meydan -asker 50 -k0 0 -k1 1 -onderyok 1 -tekrar $((N*2)) -sure 600 -tohum 12 & ;;
  taktik) o taktik_1e_1_4 meydan -asker 50 -k0 0 -k1 0 -onderyok 1 -duz1 1 -oran1 1.4 -tekrar $((N*2)) -sure 600 -tohum 13 & ;;
  kanat) o yandan_esit meydan -k0 0 -k1 0 -sinif0 1 -sinif1 1 -butce 2200 -komutansiz 1 -yandan 1 -dur1 1 -tekrar $N -sure 400 -tohum 14 & ;;
  kademe) o kademe4_kademe1 sefer_kademe -asker 40 -onderyok 1 -duz0 1 -duz1 1 -tekrar $N -sure 400 -tohum 15 & ;;
  kademe2) o kademe3_kademe2 sefer_kademe -asker 40 -bizde a_agir:3,a_karg:2 -onlarda a_piyade:3,a_mizrak:2 -onderyok 1 -duz0 1 -duz1 1 -tekrar $N -sure 400 -tohum 16 & ;;
  d*) d=${y:1}; k=$([ $d = 2 ] && echo 1 || ([ $d = 3 ] && echo 2 || echo 0)); o "doktrin$d" meydan -asker 60 -k0 0 -k1 $k -doktrin1 $d -tekrar $N -sure 600 -tohum $((20+d)) & ;;
esac; done; wait
