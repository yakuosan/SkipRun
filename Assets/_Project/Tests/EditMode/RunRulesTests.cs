using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 FLOW / SKIP / REWIND / GAUGE / MISS / SCORE
    public class RunRulesTests
    {
        const float Dt = 1f / 60f;
        static readonly TapResult None = new TapResult();
        static readonly TapResult Tap = new TapResult { Tap = true };
        static readonly TapResult SkipInput = new TapResult { Tap = true, DoubleRight = true };
        static readonly TapResult RewindInput = new TapResult { Tap = true, DoubleLeft = true };

        static RunRules NewRules(float best = 0f, int seed = 7)
        {
            int next = seed;
            return new RunRules(best, () => next++);
        }

        static RunRules Running(float best = 0f, int seed = 7)
        {
            var rules = NewRules(best, seed);
            rules.Update(Dt, Tap);
            Assert.That(rules.State, Is.EqualTo(RunState.Running));
            return rules;
        }

        // 何も操作せずに走らせると、最初の障害物でミスする
        static void RunUntilMiss(RunRules rules)
        {
            for (int i = 0; i < 60 * 120 && rules.State == RunState.Running; i++) rules.Update(Dt, None);
            Assert.That(rules.State, Is.EqualTo(RunState.Miss), "ミスしなかった");
        }

        static void Wait(RunRules rules, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) rules.Update(Dt, None);
        }

        // ---------- FLOW ----------

        [Test]
        public void FLOW_01_起動時はタイトルで時間は止まっている()
        {
            var rules = NewRules();
            Assert.That(rules.State, Is.EqualTo(RunState.Title));
            Wait(rules, 1f);
            Assert.That(rules.Time, Is.EqualTo(0f));
        }

        [Test]
        public void FLOW_02_タイトルでタップするとプレイが始まりジャンプはしない()
        {
            var rules = NewRules();
            rules.Update(Dt, Tap);
            Assert.That(rules.State, Is.EqualTo(RunState.Running));
            Assert.That(rules.Player.Grounded, Is.True);
        }

        [Test]
        public void FLOW_03_プレイ中は時間が実時間どおり進む()
        {
            var rules = Running();
            float before = rules.Time;
            for (int i = 0; i < 30; i++) rules.Update(Dt, None);
            Assert.That(rules.Time - before, Is.EqualTo(30 * Dt).Within(1e-4f));
        }

        [Test]
        public void FLOW_04_ミス中は時間が止まる()
        {
            var rules = Running();
            RunUntilMiss(rules);
            float t = rules.Time;
            rules.Update(Dt, None);
            Assert.That(rules.Time, Is.EqualTo(t));
        }

        [Test]
        public void FLOW_05_ゲームオーバー後のタップで新しいコースから始まる()
        {
            var seeds = new List<int>();
            int next = 100;
            var rules = new RunRules(0f, () => { seeds.Add(next); return next++; });
            rules.Update(Dt, Tap);
            rules.Update(Dt, SkipInput); // ゲージを使い切る
            RunUntilMiss(rules);
            Wait(rules, 1f);
            Assert.That(rules.State, Is.EqualTo(RunState.GameOver));

            Wait(rules, RunRules.GameOverInputDelay);
            rules.Update(Dt, Tap);

            Assert.That(rules.State, Is.EqualTo(RunState.Running));
            Assert.That(rules.Time, Is.EqualTo(0f));
            Assert.That(rules.Gauge, Is.EqualTo(Tuning.GaugeStart));
            Assert.That(rules.Coins, Is.EqualTo(0));
            Assert.That(seeds.Count, Is.EqualTo(2), "COURSE-02:ランごとに新しいシード");
        }

        [Test]
        public void FLOW_06_ゲームオーバー直後のタップは無視する()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            RunUntilMiss(rules);
            Wait(rules, RunRules.NoGaugeMissTime + Dt);
            Assert.That(rules.State, Is.EqualTo(RunState.GameOver));

            rules.Update(Dt, Tap);
            Assert.That(rules.State, Is.EqualTo(RunState.GameOver));
        }

        // ---------- SKIP ----------

        [Test]
        public void SKIP_01_右ダブルタップで時間が10秒進みゲージが減る()
        {
            var rules = Running();
            float t = rules.Time;
            rules.Update(Dt, SkipInput);
            Assert.That(rules.Time, Is.EqualTo(t + Tuning.SkipSeconds).Within(1e-4f));
            Assert.That(rules.Gauge, Is.EqualTo(Tuning.GaugeStart - 1));
        }

        [Test]
        public void SKIP_02_スキップ後は地面に立ち無敵になる()
        {
            var rules = Running();
            rules.Update(Dt, Tap);
            rules.Update(Dt, None); // 空中にいる
            rules.Update(Dt, SkipInput);
            Assert.That(rules.Player.Grounded, Is.True);
            Assert.That(rules.Player.Y, Is.EqualTo(0f));
            Assert.That(rules.InvincibleTimer, Is.EqualTo(Tuning.InvincibleTime));
        }

        [Test]
        public void SKIP_03_スキップした入力ではジャンプしない()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            rules.Update(Dt, None);
            Assert.That(rules.Player.Grounded, Is.True);
        }

        [Test]
        public void SKIP_04_ゲージが0ならスキップせず通常のタップになる()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            Wait(rules, 0.5f);
            float t = rules.Time;

            rules.Update(Dt, SkipInput);
            Assert.That(rules.Time, Is.EqualTo(t + Dt).Within(1e-4f));
            Assert.That(rules.Player.Grounded, Is.False, "ジャンプしている");
        }

        [Test]
        public void SKIP_05_スキップで飛ばした区間のコインは取らない()
        {
            var rules = Running();
            var collected = new List<int>();
            rules.CoinCollected += collected.Add;
            rules.Update(Dt, SkipInput);
            Assert.That(collected, Is.Empty);
        }

        [Test]
        public void SKIP_06_スキップを知らせスキップポーズにする()
        {
            var rules = Running();
            var seeks = new List<Side>();
            rules.Seeked += seeks.Add;
            rules.Update(Dt, SkipInput);
            Assert.That(seeks.Count, Is.EqualTo(1));
            Assert.That(seeks[0], Is.EqualTo(Side.Right));
            Assert.That(rules.SkipPoseTimer, Is.EqualTo(RunRules.SkipPoseTime));
        }

        [Test]
        public void FLOW_07_スキップの演出中は時間が止まり入力も受け付けない()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            float t = rules.Time;
            float invincible = rules.InvincibleTimer;
            for (float e = 0f; e < Tuning.FlipEffectDuration - 2f * Dt; e += Dt)
            {
                rules.Update(Dt, Tap);
                Assert.That(rules.Time, Is.EqualTo(t), "演出中に時間が進んだ");
                Assert.That(rules.Player.Grounded, Is.True, "演出中にジャンプした");
            }
            Assert.That(rules.InvincibleTimer, Is.EqualTo(invincible), "演出中に無敵時間が減った");
        }

        [Test]
        public void FLOW_07_演出が終わると時間が進み始める()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            float t = rules.Time;
            Wait(rules, Tuning.FlipEffectDuration + 0.2f);
            Assert.That(rules.Time, Is.GreaterThan(t + 0.1f));
        }

        // ---------- REWIND ----------

        [Test]
        public void REWIND_01_ミス中の左ダブルタップで10秒戻って再開する()
        {
            var rules = Running();
            RunUntilMiss(rules);
            float t = rules.Time;
            int gauge = rules.Gauge;

            rules.Update(Dt, RewindInput);

            Assert.That(rules.State, Is.EqualTo(RunState.Running));
            Assert.That(rules.Time, Is.EqualTo(System.Math.Max(0f, t - Tuning.SkipSeconds)).Within(1e-4f));
            Assert.That(rules.Gauge, Is.EqualTo(gauge - 1));
        }

        [Test]
        public void FLOW_07_巻き戻しの演出中も時間が止まる()
        {
            var rules = Running();
            RunUntilMiss(rules);
            rules.Update(Dt, RewindInput);
            float t = rules.Time;
            for (int i = 0; i < 10; i++) rules.Update(Dt, None);
            Assert.That(rules.Time, Is.EqualTo(t));
            Assert.That(rules.State, Is.EqualTo(RunState.Running));
        }

        [Test]
        public void REWIND_02_巻き戻し後は地面に立ち無敵になる()
        {
            var rules = Running();
            RunUntilMiss(rules);
            rules.Update(Dt, RewindInput);
            Assert.That(rules.Player.Grounded, Is.True);
            Assert.That(rules.Player.Y, Is.EqualTo(0f));
            Assert.That(rules.InvincibleTimer, Is.EqualTo(Tuning.InvincibleTime));
        }

        [Test]
        public void FX_09_巻き戻すと巻き戻しのポーズが始まりめくりの後に減る()
        {
            var rules = Running();
            RunUntilMiss(rules);
            rules.Update(Dt, RewindInput);
            Assert.That(rules.RewindPoseTimer, Is.EqualTo(Tuning.RewindPoseTime));
            // ページめくりの間は減らない
            Wait(rules, Tuning.FlipEffectDuration - 2f * Dt);
            Assert.That(rules.RewindPoseTimer, Is.EqualTo(Tuning.RewindPoseTime));
            Wait(rules, Tuning.RewindPoseTime + 0.2f);
            Assert.That(rules.RewindPoseTimer, Is.EqualTo(0f));
        }

        [Test]
        public void FX_09_スキップでは巻き戻しのポーズにならない()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            Assert.That(rules.RewindPoseTimer, Is.EqualTo(0f));
        }

        [Test]
        public void REWIND_03_プレイ中の左ダブルタップでは巻き戻さない()
        {
            var rules = Running();
            Wait(rules, 1f);
            float t = rules.Time;
            int gauge = rules.Gauge;
            rules.Update(Dt, RewindInput);
            Assert.That(rules.Time, Is.EqualTo(t + Dt).Within(1e-4f));
            Assert.That(rules.Gauge, Is.EqualTo(gauge));
        }

        [Test]
        public void REWIND_04_取ったコインは巻き戻しても復活しない()
        {
            // 何も操作しなくても、ミスするまでにコインを取れるシードで確かめる
            for (int seed = 1; seed < 200; seed++)
            {
                var rules = Running(seed: seed);
                var collected = new List<int>();
                rules.CoinCollected += collected.Add;
                RunUntilMiss(rules);
                if (collected.Count == 0) continue;

                var before = collected.ToList();
                rules.Update(Dt, RewindInput);
                Wait(rules, Tuning.SkipSeconds);

                foreach (int id in before) Assert.That(rules.IsCollected(id), Is.True, $"coin {id}");
                Assert.That(collected.Distinct().Count(), Is.EqualTo(collected.Count), "同じコインを2回取った");
                return;
            }
            Assert.Fail("コインを取れるシードが見つからなかった");
        }

        [Test]
        public void REWIND_05_巻き戻しを知らせる()
        {
            var rules = Running();
            RunUntilMiss(rules);
            var seeks = new List<Side>();
            rules.Seeked += seeks.Add;
            rules.Update(Dt, RewindInput);
            Assert.That(seeks.Count, Is.EqualTo(1));
            Assert.That(seeks[0], Is.EqualTo(Side.Left));
        }

        // ---------- GAUGE ----------

        [Test]
        public void GAUGE_01_ラン開始時のゲージはGaugeStart()
        {
            Assert.That(NewRules().Gauge, Is.EqualTo(Tuning.GaugeStart));
        }

        [Test]
        public void GAUGE_03_コインがCoinsPerGauge枚でゲージが1つ増える()
        {
            int gauge = 0, coins = 0;
            for (int i = 0; i < Tuning.CoinsPerGauge - 1; i++) RunRules.ApplyCoin(ref gauge, ref coins);
            Assert.That(gauge, Is.EqualTo(0));
            Assert.That(coins, Is.EqualTo(Tuning.CoinsPerGauge - 1));

            RunRules.ApplyCoin(ref gauge, ref coins);
            Assert.That(gauge, Is.EqualTo(1));
            Assert.That(coins, Is.EqualTo(0));
        }

        [Test]
        public void GAUGE_04_ゲージ最大ならコイン数はCoinsPerGaugeで止まる()
        {
            int gauge = Tuning.GaugeMax, coins = 0;
            for (int i = 0; i < Tuning.CoinsPerGauge * 3; i++) RunRules.ApplyCoin(ref gauge, ref coins);
            Assert.That(gauge, Is.EqualTo(Tuning.GaugeMax));
            Assert.That(coins, Is.EqualTo(Tuning.CoinsPerGauge));
        }

        // ---------- MISS ----------

        [Test]
        public void MISS_04_ゲージがあればMissWaitTimeのあいだ巻き戻しを待つ()
        {
            var rules = Running();
            var missed = 0;
            rules.Missed += () => missed++;
            RunUntilMiss(rules);
            Assert.That(missed, Is.EqualTo(1));
            Assert.That(rules.StateTimer, Is.EqualTo(Tuning.MissWaitTime));

            Wait(rules, Tuning.MissWaitTime - 0.1f);
            Assert.That(rules.State, Is.EqualTo(RunState.Miss));
        }

        [Test]
        public void MISS_05_巻き戻さなければゲームオーバーになる()
        {
            var rules = Running();
            RunUntilMiss(rules);
            Wait(rules, Tuning.MissWaitTime + 0.1f);
            Assert.That(rules.State, Is.EqualTo(RunState.GameOver));
        }

        [Test]
        public void MISS_06_ゲージがなければすぐゲームオーバーになる()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            RunUntilMiss(rules);
            Assert.That(rules.StateTimer, Is.EqualTo(RunRules.NoGaugeMissTime));
            rules.Update(Dt, RewindInput);
            Assert.That(rules.State, Is.EqualTo(RunState.Miss), "ゲージ0では巻き戻せない");
            Wait(rules, RunRules.NoGaugeMissTime);
            Assert.That(rules.State, Is.EqualTo(RunState.GameOver));
        }

        [Test]
        public void MISS_03_無敵中は障害物に当たらない()
        {
            var rules = Running();
            RunUntilMiss(rules);
            rules.Update(Dt, RewindInput);
            // 巻き戻し直後の無敵時間中はミスしない
            for (float t = 0f; t < Tuning.InvincibleTime - 0.05f; t += Dt)
            {
                rules.Update(Dt, None);
                Assert.That(rules.State, Is.EqualTo(RunState.Running));
            }
        }

        // ---------- SCORE ----------

        [Test]
        public void SCORE_01_巻き戻してもスコアは減らない()
        {
            var rules = Running();
            RunUntilMiss(rules);
            float reached = rules.Time;
            rules.Update(Dt, RewindInput);
            Assert.That(rules.Time, Is.LessThan(reached));
            Assert.That(rules.Score, Is.EqualTo(reached));
        }

        [Test]
        public void SCORE_01_スキップで進んだ分もスコアに入る()
        {
            var rules = Running();
            rules.Update(Dt, SkipInput);
            Assert.That(rules.Score, Is.EqualTo(Tuning.SkipSeconds).Within(1e-4f));
        }

        [Test]
        public void SCORE_01_ゲームオーバー時のスコアは到達した最大の時間()
        {
            var rules = Running();
            float maxTime = 0f;
            while (rules.State != RunState.GameOver)
            {
                // ミスしたら、ゲージがある限り巻き戻す
                rules.Update(Dt, rules.State == RunState.Miss ? RewindInput : None);
                maxTime = System.Math.Max(maxTime, rules.Time);
            }
            Assert.That(rules.Score, Is.EqualTo(maxTime).Within(1e-4f));
        }

        [Test]
        public void SCORE_03_ベストを超えたら更新する()
        {
            var rules = Running(best: 0.5f);
            RunUntilMiss(rules);
            Wait(rules, Tuning.MissWaitTime + 0.1f);
            Assert.That(rules.IsNewBest, Is.True);
            Assert.That(rules.Best, Is.EqualTo(rules.Score));
        }

        [Test]
        public void SCORE_03_ベストに届かなければ更新しない()
        {
            var rules = Running(best: 9999f);
            RunUntilMiss(rules);
            Wait(rules, Tuning.MissWaitTime + 0.1f);
            Assert.That(rules.IsNewBest, Is.False);
            Assert.That(rules.Best, Is.EqualTo(9999f));
        }

        // ---------- FX 用の出来事の知らせ ----------

        [Test]
        public void FX_01_接地からのジャンプを知らせる()
        {
            var rules = Running();
            int jumped = 0;
            rules.Jumped += () => jumped++;
            rules.Update(Dt, Tap);
            Assert.That(jumped, Is.EqualTo(1));
            rules.Update(Dt, Tap); // 空中で押してもジャンプしない
            Assert.That(jumped, Is.EqualTo(1));
        }

        [Test]
        public void FX_02_着地を知らせる()
        {
            var rules = Running();
            int landed = 0;
            rules.Landed += () => landed++;
            rules.Update(Dt, Tap);
            for (int i = 0; i < 60 && landed == 0; i++) rules.Update(Dt, None);
            Assert.That(landed, Is.EqualTo(1));
        }

        [Test]
        public void FX_02_スキップの位置合わせは着地として知らせない()
        {
            var rules = Running();
            int landed = 0;
            rules.Landed += () => landed++;
            rules.Update(Dt, Tap);
            rules.Update(Dt, None);
            rules.Update(Dt, SkipInput);
            Assert.That(landed, Is.EqualTo(0));
        }

        [Test]
        public void FX_04_ゲージが増えたかを返す()
        {
            int gauge = 0, coins = Tuning.CoinsPerGauge - 2;
            Assert.That(RunRules.ApplyCoin(ref gauge, ref coins), Is.False);
            Assert.That(RunRules.ApplyCoin(ref gauge, ref coins), Is.True);
            gauge = Tuning.GaugeMax;
            coins = Tuning.CoinsPerGauge - 1;
            Assert.That(RunRules.ApplyCoin(ref gauge, ref coins), Is.False, "最大のときは増えない");
        }

        [Test]
        public void ONB_04_ミス画面で待つ時間を変えられる()
        {
            var rules = Running();
            rules.MissWaitTime = Tuning.RewindHintWaitTime;
            RunUntilMiss(rules);
            Assert.That(rules.StateTimer, Is.EqualTo(Tuning.RewindHintWaitTime));
            Wait(rules, Tuning.MissWaitTime + 0.2f);
            Assert.That(rules.State, Is.EqualTo(RunState.Miss), "延ばした時間のあいだは待つ");
        }
    }
}
