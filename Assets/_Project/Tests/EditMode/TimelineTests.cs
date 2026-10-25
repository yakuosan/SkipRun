using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 MOVE-01, MOVE-02 / 設計 3章「時間と移動」
    public class TimelineTests
    {
        const float Eps = 1e-3f;
        static float TimeToMaxSpeed => (Tuning.MaxSpeed - Tuning.BaseSpeed) / Tuning.Accel;

        [Test]
        public void MOVE_02_開始時の速度はBaseSpeed()
        {
            Assert.That(Timeline.Speed(0f), Is.EqualTo(Tuning.BaseSpeed).Within(Eps));
        }

        [TestCase(10f)]
        [TestCase(60f)]
        public void MOVE_02_速度はAccelずつ上がる(float t)
        {
            Assert.That(Timeline.Speed(t), Is.EqualTo(Tuning.BaseSpeed + Tuning.Accel * t).Within(Eps));
        }

        [TestCase(120f)]
        [TestCase(300f)]
        [TestCase(10000f)]
        public void MOVE_02_速度はMaxSpeedで止まる(float t)
        {
            Assert.That(Timeline.Speed(t), Is.EqualTo(Tuning.MaxSpeed).Within(Eps));
        }

        [Test]
        public void MOVE_01_距離は0から始まる()
        {
            Assert.That(Timeline.Distance(0f), Is.EqualTo(0f).Within(Eps));
        }

        [Test]
        public void MOVE_01_距離は最高速度に達する前後でつながっている()
        {
            float tMax = TimeToMaxSpeed;
            float before = Timeline.Distance(tMax - 1e-3f);
            float after = Timeline.Distance(tMax + 1e-3f);
            Assert.That(after - before, Is.EqualTo(Tuning.MaxSpeed * 2e-3f).Within(0.01f));
        }

        [Test]
        public void MOVE_01_距離の増え方は速度と一致する()
        {
            const float dt = 0.01f;
            for (float t = 0f; t < 300f; t += 7.3f)
            {
                float slope = (Timeline.Distance(t + dt) - Timeline.Distance(t)) / dt;
                Assert.That(slope, Is.EqualTo(Timeline.Speed(t + dt * 0.5f)).Within(0.05f), $"t={t}");
            }
        }

        [Test]
        public void MOVE_01_距離から求めた速度は時間から求めた速度と一致する()
        {
            for (float t = 0f; t < 300f; t += 5.1f)
            {
                Assert.That(Timeline.SpeedAtDistance(Timeline.Distance(t)), Is.EqualTo(Timeline.Speed(t)).Within(0.01f), $"t={t}");
            }
        }
    
        [Test]
        public void COURSE_06_距離から求めた時刻は時間から求めた距離の逆になる()
        {
            for (float t = 0f; t < 300f; t += 5.1f)
            {
                Assert.That(Timeline.TimeAtDistance(Timeline.Distance(t)), Is.EqualTo(t).Within(0.01f), $"t={t}");
            }
        }
    }
}
