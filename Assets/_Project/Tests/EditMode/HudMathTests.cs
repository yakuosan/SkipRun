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

        // ---------- UI-11 UI の大きさ ----------

        static float Scale(float width, float height)
        {
            var reference = HudMath.ReferenceResolution(width / height);
            return System.Math.Min(width / reference.x, height / reference.y); // CanvasScaler の Expand と同じ
        }

        [Test]
        public void UI_11_縦長は1080x1920横長は1920x1080を基準にする()
        {
            Assert.That(HudMath.ReferenceResolution(9f / 16f), Is.EqualTo(new UnityEngine.Vector2(1080f, 1920f)));
            Assert.That(HudMath.ReferenceResolution(16f / 9f), Is.EqualTo(new UnityEngine.Vector2(1920f, 1080f)));
        }

        [Test]
        public void UI_11_横長の画面でUIが小さくなりすぎない()
        {
            Assert.That(Scale(1280f, 720f), Is.GreaterThan(0.6f));
            Assert.That(Scale(1920f, 1080f), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void UI_11_正方形の前後で大きさが飛ばない()
        {
            float justPortrait = Scale(999f, 1000f), justLandscape = Scale(1001f, 1000f);
            Assert.That(justLandscape / justPortrait, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void UI_11_中央のカードはどの比率でも画面に収まる()
        {
            // 基準解像度の短い辺(1080)に、いちばん大きいカード(タイトル 900×1000)が収まる
            foreach (float aspect in new[] { 9f / 32f, 9f / 16f, 1f, 16f / 9f, 32f / 9f })
            {
                var reference = HudMath.ReferenceResolution(aspect);
                Assert.That(reference.x, Is.GreaterThanOrEqualTo(900f), $"aspect={aspect}");
                Assert.That(reference.y, Is.GreaterThanOrEqualTo(1000f), $"aspect={aspect}");
            }
        }
    }
}
