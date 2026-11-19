# 02 設計

## 1. 全体構成

シーンには「カメラ」と「GameManager」の2つしかありません。残りのオブジェクトはすべて実行時にコードで作ります。

```
Assets/_Project/Scripts/
├─ GameManager.cs       … 部品の組み立てと表示の更新(ルールは持たない)
├─ RunRules.cs          … ルール:時間・ゲージ・コイン・ミス・スコア・状態遷移(純粋ロジック)
├─ Timeline.cs          … 再生時間 t → 距離・速度(純粋関数)
├─ Course.cs            … シードからのコース生成と当たり判定(純粋ロジック)
├─ PlayerController.cs  … ジャンプ・落下(純粋ロジック)
├─ TapInput.cs          … TapDetector(ダブルタップ判定、純粋ロジック)と TapInput(マウス・キーの読み取り)
├─ CameraFraming.cs     … 画面比率と速度からカメラの範囲を決める(純粋ロジック)
├─ Texts.cs             … 文言(英日)と言語の決定。文言表と一致することをテストで確認
├─ SaveData.cs          … ベストの保存
├─ PaperBackground.cs   … ノートの罫線(表示専用)
├─ CourseView.cs        … コースの描画(表示専用)
├─ FlipRig.cs / FlipPoses.cs / PencilLine.cs … 主人公の骨格・ポーズ・鉛筆の線(純粋ロジック)
├─ FlipView.cs          … 主人公の描画(表示専用)
├─ GameUI.cs            … UI の構築と表示(表示専用)
├─ Shapes.cs            … 図形スプライト・フォント・色
├─ Tuning.cs            … パラメータ
├─ SkipRun.asmdef
└─ Editor/SkipRunSetup.cs … メニュー「SkipRun > Setup Project」(SkipRun.Editor.asmdef)

Assets/_Project/Tests/EditMode/ … EditMode テスト(SkipRun.Tests.EditMode.asmdef)
Assets/_Project/Tests/PlayMode/ … PlayMode のスモークテスト(SkipRun.Tests.PlayMode.asmdef)。GameManager.InputOverride で自動操作する
tools/test-runner/              … Unity 外でテストを回す簡易ランナー
```

### 方針
- **ロジックと表示を分ける**。ロジック(Timeline / Course / PlayerController / ルール)は MonoBehaviour にせず、Unity を起動しなくてもテストできるようにする(NFR-07)。
- **位置は時間から計算する**。プレイヤーの横位置を毎フレーム積み上げず、常に `x = D(t)` で求める。スキップと巻き戻しは `t` を変えるだけで済む。
- **コースは決定論的に作る**。チャンクごとに `(シード, チャンク番号)` から乱数を初期化するので、どの順で生成しても同じ形になる。

## 2. 状態遷移

```mermaid
stateDiagram-v2
    [*] --> Title
    Title --> Running: タップ
    Running --> Running: 右ダブルタップ & ゲージ≥1 / スキップ
    Running --> Miss: 障害物に接触 / 落下
    Miss --> Running: 左ダブルタップ & ゲージ≥1 / 巻き戻し
    Miss --> GameOver: 猶予切れ
    GameOver --> Running: 0.6秒後にタップ / 新しいコース
```

| 状態 | t が進むか | 受け付ける入力 |
|---|---|---|
| Title | 進まない | タップ → Running |
| Running | 進む | タップ(ジャンプ)、右ダブルタップ(スキップ) |
| Miss | 進まない | 左ダブルタップ(巻き戻し) |
| GameOver | 進まない | タップ(`GameOverInputDelay` 後) |

## 3. 時間と移動

### 速度と距離
`T* = (MaxSpeed − BaseSpeed) / Accel`(現在値では 120 秒)

- 速度:`v(t) = min(BaseSpeed + Accel·t, MaxSpeed)`
- 距離:
  - `t ≤ T*`:`D(t) = BaseSpeed·t + ½·Accel·t²`
  - `t > T*`:`D(t) = D(T*) + MaxSpeed·(t − T*)`
- 距離から速度(コース生成用):`v(x) = min(√(BaseSpeed² + 2·Accel·x), MaxSpeed)`

### ジャンプ
- 滞空時間 `2·JumpVelocity / Gravity` ≈ 0.733 秒、最高到達点 `JumpVelocity² / (2·Gravity)` ≈ 2.02
- 横に進む距離 = 速度 × 0.733(速度6で約4.4、速度12で約8.8)

### スコア(SCORE-01)
- `bestTimeInRun = max(bestTimeInRun, t)` を、毎フレームの `t` 更新後とスキップ直後に行う
- ゲームオーバー時のスコアは `bestTimeInRun`。HUD の時間とシークバーは現在の `t`(再生位置)を表示する

### 先行入力とコヨーテタイム(MOVE-07, MOVE-08、PlayerController)
- `TryJump`:接地中、またはコヨーテの残り時間がある間はジャンプする。それ以外は先行入力の残り時間を `JumpBufferTime` にして false を返す
- `Step`:先行入力とコヨーテの残り時間を dt ずつ減らす。地面がなくなって接地をやめたときだけ、コヨーテの残り時間を `CoyoteTime` にする(ジャンプしたときは 0)。着地した瞬間に先行入力が残っていれば、その場でジャンプする
- `ResetAt`(スキップ・巻き戻し・ラン開始)で両方とも 0 に戻す

### 1フレームの処理順(Running)
1. 右ダブルタップ かつ ゲージ≥1 → スキップして、このフレームは終わり
2. タップ → ジャンプを試す
3. `t += dt`、無敵タイマーとスキップポーズのタイマーを減らす
4. 縦の動きを更新する(無敵中は「地面あり」として扱う)
5. コインを取得する
6. 落下判定 → 接触判定(無敵中は接触判定をしない)→ 当たればミス

## 4. コース生成

### チャンク
- 長さ `ChunkLength`(16)。番号 `i` のチャンクは `[16i, 16i+16)` の範囲
- 乱数のシード:`seed * 486187739 + i * 16777619`(オーバーフローは無視)
- アイテムの ID:`i * 1000 + 連番`(コインの取得済み管理に使う)

### 通常チャンクの生成手順
- チャンクは、前のチャンクの最後の障害物から間隔を数えるので、番号の小さい順に作る(`GetChunk(i)` は、まだ作っていない前のチャンクから順に作ってキャッシュする)。同じシードなら、どの順番で呼んでも同じになる(COURSE-01)
1. カーソル `x` を、前のチャンク(障害物のないチャンクは最大4つさかのぼる)の最後の障害物(ブロック・穴・AD 壁)の終わりに置く。なければチャンクの先頭
2. 以下を繰り返す:
   - 難しさ `d = clamp01((T(x) − EasyTime) / RampTime)`。`T(x)` はスキップせずに走ったとき `x` に着く時刻(`Timeline.TimeAtDistance`)
   - `gap = v(x) × 乱数[lerp(GapEasyMin, GapHardMin, d), lerp(GapEasyMax, GapHardMax, d)]`
   - `lerp(HoleRateEasy, HoleRateHard, d)` の確率で穴、それ以外はブロック
   - 障害物ごとの厳しさ `h = 乱数[0.5·d, d]`(難しくなるほど、やさしい障害物も減る)
   - 穴の幅 `max(1.5, v(x) × lerp(HoleAirMin, HoleAirMax, h))`、ブロックの幅 `lerp(0.8, BlockWidthMax, h)`
   - 障害物の位置 `max(x + gap, チャンクの先頭)`。障害物がチャンクの末尾を越えるなら終わり(当たり判定はその位置のチャンクだけを見るので、チャンクをまたがせない)
   - 55% で、カーソル(チャンクの先頭より前ならチャンクの先頭)と障害物の間の中央にコインを3〜5枚並べる(高さ 0.8、間隔 0.7)。列がチャンクの先頭より前にはみ出すときは置かない
   - ブロックの高さは `HighBlockRate·d` の確率で 1.3、それ以外は 0.8。ブロックの場合、30% でその上(高さ + 1.0)にコインを1枚置く
- 越えられる理由:穴の幅は最大でも `v × 0.72秒` で、滞空時間 `2·JumpVelocity / Gravity`(0.73秒)の間に進む距離より短い。高さ 1.3 のブロックの上にいられる時間は 0.44秒で、最も速い 12 unit/秒 で 5.2 unit 進むので、幅 3.6 + 体の幅 0.5 を越えられる(COURSE-05)
- 数字で確かめる:`tools/difficulty/run.sh` は、障害物ごとの猶予(押せば越えられる時間の幅)と、押すタイミングがずれるボットの生存時間を測る(COURSE-12)

### AD 壁のチャンク
- `rel = i − AdFirstChunk`、`group = rel / AdGroupSize`
- `group` から作った乱数で 0〜3 を選び、`rel % AdGroupSize` と一致したチャンクを AD チャンクにする
- 隣り合う AD 壁の間は、最低でも `AdGroupSize − 3` = 7 チャンク空く
- AD チャンクには、中央に幅 1.2・高さ 30 の壁だけを置く

### ボーナス区間(AD チャンクの直前、COURSE-11)
- `IsAdChunk(i + 1)` が真のチャンク `i` をボーナス区間にする
- 障害物・穴は置かない。チャンクの中央に、高さ 0.8・間隔 0.7 でコインを `CoinsPerGauge` 枚並べる(全長 6.3)
- 高さ 0.8 は、地面を走っているときの当たり判定 `[0, 1.5]` に入る。ジャンプの頂点付近(y ≈ 2.0)では取れない
- コイン数は常に `CoinsPerGauge` 未満なので、10枚取れば必ずしきい値を1回越え、ゲージが最大でない限り1つ増える
- `AdFirstChunk − 1` = 7 ≥ `SafeChunks` なので、安全チャンクとは重ならない

## 5. 当たり判定

| 対象 | 形 |
|---|---|
| プレイヤー | 横 `x ± PlayerHalfWidth`(0.25)、縦 `[y, y + PlayerHeight]`(1.5) |
| ブロック / AD 壁 | 横 `[X, X+幅]`、縦 `[0, 高さ]`。横が重なり、かつ `y < 高さ` なら接触 |
| 地面 | 足の左右(`x ± PlayerHalfWidth × 0.6`)のどちらかが穴の外なら地面あり |
| コイン | 横 `|コインの中心 − x| < PlayerHalfWidth + 0.3`、縦 `[y − 0.3, y + PlayerHeight + 0.3]` |

## 6. 画面

### 画面の配置(カメラ)(NFR-03, VISUAL-06)
カメラは平行投影。画面比率 `aspect`(幅 / 高さ)と今の速度 `v` から、毎フレーム次のように決める(`CameraFraming.Compute`):

1. 必要な幅 `needW = ViewBehind + v × ViewAheadSeconds`
2. 必要な高さ `needH = max((ViewBelow) / GroundScreenY, ViewAbove / (1 − GroundScreenY))`
   - 地面を下から `GroundScreenY` の位置に置いたとき、下に `ViewBelow`、上に `ViewAbove` が収まる高さ
3. `halfH = max(needH, needW / aspect) / 2` → `orthographicSize = halfH`
4. カメラの左端 = プレイヤーの x − `ViewBehind`。`camX = x − ViewBehind + halfH × aspect`
5. `camY = halfH × (1 − 2 × GroundScreenY)`(地面 y=0 が下から `GroundScreenY` の位置に来る)

| 比率 | 速度6 のとき見える高さ | 速度12 のとき見える高さ |
|---|---|---|
| 9:32(とても縦長) | 34.5 | 60.1 |
| 9:16(スマホ縦) | 17.2 | 30.0 |
| 16:9(横長) | 8.0(高さの条件で決まる) | 9.5 |
| 32:9 | 8.0(高さの条件で決まる) | 8.0(高さの条件で決まる) |

縦長の画面ほどカメラが引くのでキャラクターは小さくなるが、反応に必要な前方の距離は、どの比率でも同じになる(公平さを優先)。

- 画面外の左右 2 unit までのチャンクだけを生成し、外れたら破棄する
- 描画順(sortingOrder):ブロック / AD 壁 / コイン 5〜6 → 棒人間 10 → 地面 20〜21(穴に落ちた棒人間が地面の後ろに隠れる)
- UI:Screen Space Overlay、拡大縮小は `Expand`。基準解像度は、縦長(幅 < 高さ)のとき 1080×1920、横長のとき 1920×1080(`HudMath.ReferenceResolution`、UI-11)。毎フレーム画面の比率を見て切り替える。UI は画面の四隅と中央に固定し、カードなど中央の部品は高さ 1080 に収まる大きさにする(タイトルのカード 1000、結果のカード 820)

### 日本語表示とフォント(UI-09, UI-10)
- フォント:Klee One SemiBold(OFL 1.1。予約フォント名の指定なし → サブセット化して同梱してよい)
- 元のフォント:`tools/fonts/source/KleeOne-SemiBold.ttf`(約 8.9 MB)。`Assets` の外に置き、ビルドには入れない。ライセンス文 `OFL.txt` も同じ場所に置く
- サブセット:`tools/fonts/build_font.sh` を実行すると、`Texts.cs` の全文字列の文字 + ASCII の表示可能文字(0x20〜0x7E)だけを含む `Assets/_Project/Resources/Fonts/FlipRunFont.ttf` を作る。ライセンス文を `Assets/_Project/Resources/Fonts/OFL.txt` にコピーする
- 読み込み:`Shapes.Font` が `Resources.Load<Font>("Fonts/FlipRunFont")` で読む。見つからなければ Unity 標準フォントで代用し、警告を出す
- テスト(`FontTests`):①`Texts` の英日すべての文字と、時間表示に使う数字・記号がフォントに含まれる ②フォントは 512 KiB 未満(ST-3.2)
- 文言を変えたら `build_font.sh` を実行する。忘れると①のテストが失敗する
- 「AD」の文字(TextMesh)も同じフォントを使う
- 言語:Playables では `getLanguage` の結果を `Texts.FromLanguageTag` に渡して決める(T-30)。それまでは英語。エディタでは GameManager の `editorLanguage` で日本語の表示を確認できる

## 6.5 主人公の描画(VISUAL-01, 02, 09〜11)

| ファイル | 役割 | 種類 |
|---|---|---|
| `FlipRig.cs` | 寸法とポーズ(関節の角度)から関節の位置を求める。`tools/art/flip_sheet.py` と同じ計算 | 純粋ロジック |
| `FlipPoses.cs` | 5つのポーズの角度と、走りのサイクル(位相 φ から角度を計算)、ポーズの補間 | 純粋ロジック |
| `PencilLine.cs` | 折れ線を、鉛筆らしく揺らしてなめらかにした点列にする | 純粋ロジック |
| `FlipView.cs` | LineRenderer で線を描き、毎フレーム関節を更新する(StickFigure を置き換え) | 表示 |

### 関節の計算(FlipRig)
- 角度は度。手足は「0 = 真下、プラス = 前(右)」、体の傾き lean は「プラス = 前傾」
- 足:ひざ = 腰 + 太もも × dir(太もも角)、足先 = ひざ + すね × dir(太もも角 + すね角)
- 腕:肩 = 腰 + (胴 − 0.06) × up(lean)、ひじ = 肩 + 上腕 × dir(上腕角 + lean)、手 = ひじ + 前腕 × dir(上腕角 + 前腕角 + lean)
- 低いほうの足先が y = 0(根元の位置)に来るように全体を上下させる。実際の高さ(ジャンプ)は PlayerController の y で決まる

### 走りのサイクル(FlipPoses.Run(φ))
- 手前の足:太もも = 15 + 45·sin φ、すね = −20 − 60·max(0, −sin φ)(後ろに振ったときにひざを曲げる)
- 奥の足:φ + π で同じ式
- 腕は足と逆に振る:手前の腕の上腕 = 5 − 50·sin φ、奥の腕 = 5 + 50·sin φ、前腕 = 70
- φ は 1 秒あたり「走る速度 × `RunCycleRate`(1.2)」ラジアン進む
- 体の傾きは 14 度

### ポーズの補間
- 各角度を、目標の角度へ毎フレーム `1 − exp(−PoseBlendRate × dt)`(PoseBlendRate = 20)の割合で近づける

### 鉛筆の線(PencilLine)
- 線の両端の間を 0.1 unit ごとに区切った点を、垂直・水平にそれぞれ ±`WobbleAmp`(0.012)の範囲でずらす(両端は半分)
- ずらし量は「線の番号・点の番号・コマ番号」から作るハッシュで決める(乱数の状態を持たない)。コマ番号 = floor(時刻 × `BoilFps`)
- 隣り合う点の中点を通る二次ベジェで、1区間あたり4点に細かくしてなめらかにする
- 太い線の上に、太さ 35%・不透明度 30% の細い線を少しずらして重ね、鉛筆のかすれを出す

### マフラー
- 首から後ろに `ScarfSegments`(7)点。走る・ジャンプ・スキップ・待機の4つの形を、ポーズに応じた重みで混ぜる
- たなびきの波は時刻で動かす(1秒あたり 10 ラジアン)
- 蛍光ピンク(不透明度 90%)の太い線(0.1)の上に、鉛筆の細い線を重ねる

### 描画順(sortingOrder)
奥の手足 9 → マフラー 10 → 胴・手前の手足 12 → 頭の塗り(紙の色)12 → 頭の線 13 → 顔 14。地面(20)より奥なので、穴に落ちると地面に隠れる

## 6.55 コースの描画(VISUAL-12〜18)

| ファイル | 役割 | 種類 |
|---|---|---|
| `CourseSketch.cs` | 地面の斜線、ブロックの塗り、破れたふち、四角や丸の輪郭などの「線の形(制御点)」を作る | 純粋ロジック |
| `PencilSketch.cs` | 線の形をいくつも持ち、LineRenderer で描く。コマ番号が変わったときだけ PencilLine で描き直す | 表示 |
| `CourseView.cs` | チャンクごとに、地面・ブロック・穴・AD 壁・コインの絵を組み立てる | 表示 |

### 線の形(CourseSketch)
- **斜線(HatchStrokes)**:地面の線の下、深さ 0.35 の帯に、間隔 0.2 で平行な短い斜線(右上がり)を並べる。1本ずつ長さと位置をシードで少しずらす。1本の線(LineRenderer)でつなぐとノコギリの歯のように見えるので、短い線をまとめて1つのメッシュで描く。細かい模様なので線の揺れは付けない
- **ぐしゃぐしゃ塗り(Scribble)**:四角の内側(ふちから 0.08 内側)を、往復するジグザグの線で埋める。往復の間隔は 0.12。往復ごとに位置を少しずらす(乱数はシードから決める)
- **破れたふち(TornEdge)**:上から下へ、0.12 ごとに左右へ ±0.08 ずれるギザギザの線
- **四角の輪郭(RectOutline)**:四角の4辺を一筆で描き、最後に 0.1 だけ行き過ぎる(手描きらしさ)
- **丸の輪郭(CircleOutline)**:丸を一筆で描き、20度だけ行き過ぎる
- 制御点はすべて、対象の四角(丸)から ±0.02 の範囲に収める(VISUAL-13)。揺れは PencilLine が加える

### 絵の組み立て(CourseView)
| 要素 | 塗り | 線 | 描画順 |
|---|---|---|---|
| 地面 | 紙の色(GroundFill)の四角 | 上の線(太さ 0.09)、斜線(メッシュ、太さ 0.03、不透明度 35%) | 20〜22 |
| 穴 | 少し暗い紙(紙の色 × 0.88)の四角 | 両側の破れたふち(0.05、地面の底まで) | 塗り −5、ふち 22 |
| ブロック | ぐしゃぐしゃ塗り(0.04、不透明度 85%) | 蛍光ピンクのふち(0.12、不透明度 90%)、鉛筆の輪郭(0.05) | 5〜7 |
| AD 壁 | 蛍光オレンジの四角、右の端に濃い帯(オレンジ × 0.85、幅 0.15) | 鉛筆の輪郭(地面から高さ 14 まで)、手書きの「AD」、鉛筆の ▶▶ | 5〜7 |
| コイン | 蛍光イエローの丸 | 鉛筆の輪郭(0.035)、きらめき(短い線3本) | 6〜7 |
| ボーナス区間 | 地面の線に沿った蛍光イエローの太い線(0.3、不透明度 70%) | ― | 21 |

- コインは1枚ずつ子オブジェクトにして、取ったら非表示にする
- `CourseView.Refresh` に時刻を渡し、コマ番号が変わったときだけ、表示中のチャンクの線を描き直す

## 6.56 背景の描画(VISUAL-19〜21)

| ファイル | 役割 | 種類 |
|---|---|---|
| `BackgroundSketch.cs` | 区画ごとに置く落書き(種類・位置・大きさ)を決め、落書きの線の形(制御点)を作る | 純粋ロジック |
| `BackgroundView.cs` | カメラに映る区画の落書きと裏写りを PencilSketch で描く。外れた区画は破棄する | 表示 |

### 落書きの置き方(BackgroundSketch.Slot)
- 区画 i は `[i·DoodleSpacing, (i+1)·DoodleSpacing)`。乱数のシードは `seed * 7919 + i * 104729 + layer`(layer は落書き 0、裏写り 1)。ランのシードを使うので、ランごとに違い、巻き戻しても同じ
- 置く確率 `lerp(DoodleRateEasy, DoodleRateHard, Course.Difficulty(区画の中央))`
- 位置:x は区画の 20〜80%、y は `[DoodleMinY, DoodleMaxY]`。大きさ(全体の倍率)0.6〜1.0。種類は8種類から等しく選ぶ
- 落書きの線の形は、大きさ 1 のとき原点を中心に半径 0.6 の円に収まる(倍率を掛けても `DoodleMinY` より下にはみ出さないよう、y の下限は中心の位置に倍率 × 0.6 を足して決める)

### 裏写り
- 区画は「奥の座標」u で数える。u = x − カメラの x × (1 − `ShowThroughParallax`)。奥の層の Transform を毎フレーム x = カメラの x × (1 − `ShowThroughParallax`) に動かし、区画をその中の u に置く(カメラが Δ 動くと、奥の層は画面上で Δ × `ShowThroughParallax` だけ動いて見える)
- 置く確率は `DoodleRateHard`、y は 1.5〜7.5、倍率 1.2〜1.8、左右反転(x 倍率 −1)、不透明度 `ShowThroughAlpha`、描画順は罫線(−10)より奥の −12

### 描き方
- 線の太さ 0.035、かすれ線は付けない(線の数を減らす)。色は鉛筆(Ink)に不透明度 `DoodleAlpha`
- 揺れはコースと同じく `BoilFps` で、コマが変わったときだけ描き直す
- 描画順は罫線より手前、コースより奥の −8

## 6.58 UI の描画(FLOW-01, UI-02〜04, UI-07, UI-08, UI-12)

| ファイル | 役割 | 種類 |
|---|---|---|
| `HudMath.cs` | 進み具合(t とベストの位置の割合)、小口の線の数、ミス画面の角のめくれ具合を計算する | 純粋ロジック |
| `UIPencilLine.cs` | UI の上に鉛筆の線を描く Graphic。座標は UI の単位(基準解像度の px)で持ち、100 px = 1 unit に直して PencilLine で揺らす | 表示 |
| `FlipbookEdgeGraphic.cs` | パラパラ漫画の束の小口(細い縦線の並び)を1つのメッシュで描く Graphic | 表示 |
| `GameUI.cs` | 各画面の組み立てと表示の切り替え | 表示 |

### 進み具合(HudMath、UI-03)
- 全体 = max(30, ベスト, t)。t の割合 = t / 全体、ベストの割合 = ベスト / 全体(ベストが0なら出さない)
- 小口の線は 6 px 間隔。線の数 = floor(帯の幅 × t の割合 / 6)。線の長さは 1本ごとに帯の高さの 70〜100% で、シードから決める

### ゲージ(UI-02)
- アイコンは 72 × 72 px の紙の四角。溜まっている分:右上の角を 26 px 折り、折った三角を蛍光ミントで塗り、鉛筆で輪郭と折り目を描く。空の分:鉛筆の点線の輪郭だけ(不透明度 50%)

### AD 警告(UI-04)
- 一辺 150 px の蛍光オレンジの四角を 45 度回し、画面の右端から半分だけのぞかせる。角度を ±4 度、1秒に2回の速さでゆらす。TXT-14 はその左に鉛筆色で書く

### ミス画面(UI-07)
- 紙の色を不透明度 25% で重ねる
- 左下の角のめくれ:ページめくりの PageCurlGraphic の影と裏面だけを使う(表面は描かない=ゲームの画面がそのまま見える)。めくれ具合は 0.20〜0.26 の間を、1秒に1往復する(`HudMath.MissCurl`)。丸まりの半径はページめくりの半分(画面の長い辺 × 0.03)にする。半径が大きいと、小さなめくれでは裏面が見えないため
- 残り時間の線:TXT-21 の下に幅 520 px の鉛筆の線を引き、残り時間の割合だけ左から描く

### 紙のカード(タイトル・結果)
- 紙の色の四角(タイトル 900 × 1000、結果 860 × 820 px)を少し傾け(タイトル 0 度、結果 −2 度)、鉛筆の枠(UIPencilLine、太さ 5 px)で囲む

### UIPencilLine
- 自作の Graphic なので `[RequireComponent(typeof(CanvasRenderer))]` を付ける(UiComponentTests)
- 揺れの大きさは 2.4 px(コースの WobbleAmp を 1 unit = 100 px で換算した 1.2 px の2倍。UI は大きく表示されるため)
- コマ番号が変わったときだけメッシュを作り直す。線は区間ごとの四角と、つなぎ目の丸で描く

## 6.59 手触りの演出(FX-01〜08)

| ファイル | 役割 | 種類 |
|---|---|---|
| `FxMath.cs` | 伸び縮みの倍率、画面の揺れ、粒の位置と不透明度、弾み方などを「出来事からの経過時間」から計算する | 純粋ロジック |
| `FxView.cs` | ワールドの演出(足元の線と点、コインの粒)を、使い回すスプライトで描く | 表示 |
| `RunRules.cs` | `Jumped` / `Landed` / `CoinPicked`(位置)/ `GaugeFilled` を知らせる | 純粋ロジック |
| `GameManager.cs` / `GameUI.cs` / `FlipView.cs` | 出来事を受けて演出を始める(揺れ、伸び縮み、UI の弾み、花丸など) | 表示 |

### 計算(FxMath)
- **伸び縮み**:出来事から t 秒後の倍率 = 1 + (最初の倍率 − 1) × (1 − t / `SquashTime`)²。`SquashTime` を過ぎたら 1
- **画面の揺れ**:オフセット = `ShakeAmplitude` × (1 − t / `ShakeTime`)² × (ノイズ x, ノイズ y)。ノイズは 1/60 秒ごとに変わる決まった値(−1〜1)。`ShakeTime` を過ぎたら 0
- **弾み(UI のポップ)**:0 〜 1 の進み具合 p に対し、倍率 = 開始値から 1 へ、少し行き過ぎて戻る(ease-out-back、行き過ぎ 1.7)
- **粒**:i 番目の粒の向き = i × 360 / 個数 + ずらし(シードから)。位置 = 中心 + 向き × 速さ × t、速さはシードから 2.5〜4 unit/秒。不透明度 = 1 − t / 寿命
- **紙の切れはし**:i 番目は画面の上の決まった位置(シードから)から、1.2 秒で画面の下まで落ちる。左右に揺れながら回る

- **巻き戻しの残像(FX-09)**:k 番目(0〜1)の残像の位置 = 主人公の位置 + (0.8 × (k + 1) × (1 − p)², 0)、不透明度 = (0.28 − 0.12k) × (1 − p)。残像はマフラーと線のかすれを描かない。p = 経過時間 / `RewindPoseTime`
- **消しゴムのかす(FX-10)**:i 番目の初速は、後ろ上向き(角度 95〜150 度、シードから)に 1.5〜3 unit/秒に、主人公の走る速さの 0.85 倍を足す(主人公から見るとゆっくり後ろへ流れ、画面からすぐ消えない)。重力 20 unit/秒²で落ち、地面(y = 0)に着いたらそこで止まる。回転は 1 秒に 2 回転ほど(着地したら止まる)。最後の 0.3 秒で消える。形は、小さな点を3〜4個、曲がった線の上に少しずつ重ねて並べた「よじれた粒」(長さ 0.1〜0.18 unit)。色は消しゴム色と黒鉛の灰色を交互にする

### 出来事の知らせ方(RunRules)
- `Jumped`:そのフレームでプレイヤーが接地から空中に変わり、かつ上向きに動いたとき(先行入力のジャンプも含む)
- `Landed`:空中から接地に変わったとき(スキップ・巻き戻し・ラン開始の位置合わせは含まない)。PlayerController のジャンプ・着地の回数(`JumpCount` / `LandCount`)の変化で判定する
- `CoinPicked(位置)`:取ったコインの位置(コースの表示を消す `CoinCollected(id)` とは別)
- `GaugeFilled(新しいゲージの数)`:コインでゲージが増えたとき
- `RewindPoseTimer`:巻き戻したときに `RewindPoseTime` にし、ページめくり演出の後、走っている間に減らす(スキップの `SkipPoseTimer` と同じ)。残っている間、主人公は巻き戻しのポーズ(FX-09)

### 描き方
- 足元の線・点、コインの粒は `FxView` が持つスプライトを使い回す(最大 40 個)。描画順は主人公の手前(15)
- 画面の揺れは、カメラの位置に足すだけ(当たり判定には使わない、FX-08)
- 伸び縮みは `FlipView` のルートの scale に掛ける。足元を中心に伸び縮みさせる(足が地面から浮かない)

## 6.6 ページめくり演出(UI-06, FLOW-07)

| ファイル | 役割 | 種類 |
|---|---|---|
| `PageFlip.cs` | 各ページがいつめくれ始め、どこまでめくれたかを時間から計算する | 純粋ロジック |
| `PageCurl.cs` | 折り目の位置から、ページ上の各点が丸まった後どこに来るかを計算する(ページカール) | 純粋ロジック |
| `PageCurlGraphic.cs` | 1枚のページの表面・裏面・影を UI のメッシュとして描く | 表示 |
| `PageFlipEffect.cs` | ページの重なりと、めくり終わった後の「+10秒」の表示 | 表示 |

### タイミング
- めくれるのは直前の画面の1枚だけ(`FlipPageCount` = 1)。演出の開始と同時に動き始め、`FlipEffectDuration`(0.4秒)でめくれ終わる
- 複数枚にする場合(`FlipPageCount` > 1)は、ページ i(0 = いちばん上)が `i × 間隔` に動き始め、`FlipPageTime` でめくれ終わる。間隔 = (`FlipEffectDuration` − `FlipPageTime`) / (`FlipPageCount` − 1)。1枚のときは `FlipPageTime` = `FlipEffectDuration`
- 1枚の中では、折り目の動きを smoothstep でなめらかに加速・減速させる

### ページカール(PageCurl)
紙を半径 R の円筒に巻きつけるようにめくる。
- 折り目は直線で、その法線 n はめくる角の向き(スキップ:右下 n ∝ (1, −0.35)、巻き戻し:左下 n ∝ (−1, −0.35))
- 点 p の、折り目からの距離 d = (p − F)·n(F は折り目上の点、`fold` = F·n)
  - d ≤ 0:そのまま(平らな表面)
  - 0 < d < πR:円筒に巻きつく。角度 a = d / R、新しい距離 d' = R·sin a。a < π/2 は表面、a ≥ π/2 は裏面
  - d ≥ πR:裏返って平らに重なる。d' = −(d − πR)(裏面)
  - 新しい位置 = p + (d' − d)·n
- R = 画面の長い辺 × 0.06
- 折り目 `fold` は、ページのいちばん n 寄りの角(めくる角)から始まり、すべてが画面の外へ出るまで(いちばん反対側の角 − πR − R)動く

### 描き方(PageCurlGraphic)
- ページを 32 × 18 のマス目に分け、各点にページカールを適用する
- 三角形ごとに、頂点の角度 a の平均が π/2 未満なら表面、以上なら裏面として、別々のメッシュに振り分ける(裏面を上に重ねる)
- 表面:ページの絵(1枚目は直前の画面、2枚目以降は白紙)。丸まるほど暗くする(明るさ 1 → 0.75)
- 裏面:罫線がうっすら透けた紙。丸まりの頂点(a ≈ π/2)を明るく、平らに重なった部分(a = π)は少し暗く(0.9)して円筒らしく見せる
- 影:めくれて見えるようになった下のページの上に、丸まりの外側(折り目 + R)から幅 R × 2.5 で、濃さ 0.3 → 0 のぼかした帯を、折り目と平行に描く

### めくれるページ
- スキップ・巻き戻しが起きた瞬間に、カメラを一度だけ RenderTexture に描かせて、直前の画面をページの絵にする(UI は含まない)
- ページの下には、スキップ・巻き戻しを反映した新しい場面がそのまま見える
- ページは HUD より奥に置く。めくっている間も、時間やゲージが変わるのが見える

### ゲームを止める(FLOW-07)
- `RunRules` に「止める残り時間」を持たせ、スキップ・巻き戻しのときに `FlipEffectDuration` にする。残っている間の `Update` は、時間を減らすだけで何もしない

## 6.7 WebGL のページ(NFR-11, NFR-12)

- テンプレート:`Assets/WebGLTemplates/FlipRun/index.html`。ビルドの設定で `PROJECT:FlipRun` を選ぶ(`SkipRunBuild` が設定する)
- キャンバスは `position: fixed` でウィンドウ全体に広げる。Unity はキャンバスの大きさに合わせて描画の解像度を変えるので、サイズ変更にそのまま追従する
- 描画の解像度は、端末の画素密度(devicePixelRatio)を最大 2 に抑える(高密度の端末での負荷を下げる)
- 背景は紙の色(#FBF7EE)。読み込み中は画面の下寄りに、鉛筆色の枠の細いバーを出し、読み込みの進み具合で塗る。読み込みが終わったら消す
- ページの拡大縮小とスクロールを止め(viewport の設定、`touch-action: none`)、長押しの文字選択も止める
- `PlayerSettings.WebGL.dataCaching` は false(NFR-12)

### 配布先ごとのビルド
| 配布先 | 出力先 | 圧縮形式 | ページ | 作り方 |
|---|---|---|---|---|
| YouTube Playables(itch.io でも可) | `Builds/WebGL` | Disabled(Playables の必須要件) | 専用テンプレート(FlipRun) | `tools/build_webgl.sh`、メニュー「SkipRun > Build WebGL」 |
| unityroom | `Builds/unityroom` | **Gzip**(unityroom の必須要件)。Decompression Fallback はオフ、Development Build はオフ | unityroom が用意するページを使う(`Build` フォルダの4ファイルだけを上げる) | `tools/build_webgl.sh unityroom`、メニュー「SkipRun > Build WebGL (unityroom)」 |

## 6.75 性能の計測モード(DEV-01〜03、T-47)

| ファイル | 役割 | 種類 |
|---|---|---|
| `FrameStats.cs` | フレームの経過時間を集めて、平均 fps・落ちたフレームの割合(25ms 超)・いちばん遅いフレームを計算する | 純粋ロジック |
| `AutoPilot.cs` | RunRules の状態から、その瞬間の入力(TapResult)を決める自動プレイ | 純粋ロジック |
| `PerfMonitor.cs` | 計測モードの切り替え、表示(IMGUI。Unity 組み込みのフォントを使うので、同梱フォントのサブセットに影響しない)、コンソールへの出力 | 表示 |
| `Plugins/WebGL/Perf.jslib` | `performance.now()`(読み込み開始からの時間)、JS ヒープ(`performance.memory`、Chrome だけ)、WebAssembly のメモリの大きさをブラウザから読む | ブラウザ |

- 読み込み時間:最初のフレーム(タイトル画面が出た時点)の `performance.now()`。ページの読み込み開始(navigation start)からの時間なので、NFR-08 の「読み込み開始から操作できるまで」にあたる
- 自動プレイ:AD 壁の手前(速度 × 0.8 秒)でゲージがあればスキップ。次の障害物の中央に、ジャンプの滞空時間の半分で着く位置で跳ぶ。ミスしたらゲージがあれば巻き戻す。タイトルとゲームオーバーではタップする
- エディタやテストでは jslib を呼ばない(WebGL のビルドでだけ使う)

## 6.76 unityroom のスコアランキング(RANK-01〜04、T-49)

| ファイル | 役割 | 種類 |
|---|---|---|
| `RankingScore.cs` | 送るかどうかと、送る値(スコアの秒)を決める | 純粋ロジック |
| `UnityroomRanking.cs` | ゲームオーバーで unityroom に送る。全体が `#if UNITYROOM` の中にある | 表示(通信) |
| `Editor/SkipRunBuild.cs` | unityroom 用のビルドに定義 `UNITYROOM` を足し(`BuildPlayerOptions.extraScriptingDefines`)、キーのファイルを確かめる | エディタ |

- ライブラリ:`naichilab/unityroom-client-library` v0.9.6(Packages/manifest.json に git の URL で、タグを固定して入れる)。`UnityroomApiClient.Instance.SendScore(ボードNo, スコア, ScoreboardWriteMode.HighScoreDesc)` で送る。ライブラリは 6 秒に1回まで送り、失敗したら2回まで送り直す。エディタでは送らずにログを出すだけ
- `UnityroomApiClient` は MonoBehaviour で、キーは非公開のフィールド `HmacKey`。シーンはコードで組み立てるので、無効にした GameObject に部品を付け、キーを入れてから有効にする(`Awake` でキーを確かめるため)。キーはリフレクションで入れる(ライブラリのバージョンを固定しているので、フィールド名は変わらない)
- キーは `Resources/unityroom_hmac.txt` から読む。前後の空白は取り除く
- unityroom の管理画面での準備(ユーザーが行う):「API利用設定」で API を使う、「APIキー」で HMAC 認証用キーを発行、「スコアランキング」でスコアボードを作る(ボードNo 1、高い順)

## 6.77 YouTube Playables の SDK(YT-01〜11、T-30〜33)

| ファイル | 役割 | 種類 |
|---|---|---|
| `WebGLTemplates/FlipRun/index.html` | SDK をいちばん先に読み込む。`firstFrameReady`、言語・セーブ・音の取得、`onPause` / `onResume` / `onAudioEnabledChange` の登録をする。結果は `window.flipRunPlatform` に置き、一時停止と音の変化は `SendMessage` ですぐにゲームへ知らせる | ブラウザ |
| `Plugins/WebGL/Playables.jslib` | `window.flipRunPlatform` を読む、`gameReady` / `saveData` / `sendScore` を呼ぶ | ブラウザ |
| `SaveState.cs` | セーブの中身(ベストと案内の進み具合)と、文字列への変換・読み取り(YT-10) | 純粋ロジック |
| `SaveSlot.cs` | 読み込みが終わるまで保存しない、遅れて読み込めたらまとめて保存する、の判断(YT-09) | 純粋ロジック |
| `Platform.cs` | Playables の中か外かで、言語・保存先・音・一時停止・スコア送信を切り替える(GameObject 名 `Platform`。テンプレートの SendMessage の宛先) | 表示側 |

### 起動の流れ
1. ページ:SDK を読み込む → `IN_PLAYABLES_ENV` なら `firstFrameReady()`、`getLanguage()`・`loadData()`・`isAudioEnabled()` を始め、`onPause` などを登録する(Unity の読み込みと並行)
2. Unity:`GameManager.Awake` はカメラと紙の色だけ用意し、`Platform` の準備(言語・セーブがそろう、または `PlatformBootTimeout` 3秒)を待ってから、今までの組み立て(Init)をする
3. タイトル画面ができたら `gameReady()`
- `loadData` が `API_UNAVAILABLE` で失敗したら、0.5秒あけて最大3回やり直す。それでも失敗したら保存しない(YT-09)
- Playables の外:待たずにすぐ組み立てる。言語は英語(エディタは `editorLanguage`)、保存先は PlayerPrefs

### セーブの形(YT-10)
```
v=1
best=95.34
tutorial=5
```
- `best` は秒(小数第2位まで)、`tutorial` は ONB-01 のビット(ジャンプ 1、スキップ 2、巻き戻し 4)
- 読むとき:`v=` が無い・数字でない、行が `キー=値` でない、値が数字でない → その行を無視する。全部だめなら初期値

### 一時停止(YT-03)
- `Time.timeScale = 0`、`AudioListener.pause = true`、`OnDemandRendering.renderFrameInterval = 10`(描画を 1/10 に減らす)。GameManager は一時停止中、ルールも入力も進めない
- 再開:元に戻し、一時停止中に溜まったタップは捨てる

## 6.8 音(SOUND-01〜06)

| ファイル | 役割 | 種類 |
|---|---|---|
| `SfxSynth.cs` | 効果音の波形(-1〜1 の数の並び)を計算で作る。雑音は決まったシードから作るので、毎回同じ音になる | 純粋ロジック |
| `WavWriter.cs` | 波形を WAV ファイルにする(確認用。tools とエディタのメニューで使う) | 純粋ロジック |
| `AudioView.cs` | 起動時に効果音を AudioClip にし、AudioSource で鳴らす。BGM は `Resources/Audio/bgm` があれば鳴らす | 表示 |

- サンプリング周波数は 22,050 Hz(効果音には十分で、メモリと合成の時間を節約できる)
- どの効果音も、最大音量を 0.85 にそろえ、始まり 2 ms と終わり 15 ms をフェードする(SOUND-06)
- 音量:効果音 0.8、BGM 0.35。ミス画面と結果画面の間は BGM を半分にする(SOUND-05)
- コインの連続:前のコインから `CoinComboWindow`(0.6秒)以内なら段を1つ上げ(最大 7)、AudioSource の pitch を 2^(段/12) にする(SOUND-04)
- 同時に鳴らせる効果音は 6 つ(AudioSource を使い回す)
- YouTube の音声設定(YT-04)とは T-32 でつなぐ。そのための `AudioView.SetMuted` を用意しておく

## 6.9 初めて遊ぶ人への案内(ONB-01〜06)

| ファイル | 役割 | 種類 |
|---|---|---|
| `Tutorial.cs` | 3つの操作を覚えたかの記録と、今どの案内を出すかの判断 | 純粋ロジック |
| `Course.DistanceToNextObstacle` | 次のブロックか穴までの距離 | 純粋ロジック |
| `SaveData` | 覚えたかの記録を保存する(Playables では saveData に置き換える、T-33) | 表示側 |
| `GameUI` | 案内の文字・矢印・輪を出す | 表示 |

### 判断(Tutorial.Evaluate)
入力:状態、次の障害物までの距離、速度、AD 壁の警告が出ているか、ゲージの数。出力:出す案内(ジャンプ / スキップ / 巻き戻し)
- ジャンプ:覚えていない かつ プレイ中 かつ 距離 < 速度 × `JumpHintSeconds`
- スキップ:覚えていない かつ プレイ中 かつ AD 壁の警告が出ている かつ ゲージ ≥ 1
- 巻き戻し:覚えていない かつ ミス中 かつ ゲージ ≥ 1
- 覚えたかの記録は、RunRules の `Jumped` / `Seeked(Right)` / `Seeked(Left)` を受けて付ける
- 巻き戻しを覚えていない間は、`RunRules.MissWaitTime` を `RewindHintWaitTime` にする(ONB-04)

### 描き方
- ジャンプの案内:主人公の頭の上(ワールド座標で主人公の位置 + 2.4)をカメラで画面の位置に直し、そこに TXT-40 と、下向きの鉛筆の矢印を出す
- タップする場所の輪:鉛筆の丸(UIPencilLine)を2重にし、大きさ 0.6 → 1.2 倍、不透明度 1 → 0 を 1 秒に 1.5 回くり返す。スキップは画面の (0.75, 0.42)、巻き戻しは (0.25, 0.42)
- ゲージの案内:コイン数の下に TXT-43 を出し、2 秒で消す

## 7. パラメータ一覧

`Assets/_Project/Scripts/Tuning.cs` が正です。この表と食い違ったら、どちらかを直します。

| 名前 | 値 | 単位 | 説明 |
|---|---|---|---|
| SkipSeconds | 10 | 秒 | スキップ / 巻き戻しで動く時間 |
| BaseSpeed | 6 | unit/秒 | 開始時の速度 |
| Accel | 0.05 | unit/秒² | 加速度 |
| MaxSpeed | 12 | unit/秒 | 最高速度 |
| Gravity | 30 | unit/秒² | 重力 |
| JumpVelocity | 11 | unit/秒 | ジャンプの初速 |
| JumpBufferTime | 0.1 | 秒 | 先行入力を覚えておく時間 |
| CoyoteTime | 0.08 | 秒 | 足場から落ちた後もジャンプできる時間 |
| PlayerHalfWidth | 0.25 | unit | 当たり判定の半幅 |
| PlayerHeight | 1.5 | unit | 当たり判定の高さ |
| FallLimit | −1.5 | unit | これより下でミス |
| GaugeMax | 3 | 個 | ゲージの最大 |
| GaugeStart | 1 | 個 | 開始時のゲージ |
| CoinsPerGauge | 10 | 枚 | ゲージ1つに必要なコイン |
| InvincibleTime | 1 | 秒 | スキップ / 巻き戻し後の無敵時間 |
| MissWaitTime | 2 | 秒 | 巻き戻しの猶予 |
| ChunkLength | 16 | unit | チャンクの長さ |
| SafeChunks | 2 | 個 | 障害物を置かない最初のチャンク数 |
| AdFirstChunk | 8 | 番目 | AD 壁が初めて出うるチャンク |
| EasyTime | 25 | 秒 | 難しさが 0 のままの時間(低いブロックと狭い穴だけ) |
| RampTime | 120 | 秒 | EasyTime から、難しさが 1 になるまでの時間 |
| GapEasyMin / GapEasyMax | 1.3 / 2.2 | 秒 | 障害物の間隔の範囲(難しさ 0) |
| GapHardMin / GapHardMax | 0.9 / 1.0 | 秒 | 障害物の間隔の範囲(難しさ 1。COURSE-04 の 0.9秒を守る) |
| HoleRateEasy / HoleRateHard | 0.6 / 0.35 | 割合 | 障害物が穴になる割合(難しさ 0 / 1) |
| HighBlockRate | 0.6 | 割合 | 難しさ 1 のときの、高さ 1.3 のブロックの割合 |
| HoleAirMin / HoleAirMax | 0.15 / 0.72 | 秒 | 穴を越えるのにかかる時間(穴の幅 = 速度 × この秒数) |
| BlockWidthMax | 3.6 | unit | ブロックの幅の上限(難しさ 1) |
| AdGroupSize | 10 | 個 | AD 壁を1つ置くチャンクのまとまり |
| GroundDepth | 20 | unit | 地面の描画の厚み(9:32 で最も引いたときも画面の下端まで届く) |
| ViewAheadSeconds | 1.2 | 秒 | 前方に見せる距離(速度 × この秒数) |
| ViewBehind | 2.5 | unit | プレイヤーの後方に見せる距離 |
| ViewBelow | 1.5 | unit | 地面より下に見せる距離 |
| ViewAbove | 6 | unit | 地面より上に見せる距離 |
| GroundScreenY | 0.25 | 割合 | 地面の画面上の縦位置 |
| AdWarningSeconds | 2.5 | 秒 | AD 壁の警告を出し始める時間 |
| DoubleTapTime | 0.3 | 秒 | ダブルタップとみなす間隔 |
| BoilFps | 8 | 回/秒 | 線のゆらぎを描き直す回数 |
| WobbleAmp | 0.012 | unit | 線のゆらぎの大きさ |
| RunCycleRate | 1.2 | rad/unit | 走りのサイクルの速さ(速度 1 あたり) |
| PoseBlendRate | 20 | 1/秒 | ポーズの補間の速さ |
| ScarfSegments | 7 | 点 | マフラーの点の数 |
| BlinkPerSecond | 3 | 回/秒 | 無敵中の点滅の回数(A11Y-03 の上限) |
| FlipPageCount | 1 | 枚 | ページめくり演出でめくれるページ数 |
| FlipEffectDuration | 0.4 | 秒 | ページめくり演出の長さ(この間ゲームを止める) |
| FlipPageTime | 0.4 | 秒 | 1枚がめくれるのにかかる時間(1枚のときは演出の長さと同じ) |
| CurlRadiusRatio | 0.06 | 割合 | ページが丸まる円筒の半径(画面の長い辺に対する割合) |
| SeekTextTime | 0.6 | 秒 | 「+10秒」の表示がフェードアウトするまでの時間 |
| SquashTime | 0.15 | 秒 | ジャンプ・着地の伸び縮みが元に戻る時間 |
| ShakeAmplitude | 0.15 | unit | ミスの画面の揺れの大きさ |
| ShakeTime | 0.25 | 秒 | ミスの画面の揺れが収まる時間 |
| MissPanelDelay | 0.15 | 秒 | ミス画面が出るまでの間 |
| CoinComboWindow | 0.6 | 秒 | コインの音が高くなっていく、続けて取ったとみなす間隔 |
| JumpHintSeconds | 1.2 | 秒 | ジャンプの案内を出し始める、次の障害物までの時間 |
| RewindHintWaitTime | 4 | 秒 | 巻き戻しを覚えるまでの、ミス画面で待つ時間 |
| RewindPoseTime | 0.5 | 秒 | 巻き戻しのポーズと残像の長さ(FX-09) |
| DoodleSpacing | 9 | unit | 落書きを置くかどうか決める区画の幅(VISUAL-19) |
| DoodleMinY / DoodleMaxY | 3.8 / 7.5 | unit | 落書きを置く高さの範囲 |
| DoodleRateEasy / DoodleRateHard | 0.3 / 0.8 | 割合 | 区画に落書きを置く割合(難しさ 0 / 1) |
| DoodleAlpha | 0.4 | 不透明度 | 落書きの濃さ |
| ShowThroughAlpha | 0.08 | 不透明度 | 裏写りの濃さ(VISUAL-20) |
| ShowThroughParallax | 0.5 | 倍 | 裏写りが流れる速さ(コースに対する倍率) |
| CrumbLife | 1.2 | 秒 | 消しゴムのかすが消えるまでの時間(FX-10) |
| RankBoardNo | 1 | 番 | unityroom のスコアボードの番号(RANK-01) |
| PlatformBootTimeout | 3 | 秒 | Playables で、言語とセーブを待つ最長の時間(YT-02) |
| SkipPoseTime | 0.35 | 秒 | スキップポーズの長さ(RunRules 内) |
| GameOverInputDelay | 0.6 | 秒 | 結果画面で入力を受け付けない時間(RunRules 内) |
| NoGaugeMissTime | 0.8 | 秒 | ゲージ0でミスしたときの表示時間(RunRules 内) |

## 8. テスト方針

### テストの種類
| 種類 | 対象 | 方法 |
|---|---|---|
| EditMode テスト | Timeline、Course、PlayerController、ルール、入力判定 | Unity Test Framework。Test Runner で数秒で回る |
| 描画の確認 | 演出やコースの見た目 | `tools/capture/capture.sh page-flip` / `course` / `ui` / `fx`:プロジェクトを複製し、バッチモードの Unity で実際に描画して、時間ごとのコマを画像に並べる。開いている Unity には触れない |
| 目視確認 | 見た目・演出・手触り | `03_tasks.md` の確認チェックリストに沿って Play で確認 |
| 実機確認 | iPhone の Safari での動作・性能 | WebGL ビルドを公開して確認 |

### テストのための設計変更(T-10, T-14, T-15 で実施済み。4 は未実施)
1. **アセンブリを分ける**:`Scripts/SkipRun.asmdef`(本体)、`Scripts/Editor/SkipRun.Editor.asmdef`(エディタ専用)、`Tests/EditMode/SkipRun.Tests.EditMode.asmdef`(テスト)
2. **ルールを `RunRules` クラスに切り出す**:今 GameManager にある「t・ゲージ・コイン・無敵・状態遷移」を、MonoBehaviour ではない純粋なクラスに移す。GameManager は入力を渡して表示を更新するだけにする。SKIP / REWIND / GAUGE / MISS / SCORE の要件は、このクラスに対してテストする。
3. **入力判定を時刻の注入で分ける**:`TapInput` の判定部分を `TapDetector.Register(time, side)` のような形にし、`UnityEngine.Input` を読む部分と分ける。INPUT-02〜04 をテストできるようにする。
4. **保存先を差し替えられるようにする**:`ISaveStore` を作り、PlayerPrefs 版と Playables 版を切り替える(YT-05)。
