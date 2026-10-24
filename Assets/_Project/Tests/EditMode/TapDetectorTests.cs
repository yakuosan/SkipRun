using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 INPUT-01〜04
    public class TapDetectorTests
    {
        const float Quick = Tuning.DoubleTapTime * 0.5f;
        const float Slow = Tuning.DoubleTapTime * 1.5f;

        [Test]
        public void INPUT_01_1回押すとタップになる()
        {
            var result = new TapDetector().Register(0f, Side.Right);
            Assert.That(result.Tap, Is.True);
            Assert.That(result.DoubleRight, Is.False);
            Assert.That(result.DoubleLeft, Is.False);
        }

        [TestCase(Side.Right)]
        [TestCase(Side.Left)]
        public void INPUT_02_同じ側を素早く2回押すとその側のダブルタップになる(Side side)
        {
            var detector = new TapDetector();
            detector.Register(1f, side);
            var second = detector.Register(1f + Quick, side);
            Assert.That(second.DoubleRight, Is.EqualTo(side == Side.Right));
            Assert.That(second.DoubleLeft, Is.EqualTo(side == Side.Left));
        }

        [Test]
        public void INPUT_02_ちょうどDoubleTapTimeならダブルタップになる()
        {
            var detector = new TapDetector();
            detector.Register(1f, Side.Right);
            Assert.That(detector.Register(1f + Tuning.DoubleTapTime, Side.Right).DoubleRight, Is.True);
        }

        [Test]
        public void INPUT_02_間隔が長いとダブルタップにならない()
        {
            var detector = new TapDetector();
            detector.Register(1f, Side.Right);
            Assert.That(detector.Register(1f + Slow, Side.Right).DoubleRight, Is.False);
        }

        [Test]
        public void INPUT_02_左右別々に押してもダブルタップにならない()
        {
            var detector = new TapDetector();
            detector.Register(1f, Side.Left);
            var second = detector.Register(1f + Quick, Side.Right);
            Assert.That(second.DoubleRight, Is.False);
            Assert.That(second.DoubleLeft, Is.False);
        }

        [Test]
        public void INPUT_03_ダブルタップの2回目もタップとして届く()
        {
            var detector = new TapDetector();
            detector.Register(1f, Side.Right);
            Assert.That(detector.Register(1f + Quick, Side.Right).Tap, Is.True);
        }

        [Test]
        public void INPUT_04_3連打してもダブルタップは1回だけ()
        {
            var detector = new TapDetector();
            int doubles = 0;
            for (int i = 0; i < 3; i++)
            {
                if (detector.Register(1f + i * Quick, Side.Right).DoubleRight) doubles++;
            }
            Assert.That(doubles, Is.EqualTo(1));
        }
    }
}
