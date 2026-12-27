#!/bin/bash
# V1 (Before) ile ayni sabit kameralarda cevre kareleri. Kullanim: cevre_kare.sh <oyun koku> <cikti klasoru> [ordu gecit kale menu talim ...]
cd "$(dirname "${BASH_SOURCE[0]}")/.."; K="$1"; C="$2"; shift 2; mkdir -p "$C" "$C/../../Loglar" Loglar
c(){ bash Araclar/cek.sh "$K" "$@"; }
for t in "${@:-ordu gecit kale}"; do case $t in
  ordu) c "$C/4_ordu" meydan_saf -asker 100 -tohum 5 -hudsuz 1 -kam 3,4.6,-72,0,3,-84,10,4.3,-77,4,3.2,-85,17,4.3,-78,22,3.2,-88,45,16,-60,0,4,0 ;;
  gecit) c "$C/4_gecit" gecit_saf -asker 60 -tohum 5 -hudsuz 1 -kam 2,14,-26,10,4,34,8,9,-74,0,3,-100 ;;
  kale) c "$C/6_kale" kusatma_saf -asker 60 -tohum 5 -hudsuz 1 -kam 40,14,-70,0,5,10,2,22,-10,4,2,24,30,8,-24,10,6,0 ;;
  menu) c "$C/1_menu" menu ;;
  talim) c "$C/2_karakter" duello_saf -binek yok -hudsuz 1 -tohum 3 -kam 1.3,1.5,-4.4,0,1.05,-7,.55,1.72,-6.15,0,1.62,-7,1.6,1.5,4.2,0,1.05,7,.5,1.7,6.1,0,1.62,7,9,3.4,-4,0,1,1 ;;
  savas) SN=140 c "$C/5_savas" meydan -asker 100 -tohum 5 -sure 72 -kareara 11 -kamera orta ;;
esac; done
