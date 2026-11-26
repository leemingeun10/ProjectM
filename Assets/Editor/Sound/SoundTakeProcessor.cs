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
        public const string BankPath = "Assets/Audio/Resources/SoundBank.asset";
        // Levelling target (RMS) for every piece; the bank volume sets the channel balance.
        public const float TargetRms = 0.16f;
        public const float EdgeFade = 0.008f;
        public const float LoopFade = 0.02f;

        // A take's measurements before cutting, for the obvious-failure check.
        public static SoundSlicing.Analysis Measure(AudioClip clip)
        {
            float[] mono = Samples(clip);
            return SoundSlicing.Analyze(mono, clip.frequency);
        }

        // guessed: the IDs filled by a guess (the take had more or fewer pieces than asked for),
        // for the 다시 만들기 marks. empty: IDs left without a clip.
        public static string Process(SoundGenerationPlan.Take take, AudioClip source, List<string> guessed, List<string> empty)
        {
            var report = new StringBuilder($"take {take.Number} ({source.name}): ");
            float[] mono = Samples(source);
            int rate = source.frequency;
            SoundSlicing.Analysis whole = SoundSlicing.Analyze(mono, rate);
            report.Append($"{whole}; ");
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
                samples = SoundSlicing.Level(samples, TargetRms);
                float fade = take.Loop ? LoopFade : EdgeFade;
                SoundSlicing.Fade(samples, rate, fade, fade);

                SoundCatalog.TryGet(piece.Ids[0], out SoundDef def);
                string folder = def.Channel == SoundChannel.Ambience ? AmbienceFolder : ClipFolder;
                Directory.CreateDirectory(folder);
                string path = $"{folder}/{piece.Ids[0]}.wav";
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

        // The take as mono samples. The generated file is imported to decompress on load so its
        // data can be read; the file itself is not changed.
        private static float[] Samples(AudioClip clip)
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
            return SoundSlicing.ToMono(data, clip.channels);
        }

        // 16-bit PCM mono WAV.
        public static void WriteWav(string path, float[] samples, int rate)
        {
            using var stream = new FileStream(path, FileMode.Create);
            using var w = new BinaryWriter(stream);
            int bytes = samples.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + bytes);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(bytes);
            foreach (float s in samples)
                w.Write((short)Mathf.RoundToInt(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
        }
    }

    // Import settings by folder: short effects mono and decompressed on load; ambience loops
    // Vorbis, compressed in memory. The generated originals keep what the generator gave them.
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
