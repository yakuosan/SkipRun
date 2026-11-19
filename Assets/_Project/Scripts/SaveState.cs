using System.Globalization;
using System.Text;
using UnityEngine;

namespace SkipRun
{
    // セーブの中身(YT-05、YT-10、02_design 6.77)。Playables の saveData に渡す文字列との変換
    public class SaveState
    {
        public const int Version = 1;
        const int TutorialMask = 7; // ジャンプ 1、スキップ 2、巻き戻し 4(ONB-01)

        public float Best;
        public int Tutorial;

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("v=").Append(Version);
            sb.Append("\nbest=").Append((Mathf.Floor(Best * 100f) / 100f).ToString("0.##", CultureInfo.InvariantCulture));
            sb.Append("\ntutorial=").Append(Tutorial);
            return sb.ToString();
        }

        // 知らないキー・壊れた行は読み飛ばす。何も読めなければ初期値
        public static SaveState Parse(string data)
        {
            var state = new SaveState();
            if (string.IsNullOrEmpty(data)) return state;
            foreach (var raw in data.Split('\n'))
            {
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string key = raw.Substring(0, eq).Trim(), value = raw.Substring(eq + 1).Trim();
                switch (key)
                {
                    case "best":
                        if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var best) && best >= 0f && !float.IsInfinity(best))
                            state.Best = best;
                        break;
                    case "tutorial":
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var bits) && bits >= 0)
                            state.Tutorial = bits & TutorialMask;
                        break;
                }
            }
            return state;
        }

        // 2つのセーブをまとめる:ベストは大きいほう、案内は覚えたものを合わせる(YT-09)
        public static SaveState Merge(SaveState a, SaveState b) => new SaveState
        {
            Best = Mathf.Max(a.Best, b.Best),
            Tutorial = a.Tutorial | b.Tutorial,
        };
    }

    // 読み込みが終わるまで保存しない(YT-09)。保存すべき文字列を返すだけで、実際に書くのは呼んだ側
    public class SaveSlot
    {
        bool loaded;
        bool failed;
        bool pending;

        public SaveState State { get; private set; } = new SaveState();

        public SaveSlot(bool needsLoad)
        {
            loaded = !needsLoad;
        }

        // 今の State を保存したい。保存してよければ書く文字列、まだならあとで(null)
        public string Save()
        {
            if (failed) return null;
            if (!loaded)
            {
                pending = true;
                return null;
            }
            return State.Serialize();
        }

        // 読み込めた。この端末の State とまとめ、待っていた保存があれば書く文字列を返す
        public string OnLoaded(string data)
        {
            State = SaveState.Merge(State, SaveState.Parse(data));
            loaded = true;
            if (!pending || failed) return null;
            pending = false;
            return State.Serialize();
        }

        // 読み込みに失敗し続けた。クラウドのセーブを消さないよう、このプレイでは保存しない
        public void OnLoadFailed() => failed = true;
    }

    // Playables の sendScore に送る値(YT-06)。ゲーム内の m:ss と同じく、秒未満は切り捨て
    public static class PlayablesScore
    {
        public static int Value(float score) => Mathf.FloorToInt(score);
        public static bool ShouldSend(float score) => Value(score) > 0;
    }
}
