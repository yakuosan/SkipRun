#!/bin/zsh
# ページめくり演出を、Unity の実際の描画で画像にする(開いている Unity には触れない)。
# プロジェクトを一時フォルダに複製(APFS のクローンなので一瞬・容量もほぼ使わない)し、
# バッチモードの Unity で描画して、時間ごとのコマを1枚の画像に並べる。
#   使い方: tools/capture/capture_page_flip.sh [出力フォルダ(省略時は tools/capture/out)]
set -e
D=$(cd $(dirname $0) && pwd); P=$(cd $D/../.. && pwd)
OUT=${1:-$D/out}; CLONE=${CAPTURE_CLONE:-${TMPDIR:-/tmp}/flip-run-capture-clone}
UNITY=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity
mkdir -p "$OUT" "$CLONE"
# Library は初回だけ複製し、2回目以降は使い回す。Assets は毎回新しくする
[ -d "$CLONE/Library" ] || cp -cR "$P/Library" "$CLONE/"
rm -rf "${CLONE:?}/Assets" "${CLONE:?}/Packages" "${CLONE:?}/ProjectSettings"
cp -cR "$P/Assets" "$P/Packages" "$P/ProjectSettings" "$CLONE/"
cp "$D/CaptureHarness.cs.txt" "$CLONE/Assets/_Project/Scripts/Editor/CaptureHarness.cs"
for SIDE in Right Left; do
  rm -rf "${OUT:?}/$SIDE"; mkdir -p "$OUT/$SIDE"
  # Unity は TMPDIR にソケットを作る。パスが長すぎると失敗するので短い場所にする
  TMPDIR=/tmp/ CAPTURE_OUT="$OUT/$SIDE" CAPTURE_SIDE=$SIDE "$UNITY" -batchmode -projectPath "$CLONE" \
    -executeMethod SkipRun.EditorTools.CaptureHarness.Run -logFile "$OUT/$SIDE.log"
  (cd "$OUT/$SIDE" && swift "$D/sheet.swift" "$OUT/sheet_$SIDE.png" 8 0.35 ${SIDE}_*.png)
  echo "$OUT/sheet_$SIDE.png"
done
