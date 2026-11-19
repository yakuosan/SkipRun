using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 YT-05、YT-06、YT-09、YT-10 / 設計 6.77「YouTube Playables の SDK」
    public class PlatformTests
    {
        // ---------- YT-10 セーブの形 ----------

        [Test]
        public void YT_10_セーブはバージョンから始まるキーと値の行()
        {
            var state = new SaveState { Best = 95.348f, Tutorial = 5 };
            Assert.That(state.Serialize(), Is.EqualTo("v=1\nbest=95.34\ntutorial=5"));
        }

        [Test]
        public void YT_10_書いたセーブを読むと同じ中身になる()
        {
            var read = SaveState.Parse(new SaveState { Best = 120.5f, Tutorial = 7 }.Serialize());
            Assert.That(read.Best, Is.EqualTo(120.5f).Within(1e-4f));
            Assert.That(read.Tutorial, Is.EqualTo(7));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("こわれたデータ")]
        [TestCase("{\"best\":12}")]
        public void YT_10_空や壊れたセーブは初期値になる(string data)
        {
            var read = SaveState.Parse(data);
            Assert.That(read.Best, Is.EqualTo(0f));
            Assert.That(read.Tutorial, Is.EqualTo(0));
        }

        [Test]
        public void YT_10_知らないキーや壊れた行は読み飛ばす()
        {
            var read = SaveState.Parse("v=2\nbest=abc\nskin=red\ntutorial=3\n\nbest=40.5\nnoequal");
            Assert.That(read.Best, Is.EqualTo(40.5f).Within(1e-4f));
            Assert.That(read.Tutorial, Is.EqualTo(3));
        }

        [Test]
        public void YT_10_古いバージョンのセーブも読める()
        {
            // v=1 より前の形はないが、v が無い・小さいセーブでも、知っているキーは読む
            var read = SaveState.Parse("best=10\ntutorial=1");
            Assert.That(read.Best, Is.EqualTo(10f));
            Assert.That(read.Tutorial, Is.EqualTo(1));
        }

        [Test]
        public void YT_10_負の値や大きすぎるビットは受け付けない()
        {
            var read = SaveState.Parse("v=1\nbest=-5\ntutorial=99");
            Assert.That(read.Best, Is.EqualTo(0f));
            Assert.That(read.Tutorial, Is.EqualTo(99 & 7));
        }

        // ---------- YT-09 読み込みが終わるまで保存しない ----------

        [Test]
        public void YT_09_読み込み前は保存せず読み込み後にまとめて保存する()
        {
            var slot = new SaveSlot(needsLoad: true);
            slot.State.Best = 50f;
            Assert.That(slot.Save(), Is.Null, "読み込み前に保存してはいけない");

            string write = slot.OnLoaded("v=1\nbest=80\ntutorial=2");
            Assert.That(write, Is.Not.Null, "待っていた保存を、読み込み後にする");
            var merged = SaveState.Parse(write);
            Assert.That(merged.Best, Is.EqualTo(80f), "ベストは大きいほう");
            Assert.That(merged.Tutorial, Is.EqualTo(2));
            Assert.That(slot.Save(), Is.Not.Null, "読み込み後はすぐ保存できる");
        }

        [Test]
        public void YT_09_保存したいことがなければ読み込み後も保存しない()
        {
            var slot = new SaveSlot(needsLoad: true);
            Assert.That(slot.OnLoaded("v=1\nbest=30"), Is.Null);
            Assert.That(slot.State.Best, Is.EqualTo(30f));
        }

        [Test]
        public void YT_09_案内の進み具合は覚えたものを合わせる()
        {
            var slot = new SaveSlot(needsLoad: true);
            slot.State.Tutorial = 1; // この端末でジャンプを覚えた
            slot.Save();
            var merged = SaveState.Parse(slot.OnLoaded("v=1\ntutorial=4")); // クラウドには巻き戻し
            Assert.That(merged.Tutorial, Is.EqualTo(5));
        }

        [Test]
        public void YT_09_読み込みに失敗したらそのプレイでは保存しない()
        {
            var slot = new SaveSlot(needsLoad: true);
            slot.State.Best = 10f;
            slot.Save();
            slot.OnLoadFailed();
            Assert.That(slot.Save(), Is.Null);
        }

        [Test]
        public void YT_07_Playablesの外では読み込みを待たずに保存できる()
        {
            var slot = new SaveSlot(needsLoad: false);
            slot.State.Best = 12f;
            Assert.That(slot.Save(), Is.Not.Null);
        }

        // ---------- YT-06 スコア ----------

        [Test]
        public void YT_06_送るスコアは秒を整数に切り捨てたもの()
        {
            Assert.That(PlayablesScore.Value(95.99f), Is.EqualTo(95));
            Assert.That(PlayablesScore.Value(60f), Is.EqualTo(60));
            Assert.That(PlayablesScore.ShouldSend(0.9f), Is.False, "切り捨てて 0 なら送らない");
            Assert.That(PlayablesScore.ShouldSend(1f), Is.True);
        }

        [Test]
        public void YT_06_送るスコアはゲーム内の時間の表示と同じ秒()
        {
            // ゲーム内は m:ss(秒未満切り捨て)。95.99 秒は 1:35 と表示され、送るのも 95
            Assert.That(PlayablesScore.Value(95.99f), Is.EqualTo(60 + 35));
        }
    }
}
