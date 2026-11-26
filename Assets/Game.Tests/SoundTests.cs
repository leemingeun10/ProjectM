using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Game.Client.Audio;
using Game.Client.Field;
using Game.Client.Flow;
using Game.Client.Save;
using Game.Client.Story;
using Game.Sim.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    // The sound base: every ID has a catalog line, a bank slot and a place in code that calls it;
    // empty slots play nothing and raise nothing; the rules pick the right IDs.
    public class SoundTests
    {
        private static IEnumerable<string> ConstIds()
            => typeof(SoundIds).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue());

        // ---- IDs ----

        [Test]
        public void Catalog_HasEveryIdOnce()
        {
            var ids = SoundCatalog.All.Select(d => d.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AreEquivalent(ConstIds().ToList(), ids);
            foreach (SoundDef d in SoundCatalog.All)
            {
                Assert.That(d.Priority, Is.InRange(1, 4), d.Id);
                Assert.Greater(d.Seconds, 0f, d.Id);
                Assert.IsFalse(string.IsNullOrEmpty(d.Where), d.Id);
            }
        }

        [Test]
        public void Catalog_ChannelCounts()
        {
            Assert.AreEqual(6, SoundCatalog.All.Count(d => d.Channel == SoundChannel.Music));
            Assert.AreEqual(4, SoundCatalog.All.Count(d => d.Channel == SoundChannel.Ambience));
            Assert.AreEqual(39, SoundCatalog.All.Count(d => d.Channel == SoundChannel.Effects));
            Assert.AreEqual(5, SoundCatalog.All.Count(d => d.Channel == SoundChannel.Ui));
        }

        [Test]
        public void Bank_HasASlotForEveryId()
        {
            var bank = Resources.Load<SoundBank>(SoundBank.ResourceName);
            Assert.IsNotNull(bank, "Assets/Audio/Resources/SoundBank.asset");
            foreach (SoundDef d in SoundCatalog.All)
                Assert.IsTrue(bank.TryGet(d.Id, out _), d.Id);
        }

        // Connected: every ID constant is named somewhere in the game code besides its own
        // definition and catalog line (a call site, a rule or the cut cue table).
        [Test]
        public void EveryId_IsCalledFromTheGameCode()
        {
            string root = Path.Combine(Application.dataPath, "Game.Client");
            var code = new System.Text.StringBuilder();
            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string name = Path.GetFileName(file);
                if (name == "SoundIds.cs" || name == "SoundCatalog.cs")
                    continue;
                code.Append(File.ReadAllText(file));
            }
            string all = code.ToString();
            foreach (FieldInfo f in typeof(SoundIds).GetFields(BindingFlags.Public | BindingFlags.Static))
                StringAssert.Contains("SoundIds." + f.Name, all, $"{f.GetRawConstantValue()} is never asked for");
        }

        [Test]
        public void SoundList_DocumentsEveryId()
        {
            string doc = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Docs", "Sound", "SoundList.md"));
            foreach (SoundDef d in SoundCatalog.All)
                StringAssert.Contains($"`{d.Id}`", doc, d.Id);
        }

        // ---- empty slots ----

        [Test]
        public void EmptySlots_PlayNothingAndRaiseNothing()
        {
            // A bank with every slot and no clip (the game's own bank is being filled).
            var emptyBank = ScriptableObject.CreateInstance<SoundBank>();
            emptyBank.AddMissing(SoundCatalog.All.Select(d => d.Id));
            AudioManager manager = AudioManager.Create(emptyBank);
            try
            {
                foreach (SoundDef d in SoundCatalog.All)
                {
                    Assert.IsFalse(manager.Play(d.Id), d.Id);
                    manager.StartLoop(d.Id);
                    manager.StopLoop(d.Id);
                    manager.SetMusic(d.Id);
                    manager.SetAmbience(d.Id);
                }
                manager.Play("no.such.id");
                manager.SetMusic(null);
                manager.SetAmbience(null);
                manager.Duck(true);
                manager.Duck(false);
                manager.ApplySettings(AudioSettingsData.Default);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Object.DestroyImmediate(manager.gameObject);
                Object.DestroyImmediate(emptyBank);
            }
        }

        [Test]
        public void Facade_OutsidePlay_LogsTheCallsAndPlaysNothing()
        {
            Sound.ClearHistory();
            Sound.Play(SoundIds.UiButton);
            Sound.Music(SoundIds.MusicLobby);
            Sound.StartLoop(SoundIds.WorkshopDrawing);
            Sound.StopLoop(SoundIds.WorkshopDrawing);
            Assert.IsNull(Sound.Current);
            Assert.AreEqual(4, Sound.History.Count);
            Assert.AreEqual(SoundIds.UiButton, Sound.History[0].Id);
            Assert.IsFalse(Sound.History[0].Heard);
            LogAssert.NoUnexpectedReceived();
            Sound.ClearHistory();
        }

        // ---- rules ----

        [Test]
        public void BossAndSeries_AreTheBossStagesTheMidBossAndTheSeries()
        {
            StoryBook book = StoryDataTests.LoadBook();
            var picked = book.stages.Where(SoundRules.IsBossOrSeries).Select(s => s.id).ToList();
            CollectionAssert.AreEqual(new[] { "1-6", "2-5", "2-7", "3-2", "3-7" }, picked);
            Assert.AreEqual(SoundIds.MusicBattleBoss, SoundRules.BattleMusicFor(book.stages[book.IndexOf("2-5")]));
            Assert.AreEqual(SoundIds.MusicBattle, SoundRules.BattleMusicFor(book.stages[book.IndexOf("1-1")]));
        }

        [Test]
        public void ScreenMusic_LobbyOnTitleAndTabs_StoryAndBattlePickTheirOwn()
        {
            foreach (GameScreen s in new[] { GameScreen.Title, GameScreen.Home, GameScreen.StoryChapters, GameScreen.Cultivation, GameScreen.Workshop, GameScreen.Sparring })
                Assert.AreEqual(SoundIds.MusicLobby, SoundRules.MusicForScreen(s), s.ToString());
            Assert.IsNull(SoundRules.MusicForScreen(GameScreen.Story));
            Assert.IsNull(SoundRules.MusicForScreen(GameScreen.Battle));
        }

        [Test]
        public void FieldMusicAndAir_FollowTheChapter_JailHasItsOwn()
        {
            Assert.AreEqual(SoundIds.MusicField1, SoundRules.FieldMusicFor("1장"));
            Assert.AreEqual(SoundIds.MusicField2, SoundRules.FieldMusicFor("2장"));
            Assert.AreEqual(SoundIds.MusicField3, SoundRules.FieldMusicFor("3장"));
            Assert.AreEqual(SoundIds.AmbRiver, SoundRules.FieldAmbienceFor("1장", false));
            Assert.AreEqual(SoundIds.AmbValleyWind, SoundRules.FieldAmbienceFor("2장", false));
            Assert.AreEqual(SoundIds.AmbMountain, SoundRules.FieldAmbienceFor("3장", false));
            Assert.AreEqual(SoundIds.AmbJail, SoundRules.FieldAmbienceFor("2장", true));

            FieldMap ch2 = FieldMaps.ForChapter("2장");
            Assert.IsTrue(FieldRules.InCutaway(ch2, ch2.Cutaway.center));
            Assert.IsFalse(FieldRules.InCutaway(ch2, ch2.Start));
        }

        [Test]
        public void Footsteps_FollowTheFloor()
        {
            FieldMap ch1 = FieldMaps.ForChapter("1장");
            Assert.AreEqual(SoundIds.StepWood, SoundRules.FootstepFor(FieldRules.FloorAt(ch1, 0f, 25f)));
            FieldMap ch3 = FieldMaps.ForChapter("3장");
            Assert.AreEqual(SoundIds.StepStone, SoundRules.FootstepFor(FieldRules.FloorAt(ch3, 0f, 7f)));
            Assert.AreEqual(SoundIds.StepEarth, SoundRules.FootstepFor(FieldGround.Earth));
            Assert.AreEqual(SoundIds.StepEarth, SoundRules.FootstepFor(FieldGround.Sand));
        }

        [Test]
        public void Impact_CounterBeatsHits_GuardOnlyWhenBladesMetUnhurt()
        {
            CollectionAssert.AreEqual(new[] { SoundIds.BattleHitSlash },
                SoundRules.ImpactSounds(BattleStepType.Slash, BattleStepType.Thrust, 0, 12, TurnReason.CrossContact));
            CollectionAssert.AreEqual(new[] { SoundIds.BattleHitThrust },
                SoundRules.ImpactSounds(BattleStepType.Slash, BattleStepType.Thrust, 9, 0, TurnReason.Miss));
            CollectionAssert.AreEqual(new[] { SoundIds.BattleCounter },
                SoundRules.ImpactSounds(BattleStepType.Counter, BattleStepType.Slash, 0, 15, TurnReason.CrossContact));
            CollectionAssert.AreEqual(new[] { SoundIds.BattleGuard },
                SoundRules.ImpactSounds(BattleStepType.Slash, BattleStepType.Slash, 0, 0, TurnReason.CrossContact));
            CollectionAssert.IsEmpty(SoundRules.ImpactSounds(BattleStepType.Slash, BattleStepType.Slash, 0, 0, TurnReason.Miss));
            Assert.AreEqual(SoundIds.BattleWin, SoundRules.OutcomeSound(BattleOutcome.WinA));
            Assert.AreEqual(SoundIds.BattleLose, SoundRules.OutcomeSound(BattleOutcome.WinB));
        }

        [Test]
        public void Volume_ToDecibels()
        {
            Assert.AreEqual(0f, SoundRules.ToDecibels(1f), 1e-4f);
            Assert.AreEqual(-6.02f, SoundRules.ToDecibels(0.5f), 0.01f);
            Assert.AreEqual(-80f, SoundRules.ToDecibels(0f));
        }

        // ---- the script's sounds ----

        [Test]
        public void CutCues_EachFindsExactlyOneLineOfItsStage()
        {
            StoryBook book = StoryDataTests.LoadBook();
            var lines = new HashSet<string>();
            foreach (CutSoundCues.Cue cue in CutSoundCues.All)
            {
                StoryStage stage = book.stages[book.IndexOf(cue.Stage)];
                var hits = stage.steps.Where(e => e.text != null && e.text.Contains(cue.Fragment)).ToList();
                Assert.AreEqual(1, hits.Count, $"{cue.Stage} \"{cue.Fragment}\"");
                Assert.IsTrue(CutSoundCues.For(stage, hits[0]).Any(c => c.Id == cue.Id), cue.Id);
                lines.Add(cue.Stage + "|" + cue.Fragment);
            }
            Assert.AreEqual(CutSoundCues.ScriptLineCount, lines.Count);
            Assert.AreEqual(13, CutSoundCues.All.Select(c => c.Id).Distinct().Count());
        }

        // ---- settings ----

        [Test]
        public void Settings_SaveInTheVerifyFolder_AndReadBack()
        {
            string previous = SaveLocation.VerifyRoot;
            string root = Path.Combine(Path.GetTempPath(), "ProjectM_SoundSettings_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = root;
            try
            {
                Assert.AreEqual(AudioSettingsData.Default.music, AudioSettingsStore.Load().music);
                AudioSettingsStore.Save(new AudioSettingsData { music = 0.25f, effects = 1.5f });
                Assert.IsTrue(File.Exists(Path.Combine(root, AudioSettingsStore.FileName)));
                AudioSettingsData back = AudioSettingsStore.Load();
                Assert.AreEqual(0.25f, back.music, 1e-5f);
                Assert.AreEqual(1f, back.effects, 1e-5f);
            }
            finally
            {
                SaveLocation.VerifyRoot = previous;
                if (Directory.Exists(root))
                    Directory.Delete(root, true);
            }
        }
    }
}
