using UnityEngine;

namespace SkipRun
{
    // 部品の組み立てと表示の更新。ルールは RunRules が持つ。シーンにはこのコンポーネントとカメラだけあれば動く
    public class GameManager : MonoBehaviour
    {
        readonly TapInput input = new TapInput();

        // 日本語の表示確認用(エディタのみ)。ビルドでは Playables の getLanguage で決め、Playables の外は英語(UI-09、YT-11)
        [SerializeField] Language editorLanguage = Language.English;

        RunRules rules;
        Camera cam;
        Platform platform;
        bool initialized;

        // PlayMode テストから自動操作するための差し替え口(T-24)。null なら実際の入力を読む
        public System.Func<TapResult> InputOverride;
        public RunRules Rules => rules;
        CourseView courseView;
        PaperBackground paper;
        BackgroundView background;
        FlipView figure;
        readonly FlipView[] ghosts = new FlipView[FxMath.RewindGhostCount]; // 巻き戻しの残像(FX-09)
        GameUI ui;
        FxView fx;
        AudioView audioView;
        RenderTexture snapshot;
        Tutorial tutorial;
        bool gaugeToastShown;

        // 手触りの演出(FX)。見た目だけで、判定には使わない(FX-08)
        float squashStart = -99f, squashX = 1f, squashY = 1f;
        float shakeStart = -99f;
        float missPanelAt = -1f;

        void Awake()
        {
            Application.targetFrameRate = 60;
#if UNITY_EDITOR
            Texts.Current = editorLanguage;
#endif

            cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.orthographic = true;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Paper;

            // Playables では言語とセーブがそろうのを待ってから組み立てる(YT-02)。外ではすぐ組み立てる
            platform = new GameObject("Platform").AddComponent<Platform>();
            if (platform.Ready) Init();
        }

        // 部品を組み立て、タイトル画面を出す
        void Init()
        {
            initialized = true;
            if (platform.InPlayables) Texts.Current = platform.Language;

            paper = new GameObject("Paper").AddComponent<PaperBackground>();
            background = new GameObject("Background").AddComponent<BackgroundView>();
            courseView = new GameObject("Course").AddComponent<CourseView>();
            figure = new GameObject("Player").AddComponent<FlipView>();
            for (int k = 0; k < ghosts.Length; k++)
            {
                ghosts[k] = new GameObject("RewindGhost").AddComponent<FlipView>();
                ghosts[k].MakeGhost();
                ghosts[k].gameObject.SetActive(false);
            }
            fx = new GameObject("Fx").AddComponent<FxView>();
            audioView = gameObject.AddComponent<AudioView>();
            var perf = gameObject.AddComponent<PerfMonitor>();
            ui = new GameObject("UI", typeof(RectTransform)).AddComponent<GameUI>();

            rules = new RunRules(SaveData.LoadBest(), () => Random.Range(int.MinValue, int.MaxValue));
#if UNITYROOM
            UnityroomRanking.Setup();
#endif
            tutorial = SaveData.LoadTutorial();
            rules.MissWaitTime = tutorial.MissWaitTime;
            rules.RunStarted += () =>
            {
                courseView.Init(rules.Course, rules.IsCollected);
                background.Init(rules.Course.Seed);
            };
            rules.CoinCollected += courseView.HideCoin;
            rules.Seeked += side =>
            {
                missPanelAt = -1f;
                ui.HideMiss();
                ui.PlayPageFlip(side, CaptureScreen());
                audioView.Play(side == Side.Right ? Sfx.Skip : Sfx.Rewind);
                if (side == Side.Right) Learn(ref tutorial.SkipLearned);
                else
                {
                    Learn(ref tutorial.RewindLearned);
                    // 消しゴムのかすは、ページがめくれ終わってからはじける(FX-10)
                    fx.EraserCrumbs(new Vector2(rules.PlayerX, 0.9f), Time.time + Tuning.FlipEffectDuration, Timeline.Speed(rules.Time));
                }
            };
            rules.Missed += () =>
            {
                // 当たった瞬間が見えるよう、画面を揺らしてから少し遅れてミス画面を出す(FX-05)
                shakeStart = Time.time;
                missPanelAt = Time.unscaledTime + Tuning.MissPanelDelay;
                audioView.Play(Sfx.Miss);
                audioView.SetDucked(true);
            };
            rules.Jumped += () =>
            {
                fx.JumpMarks(new Vector2(rules.PlayerX, rules.Player.Y), Time.time);
                StartSquash(0.9f, 1.15f);
                audioView.Play(Sfx.Jump);
                Learn(ref tutorial.JumpLearned);
            };
            rules.Landed += () =>
            {
                fx.LandDust(new Vector2(rules.PlayerX, 0f), Time.time);
                StartSquash(1.15f, 0.8f);
                audioView.Play(Sfx.Land);
            };
            rules.CoinPicked += position =>
            {
                fx.CoinBurst(position, Time.time);
                ui.PopCoin();
                audioView.PlayCoin(Time.time);
            };
            rules.GaugeFilled += gauge =>
            {
                ui.PopGauge(gauge - 1);
                audioView.Play(Sfx.Gauge);
                // スキップを覚える前に初めてゲージが溜まったら、使い方を短く知らせる(ONB-05)
                if (!tutorial.SkipLearned && !gaugeToastShown)
                {
                    gaugeToastShown = true;
                    ui.ShowGaugeToast();
                }
            };
            rules.GameEnded += () =>
            {
                missPanelAt = -1f;
                ui.HideMiss();
                if (rules.IsNewBest) SaveData.SaveBest(rules.Best);
                platform.SendScore(rules.Score); // YouTube のスコア(YT-06)
#if UNITYROOM
                UnityroomRanking.Send(rules.Score); // unityroom のランキング(RANK-01)
#endif
                audioView.Play(rules.IsNewBest ? Sfx.NewBest : Sfx.GameOver);
                audioView.SetDucked(true);
                ui.ShowGameOver(rules.Score, rules.Best, rules.IsNewBest);
            };

            courseView.Init(rules.Course, rules.IsCollected);
            background.Init(rules.Course.Seed);
            ui.ShowTitle(true);
            // 計測モードの自動プレイ(DEV-03)
            if (perf.Bot && InputOverride == null) InputOverride = () => AutoPilot.Decide(rules);
            perf.Context = () => $"state={rules.State} t={rules.Time:F1} chunk={Course.ChunkIndexAt(rules.PlayerX)} freeze={rules.FreezeTimer:F2}";
            platform.GameReady();
        }

        void Update()
        {
            if (!initialized)
            {
                if (platform.Ready) Init();
                return;
            }
            // YouTube の一時停止中は、ルールも入力も進めない(YT-03)。その間のタップは読み捨てる
            if (platform.Paused)
            {
                input.Poll();
                return;
            }

            // 処理落ちしたフレームで障害物をすり抜けないように上限をかける(NFR-05)
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);

            var previous = rules.State;
            rules.Update(dt, InputOverride != null ? InputOverride() : input.Poll());
            if (previous != RunState.Running && rules.State == RunState.Running)
            {
                // タイトルや結果画面からプレイを始めた(巻き戻しは Seeked で鳴らす)
                if (previous != RunState.Miss) audioView.Play(Sfx.Start);
                audioView.StartBgm();
                audioView.SetDucked(false);
            }
            if (previous == RunState.Title && rules.State == RunState.Running) ui.ShowTitle(false);
            if (previous == RunState.GameOver && rules.State == RunState.Running) ui.HideGameOver();
            if (missPanelAt >= 0f && Time.unscaledTime >= missPanelAt)
            {
                missPanelAt = -1f;
                if (rules.State == RunState.Miss) ui.ShowMiss(rules.Gauge > 0);
            }
            if (rules.State == RunState.Miss && rules.Gauge > 0) ui.SetMissTimer(rules.MissTimeRatio);

            UpdateView(dt);
        }

        // 操作を初めて成功したら記録して保存する(ONB-01)
        void Learn(ref bool learned)
        {
            if (learned) return;
            learned = true;
            rules.MissWaitTime = tutorial.MissWaitTime;
            SaveData.SaveTutorial(tutorial);
        }

        void StartSquash(float scaleX, float scaleY)
        {
            squashStart = Time.time;
            squashX = scaleX;
            squashY = scaleY;
        }

        // 直前の画面を、ページめくり演出の1枚目のページにする(UI は含まない)。
        // スキップ・巻き戻しは RunRules.Update の中で起きるので、まだ前のフレームの位置で描かれる
        Texture CaptureScreen()
        {
            // カメラの描画先の大きさに合わせる(ふつうは画面と同じ。録画では縦長の画像に描くので、画面とは違う)
            int width = Mathf.Max(1, cam.pixelWidth / 2);
            int height = Mathf.Max(1, cam.pixelHeight / 2);
            if (snapshot == null || snapshot.width != width || snapshot.height != height)
            {
                if (snapshot != null) Destroy(snapshot);
                snapshot = new RenderTexture(width, height, 16);
            }
            var previous = cam.targetTexture;
            cam.targetTexture = snapshot;
            cam.Render();
            cam.targetTexture = previous;
            return snapshot;
        }

        void OnDestroy()
        {
            if (snapshot != null) Destroy(snapshot);
        }

        // 巻き戻しの残像:主人公の前から近づきながら消える(FX-09)
        void UpdateGhosts(float dt, float x, float y, float runSpeed)
        {
            bool show = rules.State == RunState.Running && rules.RewindPoseTimer > 0f;
            float p = 1f - rules.RewindPoseTimer / Tuning.RewindPoseTime;
            for (int k = 0; k < ghosts.Length; k++)
            {
                var g = FxMath.RewindGhost(k, p);
                bool visible = show && g.Alpha > 0.01f;
                if (ghosts[k].gameObject.activeSelf != visible) ghosts[k].gameObject.SetActive(visible);
                if (!visible) continue;
                ghosts[k].transform.position = new Vector3(x + g.Offset, y, 0.1f);
                ghosts[k].Animate(dt, FlipPoseKind.Rewind, runSpeed, false, Time.time + k * 0.05f);
                ghosts[k].SetAlpha(g.Alpha);
            }
        }

        void UpdateView(float dt)
        {
            var player = rules.Player;
            float x = rules.PlayerX;
            figure.transform.position = new Vector3(x, player.Y, 0f);

            bool running = rules.State == RunState.Running;
            FlipPoseKind pose;
            if (rules.State == RunState.Title) pose = FlipPoseKind.Idle;
            else if (rules.State == RunState.Miss || rules.State == RunState.GameOver) pose = FlipPoseKind.Miss;
            else if (rules.SkipPoseTimer > 0f) pose = FlipPoseKind.Skip;
            else if (rules.RewindPoseTimer > 0f) pose = FlipPoseKind.Rewind;
            else if (!player.Grounded) pose = FlipPoseKind.Jump;
            else pose = FlipPoseKind.Run;
            float runSpeed = running ? Timeline.Speed(rules.Time) : 0f;
            figure.Animate(dt, pose, runSpeed, running && rules.Invincible, Time.time);
            // ジャンプ・着地の伸び縮み。足元を中心に伸び縮みさせる(FX-01, FX-02)
            float squashT = Time.time - squashStart;
            figure.transform.localScale = new Vector3(FxMath.Squash(squashT, squashX), FxMath.Squash(squashT, squashY), 1f);
            UpdateGhosts(dt, x, player.Y, runSpeed);
            fx.Tick(Time.time);

            // 画面比率は毎フレーム読み直すので、ウィンドウのサイズが変わっても次のフレームで追従する
            var frame = CameraFraming.Compute(x, cam.aspect, Timeline.Speed(rules.Time));
            cam.orthographicSize = frame.HalfHeight;
            var shake = FxMath.Shake(Time.time - shakeStart, 7);
            cam.transform.position = new Vector3(frame.CenterX + shake.x, frame.CenterY + shake.y, -10f);
            courseView.Refresh(frame.Left - 2f, frame.Right + 2f, Time.time);
            paper.Refresh(frame);
            background.Refresh(frame, Time.time);

            bool adAhead = running &&
                           rules.Course.DistanceToNextAdWall(x) < Timeline.Speed(rules.Time) * Tuning.AdWarningSeconds;
            ui.SetHud(rules.Time, rules.Best, rules.Gauge, rules.Coins, adAhead);

            // 初めて遊ぶ人への案内(ONB-02〜04)
            var hint = tutorial.Evaluate(rules.State, rules.Course.DistanceToNextObstacle(x), Timeline.Speed(rules.Time), adAhead, rules.Gauge);
            var jumpAt = cam.WorldToViewportPoint(new Vector3(x, player.Y + 2.4f, 0f));
            ui.SetHint(hint, jumpAt);
        }
    }
}
