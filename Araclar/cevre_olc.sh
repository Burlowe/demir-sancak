#!/bin/bash
# Butun haritalarda yalniz cevrenin ekran karti maliyeti (4K, Yüksek). Kullanim: cevre_olc.sh <oyun koku> <gunluk adi> [grafik]
cd "$(dirname "${BASH_SOURCE[0]}")/.."
SN=600 SATIR=80 bash Araclar/cevre.sh "$1" "$2" ${SAHNE:-Ova,Gecit,Orman,Bozkir,Kar,Dag,Koy,Kamp,Talim,Kale,KaleBozkir,KaleKuzey} -grafik ${3:-2} -olc 1
