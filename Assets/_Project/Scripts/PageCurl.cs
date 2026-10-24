using UnityEngine;

namespace SkipRun
{
    public struct CurlPoint
    {
        public Vector2 Position;
        public float Angle;   // 0 = 平らな表面、0〜π = 円筒に巻きついている、π = 裏返って平ら
        public bool IsBack => Angle >= Mathf.PI * 0.5f;
    }

    // ページカール(02_design 6.6)。紙を半径 R の円筒に巻きつけるようにめくる。
    // 折り目は法線 n と、n 方向の位置 fold で表す
    public static class PageCurl
    {
        // スキップは右下、巻き戻しは左下の角からめくる
        public static Vector2 Normal(bool fromRight) => new Vector2(fromRight ? 1f : -1f, -0.35f).normalized;

        public static CurlPoint Apply(Vector2 p, Vector2 n, float fold, float radius)
        {
            float d = Vector2.Dot(p, n) - fold;
            if (d <= 0f) return new CurlPoint { Position = p, Angle = 0f };

            float halfTurn = Mathf.PI * radius;
            float angle, moved;
            if (d < halfTurn)
            {
                angle = d / radius;
                moved = radius * Mathf.Sin(angle);
            }
            else
            {
                angle = Mathf.PI;
                moved = -(d - halfTurn);
            }
            return new CurlPoint { Position = p + (moved - d) * n, Angle = angle };
        }

        // progress 0:めくる角に折り目がある(ページは平ら)、1:ページがすべて画面の外に出た
        public static float FoldOffset(Rect page, Vector2 n, float radius, float progress)
        {
            float max = float.MinValue, min = float.MaxValue;
            foreach (var corner in Corners(page))
            {
                float d = Vector2.Dot(corner, n);
                max = Mathf.Max(max, d);
                min = Mathf.Min(min, d);
            }
            float end = min - Mathf.PI * radius - radius;
            return Mathf.Lerp(max, end, progress);
        }

        static Vector2[] Corners(Rect r) => new[]
        {
            new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax),
        };
    }
}
