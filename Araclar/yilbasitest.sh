#!/bin/bash
# kullanim: yilbasitest.sh <gunluk adi> <sahne|hepsi|harita|vitrin> [ek bayraklar]   -> Loglar/resim/yb_<gunluk adi>/*.png  (KAFA=1: goruntusuz, yalniz NavMesh denetimi)
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"; if [ "$KAFA" = "1" ]; then al oyun 6; else al grafik 1; fi; bellek 2000
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; L="$K/Loglar/yb_$1.log"; R="$K/Loglar/resim/yb_$1"; T=$2; shift 2; mkdir -p "$R"
G="-screen-fullscreen 0 -popupwindow -screen-width ${W:-1920} -screen-height ${H:-1080}"; [ "$KAFA" = "1" ] && G="-batchmode -nographics"
timeout ${SN:-400} "${OYUN:-$K/Build/Windows}/DemirSancak.exe" $G -logFile "$L" -yilbasitest $T -yilbasi 1 -kare "$R" -grafik ${GR:-3} "$@" > /dev/null; r=$?
grep -aE "^TEST" "$L" | grep -v "TEST kare"; grep -aE "Exception|NullRef|Shader error" "$L" | sort | uniq -c | head -5; ls "$R" | wc -l; echo "cikis $r"
