using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkipRun.Tests
{
    // 要件 VISUAL-12〜16 / 設計 6.55「線の形(CourseSketch)」
    public class CourseSketchTests
    {
        const float Tolerance = 0.02f;
        static readonly Rect Block = new Rect(3f, 0f, 0.8f, 1.3f);

        static void AssertInside(IEnumerable<Vector2> points, Rect rect, float tolerance, string label)
        {
            foreach (var p in points)
            {
                Assert.That(p.x, Is.InRange(rect.xMin - tolerance, rect.xMax + tolerance), $"{label} x {p}");
                Assert.That(p.y, Is.InRange(rect.yMin - tolerance, rect.yMax + tolerance), $"{label} y {p}");
            }
        }

        // ---------- VISUAL-12 地面の斜線 ----------

        [Test]
        public void VISUAL_12_斜線は地面の線の下の帯に収まる()
        {
            var strokes = CourseSketch.HatchStrokes(10f, 16f, seed: 1);
            Assert.That(strokes.Count, Is.GreaterThan(20));
            foreach (var (top, bottom) in strokes)
            {
                foreach (var p in new[] { top, bottom })
                {
                    Assert.That(p.x, Is.InRange(10f, 16f), $"{p}");
                    Assert.That(p.y, Is.InRange(-CourseSketch.HatchDepth, 0f), $"{p}");
                }
            }
        }

        [Test]
        public void VISUAL_12_斜線は平行な右上がりの短い線()
        {
            var strokes = CourseSketch.HatchStrokes(0f, 6f, seed: 2);
            foreach (var (top, bottom) in strokes)
            {
                Assert.That(top.y, Is.GreaterThan(bottom.y));
                Assert.That(top.x, Is.GreaterThan(bottom.x), "右上がりでない");
                float angle = Mathf.Atan2(top.y - bottom.y, top.x - bottom.x) * Mathf.Rad2Deg;
                Assert.That(angle, Is.InRange(50f, 75f), "傾きがそろっていない");
            }
        }

        [Test]
        public void VISUAL_12_斜線の間隔はHatchSpacingくらい()
        {
            var strokes = CourseSketch.HatchStrokes(0f, 10f, seed: 3);
            Assert.That(strokes.Count, Is.InRange((int)(10f / CourseSketch.HatchSpacing) - 2, (int)(10f / CourseSketch.HatchSpacing) + 2));
        }

        [Test]
        public void VISUAL_12_短い地面でも壊れない()
        {
            Assert.That(CourseSketch.HatchStrokes(5f, 5.05f, seed: 4).Count, Is.GreaterThanOrEqualTo(0));
        }

        // ---------- VISUAL-13 ブロック ----------

        [Test]
        public void VISUAL_13_塗りはブロックの内側を埋める()
        {
            var points = CourseSketch.Scribble(Block, seed: 1);
            var inner = new Rect(Block.xMin + CourseSketch.ScribbleInset, Block.yMin + CourseSketch.ScribbleInset,
                Block.width - CourseSketch.ScribbleInset * 2f, Block.height - CourseSketch.ScribbleInset * 2f);
            AssertInside(points, inner, Tolerance, "scribble");
            Assert.That(points.Max(p => p.x) - points.Min(p => p.x), Is.GreaterThan(inner.width * 0.8f), "横に広がっていない");
            Assert.That(points.Max(p => p.y) - points.Min(p => p.y), Is.GreaterThan(inner.height * 0.8f), "縦に広がっていない");
        }

        [Test]
        public void VISUAL_13_塗りはシードで決まる()
        {
            CollectionAssert.AreEqual(CourseSketch.Scribble(Block, 5), CourseSketch.Scribble(Block, 5));
            CollectionAssert.AreNotEqual(CourseSketch.Scribble(Block, 5), CourseSketch.Scribble(Block, 6));
        }

        [Test]
        public void VISUAL_13_輪郭は当たり判定の四角から外れない()
        {
            AssertInside(CourseSketch.RectOutline(Block), Block, Tolerance, "outline");
        }

        [Test]
        public void VISUAL_13_輪郭は一筆で描いて少し行き過ぎる()
        {
            var points = CourseSketch.RectOutline(Block);
            float overshoot = Vector2.Distance(points[0], points[points.Count - 1]);
            Assert.That(overshoot, Is.InRange(0.05f, 0.15f));
        }

        // ---------- VISUAL-14 穴 ----------

        [Test]
        public void VISUAL_14_破れたふちは上から下へギザギザに進む()
        {
            var points = CourseSketch.TornEdge(7f, 0f, -3f, seed: 2);
            Assert.That(points[0].y, Is.EqualTo(0f));
            Assert.That(points[points.Count - 1].y, Is.EqualTo(-3f));
            for (int i = 1; i < points.Count; i++) Assert.That(points[i].y, Is.LessThan(points[i - 1].y), $"i={i}");
            foreach (var p in points) Assert.That(Mathf.Abs(p.x - 7f), Is.LessThanOrEqualTo(CourseSketch.TornAmp + 1e-4f));
            Assert.That(points.Select(p => p.x).Distinct().Count(), Is.GreaterThan(3), "ギザギザしていない");
        }

        // ---------- VISUAL-16 コイン ----------

        [Test]
        public void VISUAL_16_丸の輪郭は半径に沿って一周より少し多く描く()
        {
            var center = new Vector2(2f, 1f);
            const float r = 0.22f;
            var points = CourseSketch.CircleOutline(center, r, seed: 3);
            foreach (var p in points) Assert.That(Vector2.Distance(p, center), Is.EqualTo(r).Within(Tolerance));
            float first = Mathf.Atan2(points[0].y - center.y, points[0].x - center.x);
            float last = Mathf.Atan2(points[points.Count - 1].y - center.y, points[points.Count - 1].x - center.x);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(first * Mathf.Rad2Deg, last * Mathf.Rad2Deg)), Is.EqualTo(20f).Within(1f));
        }
    }
}
