using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    public enum DoodleKind { Flower, Cloud, Sun, Star, Spiral, Arrow, House, Bird }

    public struct Doodle
    {
        public DoodleKind Kind;
        public Vector2 Center;
        public float Scale;
        public bool Mirror; // 裏写りは左右反転
        public int Seed;    // 線の形の手ぶれ
    }

    // 背景の落書きと裏写り(02_design 6.56)。区画ごとの置き方と、落書きの線の形(制御点)を決める
    public static class BackgroundSketch
    {
        public const float DoodleRadius = 0.6f; // 大きさ 1 の落書きが収まる円の半径
        const float Jitter = 0.02f;             // 手描きらしさのための、制御点のずれ

        // 区画 index に落書きを置くなら true。layer 0 は落書き、1 は裏写り(index は奥の座標 u で数える)
        public static bool Slot(int seed, int index, int layer, out Doodle doodle)
        {
            var rng = new System.Random(unchecked(seed * 7919 + index * 104729 + layer));
            float start = index * Tuning.DoodleSpacing;
            doodle = default;

            float rate = layer == 0
                ? Mathf.Lerp(Tuning.DoodleRateEasy, Tuning.DoodleRateHard, Course.Difficulty(start + Tuning.DoodleSpacing * 0.5f))
                : Tuning.DoodleRateHard;
            if (rng.NextDouble() >= rate) return false;

            var kind = (DoodleKind)rng.Next(0, 8);
            float x = start + Tuning.DoodleSpacing * Range(rng, 0.2f, 0.8f);
            if (layer == 0)
            {
                float scale = Range(rng, 0.6f, 1f);
                // 下の端が DoodleMinY を下回らないように、中心の下限を上げる(VISUAL-21)
                float y = Range(rng, Tuning.DoodleMinY + scale * DoodleRadius, Tuning.DoodleMaxY);
                doodle = new Doodle { Kind = kind, Center = new Vector2(x, y), Scale = scale, Seed = rng.Next() };
            }
            else
            {
                doodle = new Doodle
                {
                    Kind = kind,
                    Center = new Vector2(x, Range(rng, 1.5f, 7.5f)),
                    Scale = Range(rng, 1.2f, 1.8f),
                    Mirror = true,
                    Seed = rng.Next(),
                };
            }
            return true;
        }

        // 裏写りの層の Transform の x。カメラが Δ 動くと、画面上では Δ × ShowThroughParallax だけ動いて見える(VISUAL-20)
        public static float ShowThroughLayerX(float cameraX) => cameraX * (1f - Tuning.ShowThroughParallax);

        // 落書きの線(ワールドの座標。裏写りなら層の中の座標)
        public static List<List<Vector2>> Strokes(Doodle doodle)
        {
            var strokes = Shape(doodle.Kind);
            var rng = new System.Random(doodle.Seed);
            float mirror = doodle.Mirror ? -1f : 1f;
            foreach (var stroke in strokes)
            {
                for (int i = 0; i < stroke.Count; i++)
                {
                    var p = stroke[i] + new Vector2(Range(rng, -Jitter, Jitter), Range(rng, -Jitter, Jitter));
                    // 手ぶれで円からはみ出さないようにする
                    if (p.magnitude > DoodleRadius) p = p.normalized * DoodleRadius;
                    stroke[i] = doodle.Center + new Vector2(p.x * mirror, p.y) * doodle.Scale;
                }
            }
            return strokes;
        }

        // 大きさ 1 のときの形。原点を中心に、半径 0.56 ほどに収める
        static List<List<Vector2>> Shape(DoodleKind kind)
        {
            var s = new List<List<Vector2>>();
            switch (kind)
            {
                case DoodleKind.Flower:
                    s.Add(Circle(new Vector2(0f, 0.12f), 0.09f, 380f));
                    for (int k = 0; k < 5; k++)
                    {
                        float a = (90f + k * 72f) * Mathf.Deg2Rad;
                        s.Add(Circle(new Vector2(0f, 0.12f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.22f, 0.11f, 360f));
                    }
                    s.Add(new List<Vector2> { new Vector2(0f, 0.02f), new Vector2(0.02f, -0.25f), new Vector2(0f, -0.54f) });
                    s.Add(new List<Vector2> { new Vector2(0.01f, -0.36f), new Vector2(0.14f, -0.26f), new Vector2(0.2f, -0.3f), new Vector2(0.1f, -0.38f), new Vector2(0.01f, -0.36f) });
                    break;
                case DoodleKind.Cloud:
                {
                    // 下は平ら、上はもこもこ
                    var c = new List<Vector2>();
                    for (int a = 0; a <= 360; a += 10)
                    {
                        float rad = a * Mathf.Deg2Rad;
                        var p = new Vector2(Mathf.Cos(rad) * 0.5f, Mathf.Sin(rad) * 0.24f);
                        if (p.y > 0f) p.y += 0.08f * Mathf.Abs(Mathf.Sin(rad * 3f)) + 0.04f;
                        else p.y *= 0.5f;
                        c.Add(p);
                    }
                    s.Add(c);
                    break;
                }
                case DoodleKind.Sun:
                    s.Add(Circle(Vector2.zero, 0.2f, 380f));
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * 45f * Mathf.Deg2Rad;
                        var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        s.Add(new List<Vector2> { d * 0.3f, d * 0.48f });
                    }
                    break;
                case DoodleKind.Star:
                {
                    var c = new List<Vector2>();
                    for (int k = 0; k <= 10; k++)
                    {
                        float a = (90f + k * 36f) * Mathf.Deg2Rad;
                        float r = k % 2 == 0 ? 0.5f : 0.2f;
                        c.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                    }
                    s.Add(c);
                    break;
                }
                case DoodleKind.Spiral:
                {
                    var c = new List<Vector2>();
                    for (int a = 0; a <= 900; a += 20)
                    {
                        float rad = a * Mathf.Deg2Rad;
                        c.Add(new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * Mathf.Lerp(0.03f, 0.48f, a / 900f));
                    }
                    s.Add(c);
                    break;
                }
                case DoodleKind.Arrow:
                {
                    // くねくねした線の先に矢じり
                    var c = new List<Vector2>();
                    for (int k = 0; k <= 12; k++)
                    {
                        float t = k / 12f;
                        c.Add(new Vector2(Mathf.Lerp(-0.5f, 0.42f, t), Mathf.Lerp(-0.12f, 0.1f, t) + 0.09f * Mathf.Sin(t * Mathf.PI * 3f)));
                    }
                    s.Add(c);
                    var tip = c[c.Count - 1];
                    s.Add(new List<Vector2> { tip + new Vector2(-0.16f, 0.1f), tip, tip + new Vector2(-0.12f, -0.14f) });
                    break;
                }
                case DoodleKind.House:
                    s.Add(new List<Vector2> { new Vector2(-0.3f, 0.08f), new Vector2(-0.3f, -0.45f), new Vector2(0.3f, -0.45f), new Vector2(0.3f, 0.08f) });
                    s.Add(new List<Vector2> { new Vector2(-0.4f, 0.04f), new Vector2(0f, 0.45f), new Vector2(0.4f, 0.04f) });
                    s.Add(new List<Vector2> { new Vector2(-0.08f, -0.45f), new Vector2(-0.08f, -0.2f), new Vector2(0.08f, -0.2f), new Vector2(0.08f, -0.45f) });
                    break;
                default: // Bird:2羽
                    s.Add(new List<Vector2> { new Vector2(-0.45f, 0.1f), new Vector2(-0.3f, 0.2f), new Vector2(-0.15f, 0.06f), new Vector2(0f, 0.2f), new Vector2(0.15f, 0.1f) });
                    s.Add(new List<Vector2> { new Vector2(0.05f, -0.2f), new Vector2(0.16f, -0.12f), new Vector2(0.26f, -0.24f), new Vector2(0.36f, -0.12f), new Vector2(0.46f, -0.2f) });
                    break;
            }
            return s;
        }

        // 手描きの丸:degrees ぶん回る(360 を少し越えると、行き過ぎて閉じる)
        static List<Vector2> Circle(Vector2 center, float radius, float degrees)
        {
            var c = new List<Vector2>();
            for (float a = 0f; a <= degrees; a += 30f)
            {
                float rad = (a + 30f) * Mathf.Deg2Rad;
                c.Add(center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius);
            }
            return c;
        }

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
