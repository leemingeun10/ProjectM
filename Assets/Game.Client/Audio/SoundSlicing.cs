using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Audio
{
    // Waveform arithmetic for the generated sounds (mono samples, -1..1): measuring a take
    // (length, peak, how much of it is silence), cutting the silence off its ends, splitting a
    // batch take ("five sounds, 0.5 s apart") into its pieces, levelling loudness and the short
    // fades that keep a loop's seam or a cut edge from clicking. Pure, so it is tested.
    public static class SoundSlicing
    {
        public const float WindowSeconds = 0.01f;
        // Quieter than this (dBFS, 10 ms RMS) counts as silence.
        public const float SilenceDb = -45f;

        public readonly struct Analysis
        {
            public readonly float Seconds;
            public readonly float Peak;
            public readonly float Rms;
            public readonly float SilentShare;

            public Analysis(float seconds, float peak, float rms, float silentShare)
            {
                Seconds = seconds;
                Peak = peak;
                Rms = rms;
                SilentShare = silentShare;
            }

            // An obvious failure, the only case a take is generated again: (nearly) silent, cut
            // off to almost nothing, or mostly silence. Taste is not judged here.
            public bool IsFailure(float wantedSeconds)
                => Peak < 0.02f || Seconds < Mathf.Min(0.2f, wantedSeconds * 0.5f) || SilentShare > 0.9f;

            public override string ToString() => $"{Seconds:F2}s peak {Peak:F2} rms {Rms:F3} silent {SilentShare:P0}";
        }

        public static float Db(float amplitude) => amplitude <= 1e-6f ? -120f : 20f * Mathf.Log10(amplitude);

        public static Analysis Analyze(float[] samples, int rate)
        {
            if (samples == null || samples.Length == 0 || rate <= 0)
                return new Analysis(0f, 0f, 0f, 1f);
            float peak = 0f;
            double sum = 0;
            foreach (float s in samples)
            {
                float a = Math.Abs(s);
                if (a > peak)
                    peak = a;
                sum += s * s;
            }
            float[] windows = WindowRms(samples, rate);
            int silent = 0;
            foreach (float w in windows)
            {
                if (Db(w) < SilenceDb)
                    silent++;
            }
            return new Analysis(samples.Length / (float)rate, peak, (float)Math.Sqrt(sum / samples.Length),
                windows.Length > 0 ? silent / (float)windows.Length : 1f);
        }

        public static float[] WindowRms(float[] samples, int rate)
        {
            int n = Math.Max(1, Mathf.RoundToInt(rate * WindowSeconds));
            var rms = new float[(samples.Length + n - 1) / n];
            for (int w = 0; w < rms.Length; w++)
            {
                double sum = 0;
                int from = w * n, to = Math.Min(samples.Length, from + n);
                for (int i = from; i < to; i++)
                    sum += samples[i] * samples[i];
                rms[w] = (float)Math.Sqrt(sum / Math.Max(1, to - from));
            }
            return rms;
        }

        // The sounding stretches of a take: runs of non-silent windows, joined across gaps
        // shorter than minGap, dropped if shorter than minLength, padded by pad on each side.
        public static List<(int start, int end)> Segments(float[] samples, int rate, float minGap = 0.2f, float minLength = 0.04f, float pad = 0.01f)
        {
            var found = new List<(int, int)>();
            float[] rms = WindowRms(samples, rate);
            int n = Math.Max(1, Mathf.RoundToInt(rate * WindowSeconds));
            int gapWindows = Mathf.CeilToInt(minGap / WindowSeconds);
            int start = -1, lastLoud = -1;
            for (int w = 0; w <= rms.Length; w++)
            {
                bool loud = w < rms.Length && Db(rms[w]) >= SilenceDb;
                if (loud)
                {
                    if (start < 0)
                        start = w;
                    lastLoud = w;
                }
                else if (start >= 0 && (w - lastLoud > gapWindows || w == rms.Length))
                {
                    int a = Math.Max(0, start * n - Mathf.RoundToInt(pad * rate));
                    int b = Math.Min(samples.Length, (lastLoud + 1) * n + Mathf.RoundToInt(pad * rate));
                    if ((b - a) / (float)rate >= minLength)
                        found.Add((a, b));
                    start = -1;
                }
            }
            return found;
        }

        public static float[] Slice(float[] samples, int start, int end)
        {
            var part = new float[Math.Max(0, end - start)];
            Array.Copy(samples, start, part, 0, part.Length);
            return part;
        }

        // Cuts the silence off both ends (keeping pad seconds); a silent take comes back empty.
        public static float[] Trim(float[] samples, int rate, float pad = 0.01f)
        {
            List<(int start, int end)> parts = Segments(samples, rate, 1e5f, 0f, pad);
            if (parts.Count == 0)
                return Array.Empty<float>();
            return Slice(samples, parts[0].start, parts[parts.Count - 1].end);
        }

        // Scales to the target RMS, but never past maxPeak (so short loud hits are not clipped).
        public static float[] Level(float[] samples, float targetRms, float maxPeak = 0.95f)
        {
            Analysis a = Analyze(samples, 1);
            if (a.Peak <= 0f || a.Rms <= 0f)
                return (float[])samples.Clone();
            float gain = Math.Min(targetRms / a.Rms, maxPeak / a.Peak);
            var output = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++)
                output[i] = samples[i] * gain;
            return output;
        }

        // Linear fades in place: seconds long at the start and / or the end.
        public static void Fade(float[] samples, int rate, float inSeconds, float outSeconds)
        {
            int fin = Math.Min(samples.Length, Mathf.RoundToInt(inSeconds * rate));
            for (int i = 0; i < fin; i++)
                samples[i] *= i / (float)fin;
            int fout = Math.Min(samples.Length, Mathf.RoundToInt(outSeconds * rate));
            for (int i = 0; i < fout; i++)
                samples[samples.Length - 1 - i] *= i / (float)fout;
        }

        // Stereo (interleaved) to mono.
        public static float[] ToMono(float[] interleaved, int channels)
        {
            if (channels <= 1)
                return (float[])interleaved.Clone();
            var mono = new float[interleaved.Length / channels];
            for (int i = 0; i < mono.Length; i++)
            {
                float sum = 0f;
                for (int c = 0; c < channels; c++)
                    sum += interleaved[i * channels + c];
                mono[i] = sum / channels;
            }
            return mono;
        }
    }
}
