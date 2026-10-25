using UnityEngine;

namespace SkipRun
{
    // UI の数値の計算(02_design 6.58)。表示から切り離してテストできるようにする
    public static class HudMath
    {
        public const float MinTotalSeconds = 30f;
        public const float EdgeSpacing = 6f;      // 小口の線の間隔(px)
        public const float MissCurlMin = 0.2f;
        public const float MissCurlMax = 0.26f;
        public const float MissCurlRadius = 0.03f; // 小さなめくれでも裏面が見えるよう、丸まりを小さくする

        public struct ProgressRatio
        {
            public float Time;
            public float Best;
            public bool ShowBest;
        }

        // 全体 = max(30秒, ベスト, t)。今とベストの位置を 0〜1 で返す(UI-03)
        public static ProgressRatio Progress(float time, float best)
        {
            float total = Mathf.Max(MinTotalSeconds, best, time);
            return new ProgressRatio
            {
                Time = Mathf.Clamp01(time / total),
                Best = Mathf.Clamp01(best / total),
                ShowBest = best > 0f,
            };
        }

        public static int EdgeCount(float width, float progress) =>
            Mathf.FloorToInt(width * Mathf.Clamp01(progress) / EdgeSpacing + 1e-4f);

        // 小口の線の長さ。1本ごとに帯の高さの 70〜100%(番号から決まる)
        public static float EdgeLength(int index, float height) =>
            height * (0.7f + 0.3f * (PencilLine.Noise(index, 0, 0, 7) * 0.5f + 0.5f));

        // ミス画面の左下の角のめくれ具合。1秒で1往復する(UI-07)
        public static float MissCurl(float time) =>
            Mathf.Lerp(MissCurlMin, MissCurlMax, 0.5f - 0.5f * Mathf.Cos(time * Mathf.PI * 2f));

        // UI の基準解像度(UI-11)。縦長は 1080×1920、横長は 1920×1080。
        // CanvasScaler の Expand と組み合わせると、正方形の前後で大きさが変わらない
        public static Vector2 ReferenceResolution(float aspect) =>
            aspect < 1f ? new Vector2(1080f, 1920f) : new Vector2(1920f, 1080f);
    }
}
