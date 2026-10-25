using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkipRun.Tests
{
    // 要件 FX-01〜10 / 設計 6.59「計算(FxMath)」
    public class FxMathTests
    {
        const float Eps = 1e-4f;

        [Test]
        public void FX_01_伸び縮みは最初の倍率から始まりSquashTimeで元に戻る()
        {
            Assert.That(FxMath.Squash(0f, 1.15f), Is.EqualTo(1.15f).Within(Eps));
            Assert.That(FxMath.Squash(Tuning.SquashTime, 1.15f), Is.EqualTo(1f).Within(Eps));
            Assert.That(FxMath.Squash(1f, 0.8f), Is.EqualTo(1f).Within(Eps));
            float previous = 0.8f;
            for (float t = 0f; t <= Tuning.SquashTime; t += 0.01f)
            {
                float s = FxMath.Squash(t, 0.8f);
                Assert.That(s, Is.GreaterThanOrEqualTo(previous - Eps), "元に戻る向きにだけ動く");
                previous = s;
            }
        }

        [Test]
        public void FX_05_画面の揺れは最大ShakeAmplitudeでShakeTimeに収まる()
        {
            float early = 0f, late = 0f;
            for (float t = 0f; t < Tuning.ShakeTime; t += 0.005f)
            {
                var o = FxMath.Shake(t, seed: 3);
                Assert.That(o.magnitude, Is.LessThanOrEqualTo(Tuning.ShakeAmplitude * 1.5f), "揺れが大きすぎる");
                if (t < Tuning.ShakeTime * 0.3f) early = Mathf.Max(early, o.magnitude);
                if (t > Tuning.ShakeTime * 0.7f) late = Mathf.Max(late, o.magnitude);
            }
            Assert.That(late, Is.LessThan(early), "だんだん小さくならない");
            Assert.That(FxMath.Shake(Tuning.ShakeTime, 3).magnitude, Is.EqualTo(0f));
            Assert.That(FxMath.Shake(1f, 3).magnitude, Is.EqualTo(0f));
        }

        [Test]
        public void FX_04_弾みは開始値から少し行き過ぎて1に落ち着く()
        {
            Assert.That(FxMath.Pop(0f, 0.6f), Is.EqualTo(0.6f).Within(Eps));
            Assert.That(FxMath.Pop(1f, 0.6f), Is.EqualTo(1f).Within(Eps));
            float max = 0f;
            for (float p = 0f; p <= 1f; p += 0.01f) max = Mathf.Max(max, FxMath.Pop(p, 0.6f));
            Assert.That(max, Is.GreaterThan(1.02f), "行き過ぎない");
            Assert.That(FxMath.Pop(2f, 0.6f), Is.EqualTo(1f).Within(Eps), "終わった後は1");
        }

        [Test]
        public void FX_03_粒は中心から広がり寿命で消える()
        {
            const int count = 6;
            const float life = 0.35f;
            var center = new Vector2(3f, 1f);
            var angles = new List<float>();
            for (int i = 0; i < count; i++)
            {
                var start = FxMath.Particle(i, count, 0f, life, center, seed: 9);
                var later = FxMath.Particle(i, count, life * 0.5f, life, center, seed: 9);
                Assert.That(Vector2.Distance(start.Position, center), Is.LessThan(Eps));
                Assert.That(Vector2.Distance(later.Position, center), Is.GreaterThan(0.3f));
                Assert.That(start.Alpha, Is.EqualTo(1f).Within(Eps));
                Assert.That(FxMath.Particle(i, count, life, life, center, 9).Alpha, Is.EqualTo(0f).Within(Eps));
                var d = later.Position - center;
                angles.Add(Mathf.Atan2(d.y, d.x));
            }
            Assert.That(angles.Select(a => Mathf.Round(a * 10f)).Distinct().Count(), Is.EqualTo(count), "同じ向きに飛ぶ粒がある");
        }

        [Test]
        public void FX_07_紙の切れはしは上から下へ落ちる()
        {
            for (int i = 0; i < 12; i++)
            {
                var top = FxMath.Confetti(i, 0f, seed: 4);
                var bottom = FxMath.Confetti(i, FxMath.ConfettiTime, seed: 4);
                Assert.That(top.y, Is.GreaterThan(0.95f), $"i={i}");
                Assert.That(bottom.y, Is.LessThan(0.05f), $"i={i}");
                Assert.That(top.x, Is.InRange(0f, 1f));
            }
        }
    
        [Test]
        public void FX_09_残像は前から主人公に近づきながら消える()
        {
            Assert.That(FxMath.RewindGhostCount, Is.EqualTo(2));
            for (int k = 0; k < FxMath.RewindGhostCount; k++)
            {
                var start = FxMath.RewindGhost(k, 0f);
                var end = FxMath.RewindGhost(k, 1f);
                Assert.That(start.Offset, Is.EqualTo(0.8f * (k + 1)).Within(Eps), "最初は主人公の前にいる");
                Assert.That(start.Alpha, Is.EqualTo(0.28f - 0.12f * k).Within(Eps), "遠いほどうすい");
                Assert.That(end.Offset, Is.EqualTo(0f).Within(Eps));
                Assert.That(end.Alpha, Is.EqualTo(0f).Within(Eps));
                float previous = float.MaxValue;
                for (float p = 0f; p <= 1f; p += 0.05f)
                {
                    float offset = FxMath.RewindGhost(k, p).Offset;
                    Assert.That(offset, Is.LessThanOrEqualTo(previous + Eps), "近づく向きにだけ動く");
                    previous = offset;
                }
            }
        }

        [Test]
        public void FX_10_消しゴムのかすは後ろ上へはじけて地面より下に行かない()
        {
            Assert.That(FxMath.CrumbCount, Is.EqualTo(12));
            for (int seed = 0; seed < 20; seed++)
            {
                for (int i = 0; i < FxMath.CrumbCount; i++)
                {
                    var early = FxMath.Crumb(i, 0.05f, Vector2.zero, seed);
                    Assert.That(early.Position.x, Is.LessThan(0f), "後ろへ");
                    Assert.That(early.Position.y, Is.GreaterThan(0f), "上へ");
                    for (float t = 0f; t <= Tuning.CrumbLife; t += 0.02f)
                    {
                        Assert.That(FxMath.Crumb(i, t, Vector2.zero, seed).Position.y, Is.GreaterThanOrEqualTo(-Eps), $"seed={seed} i={i} t={t}");
                    }
                }
            }
        }

        [Test]
        public void FX_10_消しゴムのかすは走る速さを引き継ぎ主人公から見て後ろへ流れる()
        {
            const float run = 10f;
            for (int i = 0; i < FxMath.CrumbCount; i++)
            {
                var c = FxMath.Crumb(i, 0.2f, Vector2.zero, 5, run);
                Assert.That(c.Position.x, Is.GreaterThan(0f), "空中では前へ運ばれる");
                Assert.That(c.Position.x, Is.LessThan(run * 0.2f), "主人公よりは遅い");
            }
        }

        [Test]
        public void FX_10_消しゴムのかすは地面に落ちたら止まりCrumbLifeで消える()
        {
            var center = new Vector2(10f, 0.8f);
            for (int i = 0; i < FxMath.CrumbCount; i++)
            {
                var a = FxMath.Crumb(i, 0.9f, center, 3);
                var b = FxMath.Crumb(i, 1.0f, center, 3);
                Assert.That(a.Position.y, Is.EqualTo(0f).Within(Eps), "0.9秒までには地面に落ちている");
                Assert.That(b.Position.x, Is.EqualTo(a.Position.x).Within(Eps), "落ちたら動かない");
                Assert.That(b.Angle, Is.EqualTo(a.Angle).Within(Eps), "落ちたら回らない");
                Assert.That(FxMath.Crumb(i, 0.5f, center, 3).Alpha, Is.EqualTo(1f).Within(Eps));
                Assert.That(FxMath.Crumb(i, Tuning.CrumbLife, center, 3).Alpha, Is.EqualTo(0f).Within(Eps));
            }
        }
    }
}
