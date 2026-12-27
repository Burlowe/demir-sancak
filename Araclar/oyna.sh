#!/bin/bash
# kullanim: oyna.sh <gunluk adi> <test adi> [ek bayraklar]   GFX=1: pencereli/grafikli
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"; if [ "$GFX" = "1" ]; then al grafik 1; else al oyun 6; fi; bellek 2000
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; L="$K/Loglar/oyun_$1.log"; T=$2; shift 2; G="-batchmode -nographics"; [ "$GFX" = "1" ] && G="-screen-fullscreen 0 -screen-width ${W:-1600} -screen-height ${H:-900}"; mkdir -p "$K/Loglar"
timeout ${SN:-150} "${OYUN:-$K/Build/Windows}/DemirSancak.exe" $G -logFile "$L" -ototest $T "$@" > /dev/null; r=$?; grep -aE "^TEST" "$L"; grep -aE "Exception|NullRef" "$L" | sort | uniq -c | head -5; echo "cikis $r"
