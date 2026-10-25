#!/bin/zsh
# コースの難しさを数字で測る(T-23)。ゲームのロジック(Scripts/*.cs)をそのまま使い、Unity を起動せずに動かす
# 使い方: tools/difficulty/run.sh [ランの数(既定 300)] [deaths]
U=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents
D=$(cd $(dirname $0) && pwd); P=$D/../..; OUT=$D/out; mkdir -p $OUT
NET=$U/NetCoreRuntime/shared/Microsoft.NETCore.App/6.0.21
RSP=$OUT/build.rsp
rm -f $OUT/sim.dll
{
  echo "-nologo -noconfig -nostdlib -t:exe -langversion:9 -nowarn:CS1701,CS1702"
  echo "-out:\"$OUT/sim.dll\""
  for f in $NET/System*.dll $NET/mscorlib.dll $NET/netstandard.dll $NET/Microsoft.*.dll; do echo "-r:\"$f\""; done
  for m in CoreModule InputLegacyModule; do echo "-r:\"$U/Managed/UnityEngine/UnityEngine.$m.dll\""; done
  # 描画や音を持たない、ルールだけのファイル
  for f in Course Timeline PlayerController RunRules Tuning TapInput; do echo "\"$P/Assets/_Project/Scripts/$f.cs\""; done
  echo "\"$D/Sim.cs\""
} > $RSP
$U/NetCoreRuntime/dotnet $U/DotNetSdkRoslyn/csc.dll @$RSP 2>&1 | grep -v "CS2023" || true
[ -f $OUT/sim.dll ] || { echo "COMPILE FAILED"; exit 1; }
cp $U/Managed/UnityEngine/UnityEngine.CoreModule.dll $U/Managed/UnityEngine/UnityEngine.SharedInternalsModule.dll $OUT/
cat > $OUT/sim.runtimeconfig.json <<JSON
{ "runtimeOptions": { "tfm": "net6.0", "framework": { "name": "Microsoft.NETCore.App", "version": "6.0.21" } } }
JSON
$U/NetCoreRuntime/dotnet $OUT/sim.dll "$@"
