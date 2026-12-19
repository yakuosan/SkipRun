# FLIP RUN(プロジェクト名 SkipRun)

Unity 2022.3.62f3 / WebGL の2Dエンドレスランナー。YouTube Playables での公開を目指す。
**公開できる最高品質が目標**(基準は `docs/spec/01_requirements.md` の6章、審査要件は `04_platform_requirements.md`)。

## 説明の言語

- ユーザーへの説明・報告・作業途中の一言は、すべて日本語で書く(ユーザーとの取り決め)。コードのコメントと仕様書も日本語。

## Git

- 既定のブランチは `main`。まとまった作業は作業用のブランチを切って進める。
- コミットメッセージは日本語。1行目に何をしたか、本文に理由や要件 ID を書く。
- コミットする前に `tools/test-runner/run.sh` で全テストが通ることを確かめる。
- `Library/` などの Unity が自動で作るもの、`tools/.venv/`、確認用の出力(`tools/*/out/`)は `.gitignore` で除外している。

## 仕様駆動で開発する

- 仕様書は `docs/spec/` にあり、これが唯一の正。進め方は `docs/spec/README.md` を参照。
- 変更は 仕様(01_requirements)→ 設計(02_design)→ タスク(03_tasks)→ テスト → 実装 の順で行う。仕様にない挙動を足さない。
- コードと仕様が食い違ったら、勝手にどちらかに合わせず、ユーザーに確認する。
- テスト名には要件 ID を入れる(例:`SKIP_01_...`)。テストは `Assets/_Project/Tests/EditMode/`。
- コードを変えたら `tools/test-runner/run.sh` で全 EditMode テストを通す(Unity を開いたままでも使える)。PlayMode テスト(`Tests/PlayMode/`)は Unity の Test Runner でしか動かない。
- 文言を変えるときは、文言表(01 の5章)と `Texts.cs` の両方を直す。食い違うと `TextsTests` が失敗する。
- 作業が終わったら、`01_requirements.md` と `03_tasks.md` のステータスを更新する。Unity 上で確認していないものは 🟡 のままにする。
- パラメータは `Assets/_Project/Scripts/Tuning.cs` と `02_design.md` のパラメータ表を必ずそろえる。

## コードの約束

- ロジック(Timeline / Course / PlayerController / RunRules / TapDetector)は MonoBehaviour にせず、UnityEngine への依存は Mathf 程度にとどめる。GameManager はルールを持たず、RunRules のイベントで表示を更新する。
- 見た目・音・文言は `docs/spec/05_world_and_art.md` の方針に従う。今の図形描画(`Shapes.cs`)は仮の絵。
- 画面の文字は英語と日本語(UI-09。英語は審査で必須)。文言は文言表(01_requirements の5章)が正で、コードでは `Texts.cs` にまとめる。WebGL では OS のフォントにフォールバックしないので、同梱したサブセットフォントにない文字は表示されない。文言を変えたら `tools/fonts/build_font.sh` でサブセットを作り直す(忘れると `FontTests` が失敗する)。
- ▶ ◀ ❚❚ などの記号は文字にせず、図形で描く。
- 素材(フォント・音・画像)を入れたら `docs/licenses.md` に記録する。
- 自作の UI 部品(Graphic を継承したクラス)には `[RequireComponent(typeof(CanvasRenderer))]` を付ける。付けないと何も描かれない(`UiComponentTests` が確認する)。
- `Text` は Klee One の行の高さが大きいので `verticalOverflow = Overflow` にする。枠に収まらないと文字が丸ごと消える。

## WebGL ビルド

- `tools/build_webgl.sh` で、開いている Unity に触れずに `Builds/WebGL` にビルドする(Unity のメニュー「SkipRun > Build WebGL」でも同じ)。unityroom 用は `tools/build_webgl.sh unityroom`(Gzip、`Builds/unityroom`)。YouTube は圧縮なし、unityroom は Gzip が必須なので、ビルドを分けている。unityroom 用はスコアランキングの送信(`UNITYROOM` の定義、RANK-01〜04)が入り、HMAC 認証用キー `Assets/_Project/Resources/unityroom_hmac.txt`(Git に入れない。ユーザーが置く)がないとビルドしない。最後にファイルの大きさが出るので、NFR-06(読み込み 15 MiB 未満、1ファイル 30 MiB 未満)と比べる。
- 動作確認は `.claude/launch.json` の `webgl-build` で開く。プレビューが起動するサーバーはデスクトップ上のプロジェクトを読む権限がないので、サーバーはターミナルで `python3 -m http.server 8766 --bind 127.0.0.1 --directory Builds/WebGL` と起動し、`webgl-build` はそこにつなぐだけにしている。

## 音の確認

- 効果音はコードで合成している(`SfxSynth`)。私(Claude)は音を聞けないので、`tools/audio/export_sfx.sh` で WAV に書き出し、ユーザーに聞いて確かめてもらう。
- BGM は `Assets/_Project/Resources/Audio/bgm` に置く(ユーザーが選んだフリー素材)。利用規約は `docs/licenses.md` に記録する。

## 見た目の確認

- 演出など見た目の変更は、ロジックのテストとコンパイルだけでは確かめられない(実際に、ページが1枚も描かれていない不具合を見逃した)。
- `tools/capture/capture.sh page-flip`(ページめくり)/ `course`(コースの絵と主人公、縦長・横長)/ `ui`(UI の各画面、英日)/ `fx`(手触りの演出の途中の瞬間)/ `art`(公開用のサムネイルとアイコンを `docs/art/store` に作る)でバッチモードの Unity に実際に描画させ、出てきた画像を見てから「できた」と報告する。新しい見た目を作ったら、`tools/capture/CaptureHarness.cs.txt` に描画の手順を足して同じように確認する。
