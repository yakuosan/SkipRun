using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkipRun.Tests
{
    // 要件 VISUAL-01, 02, 09, 10 / 設計 6.5「主人公の描画」
    public class FlipTests
    {
        const float Eps = 1e-3f;

        static IEnumerable<(string name, FlipPose pose)> AllPoses()
        {
            yield return ("Idle", FlipPoses.Idle);
            yield return ("Jump", FlipPoses.Jump);
            yield return ("Skip", FlipPoses.Skip);
            yield return ("Miss", FlipPoses.Miss);
            for (int i = 0; i < 12; i++) yield return ($"Run{i}", FlipPoses.RunCycle(i * Mathf.PI / 6f));
        }

        // ---------- 骨格(FlipRig) ----------

        [Test]
        public void VISUAL_01_どのポーズでも手足の長さが変わらない()
        {
            foreach (var (name, pose) in AllPoses())
            {
                var j = FlipRig.Solve(pose);
                Assert.That(Vector2.Distance(j.Hip, j.KneeNear), Is.EqualTo(FlipRig.Thigh).Within(Eps), name);
                Assert.That(Vector2.Distance(j.KneeNear, j.FootNear), Is.EqualTo(FlipRig.Shin).Within(Eps), name);
                Assert.That(Vector2.Distance(j.Hip, j.KneeFar), Is.EqualTo(FlipRig.Thigh).Within(Eps), name);
                Assert.That(Vector2.Distance(j.KneeFar, j.FootFar), Is.EqualTo(FlipRig.Shin).Within(Eps), name);
                Assert.That(Vector2.Distance(j.Shoulder, j.ElbowNear), Is.EqualTo(FlipRig.UpperArm).Within(Eps), name);
                Assert.That(Vector2.Distance(j.ElbowNear, j.HandNear), Is.EqualTo(FlipRig.Forearm).Within(Eps), name);
                Assert.That(Vector2.Distance(j.Hip, j.Neck), Is.EqualTo(FlipRig.Torso).Within(Eps), name);
                Assert.That(Vector2.Distance(j.Neck, j.Head), Is.EqualTo(FlipRig.Neck + FlipRig.HeadRadius).Within(Eps), name);
            }
        }

        [Test]
        public void VISUAL_01_どのポーズでも低いほうの足が地面に着いている()
        {
            foreach (var (name, pose) in AllPoses())
            {
                var j = FlipRig.Solve(pose);
                Assert.That(Mathf.Min(j.FootNear.y, j.FootFar.y), Is.EqualTo(0f).Within(Eps), name);
            }
        }

        [Test]
        public void VISUAL_01_立ち姿の高さは当たり判定と大きくずれない()
        {
            var j = FlipRig.Solve(FlipPoses.Idle);
            float top = j.Head.y + FlipRig.HeadRadius;
            Assert.That(top, Is.InRange(Tuning.PlayerHeight, Tuning.PlayerHeight + 0.4f));
        }

        [Test]
        public void VISUAL_01_体の傾きはプラスで前に倒れる()
        {
            var lean = FlipRig.Solve(new FlipPose { Lean = 30f });
            Assert.That(lean.Neck.x, Is.GreaterThan(lean.Hip.x));
        }

        // ---------- ポーズ(FlipPoses) ----------

        [Test]
        public void VISUAL_02_走りは手前と奥の足が交互に前に出る()
        {
            var a = FlipPoses.RunCycle(Mathf.PI / 2f);
            var b = FlipPoses.RunCycle(Mathf.PI * 1.5f);
            Assert.That(a.LegNear.x, Is.GreaterThan(a.LegFar.x));
            Assert.That(b.LegNear.x, Is.LessThan(b.LegFar.x));
        }

        [Test]
        public void VISUAL_02_腕は同じ側の足と逆に振る()
        {
            for (int i = 1; i < 12; i++)
            {
                if (i == 6) continue; // sin φ = 0 の瞬間は振りがない
                var p = FlipPoses.RunCycle(i * Mathf.PI / 6f);
                Assert.That(Mathf.Sign(p.ArmNear.x - 5f), Is.EqualTo(-Mathf.Sign(p.LegNear.x - 15f)), $"i={i}");
            }
        }

        [Test]
        public void VISUAL_01_補間の両端は元のポーズ()
        {
            var a = FlipPoses.Idle;
            var b = FlipPoses.Skip;
            Assert.That(FlipPose.Lerp(a, b, 0f).Lean, Is.EqualTo(a.Lean).Within(Eps));
            Assert.That(FlipPose.Lerp(a, b, 1f).Lean, Is.EqualTo(b.Lean).Within(Eps));
            Assert.That(FlipPose.Lerp(a, b, 1f).ArmFar.x, Is.EqualTo(b.ArmFar.x).Within(Eps));
        }

        [Test]
        public void VISUAL_01_補間は角度の近いほうを回る()
        {
            var a = new FlipPose { ArmNear = new Vector2(170f, 0f) };
            var b = new FlipPose { ArmNear = new Vector2(-170f, 0f) };
            float mid = Mathf.Repeat(FlipPose.Lerp(a, b, 0.5f).ArmNear.x, 360f);
            Assert.That(mid, Is.EqualTo(180f).Within(Eps));
        }

        // ---------- 鉛筆の線(PencilLine) ----------

        static readonly Vector2[] Line = { new Vector2(0f, 0f), new Vector2(0.5f, 0.3f), new Vector2(1f, 0f) };

        static List<Vector3> Build(int lineId, int frame)
        {
            var output = new List<Vector3>();
            PencilLine.Build(Line, Tuning.WobbleAmp, lineId, frame, output);
            return output;
        }

        [Test]
        public void VISUAL_09_同じコマの間は線の揺れ方が変わらない()
        {
            CollectionAssert.AreEqual(Build(3, 10), Build(3, 10));
        }

        [Test]
        public void VISUAL_09_コマが変わると線の揺れ方が変わる()
        {
            CollectionAssert.AreNotEqual(Build(3, 10), Build(3, 11));
        }

        [Test]
        public void VISUAL_09_線ごとに揺れ方が違う()
        {
            CollectionAssert.AreNotEqual(Build(3, 10), Build(4, 10));
        }

        [Test]
        public void VISUAL_09_揺れは元の線から大きく外れない()
        {
            foreach (var p in Build(1, 5))
            {
                float d = Mathf.Min(DistanceToSegment(p, Line[0], Line[1]), DistanceToSegment(p, Line[1], Line[2]));
                // 揺れ(縦横 ±WobbleAmp)に、角をなめらかに丸める分を足した範囲
                Assert.That(d, Is.LessThanOrEqualTo(Tuning.WobbleAmp * 2.5f), $"{p}");
            }
        }

        [Test]
        public void VISUAL_09_線の両端は元の両端の近く()
        {
            var points = Build(1, 5);
            Assert.That(Vector2.Distance(points[0], Line[0]), Is.LessThanOrEqualTo(Tuning.WobbleAmp));
            Assert.That(Vector2.Distance(points[points.Count - 1], Line[2]), Is.LessThanOrEqualTo(Tuning.WobbleAmp));
        }

        [Test]
        public void VISUAL_09_描き直しは1秒にBoilFps回()
        {
            var frames = new HashSet<int>();
            for (float t = 0f; t < 1f; t += 0.001f) frames.Add(PencilLine.BoilFrame(t));
            Assert.That(frames.Count, Is.EqualTo(Tuning.BoilFps));
        }

        static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // ---------- マフラー(VISUAL-10) ----------

        static Vector2[] Scarf(ScarfWeights weights)
        {
            var points = new Vector2[Tuning.ScarfSegments + 1];
            FlipScarf.Solve(Vector2.zero, weights, 0f, points);
            return points;
        }

        [Test]
        public void VISUAL_10_走るとマフラーは後ろにたなびく()
        {
            var tip = Scarf(ScarfWeights.Only(ScarfShape.Trail)).Last();
            Assert.That(tip.x, Is.LessThan(-0.8f));
        }

        [Test]
        public void VISUAL_10_止まるとマフラーは垂れ下がる()
        {
            var tip = Scarf(ScarfWeights.Only(ScarfShape.Hang)).Last();
            Assert.That(tip.y, Is.LessThan(-0.5f));
            Assert.That(Mathf.Abs(tip.x), Is.LessThan(Mathf.Abs(tip.y)));
        }

        [Test]
        public void VISUAL_10_スキップではまっすぐ後ろに伸びる()
        {
            var points = Scarf(ScarfWeights.Only(ScarfShape.Straight));
            Assert.That(points.Last().x, Is.LessThan(-1f));
            Assert.That(points.Max(p => Mathf.Abs(p.y)), Is.LessThan(0.1f));
        }

        [Test]
        public void VISUAL_10_ジャンプでは垂れずに後ろへなびく()
        {
            var up = Scarf(ScarfWeights.Only(ScarfShape.Up)).Last();
            var hang = Scarf(ScarfWeights.Only(ScarfShape.Hang)).Last();
            Assert.That(up.y, Is.GreaterThan(hang.y + 0.4f));
            Assert.That(up.x, Is.LessThan(0f));
        }

        [Test]
        public void VISUAL_10_マフラーは首から始まる()
        {
            var neck = new Vector2(1f, 2f);
            var points = new Vector2[Tuning.ScarfSegments + 1];
            FlipScarf.Solve(neck, ScarfWeights.Only(ScarfShape.Trail), 3f, points);
            Assert.That(Vector2.Distance(points[0], neck), Is.LessThan(Eps));
        }
    }
}
