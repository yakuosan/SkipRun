using System.Runtime.InteropServices;
using UnityEngine;

namespace SkipRun
{
    // 性能の計測モード(DEV-01〜03、02_design 6.75)。計測モードでないときは何もしない
    public class PerfMonitor : MonoBehaviour
    {
        const float WindowSeconds = 60f; // 統計を区切る間隔
        const float LogInterval = 10f;
        const float WarmUp = 1f;         // 起動直後(音の合成などの準備)は数えない

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double PerfNowMs();
        [DllImport("__Internal")] static extern double PerfJsHeapMB();
        [DllImport("__Internal")] static extern double PerfWasmMB();
#else
        static double PerfNowMs() => Time.realtimeSinceStartupAsDouble * 1000.0;
        static double PerfJsHeapMB() => -1.0;
        static double PerfWasmMB() => -1.0;
#endif

        readonly FrameStats current = new FrameStats();
        readonly PerfToggle toggle = new PerfToggle();
        FrameStats last; // 区切りの済んだ直前の 60 秒
        bool active;
        bool bot;
        float loadSeconds = -1f;
        float startupAt;
        float nextLog;
        int windowIndex;
        GUIStyle style;

        public bool Bot => bot;
        // 遅いフレームのときに一緒に書く、ゲームの状況(GameManager が渡す)
        public System.Func<string> Context;

        void Awake()
        {
            string url = Application.absoluteURL ?? "";
            active = url.Contains("perf=1");
            bot = active && url.Contains("bot=1");
        }

        void Update()
        {
            // 最初のフレーム(タイトル画面が出た時点)までの時間 = 読み込み開始から操作できるまで(NFR-08)
            if (loadSeconds < 0f)
            {
                loadSeconds = (float)(PerfNowMs() / 1000.0);
                startupAt = Time.realtimeSinceStartup;
            }

            if (Input.GetMouseButtonDown(0))
            {
                var p = Input.mousePosition;
                if (toggle.Tap(p.x / Screen.width, p.y / Screen.height, Time.unscaledTime)) SetActive(!active);
            }
            if (!active || Time.realtimeSinceStartup < startupAt + WarmUp) return;

            current.Add(Time.unscaledDeltaTime);
            if (Time.unscaledDeltaTime > FrameStats.DroppedSeconds)
                Debug.Log($"[Perf] slow {Time.unscaledDeltaTime * 1000f:F0}ms at {Time.unscaledTime:F2}s {Context?.Invoke()}");
            if (Time.unscaledTime >= nextLog)
            {
                nextLog = Time.unscaledTime + LogInterval;
                Debug.Log("[Perf] " + Summary(current));
            }
            if (current.Seconds >= WindowSeconds)
            {
                windowIndex++;
                Debug.Log($"[Perf] 区切り {windowIndex}: " + Summary(current));
                last = current.Clone();
                current.Reset();
            }
        }

        void SetActive(bool value)
        {
            active = value;
            current.Reset();
            last = null;
            nextLog = 0f;
        }

        string Summary(FrameStats s) =>
            $"fps {s.AverageFps:F1}  drop {s.DroppedRatio * 100f:F2}% ({s.Dropped}/{s.Frames})  worst {s.WorstMs:F0}ms  " +
            $"load {loadSeconds:F2}s  js {PerfJsHeapMB():F0}MB  wasm {PerfWasmMB():F0}MB{(bot ? "  bot" : "")}";

        void OnGUI()
        {
            if (!active) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 55) };
                style.normal.textColor = Color.black;
            }
            string text = "now  " + Summary(current);
            if (last != null) text += "\nlast " + Summary(last);
            var size = style.CalcSize(new GUIContent(text));
            var rect = new Rect(8f, 8f, Mathf.Min(size.x + 12f, Screen.width - 16f), size.y + 8f);
            GUI.color = new Color(1f, 1f, 1f, 0.8f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 6f, rect.y + 4f, rect.width - 12f, rect.height - 8f), text, style);
        }
    }
}
