using UnityEngine;

namespace SkipRun
{
    // ページめくり演出のタイミング(UI-06、02_design 6.6)。ページ 0 がいちばん上
    public static class PageFlip
    {
        // ページが動き始める間隔。1枚だけのときは間隔がない(0 で割らない)
        static float Interval => Tuning.FlipPageCount > 1
            ? (Tuning.FlipEffectDuration - Tuning.FlipPageTime) / (Tuning.FlipPageCount - 1)
            : 0f;

        public static float PageStartTime(int page) => page * Interval;

        // 0 = まだ平ら、1 = めくれ終わった
        public static float PageProgress(int page, float elapsed) =>
            Mathf.Clamp01((elapsed - PageStartTime(page)) / Tuning.FlipPageTime);

        // 折り目の動き。なめらかに加速して減速する(smoothstep)
        public static float Ease(float progress) => progress * progress * (3f - 2f * progress);

        public static bool IsPlaying(float elapsed) => elapsed < Tuning.FlipEffectDuration;
    }
}
