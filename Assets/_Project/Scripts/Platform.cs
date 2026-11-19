using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SkipRun
{
    // YouTube Playables の中か外かで、言語・保存先・音・一時停止・スコア送信を切り替える(YT-01〜11、02_design 6.77)。
    // ページ側(テンプレート)が SDK を呼んで window.flipRunPlatform に結果を置き、ここはそれを読む。
    // 一時停止と音の変化は、テンプレートから SendMessage("Platform", ...) ですぐに届く
    public class Platform : MonoBehaviour
    {
        const int PausedFrameInterval = 10; // 一時停止中は描画を 1/10 に減らす

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int PfInPlayables();
        [DllImport("__Internal")] static extern string PfLanguage();
        [DllImport("__Internal")] static extern int PfAudioEnabled();
        [DllImport("__Internal")] static extern int PfPaused();
        [DllImport("__Internal")] static extern int PfLoadState();
        [DllImport("__Internal")] static extern string PfLoadedData();
        [DllImport("__Internal")] static extern void PfGameReady();
        [DllImport("__Internal")] static extern void PfSaveData(string data);
        [DllImport("__Internal")] static extern void PfSendScore(int score);
#else
        // エディタやほかのプラットフォームは Playables の外(YT-07)
        static int PfInPlayables() => 0;
        static string PfLanguage() => "";
        static int PfAudioEnabled() => 1;
        static int PfPaused() => 0;
        static int PfLoadState() => 1;
        static string PfLoadedData() => "";
        static void PfGameReady() { }
        static void PfSaveData(string data) { }
        static void PfSendScore(int score) { }
#endif

        public static Platform Instance { get; private set; }

        public bool InPlayables { get; private set; }
        public bool Ready { get; private set; }
        public bool Paused { get; private set; }
        public SaveSlot Slot { get; private set; }

        bool loadHandled;
        bool gameReadySent;
        float startedAt;

        void Awake()
        {
            Instance = this;
            InPlayables = PfInPlayables() == 1;
            Slot = new SaveSlot(needsLoad: InPlayables);
            startedAt = Time.realtimeSinceStartup;
            if (!InPlayables)
            {
                Ready = true;
                return;
            }
            ApplyAudio(PfAudioEnabled() == 1);
            ApplyPause(PfPaused() == 1);
            Poll();
        }

        void Update()
        {
            if (InPlayables) Poll();
        }

        // 言語とセーブがそろうか、待ち時間が過ぎたら準備完了(YT-02)。セーブは待ち時間の後に届いても受け取る
        void Poll()
        {
            if (!loadHandled)
            {
                int state = PfLoadState();
                if (state == 1)
                {
                    loadHandled = true;
                    var write = Slot.OnLoaded(PfLoadedData());
                    if (write != null) PfSaveData(write);
                }
                else if (state == 2)
                {
                    loadHandled = true;
                    Slot.OnLoadFailed();
                    Debug.LogWarning("[Platform] loadData に失敗したので、このプレイでは保存しない");
                }
            }
            if (!Ready && ((loadHandled && PfLanguage() != "") || Time.realtimeSinceStartup - startedAt > Tuning.PlatformBootTimeout))
            {
                Ready = true;
            }
        }

        // Playables の言語(YT-11)。まだ届いていなければ英語
        public Language Language => Texts.FromLanguageTag(InPlayables ? PfLanguage() : "");

        // タイトル画面ができて操作できるようになったら、1回だけ(YT-02)
        public void GameReady()
        {
            if (!InPlayables || gameReadySent) return;
            gameReadySent = true;
            PfGameReady();
        }

        // 今のセーブを書く。読み込み前なら、読み込み後にまとめて書く(YT-09)
        public void WriteSave()
        {
            var data = Slot.Save();
            if (data != null) PfSaveData(data);
        }

        public void SendScore(float score)
        {
            if (InPlayables && PlayablesScore.ShouldSend(score)) PfSendScore(PlayablesScore.Value(score));
        }

        // ---------- テンプレートから SendMessage で届く ----------

        void OnYtPause()
        {
            ApplyPause(true);
            WriteSave(); // 一時停止のときにセーブする(IN-6.3)
        }

        void OnYtResume() => ApplyPause(false);

        void OnYtAudio(string enabled) => ApplyAudio(enabled == "1");

        // 時間・入力・音を止め、描画を減らす(YT-03)。入力は GameManager が Paused を見て止める
        void ApplyPause(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            OnDemandRendering.renderFrameInterval = paused ? PausedFrameInterval : 1;
        }

        static void ApplyAudio(bool enabled) => AudioListener.volume = enabled ? 1f : 0f; // YT-04
    }
}
