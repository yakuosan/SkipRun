#!/bin/zsh
# 実際の Unity の描画で、見た目を画像にする(開いている Unity には触れない)。
# プロジェクトを一時フォルダに複製(APFS のクローンなので一瞬・容量もほぼ使わない)し、
# バッチモードの Unity で描画して、コマを1枚の画像に並べる。
#   使い方: tools/capture/capture.sh <page-flip|course|ui|fx|art> [出力フォルダ(省略時は tools/capture/out)]
#     page-flip:スキップ・巻き戻しのページめくり演出を 0.04 秒ごとに
#     course   :コースの絵と主人公を、縦長・横長の画面で(線の揺れの2コマ分)
#     ui       :UI の各画面(HUD・タイトル・ミス・ゲージ0のミス・結果)を英語と日本語で
#     fx       :手触りの演出(着地・ジャンプ・コイン・ゲージ・結果・ベスト更新)の途中の瞬間
#     art      :公開用のサムネイルとアイコン(docs/art/store にも置く)
#     video    :紹介動画(実際のゲームを自動操作で録画し、promo_video.swift で音とタップの印を付けて MP4 にする)
set -e
MODE=${1:?page-flip / course / ui / fx / art のどれかを指定する}
D=$(cd $(dirname $0) && pwd); P=$(cd $D/../.. && pwd)
OUT=${2:-$D/out}; CLONE=${CAPTURE_CLONE:-${TMPDIR:-/tmp}/flip-run-capture-clone}
UNITY=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity
mkdir -p "$OUT" "$CLONE"
# Library は初回だけ複製し、2回目以降は使い回す。Assets は毎回新しくする
[ -d "$CLONE/Library" ] || cp -cR "$P/Library" "$CLONE/"
rm -rf "${CLONE:?}/Assets" "${CLONE:?}/Packages" "${CLONE:?}/ProjectSettings"
cp -cR "$P/Assets" "$P/Packages" "$P/ProjectSettings" "$CLONE/"
cp "$D/CaptureHarness.cs.txt" "$CLONE/Assets/_Project/Scripts/Editor/CaptureHarness.cs"
cp "$D/PromoVideo.cs.txt" "$CLONE/Assets/_Project/Scripts/Editor/PromoVideo.cs"

run() { # $1 = 出力名, $2 = 呼ぶメソッド, 残り = 環境変数
  local name=$1 method=$2; shift 2
  rm -rf "${OUT:?}/$name"; mkdir -p "$OUT/$name"
  # Unity は TMPDIR にソケットを作る。パスが長すぎると失敗するので短い場所にする
  env TMPDIR=/tmp/ CAPTURE_OUT="$OUT/$name" "$@" "$UNITY" -batchmode -projectPath "$CLONE" \
    -executeMethod "SkipRun.EditorTools.CaptureHarness.$method" -logFile "$OUT/$name.log"
}

case $MODE in
  page-flip)
    for SIDE in Right Left; do
      run "flip_$SIDE" Run CAPTURE_SIDE=$SIDE
      (cd "$OUT/flip_$SIDE" && swift "$D/sheet.swift" "$OUT/sheet_flip_$SIDE.png" 8 0.35 ${SIDE}_*.png)
      echo "$OUT/sheet_flip_$SIDE.png"
    done ;;
  course)
    run course RunCourse
    (cd "$OUT/course" && swift "$D/sheet.swift" "$OUT/sheet_course_portrait.png" 7 0.6 *_portrait_0.png \
      && swift "$D/sheet.swift" "$OUT/sheet_course_landscape.png" 4 0.6 *_landscape_0.png)
    echo "$OUT/sheet_course_portrait.png"; echo "$OUT/sheet_course_landscape.png" ;;
  ui)
    run ui RunUi
    (cd "$OUT/ui" && swift "$D/sheet.swift" "$OUT/sheet_ui_portrait.png" 8 0.5 English_portrait_*.png Japanese_portrait_*.png \
      && swift "$D/sheet.swift" "$OUT/sheet_ui_landscape.png" 4 0.5 English_landscape_*.png)
    echo "$OUT/sheet_ui_portrait.png"; echo "$OUT/sheet_ui_landscape.png" ;;
  fx)
    run fx RunFx
    (cd "$OUT/fx" && swift "$D/sheet.swift" "$OUT/sheet_fx.png" 3 0.5 [a-f]_*.png && swift "$D/sheet.swift" "$OUT/sheet_fx_rewind.png" 3 0.5 g_*.png)
    echo "$OUT/sheet_fx.png"; echo "$OUT/sheet_fx_rewind.png" ;;
  art)
    run art RunArt
    mkdir -p "$P/docs/art/store" && cp "$OUT"/art/*.png "$P/docs/art/store/"
    sips -Z 512 "$P/docs/art/store/icon_1024.png" --out "$P/docs/art/store/icon_512.png" >/dev/null
    ls "$P/docs/art/store" ;;
  video)
    rm -rf "${OUT:?}/video"; mkdir -p "$OUT/video"
    env TMPDIR=/tmp/ CAPTURE_OUT="$OUT/video" "$UNITY" -batchmode -projectPath "$CLONE" \
      -executeMethod SkipRun.EditorTools.PromoVideo.Run -logFile "$OUT/video.log"
    swift "$D/promo_video.swift" "$OUT/video" "$P" "$OUT/fliprun_promo.mp4"
    echo "$OUT/fliprun_promo.mp4" ;;
  *) echo "page-flip / course / ui / fx / art / video のどれかを指定する"; exit 1 ;;
esac
