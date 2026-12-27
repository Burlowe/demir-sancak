#!/bin/bash
# kullanim: unity.sh <log adi> <Sinif.Metot> [ek bayraklar]   (-nographics varsayilan; GFX=1 ile ekran karti acik)
source "$(dirname "${BASH_SOURCE[0]}")/kilit.sh"; al unity 2; bellek 3500
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; L="$K/Loglar/$1.log"; M=$2; shift 2; NG="-nographics"; [ "$GFX" = "1" ] && NG=""; Q="-quit"; [ "$NOQUIT" = "1" ] && Q=""; mkdir -p "$K/Loglar"
"${UNITY:-/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe}" -batchmode $NG $Q -projectPath "$K/UnityProje" -executeMethod $M -logFile "$L" "$@"; r=$?
grep -aE "error CS|^Shader error|Exception:|AYAR|VARLIK|RIG|KUTUPHANE|SILAH|KLIP|ANIM|TEST|SAHNE|DERLE|DUNYA|Dilim yok|doku yok|alani yok" "$L" | sort -u | head -${SATIR:-60}; echo "cikis $r"
