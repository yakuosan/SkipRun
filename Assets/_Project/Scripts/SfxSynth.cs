using System;
using UnityEngine;

namespace SkipRun
{
    public enum Sfx { Jump, Land, Coin, Gauge, Skip, Rewind, Miss, GameOver, NewBest, Start }

    // 効果音を計算で作る(02_design 6.8、05 の10章の表)。
    // 雑音は決まったシードから作るので、毎回同じ音になる
    public static class SfxSynth
    {
        public const int SampleRate = 22050;
        const float Peak = 0.85f;
        const float FadeIn = 0.002f, FadeOut = 0.015f;

        public static float[] Generate(Sfx sfx)
        {
            // 巻き戻しは、スキップの音の逆再生に、消しゴムでこする音を重ねる
            if (sfx == Sfx.Rewind)
            {
                var skip = Generate(Sfx.Skip);
                Array.Reverse(skip);
                var rewind = new float[N(0.58f)];
                Array.Copy(skip, rewind, skip.Length);
                Eraser(rewind, 0.28f, 0.3f, 0.6f, 30);
                Finish(rewind);
                return rewind;
            }

            float[] s;
            switch (sfx)
            {
                case Sfx.Jump: s = Jump(); break;
                case Sfx.Land: s = Land(); break;
                case Sfx.Coin: s = Coin(); break;
                case Sfx.Gauge: s = Gauge(); break;
                case Sfx.Skip: s = Skip(); break;
                case Sfx.Miss: s = Miss(); break;
                case Sfx.GameOver: s = GameOver(); break;
                case Sfx.NewBest: s = NewBest(); break;
                default: s = Start(); break;
            }
            Finish(s);
            return s;
        }

        // ---------- 1つずつの音 ----------

        // 鉛筆を走らせる「シュッ」:高い音に寄せた雑音を、だんだん高くする
        static float[] Jump()
        {
            var s = new float[N(0.12f)];
            var noise = new Noise(1);
            float low = 0f, lp = 0f, aLow = Coef(1500f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = T(i), x = noise.Next();
                low += aLow * (x - low);
                float high = x - low;
                lp += Coef(Mathf.Lerp(2000f, 7000f, t / 0.12f)) * (high - lp);
                s[i] = lp * Mathf.Min(1f, t / 0.01f) * Mathf.Exp(-t * 18f);
            }
            return s;
        }

        // 軽い「トン」:150 Hz から 90 Hz に下がる低い音と、小さなカチッ
        static float[] Land()
        {
            var s = new float[N(0.1f)];
            var noise = new Noise(2);
            float phase = 0f, click = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = T(i);
                phase += 2f * Mathf.PI * Mathf.Lerp(150f, 90f, t / 0.1f) / SampleRate;
                click += Coef(2500f) * (noise.Next() - click);
                s[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 35f) + (t < 0.006f ? click * 0.6f : 0f);
            }
            return s;
        }

        // 高い「キラッ」:ベルのような2音(ミ → ラ)
        static float[] Coin()
        {
            var s = new float[N(0.25f)];
            Bell(s, 0f, 1318.5f, 12f, 0.8f);
            Bell(s, 0.06f, 1760f, 10f, 1f);
            return s;
        }

        // 紙を折る「パサッ」と、上がる3音の小さなチャイム
        static float[] Gauge()
        {
            var s = new float[N(0.35f)];
            Rustle(s, 0f, 0.06f, 1500f, 5000f, 0.012f, 0.9f, 3);
            Bell(s, 0.08f, 1046.5f, 14f, 0.6f);
            Bell(s, 0.16f, 1318.5f, 14f, 0.6f);
            Bell(s, 0.24f, 1568f, 12f, 0.7f);
            return s;
        }

        // ページをめくる「パラララッ」:紙がこすれる短い音を間隔を詰めながら6回、最後に「バサッ」
        static float[] Skip()
        {
            var s = new float[N(0.4f)];
            float[] starts = { 0f, 0.07f, 0.13f, 0.18f, 0.225f, 0.265f };
            for (int k = 0; k < starts.Length; k++)
            {
                Rustle(s, starts[k], 0.03f, 1200f, 6000f, 0.01f, 0.55f + 0.08f * k, (uint)(10 + k));
            }
            Rustle(s, 0.3f, 0.1f, 400f, 3000f, 0.04f, 1f, 20);
            return s;
        }

        // 鉛筆で「ガリッ」:細かく震える雑音と低い「ドン」
        static float[] Miss()
        {
            var s = new float[N(0.2f)];
            var noise = new Noise(4);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = T(i);
                lp += Coef(3000f) * (noise.Next() - lp);
                float saw = Mathf.Repeat(t * 55f, 1f);
                phase += 2f * Mathf.PI * 70f / SampleRate;
                s[i] = lp * (0.4f + 0.6f * saw) * Mathf.Exp(-t * 10f) + 0.8f * Mathf.Sin(phase) * Mathf.Exp(-t * 30f);
            }
            return s;
        }

        // 本を閉じる「パタン」:低い「ドン」と紙の音
        static float[] GameOver()
        {
            var s = new float[N(0.3f)];
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = T(i);
                phase += 2f * Mathf.PI * Mathf.Lerp(85f, 55f, t / 0.3f) / SampleRate;
                s[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 14f);
            }
            Rustle(s, 0f, 0.03f, 800f, 4000f, 0.008f, 0.8f, 5);
            Rustle(s, 0.04f, 0.12f, 1500f, 5000f, 0.05f, 0.25f, 6);
            return s;
        }

        // 短いファンファーレ:ド・ミ・ソ・ド
        static float[] NewBest()
        {
            var s = new float[N(0.7f)];
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int k = 0; k < freqs.Length; k++)
            {
                Tone(s, k * 0.1f, freqs[k], k == freqs.Length - 1 ? 3.5f : 7f, 0.8f);
            }
            return s;
        }

        // 鉛筆で「チョン」
        static float[] Start()
        {
            var s = new float[N(0.08f)];
            var noise = new Noise(7);
            float low = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = T(i), x = noise.Next();
                low += Coef(3000f) * (x - low);
                s[i] = (x - low) * Mathf.Exp(-t * 80f) + 0.4f * Mathf.Sin(2f * Mathf.PI * 1200f * t) * Mathf.Exp(-t * 60f);
            }
            return s;
        }

        // ---------- 部品 ----------

        // 紙がこすれる音:低い音と高い音を削った雑音を、鋭く立ち上げて decay 秒で消す
        static void Rustle(float[] s, float start, float length, float lowCut, float highCut, float decay, float gain, uint seed)
        {
            var noise = new Noise(seed);
            float low = 0f, lp = 0f, aLow = Coef(lowCut), aHigh = Coef(highCut);
            int from = N(start), to = Mathf.Min(s.Length, N(start + length));
            for (int i = from; i < to; i++)
            {
                float t = T(i - from), x = noise.Next();
                low += aLow * (x - low);
                lp += aHigh * ((x - low) - lp);
                s[i] += lp * gain * Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t / decay);
            }
        }

        // 消しゴムでこする「キュキュッ」:帯域を絞った雑音を、行って戻る山にして3回。かすかに高い鳴きを混ぜる
        static void Eraser(float[] s, float start, float length, float gain, uint seed)
        {
            var noise = new Noise(seed);
            float low = 0f, lp = 0f, aLow = Coef(900f), aHigh = Coef(3200f);
            int from = N(start), to = Mathf.Min(s.Length, N(start + length));
            const int strokes = 3;
            for (int i = from; i < to; i++)
            {
                float t = T(i - from), x = noise.Next();
                low += aLow * (x - low);
                lp += aHigh * ((x - low) - lp);
                float phase = t / length * strokes;
                float stroke = Mathf.Sin(Mathf.PI * Mathf.Repeat(phase, 1f));
                float env = stroke * stroke * (1f - 0.25f * Mathf.Floor(phase));
                float squeak = 0.25f * Mathf.Sin(2f * Mathf.PI * (1500f + 120f * Mathf.Sin(t * 60f)) * t);
                s[i] += gain * env * (lp * 2.2f + squeak);
            }
        }

        // ベルのような音:基音と、少しずれた倍音
        static void Bell(float[] s, float start, float freq, float decay, float gain)
        {
            for (int i = N(start); i < s.Length; i++)
            {
                float t = T(i) - start;
                float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * decay);
                s[i] += gain * env * (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t));
            }
        }

        // やわらかい音:基音と3倍音
        static void Tone(float[] s, float start, float freq, float decay, float gain)
        {
            for (int i = N(start); i < s.Length; i++)
            {
                float t = T(i) - start;
                float env = Mathf.Min(1f, t / 0.005f) * Mathf.Exp(-t * decay);
                s[i] += gain * env * (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t));
            }
        }

        // 最大音量をそろえ、始まりと終わりを短くフェードする(SOUND-06)
        static void Finish(float[] s)
        {
            float max = 0f;
            foreach (float v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float scale = max > 0f ? Peak / max : 0f;
            int fadeIn = N(FadeIn), fadeOut = N(FadeOut);
            for (int i = 0; i < s.Length; i++)
            {
                float k = scale;
                if (i < fadeIn) k *= (float)i / fadeIn;
                int fromEnd = s.Length - 1 - i;
                if (fromEnd < fadeOut) k *= (float)fromEnd / fadeOut;
                s[i] *= k;
            }
        }

        static int N(float seconds) => Mathf.RoundToInt(seconds * SampleRate);
        static float T(int i) => (float)i / SampleRate;
        static float Coef(float cutoff) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SampleRate);

        // 決まったシードから作る -1〜1 の雑音
        struct Noise
        {
            uint state;
            public Noise(uint seed) { state = seed * 2654435761u + 1u; }
            public float Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return state / (float)uint.MaxValue * 2f - 1f;
            }
        }
    }

    // 音を鳴らすときの計算(SOUND-04)
    public static class SoundMath
    {
        public const int MaxCoinStep = 7;

        // 前のコインから CoinComboWindow 以内なら1段上げる(最大 MaxCoinStep)。間が空いたら 0 に戻す
        public static int NextCoinStep(float previousTime, float now, int step) =>
            now - previousTime <= Tuning.CoinComboWindow ? Mathf.Min(step + 1, MaxCoinStep) : 0;

        // 段ごとに半音ずつ上げる
        public static float CoinPitch(int step) => Mathf.Pow(2f, step / 12f);
    }
}
