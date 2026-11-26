using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.Client.Audio;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Sound
{
    // Turns one generated take (kept untouched in Assets/Audio/Generated) into the clips the bank
    // uses: mono, cut into its pieces, silence trimmed, levelled to one loudness, short fades at
    // the cut edges (and at both ends of a loop so its seam does not click), written as WAV to
    // Assets/Audio/Clips (effects, UI) or Assets/Audio/Ambience (loops of the ambience channel),
    // then put into the SoundBank slots with their volume and pitch variation.
    public static class SoundTakeProcessor
    {
        public const string ClipFolder = "Assets/Audio/Clips";
        public const string AmbienceFolder = "Assets/Audio/Ambience";
        public const string MusicFolder = "Assets/Audio/Music";
        public const string BankPath = "Assets/Audio/Resources/SoundBank.asset";
        // Levelling target (RMS) for every piece; the bank volume sets the channel balance.
        public const float TargetRms = 0.16f;
        public const float EdgeFade = 0.008f;
        public const float LoopFade = 0.02f;
        // Round 2 loops: the seam is a crossfade of this length instead of two fades to silence.
        public const float LoopCrossfade = 0.08f;
        // Music is levelled lower than the effects (the bank volume lowers it further).
        public const float MusicRms = 0.1f;

        // A take's measurements before cutting, for the obvious-failure check.
        public static SoundSlicing.Analysis Measure(AudioClip clip)
        {
            float[] mono = Samples(clip);
            return SoundSlicing.Analyze(mono, clip.frequency);
        }

        // guessed: the IDs filled by a guess (the take had more or fewer pieces than asked for),
        // for the 다시 만들기 marks. empty: IDs left without a clip.
        // suffix: added to the written file names (round 2: ".r2", so the first round's clips are
        // kept as they were). round2: a loop's seam is crossfaded rather than faded, and quiet takes are cut relative to their own peak.
        public static string Process(SoundGenerationPlan.Take take, AudioClip source, List<string> guessed, List<string> empty,
            string suffix = "", bool round2 = false)
        {
            var report = new StringBuilder($"take {take.Number} ({source.name}): ");
            float[] mono = Samples(source);
            int rate = source.frequency;
            SoundSlicing.Analysis whole = SoundSlicing.Analyze(mono, rate);
            report.Append($"{whole}; ");
            // Round 2: quiet single takes are scaled to a 0.9 peak first, so the
            // silence threshold is relative to the take (a soft brush is not cut to its loudest bit).
            if (round2 && whole.Peak > 0f)
            {
                float g = 0.9f / whole.Peak;
                for (int i = 0; i < mono.Length; i++)
                    mono[i] *= g;
            }
            List<(int start, int end)> parts = SoundSlicing.Segments(mono, rate);
            report.Append($"{parts.Count} pieces (asked {take.Expected})");
            // Which stretch is which asked-for sound.
            var bySound = new Dictionary<int, (int start, int end)>();
            bool guess = parts.Count != take.Expected;
            if (parts.Count >= take.Expected)
            {
                List<(int start, int end)> groups = SoundSlicing.Group(parts, take.Expected);
                for (int i = 0; i < groups.Count; i++)
                    bySound[i] = groups[i];
                if (guess)
                    report.Append(" -> grouped at the widest gaps");
            }
            else
            {
                int[] slots = SoundSlicing.Slots(parts, mono.Length, take.Expected);
                for (int i = 0; i < parts.Count; i++)
                {
                    if (slots[i] >= 0)
                        bySound[slots[i]] = parts[i];
                }
                report.Append($" -> placed by position as sounds [{string.Join(",", slots)}]");
            }
            report.Append("; ");

            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            foreach (SoundGenerationPlan.Piece piece in take.Pieces)
            {
                float[] samples;
                if (piece.Index < 0)
                    samples = take.Loop ? (float[])mono.Clone() : SoundSlicing.Trim(mono, rate);
                else if (bySound.TryGetValue(piece.Index, out (int start, int end) span))
                {
                    samples = SoundSlicing.Slice(mono, span.start, span.end);
                    if (guess)
                        guessed.AddRange(piece.Ids);
                }
                else
                {
                    report.Append($"[sound {piece.Index + 1} not found: {string.Join(",", piece.Ids)} left empty] ");
                    empty.AddRange(piece.Ids);
                    continue;
                }
                if (piece.PeakAfter > 0f)
                    samples = SoundSlicing.AroundPeak(samples, rate, piece.PeakBefore, piece.PeakAfter);
                if (piece.RepeatAt != null)
                    samples = SoundSlicing.Repeat(samples, rate, piece.RepeatAt, piece.RepeatGains);
                if (piece.LowPassHz > 0f)
                    samples = SoundSlicing.LowPass(samples, rate, piece.LowPassHz);
                samples = SoundSlicing.Level(samples, TargetRms);
                if (take.Loop && round2)
                    samples = SoundSlicing.CrossfadeLoop(samples, 1, rate, LoopCrossfade);
                else
                {
                    float fade = take.Loop ? LoopFade : EdgeFade;
                    SoundSlicing.Fade(samples, rate, fade, fade);
                }

                SoundCatalog.TryGet(piece.Ids[0], out SoundDef def);
                string folder = def.Channel == SoundChannel.Ambience ? AmbienceFolder : ClipFolder;
                Directory.CreateDirectory(folder);
                string path = $"{folder}/{piece.Ids[0]}{suffix}.wav";
                WriteWav(path, samples, rate);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                foreach (string id in piece.Ids)
                    bank.SetSlot(id, clip, piece.Volume, piece.PitchJitter, piece.PitchJitter > 0f ? 0.1f : 0f);
                report.Append($"{piece.Ids[0]} {samples.Length / (float)rate:F2}s -> {string.Join(",", piece.Ids)}; ");
            }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // A generated piece of music (kept untouched in Assets/Audio/Generated) made into a loop:
        // stereo kept, silent ends cut, levelled to MusicRms, the end crossfaded into the start,
        // written to Assets/Audio/Music/<id>.wav (streamed Vorbis) and put in the slot.
        public static string ProcessMusic(AudioClip source, string id, float volume, float crossfade, float endSeconds = 0f)
        {
            float[] data = RawSamples(source, out int channels);
            int rate = source.frequency;
            float[] mono = SoundSlicing.ToMono(data, channels);
            List<(int start, int end)> parts = SoundSlicing.Segments(mono, rate, 1e5f, 0f, 0.01f);
            if (parts.Count == 0)
                return $"{source.name}: silent";
            int start = parts[0].start, end = parts[parts.Count - 1].end;
            // endSeconds: the loop closes there (before a fade-out ending), not at the last sound.
            if (endSeconds > 0f)
                end = Mathf.Min(end, Mathf.RoundToInt(endSeconds * rate));
            var cut = new float[(end - start) * channels];
            System.Array.Copy(data, start * channels, cut, 0, cut.Length);
            SoundSlicing.Analysis a = SoundSlicing.Analyze(SoundSlicing.ToMono(cut, channels), rate);
            float gain = Mathf.Min(MusicRms / Mathf.Max(a.Rms, 1e-6f), 0.95f / Mathf.Max(a.Peak, 1e-6f));
            for (int i = 0; i < cut.Length; i++)
                cut[i] *= gain;
            float[] loop = SoundSlicing.CrossfadeLoop(cut, channels, rate, crossfade);
            Directory.CreateDirectory(MusicFolder);
            string path = $"{MusicFolder}/{id}.wav";
            WriteWav(path, loop, rate, channels);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            bank.SetSlot(id, clip, volume, 0f, 0f);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return $"{source.name}: {source.length:F1}s {channels}ch {rate}Hz -> {loop.Length / channels / (float)rate:F1}s loop " +
                $"(cut {start / (float)rate:F2}s / {(mono.Length - end) / (float)rate:F2}s, gain {gain:F2}, seam {crossfade}s) -> {id}";
        }

        // The take as mono samples. The generated file is imported to decompress on load so its
        // data can be read; the file itself is not changed.
        private static float[] Samples(AudioClip clip)
        {
            float[] data = RawSamples(clip, out int channels);
            return SoundSlicing.ToMono(data, channels);
        }

        private static float[] RawSamples(AudioClip clip, out int channels)
        {
            string path = AssetDatabase.GetAssetPath(clip);
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                if (s.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    importer.defaultSampleSettings = s;
                    importer.SaveAndReimport();
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
            }
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            channels = clip.channels;
            return data;
        }

        // 16-bit PCM WAV (interleaved samples when channels > 1).
        public static void WriteWav(string path, float[] samples, int rate, int channels = 1)
        {
            using var stream = new FileStream(path, FileMode.Create);
            using var w = new BinaryWriter(stream);
            int bytes = samples.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytes);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)channels);
            w.Write(rate);
            w.Write(rate * 2 * channels);
            w.Write((short)(2 * channels));
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(bytes);
            foreach (float s in samples)
                w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
        }
    }

    // Import settings by folder: short effects mono and decompressed on load; ambience loops
    // Vorbis, compressed in memory; music Vorbis, streamed. The generated originals keep what the generator gave them.
    public sealed class SoundImportRules : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            var importer = (AudioImporter)assetImporter;
            if (assetPath.StartsWith(SoundTakeProcessor.ClipFolder + "/"))
            {
                importer.forceToMono = true;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                importer.defaultSampleSettings = s;
            }
            else if (assetPath.StartsWith(SoundTakeProcessor.MusicFolder + "/"))
            {
                importer.forceToMono = false;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
                importer.defaultSampleSettings = s;
            }
            else if (assetPath.StartsWith(SoundTakeProcessor.AmbienceFolder + "/"))
            {
                importer.forceToMono = false;
                AudioImporterSampleSettings s = importer.defaultSampleSettings;
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                importer.defaultSampleSettings = s;
            }
        }
    }
}
