#!/bin/bash
# Denge matrisi: esit bedelli siniflar (komutansiz, duz hucum), esit ordular, kademe, taktik. Kullanim: bash Araclar/savas_denge.sh [tekrar]
cd "$(dirname "${BASH_SOURCE[0]}")/.."; N=${1:-6}; export SN=560; A=(Hafif Agir Mizrak Okcu Suvari AtliOkcu); Y=()
o(){ local ad=$1; shift; bash Araclar/oyna.sh "d_$ad" "$@" > "Loglar/denge_$ad.txt" 2>&1; echo "$ad | $(grep -a 'TEST OZET' "Loglar/denge_$ad.txt" | sed 's/TEST OZET //')"; }
P=${P:-"01 02 03 04 05 12 13 14 15 23 24 25 34 35 45"}; for q in $P; do i=${q:0:1}; j=${q:1:1}; o "${A[$i]}_${A[$j]}" meydan -komutansiz 1 -sinif0 $i -sinif1 $j -butce ${B:-1800} -k0 ${K0:-0} -k1 ${K1:-0} -tekrar $N -sure 400 -tohum $((i*7+j)) & done
wait
