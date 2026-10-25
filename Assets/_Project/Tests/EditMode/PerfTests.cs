using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 DEV-01〜03、QA-VIS-04 / 設計 6.75「性能の計測モード」
    public class PerfTests
    {
        const float Dt = 1f / 60f;

        [Test]
        public void QA_VIS_04_落ちたフレームは25msを超えたものだけ数える()
        {
            var stats = new FrameStats();
            for (int i = 0; i < 97; i++) stats.Add(i % 2 == 0 ? 0.0162f : 0.0171f); // 16.7ms の前後の揺れは数えない
            stats.Add(0.026f);
            stats.Add(0.034f);
            stats.Add(0.050f);
            Assert.That(stats.Frames, Is.EqualTo(100));
            Assert.That(stats.DroppedRatio, Is.EqualTo(0.03f).Within(1e-5f));
            Assert.That(stats.WorstMs, Is.EqualTo(50f).Within(1e-3f));
        }

        [Test]
        public void DEV_01_平均fpsは経過時間の合計から求める()
        {
            var stats = new FrameStats();
            for (int i = 0; i < 120; i++) stats.Add(Dt);
            Assert.That(stats.AverageFps, Is.EqualTo(60f).Within(0.01f));
            Assert.That(stats.Seconds, Is.EqualTo(2f).Within(1e-3f));
        }

        [Test]
        public void DEV_01_区切ると最初から数え直す()
        {
            var stats = new FrameStats();
            stats.Add(0.1f);
            var saved = stats.Clone();
            stats.Reset();
            Assert.That(saved.Frames, Is.EqualTo(1), "区切る前の統計は残せる");
            Assert.That(stats.Frames, Is.EqualTo(0));
            Assert.That(stats.DroppedRatio, Is.EqualTo(0f));
            Assert.That(stats.WorstMs, Is.EqualTo(0f));
            Assert.That(stats.AverageFps, Is.EqualTo(0f));
        }

        [Test]
        public void DEV_02_左上の角を3秒以内に5回タップすると切り替わる()
        {
            var toggle = new PerfToggle();
            // 角の外のタップは数えない
            Assert.That(toggle.Tap(0.5f, 0.5f, 0f), Is.False);
            for (int i = 0; i < 4; i++) Assert.That(toggle.Tap(0.05f, 0.95f, 0.1f * i), Is.False);
            Assert.That(toggle.Tap(0.05f, 0.95f, 0.5f), Is.True);
            // 間が空きすぎると数え直す
            var slow = new PerfToggle();
            for (int i = 0; i < 5; i++) Assert.That(slow.Tap(0.05f, 0.95f, i * 0.9f), Is.False);
        }

        // 自動プレイで、指定した秒数のあいだ遊び続ける。最後の状態と、到達した時間の最大を返す
        static (RunRules rules, float maxTime, int games) Play(int seed, float seconds)
        {
            int next = seed;
            var rules = new RunRules(0f, () => next++);
            int games = 0;
            float maxTime = 0f;
            rules.GameEnded += () => games++;
            for (float t = 0f; t < seconds; t += Dt)
            {
                rules.Update(Dt, AutoPilot.Decide(rules));
                maxTime = System.Math.Max(maxTime, rules.Time);
            }
            return (rules, maxTime, games);
        }

        [Test]
        public void DEV_03_自動プレイはタイトルから始めて遊び続ける()
        {
            var (rules, maxTime, _) = Play(3, 5f);
            Assert.That(rules.State, Is.Not.EqualTo(RunState.Title));
            Assert.That(maxTime, Is.GreaterThan(3f));
        }

        [Test]
        public void DEV_03_自動プレイはたいてい1分以上走り続ける()
        {
            // 性能を測るには、ゲームが進んで障害物や落書きが増える場面まで走れるとよい
            var reached = Enumerable.Range(0, 10).Select(s => Play(100 + s, 90f).maxTime).OrderBy(t => t).ToList();
            Assert.That(reached[reached.Count / 2], Is.GreaterThan(60f), string.Join(", ", reached.Select(t => t.ToString("F0"))));
        }

        [Test]
        public void DEV_03_自動プレイはゲームオーバーになっても再開する()
        {
            // 何も操作せずにゲームオーバーにしてから、自動プレイに任せる
            int next = 9;
            var rules = new RunRules(0f, () => next++);
            rules.Update(Dt, new TapResult { Tap = true });
            for (float t = 0f; t < 120f && rules.State != RunState.GameOver; t += Dt) rules.Update(Dt, default);
            Assert.That(rules.State, Is.EqualTo(RunState.GameOver));

            for (float t = 0f; t < 2f && rules.State == RunState.GameOver; t += Dt) rules.Update(Dt, AutoPilot.Decide(rules));
            Assert.That(rules.State, Is.EqualTo(RunState.Running));
        }
    }
}
