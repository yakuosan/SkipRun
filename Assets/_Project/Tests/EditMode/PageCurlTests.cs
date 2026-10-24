using NUnit.Framework;
using UnityEngine;

namespace SkipRun.Tests
{
    // 要件 UI-06 / 設計 6.6「ページカール」
    public class PageCurlTests
    {
        const float Eps = 1e-3f;
        const float R = 0.1f;
        static readonly Rect Page = new Rect(0f, 0f, 9f, 16f);
        static readonly Vector2[] Corners =
        {
            new Vector2(Page.xMin, Page.yMin), new Vector2(Page.xMax, Page.yMin),
            new Vector2(Page.xMin, Page.yMax), new Vector2(Page.xMax, Page.yMax),
        };

        static readonly Vector2 N = PageCurl.Normal(fromRight: true);

        [Test]
        public void UI_06_スキップは右下の角から巻き戻しは左下の角からめくれる()
        {
            var skip = PageCurl.Normal(fromRight: true);
            var rewind = PageCurl.Normal(fromRight: false);
            Assert.That(skip.x, Is.GreaterThan(0f));
            Assert.That(skip.y, Is.LessThan(0f));
            Assert.That(rewind.x, Is.LessThan(0f));
            Assert.That(rewind.y, Is.LessThan(0f));
            Assert.That(skip.magnitude, Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void UI_06_折り目より手前の点は動かない()
        {
            var p = new Vector2(2f, 3f);
            float fold = Vector2.Dot(p, N) + 0.5f;
            var c = PageCurl.Apply(p, N, fold, R);
            Assert.That(Vector2.Distance(c.Position, p), Is.LessThan(Eps));
            Assert.That(c.Angle, Is.EqualTo(0f));
            Assert.That(c.IsBack, Is.False);
        }

        [Test]
        public void UI_06_丸まりの途中の点は円筒に沿う()
        {
            var p = new Vector2(5f, 5f);
            float d = R * Mathf.PI * 0.5f; // ちょうど真上を向く位置
            float fold = Vector2.Dot(p, N) - d;
            var c = PageCurl.Apply(p, N, fold, R);
            Assert.That(Vector2.Dot(c.Position, N) - fold, Is.EqualTo(R).Within(Eps));
            Assert.That(c.Angle, Is.EqualTo(Mathf.PI * 0.5f).Within(Eps));
        }

        [Test]
        public void UI_06_丸まりきった先は裏返って重なる()
        {
            var p = new Vector2(5f, 5f);
            float d = R * Mathf.PI + 0.7f;
            float fold = Vector2.Dot(p, N) - d;
            var c = PageCurl.Apply(p, N, fold, R);
            Assert.That(c.IsBack, Is.True);
            Assert.That(Vector2.Dot(c.Position, N) - fold, Is.EqualTo(-0.7f).Within(Eps));
            Assert.That(c.Angle, Is.EqualTo(Mathf.PI).Within(Eps));
        }

        [Test]
        public void UI_06_折り目に沿った方向には動かない()
        {
            var p = new Vector2(5f, 5f);
            var along = new Vector2(-N.y, N.x);
            float fold = Vector2.Dot(p, N) - 1f;
            var c = PageCurl.Apply(p, N, fold, R);
            Assert.That(Vector2.Dot(c.Position - p, along), Is.EqualTo(0f).Within(Eps));
        }

        [Test]
        public void UI_06_めくり始めはページ全体が平ら()
        {
            float fold = PageCurl.FoldOffset(Page, N, R, 0f);
            foreach (var corner in Corners)
            {
                Assert.That(PageCurl.Apply(corner, N, fold, R).Angle, Is.EqualTo(0f), $"{corner}");
            }
        }

        [Test]
        public void UI_06_めくり終わるとページは画面の外に出ている()
        {
            float fold = PageCurl.FoldOffset(Page, N, R, 1f);
            float screenMin = float.MaxValue;
            foreach (var corner in Corners) screenMin = Mathf.Min(screenMin, Vector2.Dot(corner, N));
            // ページ上のどの点も、画面のいちばん手前の角より外側にある
            for (float x = Page.xMin; x <= Page.xMax; x += 0.5f)
            {
                for (float y = Page.yMin; y <= Page.yMax; y += 0.5f)
                {
                    var c = PageCurl.Apply(new Vector2(x, y), N, fold, R);
                    Assert.That(Vector2.Dot(c.Position, N), Is.LessThan(screenMin), $"({x},{y})");
                }
            }
        }

        [Test]
        public void UI_06_折り目はめくる角から反対側へ進む()
        {
            float start = PageCurl.FoldOffset(Page, N, R, 0f);
            float mid = PageCurl.FoldOffset(Page, N, R, 0.5f);
            float end = PageCurl.FoldOffset(Page, N, R, 1f);
            Assert.That(start, Is.GreaterThan(mid));
            Assert.That(mid, Is.GreaterThan(end));
        }
    }
}
