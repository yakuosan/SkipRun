using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SkipRun.Tests
{
    // 要件 SOUND-01, SOUND-04, SOUND-06 / 設計 6.8「音」、05 の10章の効果音の表
    public class SfxSynthTests
    {
        static readonly Sfx[] All = (Sfx[])Enum.GetValues(typeof(Sfx));

        [TestCase(Sfx.Jump, 0.12f)]
        [TestCase(Sfx.Land, 0.1f)]
        [TestCase(Sfx.Coin, 0.25f)]
        [TestCase(Sfx.Gauge, 0.35f)]
        [TestCase(Sfx.Skip, 0.4f)]
        [TestCase(Sfx.Rewind, 0.58f)]
        [TestCase(Sfx.Miss, 0.2f)]
        [TestCase(Sfx.GameOver, 0.3f)]
        [TestCase(Sfx.NewBest, 0.7f)]
        [TestCase(Sfx.Start, 0.08f)]
        public void SOUND_01_効果音の長さは表のとおり(Sfx sfx, float seconds)
        {
            var samples = SfxSynth.Generate(sfx);
            Assert.That(samples.Length / (float)SfxSynth.SampleRate, Is.EqualTo(seconds).Within(0.01f));
        }

        [Test]
        public void SOUND_06_音が割れず小さすぎない()
        {
            foreach (var sfx in All)
            {
                float peak = SfxSynth.Generate(sfx).Max(Mathf.Abs);
                Assert.That(peak, Is.InRange(0.5f, 0.9f), sfx.ToString());
            }
        }

        [Test]
        public void SOUND_06_始まりと終わりにプツッという音が出ない()
        {
            foreach (var sfx in All)
            {
                var s = SfxSynth.Generate(sfx);
                Assert.That(Mathf.Abs(s[0]), Is.LessThan(0.01f), $"{sfx} 始まり");
                Assert.That(Mathf.Abs(s[s.Length - 1]), Is.LessThan(0.01f), $"{sfx} 終わり");
            }
        }

        [Test]
        public void SOUND_01_毎回同じ音になる()
        {
            foreach (var sfx in All)
            {
                CollectionAssert.AreEqual(SfxSynth.Generate(sfx), SfxSynth.Generate(sfx), sfx.ToString());
            }
        }

        [Test]
        public void SOUND_01_巻き戻しの音はスキップの音の逆再生から始まる()
        {
            // 消しゴムの音が重なる 0.28 秒までは、スキップの音を逆にしたもの(音量はそろえ直すので比で比べる)
            var skip = SfxSynth.Generate(Sfx.Skip);
            var rewind = SfxSynth.Generate(Sfx.Rewind);
            int until = (int)(0.27f * SfxSynth.SampleRate);
            int peakAt = 0;
            for (int i = 1; i < until; i++) if (Mathf.Abs(skip[skip.Length - 1 - i]) > Mathf.Abs(skip[skip.Length - 1 - peakAt])) peakAt = i;
            float ratio = rewind[peakAt] / skip[skip.Length - 1 - peakAt];
            Assert.That(ratio, Is.InRange(0.3f, 1.5f));
            for (int i = 200; i < until; i += 97)
            {
                Assert.That(rewind[i], Is.EqualTo(skip[skip.Length - 1 - i] * ratio).Within(1e-3f), $"i={i}");
            }
        }

        [Test]
        public void SOUND_01_巻き戻しの音の後半に消しゴムの音が重なる()
        {
            // 0.4 秒(めくる音の終わり)より後にも、はっきりした音が残っている
            var rewind = SfxSynth.Generate(Sfx.Rewind);
            int from = (int)(0.42f * SfxSynth.SampleRate), to = (int)(0.55f * SfxSynth.SampleRate);
            float peak = 0f;
            for (int i = from; i < to; i++) peak = Mathf.Max(peak, Mathf.Abs(rewind[i]));
            Assert.That(peak, Is.GreaterThan(0.1f));
        }


        [Test]
        public void SOUND_01_スキップの音はページをめくるように何度も鳴る()
        {
            // 10 ms ごとの音量の山を数える(紙がこすれる短い音が6回 + 最後のバサッ)
            var s = SfxSynth.Generate(Sfx.Skip);
            int window = SfxSynth.SampleRate / 100;
            var energy = Enumerable.Range(0, s.Length / window).Select(w => s.Skip(w * window).Take(window).Max(Mathf.Abs)).ToArray();
            int peaks = 0;
            for (int i = 1; i < energy.Length - 1; i++)
            {
                if (energy[i] > energy[i - 1] && energy[i] >= energy[i + 1] && energy[i] > 0.15f) peaks++;
            }
            Assert.That(peaks, Is.GreaterThanOrEqualTo(5));
        }

        // ---------- SOUND-04 コインの連続 ----------

        [Test]
        public void SOUND_04_続けて取るとコインの音が半音ずつ上がり最大7段()
        {
            int step = SoundMath.NextCoinStep(-99f, 0f, 0);
            Assert.That(step, Is.EqualTo(0));
            float t = 0f;
            for (int i = 1; i <= 10; i++)
            {
                t += Tuning.CoinComboWindow * 0.5f;
                step = SoundMath.NextCoinStep(t - Tuning.CoinComboWindow * 0.5f, t, step);
            }
            Assert.That(step, Is.EqualTo(SoundMath.MaxCoinStep));
            Assert.That(SoundMath.NextCoinStep(t, t + Tuning.CoinComboWindow * 2f, step), Is.EqualTo(0), "間が空くと戻る");
        }

        [Test]
        public void SOUND_04_段ごとの音の高さは半音ずつ()
        {
            Assert.That(SoundMath.CoinPitch(0), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(SoundMath.CoinPitch(12), Is.EqualTo(2f).Within(1e-4f));
            Assert.That(SoundMath.CoinPitch(1), Is.EqualTo(Mathf.Pow(2f, 1f / 12f)).Within(1e-5f));
        }
    }
}
