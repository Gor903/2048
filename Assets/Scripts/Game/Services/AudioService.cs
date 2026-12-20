using System.Collections.Generic;
using UnityEngine;

namespace Tilevault.Game.Services
{
    // Tones are synthesised at startup: nothing in the bundle and no licence trail.
    public sealed class AudioService
    {
        const int SampleRate = 44100;

        readonly AudioSource source;
        readonly SaveService save;

        AudioClip move;
        AudioClip button;
        AudioClip win;
        AudioClip gameOver;
        AudioClip[] merges;   // one per exponent, so bigger merges sound bigger

        public AudioService(AudioSource source, SaveService save)
        {
            this.source = source;
            this.save = save;
            Build();
        }

        public bool Enabled
        {
            get => save.Data.soundOn;
            set
            {
                save.Data.soundOn = value;
                save.Save();
            }
        }

        public const string MoveTone = "move";
        public const string ButtonTone = "button";
        public const string WinTone = "win";
        public const string GameOverTone = "over";
        public const int MergeToneCount = 12;

        public const float MaxPeak = 0.9f;

        const float ArpeggioDecay = 9f;
        const float HarmonicGain = 0.3f;
        const float MoveGain = 0.35f;
        const float ButtonGain = 0.4f;
        const float MergeGain = 0.45f;
        const float WinGain = 0.7f;
        const float GameOverGain = 0.7f;

        public static string MergeTone(int i) => $"merge{i}";

        // Pure sample data, so a test can check loudness without an audio device.
        public static Dictionary<string, float[]> SynthesiseTones()
        {
            var tones = new Dictionary<string, float[]>
            {
                [MoveTone] = BlipSamples(220f, 0.055f, 26f, MoveGain),
                [ButtonTone] = BlipSamples(330f, 0.045f, 32f, ButtonGain),
            };

            for (int i = 0; i < MergeToneCount; i++)
            {
                // A rising ramp keeps a long merge chain musical.
                float freq = 262f * Mathf.Pow(1.1225f, i);
                tones[MergeTone(i)] = BlipSamples(freq, 0.12f, 14f, MergeGain);
            }

            tones[WinTone] = ArpeggioSamples(new[] { 523f, 659f, 784f, 1047f }, 0.11f, WinGain);
            tones[GameOverTone] = ArpeggioSamples(new[] { 392f, 330f, 262f, 196f }, 0.14f, GameOverGain);
            return tones;
        }

        void Build()
        {
            Dictionary<string, float[]> tones = SynthesiseTones();
            move = ToClip(MoveTone, tones[MoveTone]);
            button = ToClip(ButtonTone, tones[ButtonTone]);
            win = ToClip(WinTone, tones[WinTone]);
            gameOver = ToClip(GameOverTone, tones[GameOverTone]);

            merges = new AudioClip[MergeToneCount];
            for (int i = 0; i < merges.Length; i++)
                merges[i] = ToClip(MergeTone(i), tones[MergeTone(i)]);
        }

        static AudioClip ToClip(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] BlipSamples(float frequency, float seconds, float decay, float gain)
        {
            int count = Mathf.CeilToInt(SampleRate * seconds);
            var data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = Mathf.Exp(-decay * t);
                float wave = Mathf.Sin(2f * Mathf.PI * frequency * t)
                             + HarmonicGain * Mathf.Sin(4f * Mathf.PI * frequency * t);
                data[i] = Limit(wave * envelope * gain);
            }

            return data;
        }

        static float[] ArpeggioSamples(float[] frequencies, float noteSeconds, float gain)
        {
            int perNote = Mathf.CeilToInt(SampleRate * noteSeconds);
            var data = new float[perNote * frequencies.Length];

            for (int n = 0; n < frequencies.Length; n++)
            for (int i = 0; i < perNote; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = Mathf.Exp(-ArpeggioDecay * t);
                data[n * perNote + i] = Limit(Mathf.Sin(2f * Mathf.PI * frequencies[n] * t) * envelope * gain);
            }

            return data;
        }

        // A hard ceiling so a retuned gain can never clip the output.
        static float Limit(float sample) => Mathf.Clamp(sample, -MaxPeak, MaxPeak);

        void Play(AudioClip clip, float volume = 1f)
        {
            if (!Enabled || clip == null || source == null) return;
            source.PlayOneShot(clip, volume);
        }

        public void PlayMove() => Play(move);
        public void PlayButton() => Play(button);
        public void PlayWin() => Play(win);
        public void PlayGameOver() => Play(gameOver);

        public void PlayMerge(int resultValue)
        {
            int index = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(resultValue, 2f)) - 2, 0, merges.Length - 1);
            Play(merges[index]);
        }
    }
}
