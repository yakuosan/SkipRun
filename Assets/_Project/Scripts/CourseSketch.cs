using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // コースの絵の「線の形(制御点)」を作る(02_design 6.55)。揺れは PencilLine が後から加える
    public static class CourseSketch
    {
        public const float HatchDepth = 0.35f;
        public const float HatchSpacing = 0.2f;
        public const float HatchAngle = 62f; // 斜線の傾き(度)
        public const float ScribbleInset = 0.08f;
        public const float ScribbleSpacing = 0.12f;
        public const float TornStep = 0.12f;
        public const float TornAmp = 0.08f;
        public const float OutlineOvershoot = 0.1f;
        public const float CircleOvershootDegrees = 20f;

        // 地面の線の下に、平行な右上がりの短い斜線を並べる。1本ずつ長さと位置を少しずらす
        public static List<(Vector2 top, Vector2 bottom)> HatchStrokes(float x0, float x1, int seed)
        {
            var rng = new System.Random(seed);
            var strokes = new List<(Vector2, Vector2)>();
            float run = HatchDepth / Mathf.Tan(HatchAngle * Mathf.Deg2Rad); // 斜線の横幅
            for (float x = x0 + run + HatchSpacing * 0.5f; x <= x1; x += HatchSpacing)
            {
                float length = 0.75f + 0.25f * (float)rng.NextDouble();          // 帯の 75〜100% の長さ
                float top = -0.04f * (float)rng.NextDouble();                     // 地面の線から少し下げて描き始める
                float tx = x - (float)rng.NextDouble() * HatchSpacing * 0.3f;
                float drop = (HatchDepth + top) * length;
                var start = new Vector2(tx, top);
                var end = new Vector2(tx - drop / Mathf.Tan(HatchAngle * Mathf.Deg2Rad), top - drop);
                if (end.x < x0) continue;
                strokes.Add((start, end));
            }
            return strokes;
        }

        // 四角の内側を、一筆のぐしゃぐしゃ塗りで埋める。
        // 1回目は下から上へ、往復ごとに端の位置と傾きを変えながら塗り、2回目は斜めに上から下へ重ねる
        public static List<Vector2> Scribble(Rect rect, int seed)
        {
            var rng = new System.Random(seed);
            float x0 = rect.xMin + ScribbleInset, x1 = rect.xMax - ScribbleInset;
            float y0 = rect.yMin + ScribbleInset, y1 = rect.yMax - ScribbleInset;
            float R() => (float)rng.NextDouble();
            var points = new List<Vector2>();

            bool right = true;
            for (float y = y0; y <= y1; y += ScribbleSpacing * (0.7f + 0.6f * R()))
            {
                // 端まで届いたり届かなかったりする。行きと帰りで高さを変えて斜めにする
                float reach = 0.15f * R() * (x1 - x0);
                float tilt = ScribbleSpacing * (0.2f + 0.8f * R());
                points.Add(new Vector2(right ? x0 + reach * 0.3f : x1 - reach * 0.3f, y));
                points.Add(new Vector2(right ? x1 - reach : x0 + reach, Mathf.Min(y + tilt, y1)));
                right = !right;
            }

            // 2回目:斜めの往復を上から下へ重ねる
            right = R() < 0.5f;
            for (float y = y1; y >= y0; y -= ScribbleSpacing * (1.2f + 0.8f * R()))
            {
                float drop = Mathf.Min((x1 - x0) * 0.8f, y - y0);
                points.Add(new Vector2(right ? x0 : x1, y));
                points.Add(new Vector2(right ? x1 : x0, Mathf.Max(y - drop * (0.4f + 0.4f * R()), y0)));
                right = !right;
            }
            return points;
        }

        // 上から下へ、左右にずれながら進むギザギザの線(破れた紙のふち)
        public static List<Vector2> TornEdge(float x, float top, float bottom, int seed)
        {
            var rng = new System.Random(seed);
            var points = new List<Vector2> { new Vector2(x, top) };
            for (float y = top - TornStep; y > bottom; y -= TornStep)
            {
                points.Add(new Vector2(x + ((float)rng.NextDouble() * 2f - 1f) * TornAmp, y));
            }
            points.Add(new Vector2(x, bottom));
            return points;
        }

        // 四角の4辺を一筆で描き、最後に少し行き過ぎる
        public static List<Vector2> RectOutline(Rect rect)
        {
            var points = new List<Vector2>
            {
                new Vector2(rect.xMin, rect.yMax),
                new Vector2(rect.xMax, rect.yMax),
                new Vector2(rect.xMax, rect.yMin),
                new Vector2(rect.xMin, rect.yMin),
                new Vector2(rect.xMin, rect.yMax),
            };
            float over = Mathf.Min(OutlineOvershoot, rect.width);
            points.Add(new Vector2(rect.xMin + over, rect.yMax));
            return points;
        }

        // 丸を一筆で描き、少し行き過ぎる。描き始めの角度はシードで決める
        public static List<Vector2> CircleOutline(Vector2 center, float radius, int seed)
        {
            float start = (float)new System.Random(seed).NextDouble() * 360f;
            var points = new List<Vector2>();
            for (float a = 0f; a <= 360f + CircleOvershootDegrees + 1e-3f; a += 20f)
            {
                float rad = (start + a) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius);
            }
            return points;
        }
    }
}
