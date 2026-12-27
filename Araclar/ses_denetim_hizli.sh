#!/bin/bash
# ses_denetim.py'yi ses adlarini 4 parcaya bolup yan yana calistirir.
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; cd "$K"; find UnityProje/Assets/Ses -name '*.wav' | sed 's#.*/##; s/\.wav$//; s/_[0-9]*$//' | sort -u > Loglar/ses_adlar.txt
for i in 0 1 2 3; do python Araclar/ses_denetim.py . $(awk "NR%4==$i" Loglar/ses_adlar.txt) > Loglar/ses_denetim_$i.txt 2>&1 & done; wait; tail -n 3 Loglar/ses_denetim_[0-3].txt
