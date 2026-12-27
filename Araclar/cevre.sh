#!/bin/bash
# Yalniz cevre testi (Kod/Harita/CevreTest.cs). Kullanim: cevre.sh <oyun koku> <gunluk adi> <sahneler> [bayraklar]   W,H: cozunurluk
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"
case " $* " in *" -olc "*) al grafik 1 ;; *) al grafik 2 ;; esac     # olcum tek basina kosulur
cd "$(dirname "${BASH_SOURCE[0]}")/.."
K="$1"; L="$(pwd -W)/Loglar/cevre_$2.log"; S="$3"; shift 3
timeout ${SN:-300} "$K/Build/Windows/DemirSancak.exe" -screen-fullscreen 0 -popupwindow -screen-width ${W:-3840} -screen-height ${H:-2160} -logFile "$L" -cevretest "$S" "$@" > /dev/null
echo "cikis $?"
grep -aE "^TEST|Shader error|Exception" "$L" | sort -u | head -${SATIR:-60}
