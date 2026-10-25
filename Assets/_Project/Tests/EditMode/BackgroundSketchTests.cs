using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkipRun.Tests
{
    // 要件 VISUAL-19〜21 / 設計 6.56「背景の描画」
    public class BackgroundSketchTests
    {
        static readonly int[] Seeds = { 1, 42, -987654, int.MaxValue };
        const float Eps = 1e-4f;

        static IEnumerable<Doodle> Doodles(int seed, int layer, int from, int count)
        {
            for (int i = from; i < from + count; i++)
            {
                if (BackgroundSketch.Slot(seed, i, layer, out var doodle)) yield return doodle;
            }
        }

        static IEnumerable<Vector2> Points(Doodle doodle) =>
            BackgroundSketch.Strokes(doodle).SelectMany(stroke => stroke);

        [Test]
        public void VISUAL_19_同じシードと区画からは同じ落書きができる([ValueSource(nameof(Seeds))] int seed)
        {
            for (int i = 0; i < 100; i++)
            {
                for (int layer = 0; layer < 2; layer++)
                {
                    bool a = BackgroundSketch.Slot(seed, i, layer, out var da);
                    bool b = BackgroundSketch.Slot(seed, i, layer, out var db);
                    Assert.That(b, Is.EqualTo(a));
                    if (!a) continue;
                    Assert.That(db.Kind, Is.EqualTo(da.Kind));
                    Assert.That(db.Center, Is.EqualTo(da.Center));
                    CollectionAssert.AreEqual(Points(da).ToList(), Points(db).ToList());
                }
            }
        }

        [Test]
        public void VISUAL_19_落書きは区画の中で決まった高さにある([ValueSource(nameof(Seeds))] int seed)
        {
            for (int i = 0; i < 300; i++)
            {
                if (!BackgroundSketch.Slot(seed, i, 0, out var d)) continue;
                float start = i * Tuning.DoodleSpacing;
                Assert.That(d.Center.x, Is.InRange(start + 0.2f * Tuning.DoodleSpacing - Eps, start + 0.8f * Tuning.DoodleSpacing + Eps));
                Assert.That(d.Scale, Is.InRange(0.6f - Eps, 1f + Eps));
                foreach (var p in Points(d))
                {
                    Assert.That(p.y, Is.InRange(Tuning.DoodleMinY - Eps, Tuning.DoodleMaxY + BackgroundSketch.DoodleRadius + Eps), $"{d.Kind}@{i}");
                }
            }
        }

        [Test]
        public void VISUAL_21_落書きはジャンプで届く高さより上にだけある([ValueSource(nameof(Seeds))] int seed)
        {
            // ジャンプの頂点で頭の上の端 = 頂点の高さ + 当たり判定の高さ
            float apex = Tuning.JumpVelocity * Tuning.JumpVelocity / (2f * Tuning.Gravity);
            float reach = apex + Tuning.PlayerHeight;
            Assert.That(Tuning.DoodleMinY, Is.GreaterThan(reach));
            foreach (var d in Doodles(seed, 0, 0, 300))
            {
                Assert.That(Points(d).Min(p => p.y), Is.GreaterThanOrEqualTo(Tuning.DoodleMinY - Eps), d.Kind.ToString());
            }
        }

        [Test]
        public void VISUAL_19_どの落書きも決まった大きさの円に収まる()
        {
            foreach (DoodleKind kind in System.Enum.GetValues(typeof(DoodleKind)))
            {
                for (int seed = 0; seed < 10; seed++)
                {
                    var d = new Doodle { Kind = kind, Center = Vector2.zero, Scale = 1f, Seed = seed };
                    var strokes = BackgroundSketch.Strokes(d);
                    Assert.That(strokes.Count, Is.GreaterThan(0), kind.ToString());
                    Assert.That(strokes.All(s => s.Count >= 2), Is.True, kind.ToString());
                    foreach (var p in strokes.SelectMany(s => s))
                    {
                        Assert.That(p.magnitude, Is.LessThanOrEqualTo(BackgroundSketch.DoodleRadius + Eps), $"{kind} {p}");
                    }
                }
            }
        }

        [Test]
        public void VISUAL_19_先に進むほど落書きが増える([ValueSource(nameof(Seeds))] int seed)
        {
            // 序盤(難しさ 0)の区画と、いちばん難しくなった後の区画で、置かれた割合を比べる
            int easyEnd = Mathf.FloorToInt(Timeline.Distance(Tuning.EasyTime) / Tuning.DoodleSpacing);
            int hardStart = Mathf.CeilToInt(Timeline.Distance(Tuning.EasyTime + Tuning.RampTime) / Tuning.DoodleSpacing);
            float early = Doodles(seed, 0, 0, easyEnd).Count() / (float)easyEnd;
            float late = Doodles(seed, 0, hardStart, 400).Count() / 400f;
            Assert.That(early, Is.InRange(Tuning.DoodleRateEasy - 0.2f, Tuning.DoodleRateEasy + 0.2f));
            Assert.That(late, Is.InRange(Tuning.DoodleRateHard - 0.1f, Tuning.DoodleRateHard + 0.1f));
        }

        [Test]
        public void VISUAL_19_8種類の落書きがすべて出てくる()
        {
            var kinds = Doodles(42, 0, 0, 500).Select(d => d.Kind).Distinct().Count();
            Assert.That(kinds, Is.EqualTo(8));
        }

        [Test]
        public void VISUAL_20_裏写りは左右反転して大きく描く([ValueSource(nameof(Seeds))] int seed)
        {
            foreach (var d in Doodles(seed, 1, 0, 200))
            {
                Assert.That(d.Mirror, Is.True);
                Assert.That(d.Scale, Is.InRange(1.2f - Eps, 1.8f + Eps));
                Assert.That(d.Center.y, Is.InRange(1.5f - Eps, 7.5f + Eps));
            }
            var front = Doodles(seed, 0, 0, 50).ToList();
            Assert.That(front.All(d => !d.Mirror), Is.True);
        }

        [Test]
        public void VISUAL_20_裏写りの層はカメラの半分の速さで流れて見える()
        {
            // 奥の層の位置 = カメラの x × (1 − ShowThroughParallax)。画面上ではカメラの動きの ShowThroughParallax 倍だけ動く
            float a = BackgroundSketch.ShowThroughLayerX(100f), b = BackgroundSketch.ShowThroughLayerX(110f);
            float onScreenShift = (b - 110f) - (a - 100f);
            Assert.That(onScreenShift, Is.EqualTo(-10f * Tuning.ShowThroughParallax).Within(Eps));
        }
    }
}
