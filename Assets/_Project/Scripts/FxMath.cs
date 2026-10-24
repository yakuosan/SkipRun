using UnityEngine;

namespace SkipRun
{
    // 手触りの演出の計算(02_design 6.59)。すべて「出来事からの経過時間」の関数で、状態を持たない
    public static class FxMath
    {
        public const float ConfettiTime = 1.2f;

        public struct Dot
        {
            public Vector2 Position;
            public float Alpha;
        }

        // start から 1 へ、だんだんゆっくり戻る(duration を過ぎたら 1)
        public static float Decay(float t, float duration, float start)
        {
            if (t < 0f || t >= duration) return 1f;
            float k = 1f - t / duration;
            return 1f + (start - 1f) * k * k;
        }

        // ジャンプ・着地の伸び縮み(FX-01, FX-02)
        public static float Squash(float t, float start) => Decay(t, Tuning.SquashTime, start);

        // ミスの画面の揺れ(FX-05)。1/60 秒ごとに向きが変わり、だんだん小さくなる
        public static Vector2 Shake(float t, int seed)
        {
            if (t < 0f || t >= Tuning.ShakeTime) return Vector2.zero;
            float k = 1f - t / Tuning.ShakeTime;
            int step = Mathf.FloorToInt(t * 60f);
            var noise = new Vector2(PencilLine.Noise(seed, step, 0, 11), PencilLine.Noise(seed, step, 0, 12));
            return noise * (Tuning.ShakeAmplitude * k * k);
        }

        // UI の弾み(FX-04)。from から 1 へ、少し行き過ぎて戻る(ease-out-back)
        public static float Pop(float progress, float from)
        {
            if (progress >= 1f) return 1f;
            float p = Mathf.Clamp01(progress) - 1f;
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float e = 1f + c3 * p * p * p + c1 * p * p;
            return Mathf.LerpUnclamped(from, 1f, e);
        }

        // 中心から散る粒(FX-03)。i 番目の向きは等間隔から少しずらす
        public static Dot Particle(int i, int count, float t, float life, Vector2 center, int seed)
        {
            float angle = i * Mathf.PI * 2f / count + PencilLine.Noise(seed, i, 0, 13) * 0.4f;
            float speed = Mathf.Lerp(2.5f, 4f, PencilLine.Noise(seed, i, 0, 14) * 0.5f + 0.5f);
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return new Dot
            {
                Position = center + dir * (speed * Mathf.Max(0f, t)),
                Alpha = 1f - Mathf.Clamp01(t / life),
            };
        }

        // 紙の切れはし(FX-07)。画面に対する割合(0〜1)で返す。上から下へ、左右に揺れながら落ちる
        public static Vector2 Confetti(int i, float t, int seed)
        {
            float x = 0.05f + 0.9f * (PencilLine.Noise(seed, i, 0, 15) * 0.5f + 0.5f);
            float delay = 0.15f * (PencilLine.Noise(seed, i, 0, 16) * 0.5f + 0.5f);
            float p = Mathf.Clamp01((t - delay) / (ConfettiTime - delay));
            return new Vector2(x + 0.03f * Mathf.Sin(t * 6f + i), Mathf.Lerp(1.05f, -0.05f, p));
        }
    }
}
