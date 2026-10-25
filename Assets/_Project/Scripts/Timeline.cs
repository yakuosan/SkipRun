using UnityEngine;

namespace SkipRun
{
    // 再生時間 t と走行距離 x の対応。位置は常に時間から計算するので、
    // スキップ / 巻き戻しは t を ±10 するだけで済む
    public static class Timeline
    {
        static float TimeToMaxSpeed => (Tuning.MaxSpeed - Tuning.BaseSpeed) / Tuning.Accel;

        public static float Speed(float t) => Mathf.Min(Tuning.BaseSpeed + Tuning.Accel * t, Tuning.MaxSpeed);

        public static float Distance(float t)
        {
            float tMax = TimeToMaxSpeed;
            if (t <= tMax) return Tuning.BaseSpeed * t + 0.5f * Tuning.Accel * t * t;
            return Distance(tMax) + Tuning.MaxSpeed * (t - tMax);
        }

        // コース生成用:スキップせずに走ったとき、その距離に着く時刻(Distance の逆)
        public static float TimeAtDistance(float x)
        {
            x = Mathf.Max(x, 0f);
            float tMax = TimeToMaxSpeed;
            float dMax = Distance(tMax);
            if (x >= dMax) return tMax + (x - dMax) / Tuning.MaxSpeed;
            float b = Tuning.BaseSpeed, a = Tuning.Accel;
            return (Mathf.Sqrt(b * b + 2f * a * x) - b) / a;
        }

        // コース生成用:その距離を走っているときの速度
        public static float SpeedAtDistance(float x)
        {
            float v = Mathf.Sqrt(Tuning.BaseSpeed * Tuning.BaseSpeed + 2f * Tuning.Accel * Mathf.Max(x, 0f));
            return Mathf.Min(v, Tuning.MaxSpeed);
        }
    }
}
