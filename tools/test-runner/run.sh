#!/bin/zsh
# Unity を起動せずに EditMode テストを実行する(Unity が開いていても使える)
# 使い方: tools/test-runner/run.sh [プロジェクトのパス(省略時はこのスクリプトの2つ上)]
U=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents
D=$(cd $(dirname $0) && pwd); P="${1:-$D/../..}"; OUT=$D/out; mkdir -p $OUT
NET=$U/NetCoreRuntime/shared/Microsoft.NETCore.App/6.0.21
RSP=$OUT/build.rsp
rm -f $OUT/tests.dll  # 古いビルドを誤って実行しないように消す
{
  echo "-nologo -noconfig -nostdlib -t:exe -langversion:9 -nowarn:CS1701,CS1702"
  echo "-out:\"$OUT/tests.dll\""
  for f in $NET/System*.dll $NET/mscorlib.dll $NET/netstandard.dll $NET/Microsoft.*.dll; do echo "-r:\"$f\""; done
  for f in $U/Managed/UnityEngine/UnityEngine.CoreModule.dll $U/Managed/UnityEngine/UnityEngine.TextRenderingModule.dll $U/Managed/UnityEngine/UnityEngine.InputLegacyModule.dll $U/Managed/UnityEngine/UnityEngine.AudioModule.dll $U/Managed/UnityEngine/UnityEngine.UIModule.dll $U/Managed/UnityEngine/UnityEngine.IMGUIModule.dll; do echo "-r:\"$f\""; done
  echo "-r:\"$P/Library/ScriptAssemblies/UnityEngine.UI.dll\""

  for f in "$P"/Assets/_Project/Scripts/*.cs "$P"/Assets/_Project/Tests/EditMode/*.cs $D/Runner.cs $D/NUnitShim.cs; do echo "\"$f\""; done
} > $RSP
$U/NetCoreRuntime/dotnet $U/DotNetSdkRoslyn/csc.dll @$RSP 2>&1 | grep -v "CS2023" || true
[ -f $OUT/tests.dll ] || { echo "COMPILE FAILED"; exit 1; }
cp $U/Managed/UnityEngine/UnityEngine.CoreModule.dll $U/Managed/UnityEngine/UnityEngine.SharedInternalsModule.dll $U/Managed/UnityEngine/UnityEngine.UIModule.dll $U/Managed/UnityEngine/UnityEngine.TextRenderingModule.dll $U/Managed/UnityEngine/UnityEngine.IMGUIModule.dll $U/Managed/UnityEngine/UnityEngine.InputLegacyModule.dll "$P/Library/ScriptAssemblies/UnityEngine.UI.dll" $OUT/ 2>/dev/null
cat > $OUT/tests.runtimeconfig.json <<JSON
{ "runtimeOptions": { "tfm": "net6.0", "framework": { "name": "Microsoft.NETCore.App", "version": "6.0.21" } } }
JSON
cd "$P" && $U/NetCoreRuntime/dotnet $OUT/tests.dll  # 仕様書を読むテストのため、プロジェクトのルートで実行する
