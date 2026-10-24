#!/bin/zsh
# WebGL ビルドを作る(開いている Unity には触れない)。
# プロジェクトを一時フォルダに複製(APFS のクローン)し、バッチモードの Unity でビルドして、
# 結果を Builds/WebGL に置く。最後にファイルの大きさを表示する。
#   使い方: tools/build_webgl.sh
set -e
P=$(cd $(dirname $0)/.. && pwd)
CLONE=${BUILD_CLONE:-${TMPDIR:-/tmp}/flip-run-build-clone}
UNITY=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity
OUT="$P/Builds/WebGL"
mkdir -p "$CLONE"
[ -d "$CLONE/Library" ] || cp -cR "$P/Library" "$CLONE/"
rm -rf "${CLONE:?}/Assets" "${CLONE:?}/Packages" "${CLONE:?}/ProjectSettings"
cp -cR "$P/Assets" "$P/Packages" "$P/ProjectSettings" "$CLONE/"
rm -rf "${OUT:?}"; mkdir -p "$OUT"
# Unity は TMPDIR にソケットを作る。パスが長すぎると失敗するので短い場所にする
env TMPDIR=/tmp/ BUILD_OUT="$OUT" "$UNITY" -batchmode -projectPath "$CLONE" -buildTarget WebGL \
  -executeMethod SkipRun.EditorTools.SkipRunBuild.BuildWebGL -logFile "$P/Builds/webgl_build.log"
grep "\[Build\]" "$P/Builds/webgl_build.log" || true
echo "--- ファイルの大きさ(KiB) ---"
(cd "$OUT" && find . -type f -exec du -k {} + | sort -rn)
echo "合計: $(du -sk "$OUT" | cut -f1) KiB / ファイル数: $(find "$OUT" -type f | wc -l | tr -d ' ')"
