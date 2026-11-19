using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // フレームの経過時間の統計(DEV-01、QA-VIS-04)。落ちたフレームは 25ms(1/60 秒の 1.5 倍)を超えたもの
    public class FrameStats
    {
        public const float DroppedSeconds = 1.5f / 60f;

        public int Frames { get; private set; }
        public int Dropped { get; private set; }
        public float Seconds { get; private set; }
        public float WorstMs { get; private set; }

        public float DroppedRatio => Frames > 0 ? Dropped / (float)Frames : 0f;
        public float AverageFps => Seconds > 0f ? Frames / Seconds : 0f;

        public void Add(float dt)
        {
            Frames++;
            Seconds += dt;
            if (dt > DroppedSeconds) Dropped++;
            WorstMs = Mathf.Max(WorstMs, dt * 1000f);
        }

        public FrameStats Clone() => (FrameStats)MemberwiseClone();

        public void Reset()
        {
            Frames = Dropped = 0;
            Seconds = WorstMs = 0f;
        }
    }

    // 計測モードの切り替え(DEV-02):左上の角(画面の 15%)を 3 秒以内に 5 回タップ。位置は画面に対する割合(左下が 0, 0)
    public class PerfToggle
    {
        const float Corner = 0.15f;
        const int TapsNeeded = 5;
        const float Window = 3f;

        readonly Queue<float> taps = new Queue<float>();

        public bool Tap(float x, float y, float time)
        {
            if (x > Corner || y < 1f - Corner) return false;
            taps.Enqueue(time);
            while (taps.Count > 0 && time - taps.Peek() > Window) taps.Dequeue();
            if (taps.Count < TapsNeeded) return false;
            taps.Clear();
            return true;
        }
    }
}
