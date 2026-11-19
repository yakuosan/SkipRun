namespace SkipRun
{
    // ゲームバランスの調整値をまとめた場所。数値を変えて遊び心地を調整する
    public static class Tuning
    {
        // スキップ / 巻き戻しで動く時間(秒)
        public const float SkipSeconds = 10f;

        // 走る速度(units/秒)。時間とともに加速し MaxSpeed で頭打ち
        public const float BaseSpeed = 6f;
        public const float Accel = 0.05f;
        public const float MaxSpeed = 12f;

        // ジャンプ
        public const float Gravity = 30f;
        public const float JumpVelocity = 11f;
        public const float JumpBufferTime = 0.1f;  // 先行入力を覚えておく時間(MOVE-07)
        public const float CoyoteTime = 0.08f;     // 足場から落ちた後もジャンプできる時間(MOVE-08)

        // プレイヤーの当たり判定
        public const float PlayerHalfWidth = 0.25f;
        public const float PlayerHeight = 1.5f;
        public const float FallLimit = -1.5f;

        // タイムゲージ
        public const int GaugeMax = 3;
        public const int GaugeStart = 1;
        public const int CoinsPerGauge = 10;

        // ミス・無敵
        public const float InvincibleTime = 1f;
        public const float MissWaitTime = 2f;

        // コース生成
        public const float ChunkLength = 16f;
        public const int SafeChunks = 2;     // 最初の何チャンクを障害物なしにするか
        public const int AdFirstChunk = 8;   // AD 壁が初登場するチャンク
        public const int AdGroupSize = 10;   // AD 壁はこのチャンク数ごとに1回
        // 難しさの上がり方(COURSE-06、02_design 4章)。時刻はスキップせずに走ったときにその場所に着く時刻
        public const float EasyTime = 25f;          // ここまでは低いブロックと狭い穴だけ
        public const float RampTime = 120f;         // EasyTime からこの秒数で、いちばん難しくなる
        public const float GapEasyMin = 1.3f;       // 障害物の間隔(秒)の範囲。いちばんやさしいとき
        public const float GapEasyMax = 2.2f;
        public const float GapHardMin = 0.9f;       // いちばん難しいとき(COURSE-04 の 0.9 秒は守る)
        public const float GapHardMax = 1.0f;
        public const float HoleRateEasy = 0.6f;     // 障害物が穴になる割合
        public const float HoleRateHard = 0.35f;
        public const float HighBlockRate = 0.6f;    // いちばん難しいときの、高いブロックの割合
        public const float HoleAirMin = 0.15f;      // 穴の幅を、越えるのにかかる時間(秒)で決める
        public const float HoleAirMax = 0.72f;
        public const float BlockWidthMax = 3.6f;    // いちばん難しいときのブロックの幅の上限
        public const float GroundDepth = 20f;  // 縦長画面でカメラを引いても地面の下が途切れない深さ

        // 画面(02_design「画面の配置(カメラ)」)
        public const float ViewAheadSeconds = 1.2f; // 前方に見せる距離 = 速度 × この秒数
        public const float ViewBehind = 2.5f;       // プレイヤーの後方に見せる距離
        public const float ViewBelow = 1.5f;        // 地面より下に見せる距離
        public const float ViewAbove = 6f;          // 地面より上に見せる距離
        public const float GroundScreenY = 0.25f;   // 地面の高さ(画面下端=0, 上端=1)
        public const float AdWarningSeconds = 2.5f;

        // 背景の落書きと裏写り(02_design 6.56)
        public const float DoodleSpacing = 9f;         // 落書きを置くかどうか決める区画の幅
        public const float DoodleMinY = 3.8f;          // ジャンプで届く高さ(約3.5)より上
        public const float DoodleMaxY = 7.5f;
        public const float DoodleRateEasy = 0.3f;      // 区画に落書きを置く割合(難しさ 0)
        public const float DoodleRateHard = 0.8f;      // 同(難しさ 1)
        public const float DoodleAlpha = 0.4f;
        public const float ShowThroughAlpha = 0.08f;   // 裏写りの濃さ
        public const float ShowThroughParallax = 0.5f; // 裏写りが流れる速さ(コースに対する倍率)

        // YouTube Playables(YT-02):言語とセーブを待つ最長の時間
        public const float PlatformBootTimeout = 3f;

        // unityroom のスコアランキング(RANK-01)
        public const int RankBoardNo = 1;

        // 入力
        public const float DoubleTapTime = 0.3f;

        // 主人公の描画(02_design 6.5)
        public const int BoilFps = 8;              // 線のゆらぎを描き直す回数(回/秒)
        public const float WobbleAmp = 0.012f;     // 線のゆらぎの大きさ
        public const float RunCycleRate = 1.2f;    // 走りのサイクルの速さ(速度 1 あたり rad)
        public const float PoseBlendRate = 20f;    // ポーズの補間の速さ
        public const int ScarfSegments = 7;        // マフラーの点の数
        public const float BlinkPerSecond = 3f;    // 無敵中の点滅の回数(A11Y-03 の上限)

        // ページめくり演出(02_design 6.6)
        public const int FlipPageCount = 1;            // めくれるページ数(直前の画面の1枚だけ)
        public const float FlipEffectDuration = 0.4f;  // 演出の長さ。この間ゲームを止める(FLOW-07)
        public const float FlipPageTime = 0.4f;        // 1枚がめくれる時間(1枚のときは演出の長さと同じ)
        public const float CurlRadiusRatio = 0.06f;    // ページが丸まる半径(画面の長い辺に対する割合)
        public const float SeekTextTime = 0.6f;        // 「+10秒」が消えるまでの時間

        // 手触りの演出(02_design 6.59)
        public const float SquashTime = 0.15f;         // ジャンプ・着地の伸び縮みが元に戻る時間
        public const float ShakeAmplitude = 0.15f;     // ミスの画面の揺れの大きさ
        public const float ShakeTime = 0.25f;          // ミスの画面の揺れが収まる時間
        public const float MissPanelDelay = 0.15f;     // ミス画面が出るまでの間
        public const float RewindPoseTime = 0.5f;      // 巻き戻しのポーズと残像の長さ(FX-09)
        public const float CrumbLife = 1.2f;           // 消しゴムのかすが消えるまでの時間(FX-10)

        // 音(02_design 6.8)
        public const float CoinComboWindow = 0.6f;     // コインの音が高くなっていく、続けて取ったとみなす間隔

        // 初めて遊ぶ人への案内(02_design 6.9)
        public const float JumpHintSeconds = 1.2f;     // ジャンプの案内を出し始める、次の障害物までの時間
        public const float RewindHintWaitTime = 4f;    // 巻き戻しを覚えるまでの、ミス画面で待つ時間
    }
}
