#!/bin/bash
# Parsomen dunya haritasini uretir: DunyaUret -> ham veri -> arayuz_harita.py. Kullanim: bash Araclar/arayuz_harita.sh
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; U="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; T="$K/Loglar/arayuzharita"; mkdir -p "$T"; cd "$K"
C=$(find "$U/DotNetSdk/sdk" -name csc.dll -path "*bincore*" | head -1); FW=$(ls -d "$U"/DotNetSdk/shared/Microsoft.NETCore.App/* | tail -1); M="$U/Managed/UnityEngine"
{ for f in "$FW"/System*.dll "$FW"/mscorlib.dll "$FW"/netstandard.dll; do case "$f" in *Native*) ;; *) echo "-r:\"$f\"";; esac; done
  echo "-r:\"$M/UnityEngine.CoreModule.dll\""; echo "-r:\"$M/UnityEngine.JSONSerializeModule.dll\""
  for f in UnityProje/Assets/Kod/Sefer/Cekirdek/*.cs UnityProje/Assets/Kod/Veri/Tanimlar.cs UnityProje/Assets/Kod/Veri/DonanimSecimi.cs Araclar/arayuz_harita/*.cs; do echo "\"$f\""; done; } > "$T/d.rsp"
"$U/DotNetSdk/dotnet.exe" "$C" -noconfig -nostdlib -nologo -optimize+ -langversion:latest -nowarn:CS1701,CS1702,CS0649,CS0169,CS0414 -target:exe "@$T/d.rsp" -out:"$T/dok.dll" | grep error | sort -u | head
cp -u "$M/UnityEngine.CoreModule.dll" "$M/UnityEngine.JSONSerializeModule.dll" "$M/UnityEngine.SharedInternalsModule.dll" "$T/" 2>/dev/null
echo "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"$(basename "$FW")\"}}}" > "$T/dok.runtimeconfig.json"
"$U/DotNetSdk/dotnet.exe" "$T/dok.dll" "$T" && python Araclar/arayuz_harita.py "$T" "$K/UnityProje/Assets/Arayuz/"
