using UnityEngine;

namespace SkipRun
{
    // 部品の組み立てと表示の更新。ルールは RunRules が持つ。シーンにはこのコンポーネントとカメラだけあれば動く
    public class GameManager : MonoBehaviour
    {
        readonly TapInput input = new TapInput();

        // 日本語の表示確認用(エディタのみ)。ビルドでは Playables の getLanguage で決める(T-30 で対応、それまでは英語)
        [SerializeField] Language editorLanguage = Language.English;

        RunRules rules;
        Camera cam;

        // PlayMode テストから自動操作するための差し替え口(T-24)。null なら実際の入力を読む
        public System.Func<TapResult> InputOverride;
        public RunRules Rules => rules;
        CourseView courseView;
        PaperBackground paper;
        FlipView figure;
        GameUI ui;
        RenderTexture snapshot;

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
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Paper;

            paper = new GameObject("Paper").AddComponent<PaperBackground>();
            courseView = new GameObject("Course").AddComponent<CourseView>();
            figure = new GameObject("Player").AddComponent<FlipView>();
            ui = new GameObject("UI", typeof(RectTransform)).AddComponent<GameUI>();

            rules = new RunRules(SaveData.LoadBest(), () => Random.Range(int.MinValue, int.MaxValue));
            rules.RunStarted += () => courseView.Init(rules.Course, rules.IsCollected);
            rules.CoinCollected += courseView.HideCoin;
            rules.Seeked += side =>
            {
                ui.HideMiss();
                ui.PlayPageFlip(side, CaptureScreen());
            };
            rules.Missed += () => ui.ShowMiss(rules.Gauge > 0);
            rules.GameEnded += () =>
            {
                ui.HideMiss();
                if (rules.IsNewBest) SaveData.SaveBest(rules.Best);
                ui.ShowGameOver(rules.Score, rules.Best, rules.IsNewBest);
            };

            courseView.Init(rules.Course, rules.IsCollected);
            ui.ShowTitle(true);
        }

        void Update()
        {
            // 処理落ちしたフレームで障害物をすり抜けないように上限をかける(NFR-05)
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);

            var previous = rules.State;
            rules.Update(dt, InputOverride != null ? InputOverride() : input.Poll());
            if (previous == RunState.Title && rules.State == RunState.Running) ui.ShowTitle(false);
            if (previous == RunState.GameOver && rules.State == RunState.Running) ui.HideGameOver();
            if (rules.State == RunState.Miss && rules.Gauge > 0) ui.SetMissTimer(rules.MissTimeRatio);

            UpdateView(dt);
        }

        // 直前の画面を、ページめくり演出の1枚目のページにする(UI は含まない)。
        // スキップ・巻き戻しは RunRules.Update の中で起きるので、まだ前のフレームの位置で描かれる
        Texture CaptureScreen()
        {
            int width = Mathf.Max(1, Screen.width / 2);
            int height = Mathf.Max(1, Screen.height / 2);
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
            else if (!player.Grounded) pose = FlipPoseKind.Jump;
            else pose = FlipPoseKind.Run;
            float runSpeed = running ? Timeline.Speed(rules.Time) : 0f;
            figure.Animate(dt, pose, runSpeed, running && rules.Invincible, Time.time);

            // 画面比率は毎フレーム読み直すので、ウィンドウのサイズが変わっても次のフレームで追従する
            var frame = CameraFraming.Compute(x, cam.aspect, Timeline.Speed(rules.Time));
            cam.orthographicSize = frame.HalfHeight;
            cam.transform.position = new Vector3(frame.CenterX, frame.CenterY, -10f);
            courseView.Refresh(frame.Left - 2f, frame.Right + 2f, Time.time);
            paper.Refresh(frame);

            bool adAhead = running &&
                           rules.Course.DistanceToNextAdWall(x) < Timeline.Speed(rules.Time) * Tuning.AdWarningSeconds;
            ui.SetHud(rules.Time, rules.Best, rules.Gauge, rules.Coins, adAhead);
        }
    }
}
