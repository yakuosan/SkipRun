using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 UI-03, UI-07 / 設計 6.58「進み具合」「ミス画面」
    public class HudMathTests
    {
        const float Eps = 1e-4f;

        [TestCase(10f, 0f, 1f / 3f, 0f)]    // 全体は最低 30 秒
        [TestCase(50f, 40f, 1f, 0.8f)]      // 今がいちばん長い
        [TestCase(20f, 60f, 1f / 3f, 1f)]   // ベストがいちばん長い
        [TestCase(0f, 0f, 0f, 0f)]
        public void UI_03_進み具合とベストの位置の割合(float time, float best, float expectedTime, float expectedBest)
        {
            var p = HudMath.Progress(time, best);
            Assert.That(p.Time, Is.EqualTo(expectedTime).Within(Eps));
            Assert.That(p.Best, Is.EqualTo(expectedBest).Within(Eps));
            Assert.That(p.ShowBest, Is.EqualTo(best > 0f));
        }

        [Test]
        public void UI_03_小口の線は進み具合に応じて増える()
        {
            const float width = 900f;
            Assert.That(HudMath.EdgeCount(width, 0f), Is.EqualTo(0));
            Assert.That(HudMath.EdgeCount(width, 1f), Is.EqualTo((int)(width / HudMath.EdgeSpacing)));
            int previous = 0;
            for (float p = 0f; p <= 1f; p += 0.05f)
            {
                int count = HudMath.EdgeCount(width, p);
                Assert.That(count, Is.GreaterThanOrEqualTo(previous));
                previous = count;
            }
        }

        [Test]
        public void UI_03_小口の線の長さは帯の高さの7割から10割()
        {
            const float height = 36f;
            for (int i = 0; i < 200; i++)
            {
                Assert.That(HudMath.EdgeLength(i, height), Is.InRange(height * 0.7f, height));
                Assert.That(HudMath.EdgeLength(i, height), Is.EqualTo(HudMath.EdgeLength(i, height)));
            }
        }

        [Test]
        public void UI_07_ミス画面の角のめくれは小さい範囲を1秒で往復する()
        {
            for (float t = 0f; t < 3f; t += 0.01f)
            {
                Assert.That(HudMath.MissCurl(t), Is.InRange(HudMath.MissCurlMin, HudMath.MissCurlMax));
                Assert.That(HudMath.MissCurl(t + 1f), Is.EqualTo(HudMath.MissCurl(t)).Within(1e-3f));
            }
            Assert.That(HudMath.MissCurl(0.5f), Is.Not.EqualTo(HudMath.MissCurl(0f)));
        }
    }
}
