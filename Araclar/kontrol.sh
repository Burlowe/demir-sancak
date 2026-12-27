#!/bin/bash
# Unity acmadan C# derleme denetimi (oyun + editor), ~5 sn. Kullanim: bash Araclar/kontrol.sh [azami satir]
K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -W)"; U="C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; cd "$K/UnityProje"; T="$K/Loglar/kontrol"; mkdir -p "$T"
C=$(find "$U/DotNetSdk/sdk" -name csc.dll -path "*bincore*" | head -1); R=Library/Bee/artifacts/1900b0aE.dag
d(){ grep -vE '^"?(Assets/|Library/PackageCache.*\.cs)|^/?-?(out|refout|analyzer|additionalfile|generatedfilesout)[:]' "$R/$1.rsp" | sed "s#\"\?[^\" ]*Assembly-CSharp.ref.dll#\"$T/oyun.dll#" > "$T/$1.rsp"; find $2 -name "*.cs" $3 | sed 's/.*/"&"/' >> "$T/$1.rsp"; "$U/DotNetSdk/dotnet.exe" "$C" -noconfig "@$T/$1.rsp" -out:"$T/$4.dll" -nologo 2>&1 | grep -E "error" | sort -u | head -${5:-40}; }
d Assembly-CSharp Assets/Kod "" oyun $1; d Assembly-CSharp-Editor Assets/Editor "" editor $1; echo "kontrol bitti"
