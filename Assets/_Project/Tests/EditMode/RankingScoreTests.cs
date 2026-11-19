using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 RANK-01 / 設計 6.76「unityroom のスコアランキング」
    public class RankingScoreTests
    {
        [Test]
        public void RANK_01_スコアが0のときは送らない()
        {
            Assert.That(RankingScore.ShouldSend(0f), Is.False);
            Assert.That(RankingScore.ShouldSend(0.01f), Is.True);
            Assert.That(RankingScore.ShouldSend(95.3f), Is.True);
        }

        [Test]
        public void RANK_01_送る値は100分の1秒で切り捨てた秒()
        {
            Assert.That(RankingScore.Value(95.678f), Is.EqualTo(95.67f).Within(1e-4f));
            Assert.That(RankingScore.Value(120f), Is.EqualTo(120f).Within(1e-4f));
        }

        [Test]
        public void RANK_01_スコアボードは1番()
        {
            Assert.That(Tuning.RankBoardNo, Is.EqualTo(1));
        }
    }
}
