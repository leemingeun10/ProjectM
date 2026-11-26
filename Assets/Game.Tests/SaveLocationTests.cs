using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Game.Client.Cultivation;
using Game.Client.Progress;
using Game.Client.Pvp;
using Game.Client.Save;
using Game.Client.Story;
using Game.Client.Technique;
using Game.Sim.Battle;
using Game.Sim.Cultivation;
using Game.Sim.Progress;
using Game.Sim.Stroke;
using Game.Sim.Technique;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    // Verify mode: every save store follows SaveLocation.VerifyRoot, and nothing is written to the
    // player's real save folder (persistentDataPath) while it is set.
    public class SaveLocationTests
    {
        private string verifyRoot;
        private string previousRoot;

        [SetUp]
        public void EnterVerifyMode()
        {
            previousRoot = SaveLocation.VerifyRoot;
            verifyRoot = Path.Combine(Path.GetTempPath(), "ProjectM_VerifySave_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = verifyRoot;
        }

        [TearDown]
        public void LeaveVerifyMode()
        {
            SaveLocation.VerifyRoot = previousRoot;
            if (Directory.Exists(verifyRoot))
                Directory.Delete(verifyRoot, true);
        }

        // The game's own files in the real folder (Unity's analytics subfolder and the test
        // runner's TestResults.xml are not game saves).
        private static Dictionary<string, string> SnapshotRealSaves()
        {
            var snapshot = new Dictionary<string, string>();
            string real = Application.persistentDataPath;
            if (!Directory.Exists(real))
                return snapshot;

            using (var sha = SHA256.Create())
            {
                foreach (string file in Directory.GetFiles(real, "*", SearchOption.TopDirectoryOnly))
                {
                    if (Path.GetFileName(file) == "TestResults.xml")
                        continue;
                    snapshot[Path.GetFileName(file)] = Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(file)))
                        + "|" + File.GetLastWriteTimeUtc(file).Ticks;
                }
            }
            return snapshot;
        }

        private static TechniqueBuilder FullTechnique()
        {
            var builder = new TechniqueBuilder();
            while (builder.TurnCount < TechniqueBuilder.MaxTurns)
            {
                builder.TryAddStep(false,
                    StrokeResult.Slash(Fixed.FromRaw(100000), Fixed.FromRaw(707), Fixed.FromRaw(707), Fixed.FromRaw(1000), Fixed.Zero),
                    new List<StrokePoint> { new StrokePoint(0, 0), new StrokePoint(1000, 1000) });
            }
            return builder;
        }

        [Test]
        public void EveryStorePath_IsUnderTheVerifyRoot()
        {
            string root = Path.GetFullPath(verifyRoot);
            var paths = new List<string>
            {
                ProgressStore.FilePath,
                StoryProgressStore.FilePath,
                CultivationStore.FilePath,
                LocalFakePvpBackend.FilePath,
            };
            for (int slot = 1; slot <= TechniqueSlotStore.SlotCount; slot++)
                paths.Add(TechniqueSlotStore.GetFilePath(slot));

            foreach (string path in paths)
                StringAssert.StartsWith(root, Path.GetFullPath(path), path);
        }

        [Test]
        public void LeavingVerifyMode_GoesBackToTheRealFolder()
        {
            SaveLocation.VerifyRoot = null;
            Assert.IsFalse(SaveLocation.IsVerifyMode);
            Assert.AreEqual(Path.GetFullPath(Path.Combine(Application.persistentDataPath, "progress.json")),
                Path.GetFullPath(ProgressStore.FilePath));
        }

        [Test]
        public void SavingEveryStore_WritesOnlyToTheVerifyRoot()
        {
            Dictionary<string, string> before = SnapshotRealSaves();

            ProgressStore.Save(new ProgressData(7));
            Assert.AreEqual(7, ProgressStore.Load().HighestClearedStage);

            StoryProgressStore.Save(new StoryProgress(3));
            Assert.AreEqual(3, StoryProgressStore.Load(StoryDataTests.LoadBook()).Cleared);

            CultivationStore.Save(new CultivationStats(5, 6, 20261126));
            Assert.AreEqual(6, CultivationStore.Load().InternalPower);

            TechniqueSlotStore.Save(2, FullTechnique());
            Assert.AreEqual(TechniqueSlotState.Complete, TechniqueSlotStore.GetStatus(2).State);
            TechniqueSlotStore.Delete(2);
            Assert.AreEqual(TechniqueSlotState.Empty, TechniqueSlotStore.GetStatus(2).State);

            var pvp = new LocalFakePvpBackend();
            pvp.ReportResult(BattleOutcome.WinA);
            Assert.AreEqual(1, pvp.GetRecord().Wins);

            foreach (string name in new[] { "progress.json", "storymap.json", "cultivation.json", "pvp_record.json" })
                Assert.IsTrue(File.Exists(Path.Combine(verifyRoot, name)), name + " in the verify folder");

            CollectionAssert.AreEquivalent(before, SnapshotRealSaves(), "the real save folder changed");
        }

        [Test]
        public void LegacyTechniqueMigration_StaysInsideTheVerifyRoot()
        {
            Dictionary<string, string> before = SnapshotRealSaves();
            File.WriteAllText(Path.Combine(verifyRoot, "technique_A.json"),
                TechniqueJsonSerializer.Serialize(FullTechnique()));

            // A new root restarts the one-time migration check.
            SaveLocation.VerifyRoot = verifyRoot + "_x";
            SaveLocation.VerifyRoot = verifyRoot;

            Assert.AreEqual(TechniqueSlotState.Complete, TechniqueSlotStore.GetStatus(1).State);
            Assert.IsTrue(File.Exists(Path.Combine(verifyRoot, "technique_A.json.migrated")));
            CollectionAssert.AreEquivalent(before, SnapshotRealSaves(), "the real save folder changed");

            Directory.Delete(verifyRoot + "_x", true);
        }
    }
}
