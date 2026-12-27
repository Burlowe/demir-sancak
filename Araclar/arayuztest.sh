#!/bin/bash
# kullanim: arayuztest.sh <gunluk adi> <hepsi | ad,ad*,...> [bayraklar]   -> gercek derlemede arayuz testi; kareler Loglar/arayuz/<gunluk adi>/<boy>/<ekran>.png
# OYUN=<klasor>: baska bir derleme kopyasi (varsayilan Build/Windows). BASSIZ=1: goruntusuz (yalniz yerlesim denetimi ve dugme taramasi; grafik sirasini beklemez)
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"; if [ "$BASSIZ" = "1" ]; then al oyun 6; else al grafik 1; fi; bellek 2500
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; L="$K/Loglar/arayuz_$1.log"; C="$K/Loglar/arayuz/$1"; N=$2; shift 2; mkdir -p "$K/Loglar"
if [ "$BASSIZ" = "1" ]; then G="-batchmode -nographics"; KR=""; else G="-screen-fullscreen 0 -popupwindow"; mkdir -p "$C"; KR="-kare $C"; fi
timeout ${SN:-900} "${OYUN:-$K/Build/Windows}/DemirSancak.exe" $G -screen-width 1920 -screen-height 1080 -logFile "$L" -arayuztest "$N" $KR "$@" > /dev/null; r=$?
grep -aE "^TEST (KALDI|HATA|UYARI|TIKLA|KAPSAM|ARAYUZ|OLCUM|NOT|KOMUT|GERCEK|SORUN.*(tepkisiz|ulasilamiyor|onay|motora|acilirken))" "$L" | sort | uniq | head -${SATIR:-120}; echo "cikis $r"
