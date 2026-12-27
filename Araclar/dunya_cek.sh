#!/bin/bash
# kullanim: dunya_cek.sh <cikti klasoru|-> <gunluk adi> [ek bayraklar]   sefer haritasi goruntuleri / olcumu (DunyaTest). W,H: cozunurluk
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"; al grafik 1; bellek 2000
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; C="$1"; N="$2"; shift 2; L="$K/Loglar/dunya_$N.log"; mkdir -p "$K/Loglar"; [ "$C" = "-" ] && KR="" || { mkdir -p "$C"; KR="-kare $C"; }
timeout ${SN:-420} "${OYUN:-$K/Build/Windows}/DemirSancak.exe" -screen-fullscreen 0 -popupwindow -screen-width ${W:-3840} -screen-height ${H:-2160} -logFile "$L" -dunyatest ${GERCEK:+gercek} $KR "$@" > /dev/null; r=$?
grep -aE "^TEST|^DUNYA" "$L" | grep -v "TEST kare" | head -${SATIR:-90}; grep -aE "Exception|NullRef|Shader error|not supported" "$L" | sort | uniq -c | head -8; echo "cikis $r"
