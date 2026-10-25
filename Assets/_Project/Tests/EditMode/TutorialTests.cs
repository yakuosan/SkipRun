using System.Linq;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 ONB-01〜06 / 設計 6.9「初めて遊ぶ人への案内」
    public class TutorialTests
    {
        const float Speed = 8f;
        static float Near => Speed * Tuning.JumpHintSeconds * 0.5f;
        static float Far => Speed * Tuning.JumpHintSeconds * 2f;

        [Test]
        public void ONB_02_ジャンプを覚える前は障害物が近いとジャンプの案内()
        {
            var t = new Tutorial();
            Assert.That(t.Evaluate(RunState.Running, Near, Speed, false, 1), Is.EqualTo(Hint.Jump));
            Assert.That(t.Evaluate(RunState.Running, Far, Speed, false, 1), Is.EqualTo(Hint.None), "遠いときは出さない");
            Assert.That(t.Evaluate(RunState.Title, Near, Speed, false, 1), Is.EqualTo(Hint.None), "プレイ中だけ");
        }

        [Test]
        public void ONB_01_ジャンプを覚えたらジャンプの案内は出ない()
        {
            var t = new Tutorial();
            t.JumpLearned = true;
            Assert.That(t.Evaluate(RunState.Running, Near, Speed, false, 1), Is.EqualTo(Hint.None));
        }

        [Test]
        public void ONB_03_スキップの案内はAD壁の警告とゲージがあるとき()
        {
            var t = new Tutorial { JumpLearned = true };
            Assert.That(t.Evaluate(RunState.Running, Far, Speed, true, 1), Is.EqualTo(Hint.Skip));
            Assert.That(t.Evaluate(RunState.Running, Far, Speed, true, 0), Is.EqualTo(Hint.None), "ゲージがなければ出さない");
            Assert.That(t.Evaluate(RunState.Running, Far, Speed, false, 1), Is.EqualTo(Hint.None), "警告がなければ出さない");
            t.SkipLearned = true;
            Assert.That(t.Evaluate(RunState.Running, Far, Speed, true, 1), Is.EqualTo(Hint.None), "覚えたら出さない");
        }

        [Test]
        public void ONB_03_スキップの案内はジャンプの案内より優先する()
        {
            var t = new Tutorial();
            Assert.That(t.Evaluate(RunState.Running, Near, Speed, true, 1), Is.EqualTo(Hint.Skip));
        }

        [Test]
        public void ONB_04_巻き戻しの案内はミス中でゲージがあるとき()
        {
            var t = new Tutorial();
            Assert.That(t.Evaluate(RunState.Miss, Far, Speed, false, 1), Is.EqualTo(Hint.Rewind));
            Assert.That(t.Evaluate(RunState.Miss, Far, Speed, false, 0), Is.EqualTo(Hint.None));
            t.RewindLearned = true;
            Assert.That(t.Evaluate(RunState.Miss, Far, Speed, false, 1), Is.EqualTo(Hint.None));
        }

        [Test]
        public void ONB_01_覚えたかの記録は保存して読み戻せる()
        {
            foreach (int bits in Enumerable.Range(0, 8))
            {
                var t = Tutorial.FromBits(bits);
                Assert.That(t.ToBits(), Is.EqualTo(bits));
            }
            var learned = new Tutorial { JumpLearned = true, RewindLearned = true };
            var restored = Tutorial.FromBits(learned.ToBits());
            Assert.That(restored.JumpLearned, Is.True);
            Assert.That(restored.SkipLearned, Is.False);
            Assert.That(restored.RewindLearned, Is.True);
        }

        [Test]
        public void ONB_04_巻き戻しを覚えるまではミス画面で長く待つ()
        {
            Assert.That(new Tutorial().MissWaitTime, Is.EqualTo(Tuning.RewindHintWaitTime));
            Assert.That(new Tutorial { RewindLearned = true }.MissWaitTime, Is.EqualTo(Tuning.MissWaitTime));
        }
    }
}
