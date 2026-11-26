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
        public static List<(int start, int end)> Segments(float[] samples, int rate, float minGap = 0.2f, float minLength = 0.04f, float pad = 0.01f, float silenceDb = SilenceDb)
        {
            var found = new List<(int, int)>();
            float[] rms = WindowRms(samples, rate);
            int n = Math.Max(1, Mathf.RoundToInt(rate * WindowSeconds));
            int gapWindows = Mathf.CeilToInt(minGap / WindowSeconds);
            int start = -1, lastLoud = -1;
            for (int w = 0; w <= rms.Length; w++)
            {
                bool loud = w < rms.Length && Db(rms[w]) >= silenceDb;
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

        // A take cut into more stretches than it was asked for (footsteps, claps of one sound):
        // joined into `count` groups at the count - 1 widest gaps.
        public static List<(int start, int end)> Group(List<(int start, int end)> parts, int count)
        {
            if (count <= 0 || parts.Count <= count)
                return new List<(int, int)>(parts);
            var gaps = new List<(int gap, int after)>();
            for (int i = 0; i + 1 < parts.Count; i++)
                gaps.Add((parts[i + 1].start - parts[i].end, i));
            gaps.Sort((x, y) => y.gap.CompareTo(x.gap));
            var cuts = new List<int>();
            for (int i = 0; i < count - 1; i++)
                cuts.Add(gaps[i].after);
            cuts.Sort();
            var groups = new List<(int, int)>();
            int first = 0;
            foreach (int cut in cuts)
            {
                groups.Add((parts[first].start, parts[cut].end));
                first = cut + 1;
            }
            groups.Add((parts[first].start, parts[parts.Count - 1].end));
            return groups;
        }

        // A take cut into fewer stretches than asked for: which of the `count` asked-for sounds
        // each stretch most likely is, from where it lies in the take (the sounds were asked for
        // in order, evenly spaced). -1 where two stretches would claim the same sound.
        public static int[] Slots(List<(int start, int end)> parts, int totalSamples, int count)
        {
            var slots = new int[parts.Count];
            var used = new bool[count];
            float width = totalSamples / (float)count;
            for (int i = 0; i < parts.Count; i++)
            {
                int slot = Mathf.Clamp(Mathf.FloorToInt((parts[i].start + parts[i].end) * 0.5f / width), 0, count - 1);
                slots[i] = used[slot] ? -1 : slot;
                if (slot >= 0 && !used[slot])
                    used[slot] = true;
            }
            return slots;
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

        // Softens the top end (two one-pole low-pass passes, 12 dB per octave above hz): UI sounds
        // heard all the time must not be sharp. Returns a new array.
        public static float[] LowPass(float[] samples, int rate, float hz)
        {
            var output = (float[])samples.Clone();
            if (hz <= 0f || rate <= 0)
                return output;
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * hz / rate);
            for (int pass = 0; pass < 2; pass++)
            {
                float y = 0f;
                for (int i = 0; i < output.Length; i++)
                {
                    y += a * (output[i] - y);
                    output[i] = y;
                }
            }
            return output;
        }

        // Makes a loop whose seam is a crossfade: the last `seconds` (per channel) are faded out
        // over the first `seconds`, faded in, and dropped from the end, so the end runs straight
        // into the start. Equal-power curves. Interleaved samples; the result is shorter by the
        // overlap. Too short a clip (less than twice the overlap) comes back unchanged.
        public static float[] CrossfadeLoop(float[] interleaved, int channels, int rate, float seconds)
        {
            channels = Math.Max(1, channels);
            int frames = interleaved.Length / channels;
            int overlap = Mathf.RoundToInt(seconds * rate);
            if (overlap <= 0 || frames < 2 * overlap)
                return (float[])interleaved.Clone();
            int outFrames = frames - overlap;
            var output = new float[outFrames * channels];
            Array.Copy(interleaved, 0, output, 0, output.Length);
            for (int i = 0; i < overlap; i++)
            {
                float t = (i + 0.5f) / overlap;
                float fadeIn = Mathf.Sin(0.5f * Mathf.PI * t);
                float fadeOut = Mathf.Cos(0.5f * Mathf.PI * t);
                for (int c = 0; c < channels; c++)
                {
                    int at = i * channels + c;
                    output[at] = interleaved[at] * fadeIn + interleaved[(outFrames + i) * channels + c] * fadeOut;
                }
            }
            return output;
        }

        // Keeps only the stretch around the loudest sample: `before` seconds ahead of it and
        // `after` seconds behind it (a click preceded by a long slide, or one of two thumps).
        public static float[] AroundPeak(float[] samples, int rate, float before, float after)
        {
            if (samples.Length == 0)
                return Array.Empty<float>();
            int at = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                if (Math.Abs(samples[i]) > Math.Abs(samples[at]))
                    at = i;
            }
            int start = Math.Max(0, at - Mathf.RoundToInt(before * rate));
            int end = Math.Min(samples.Length, at + Mathf.RoundToInt(after * rate));
            return Slice(samples, start, end);
        }

        // Plays one hit several times (a drum struck twice or three times): copies of the hit
        // start at the given times (seconds) with the given gains, overlapping tails add up.
        // The result runs to the end of the last copy.
        public static float[] Repeat(float[] hit, int rate, float[] times, float[] gains)
        {
            if (hit.Length == 0 || times == null || times.Length == 0)
                return (float[])hit.Clone();
            int last = 0;
            foreach (float t in times)
                last = Math.Max(last, Mathf.RoundToInt(t * rate));
            var output = new float[last + hit.Length];
            for (int h = 0; h < times.Length; h++)
            {
                int at = Mathf.RoundToInt(times[h] * rate);
                float g = gains != null && h < gains.Length ? gains[h] : 1f;
                for (int i = 0; i < hit.Length; i++)
                    output[at + i] += hit[i] * g;
            }
            return output;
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
