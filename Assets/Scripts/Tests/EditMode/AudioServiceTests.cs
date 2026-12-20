using System.Linq;
using NUnit.Framework;
using Tilevault.Game.Services;

namespace Tilevault.Tests
{
    public class AudioServiceTests
    {
        // Below this a tone is too quiet to hear over a phone speaker.
        const float MinPeak = 0.35f;

        static float Peak(float[] samples) => samples.Max(s => System.Math.Abs(s));

        [Test]
        public void EveryTone_PeaksBetweenMinAndMax()
        {
            foreach (var tone in AudioService.SynthesiseTones())
            {
                float peak = Peak(tone.Value);
                Assert.GreaterOrEqual(peak, MinPeak, $"{tone.Key} is too quiet");
                Assert.LessOrEqual(peak, AudioService.MaxPeak, $"{tone.Key} is too loud");
            }
        }

        [Test]
        public void MoveWithAnyMerge_NeverClips()
        {
            var tones = AudioService.SynthesiseTones();
            float[] move = tones[AudioService.MoveTone];

            for (int i = 0; i < AudioService.MergeToneCount; i++)
            {
                float[] merge = tones[AudioService.MergeTone(i)];
                int length = System.Math.Max(move.Length, merge.Length);
                float peak = 0f;
                for (int s = 0; s < length; s++)
                {
                    float sum = (s < move.Length ? move[s] : 0f) + (s < merge.Length ? merge[s] : 0f);
                    peak = System.Math.Max(peak, System.Math.Abs(sum));
                }

                Assert.LessOrEqual(peak, 1f, $"move + merge{i} clips");
            }
        }
    }
}
