using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 UI-06 / 設計 6.6「ページめくり演出」のタイミング
    public class PageFlipTests
    {
        const float Eps = 1e-4f;

        [Test]
        public void UI_06_めくれるのは1枚だけ()
        {
            Assert.That(Tuning.FlipPageCount, Is.EqualTo(1));
        }

        [Test]
        public void UI_06_1枚のときは演出の長さいっぱいでめくれる()
        {
            if (Tuning.FlipPageCount == 1)
            {
                Assert.That(Tuning.FlipPageTime, Is.EqualTo(Tuning.FlipEffectDuration));
            }
            Assert.That(PageFlip.PageStartTime(0), Is.EqualTo(0f));
            Assert.That(PageFlip.PageProgress(0, Tuning.FlipEffectDuration * 0.5f), Is.EqualTo(0.5f).Within(Eps));
        }

        [Test]
        public void UI_06_1枚目は演出の開始と同時にめくれ始める()
        {
            Assert.That(PageFlip.PageProgress(0, 0f), Is.EqualTo(0f));
            Assert.That(PageFlip.PageProgress(0, 0.01f), Is.GreaterThan(0f));
        }

        [Test]
        public void UI_06_最後のページはちょうど演出の終わりにめくれ終わる()
        {
            int last = Tuning.FlipPageCount - 1;
            Assert.That(PageFlip.PageProgress(last, Tuning.FlipEffectDuration - 0.01f), Is.LessThan(1f));
            Assert.That(PageFlip.PageProgress(last, Tuning.FlipEffectDuration), Is.EqualTo(1f).Within(Eps));
        }

        [Test]
        public void UI_06_ページは上から順にめくれ始める()
        {
            for (int i = 1; i < Tuning.FlipPageCount; i++)
            {
                Assert.That(PageFlip.PageStartTime(i), Is.GreaterThan(PageFlip.PageStartTime(i - 1)), $"page {i}");
            }
        }

        [Test]
        public void UI_06_1枚がめくれるのにFlipPageTimeかかる()
        {
            for (int i = 0; i < Tuning.FlipPageCount; i++)
            {
                float start = PageFlip.PageStartTime(i);
                Assert.That(PageFlip.PageProgress(i, start + Tuning.FlipPageTime * 0.5f), Is.EqualTo(0.5f).Within(Eps), $"page {i}");
                Assert.That(PageFlip.PageProgress(i, start + Tuning.FlipPageTime), Is.EqualTo(1f).Within(Eps), $"page {i}");
            }
        }

        [Test]
        public void UI_06_めくれ具合は0から1の範囲で戻らない()
        {
            for (int i = 0; i < Tuning.FlipPageCount; i++)
            {
                float previous = 0f;
                for (float t = -0.1f; t < Tuning.FlipEffectDuration + 0.2f; t += 0.01f)
                {
                    float p = PageFlip.PageProgress(i, t);
                    Assert.That(p, Is.InRange(0f, 1f));
                    Assert.That(p, Is.GreaterThanOrEqualTo(previous));
                    previous = p;
                }
            }
        }

        [Test]
        public void UI_06_折り目はなめらかに加速して減速する()
        {
            Assert.That(PageFlip.Ease(0f), Is.EqualTo(0f));
            Assert.That(PageFlip.Ease(1f), Is.EqualTo(1f).Within(Eps));
            Assert.That(PageFlip.Ease(0.5f), Is.EqualTo(0.5f).Within(Eps));
            Assert.That(PageFlip.Ease(0.1f), Is.LessThan(0.1f), "はじめはゆっくり");
            Assert.That(PageFlip.Ease(0.9f), Is.GreaterThan(0.9f), "終わりもゆっくり");
        }

        [Test]
        public void UI_06_演出中かどうか()
        {
            Assert.That(PageFlip.IsPlaying(0f), Is.True);
            Assert.That(PageFlip.IsPlaying(Tuning.FlipEffectDuration - 0.01f), Is.True);
            Assert.That(PageFlip.IsPlaying(Tuning.FlipEffectDuration), Is.False);
        }
    }
}
