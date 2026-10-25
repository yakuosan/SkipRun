using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // 音を鳴らす(02_design 6.8)。効果音は起動時に SfxSynth で作り、AudioSource を使い回して鳴らす。
    // BGM は Resources/Audio/bgm があれば鳴らし、なければ BGM なしで動く(SOUND-02)
    public class AudioView : MonoBehaviour
    {
        const int Voices = 6;
        const float SfxVolume = 0.8f;
        const float BgmVolume = 0.35f;

        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        AudioSource[] voices;
        AudioSource bgm;
        int nextVoice;
        int coinStep;
        float lastCoinTime = -99f;

        void Awake()
        {
            foreach (Sfx sfx in Enum.GetValues(typeof(Sfx)))
            {
                var data = SfxSynth.Generate(sfx);
                var clip = AudioClip.Create(sfx.ToString(), data.Length, 1, SfxSynth.SampleRate, false);
                clip.SetData(data, 0);
                clips[sfx] = clip;
            }

            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = NewSource();

            bgm = NewSource();
            bgm.loop = true;
            bgm.volume = BgmVolume;
            bgm.clip = Resources.Load<AudioClip>("Audio/bgm");
        }

        void OnDestroy()
        {
            foreach (var clip in clips.Values) Destroy(clip);
        }

        public void Play(Sfx sfx, float pitch = 1f)
        {
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            voice.pitch = pitch;
            voice.volume = SfxVolume;
            voice.clip = clips[sfx];
            voice.Play();
        }

        // 続けて取ると半音ずつ高くなる(SOUND-04)
        public void PlayCoin(float time)
        {
            coinStep = SoundMath.NextCoinStep(lastCoinTime, time, coinStep);
            lastCoinTime = time;
            Play(Sfx.Coin, SoundMath.CoinPitch(coinStep));
        }

        // タイトルから始めたときに鳴らし始める(SOUND-03)
        public void StartBgm()
        {
            if (bgm.clip != null && !bgm.isPlaying) bgm.Play();
        }

        // ミス画面と結果画面の間は BGM を半分にする(SOUND-05)
        public void SetDucked(bool ducked) => bgm.volume = BgmVolume * (ducked ? 0.5f : 1f);

        // YouTube の音声設定(YT-04)とつなぐための口。T-32 で使う
        public void SetMuted(bool muted) => AudioListener.volume = muted ? 0f : 1f;

        AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
