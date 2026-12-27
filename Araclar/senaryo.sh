#!/bin/bash
# 16 adimlik sefer senaryosu gercek surumde, sanal fare ve klavyeyle.  kullanim: senaryo.sh <1|2> <gunluk adi> [ek bayraklar]   KAFA=1: goruntusuz
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"; if [ "$KAFA" = "1" ]; then al oyun 6; else al grafik 1; fi; bellek 2500
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; B=$1; N=$2; shift 2; L="$K/Loglar/senaryo_$N.log"; R="$K/Loglar/resim/senaryo_$N"; mkdir -p "$R"
G="-screen-fullscreen 0 -popupwindow -screen-width ${W:-1920} -screen-height ${H:-1080}"; KR="-kare $R"; [ "$KAFA" = "1" ] && G="-batchmode -nographics" && KR=""
timeout ${SN:-900} "${OYUN:-$K/Build/Windows}/DemirSancak.exe" $G -logFile "$L" -senaryo $B $KR "$@" > /dev/null; r=$?
grep -aE "^TEST" "$L" | cut -c1-240 | tail -${SATIR:-80}; grep -aE "Exception|NullRef" "$L" | sort | uniq -c | head -8; echo "cikis $r"
