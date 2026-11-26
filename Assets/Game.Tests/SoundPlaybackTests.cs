using System.Collections.Generic;
using Game.Client.Audio;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests
{
    // Playback with real (made-up) clips: the per-ID voice cap, the repeat gap, ducking, pitch and
    // volume variation; and the waveform cutting the generated takes go through.
    public class SoundPlaybackTests
    {
        private SoundBank bank;
        private AudioManager manager;
        private float now;

        private static AudioClip Tone(string name, float seconds, int rate = 22050)
        {
            var data = new float[Mathf.RoundToInt(seconds * rate)];
            for (int i = 0; i < data.Length; i++)
                data[i] = 0.5f * Mathf.Sin(i * 0.1f);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        [SetUp]
        public void SetUp()
        {
            bank = ScriptableObject.CreateInstance<SoundBank>();
            bank.SetSlot(SoundIds.UiButton, Tone("button", 2f), 0.5f, 0.1f, 0.1f);
            bank.SetSlot(SoundIds.BattleWin, Tone("win", 2f), 1f, 0f, 0f);
            bank.SetSlot(SoundIds.MusicLobby, Tone("music", 2f), 1f, 0f, 0f);
            manager = AudioManager.Create(bank);
            now = 0f;
            manager.Clock = () => now;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(manager.gameObject);
            Object.DestroyImmediate(bank);
        }

        [Test]
        public void SameSound_WithinTheGap_IsDropped()
        {
            Assert.IsTrue(manager.Play(SoundIds.UiButton));
            now += SoundRules.SameSoundGap * 0.5f;
            Assert.IsFalse(manager.Play(SoundIds.UiButton));
            now += SoundRules.SameSoundGap;
            Assert.IsTrue(manager.Play(SoundIds.UiButton));
        }

        [Test]
        public void SameSound_NeverMoreThanItsVoiceCap()
        {
            SoundCatalog.TryGet(SoundIds.UiButton, out SoundDef button);
            int played = 0;
            for (int i = 0; i < 8; i++)
            {
                now += 0.1f;
                played += manager.Play(SoundIds.UiButton) ? 1 : 0;
            }
            Assert.AreEqual(button.MaxVoices, played);
            Assert.AreEqual(button.MaxVoices, manager.Sounding(SoundIds.UiButton));

            SoundCatalog.TryGet(SoundIds.BattleWin, out SoundDef win);
            Assert.AreEqual(1, win.MaxVoices);
            Assert.IsTrue(manager.Play(SoundIds.BattleWin));
            now += 0.1f;
            Assert.IsFalse(manager.Play(SoundIds.BattleWin));
        }

        [Test]
        public void Duck_LowersTheMusicAndLetsItBack()
        {
            manager.SetMusic(SoundIds.MusicLobby);
            manager.Duck(true);
            for (int i = 0; i < 30; i++)
                manager.Tick(0.02f);
            Assert.AreEqual(SoundRules.DuckLevel, manager.MusicDuck, 1e-4f);
            manager.Duck(false);
            for (int i = 0; i < 30; i++)
                manager.Tick(0.02f);
            Assert.AreEqual(1f, manager.MusicDuck, 1e-4f);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void Variation_StaysWithinItsRange()
        {
            bank.TryGet(SoundIds.UiButton, out SoundBank.Entry e);
            Assert.AreEqual(0.9f, e.PitchFor(0f), 1e-5f);
            Assert.AreEqual(1.1f, e.PitchFor(1f), 1e-5f);
            Assert.AreEqual(0.5f, e.VolumeFor(0f), 1e-5f);
            Assert.AreEqual(0.45f, e.VolumeFor(1f), 1e-5f);
        }

        // ---- cutting a take ----

        // Bursts of tone, each `on` seconds, separated by `gap` seconds of silence.
        private static float[] Bursts(int count, float on, float gap, int rate, float lead = 0.3f)
        {
            var list = new List<float>();
            for (int i = 0; i < Mathf.RoundToInt(lead * rate); i++)
                list.Add(0f);
            for (int b = 0; b < count; b++)
            {
                for (int i = 0; i < Mathf.RoundToInt(on * rate); i++)
                    list.Add(0.4f * Mathf.Sin(i * 0.2f));
                for (int i = 0; i < Mathf.RoundToInt(gap * rate); i++)
                    list.Add(0f);
            }
            return list.ToArray();
        }

        [Test]
        public void Batch_IsCutIntoItsPieces()
        {
            const int rate = 22050;
            float[] take = Bursts(5, 0.3f, 0.6f, rate);
            List<(int start, int end)> parts = SoundSlicing.Segments(take, rate);
            Assert.AreEqual(5, parts.Count);
            foreach ((int start, int end) in parts)
                Assert.AreEqual(0.32f, (end - start) / (float)rate, 0.03f);
        }

        [Test]
        public void Trim_CutsTheSilentEnds_Level_ReachesTheTarget()
        {
            const int rate = 22050;
            float[] take = Bursts(1, 0.5f, 0.7f, rate);
            float[] trimmed = SoundSlicing.Trim(take, rate);
            Assert.AreEqual(0.52f, trimmed.Length / (float)rate, 0.03f);
            float[] level = SoundSlicing.Level(trimmed, 0.16f);
            SoundSlicing.Analysis a = SoundSlicing.Analyze(level, rate);
            Assert.AreEqual(0.16f, a.Rms, 0.01f);
            Assert.LessOrEqual(a.Peak, 0.95f + 1e-4f);
        }

        [Test]
        public void Failure_SilenceOrCutShort_IsCaught_ARealTakeIsNot()
        {
            const int rate = 22050;
            Assert.IsTrue(SoundSlicing.Analyze(new float[rate * 2], rate).IsFailure(2f));
            Assert.IsTrue(SoundSlicing.Analyze(Bursts(1, 0.05f, 0f, rate, 0f), rate).IsFailure(3f));
            Assert.IsFalse(SoundSlicing.Analyze(Bursts(3, 0.4f, 0.5f, rate), rate).IsFailure(3f));
        }

        [Test]
        public void Group_JoinsOverCutPiecesAtTheWidestGaps()
        {
            var parts = new List<(int start, int end)> { (0, 10), (15, 25), (100, 110), (115, 120), (300, 310) };
            List<(int start, int end)> groups = SoundSlicing.Group(parts, 3);
            CollectionAssert.AreEqual(new[] { (0, 25), (100, 120), (300, 310) }, groups);
            Assert.AreEqual(parts.Count, SoundSlicing.Group(parts, 9).Count);
        }

        [Test]
        public void Slots_PlaceTooFewPiecesByWhereTheyLie()
        {
            // Five sounds asked for over 1000 samples; three found, around sounds 1, 3 and 5.
            var parts = new List<(int start, int end)> { (20, 120), (450, 520), (850, 950) };
            CollectionAssert.AreEqual(new[] { 0, 2, 4 }, SoundSlicing.Slots(parts, 1000, 5));
            // Two pieces in the same slot: the second is not placed.
            var crowded = new List<(int start, int end)> { (10, 50), (60, 90) };
            CollectionAssert.AreEqual(new[] { 0, -1 }, SoundSlicing.Slots(crowded, 1000, 5));
        }

        [Test]
        public void Fade_EndsAtZero()
        {
            var s = new float[1000];
            for (int i = 0; i < s.Length; i++)
                s[i] = 1f;
            SoundSlicing.Fade(s, 1000, 0.1f, 0.1f);
            Assert.AreEqual(0f, s[0], 1e-5f);
            Assert.AreEqual(0f, s[s.Length - 1], 1e-5f);
            Assert.AreEqual(1f, s[500], 1e-5f);
        }
    }
}
