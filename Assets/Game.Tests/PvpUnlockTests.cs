using System;
using System.IO;
using Game.Client.Progress;
using Game.Client.Pvp;
using Game.Client.Save;
using Game.Client.Story;
using Game.Sim.Progress;
using NUnit.Framework;

namespace Game.Tests
{
    // 비무 opens once part 1 of the story is cleared (an ending finished), decided by the client
    // from the story save. The old 수련 record alone no longer opens it.
    public class PvpUnlockTests
    {
        private string previousRoot;
        private string root;

        [SetUp]
        public void SetUp()
        {
            previousRoot = SaveLocation.VerifyRoot;
            root = Path.Combine(Path.GetTempPath(), "ProjectM_PvpUnlock_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = root;
        }

        [TearDown]
        public void TearDown()
        {
            SaveLocation.VerifyRoot = previousRoot;
            if (Directory.Exists(root))
                Directory.Delete(root, true);
        }

        private static StoryProgress AllAnswered(int cleared, bool ending)
            => new StoryProgress(cleared, StoryAnswer.Revenge, StoryAnswer.Revenge, StoryAnswer.Revenge, StoryAnswer.Revenge,
                ending || cleared >= 0 ? StoryAnswer.Revenge : StoryAnswer.None, ending);

        [Test]
        public void Rule_OpensOnlyOnceAnEndingIsCleared()
        {
            StoryBook book = StoryDataTests.LoadBook();
            Assert.IsFalse(PvpUnlockRules.IsUnlocked(default(StoryProgress)));
            // Every chapter through 3-7 cleared and the final choice made, ending not yet played.
            Assert.IsFalse(PvpUnlockRules.IsUnlocked(AllAnswered(book.MainCount, false)));
            Assert.IsTrue(PvpUnlockRules.IsUnlocked(AllAnswered(book.MainCount, true)));
        }

        [Test]
        public void Save_BeforeAndAfterTheEnding_LockedThenOpen()
        {
            StoryBook book = StoryDataTests.LoadBook();
            StoryProgressStore.Save(AllAnswered(book.MainCount, false));
            Assert.IsFalse(PvpUnlockRules.IsUnlocked(book));

            // Playing the ending the final choice leads to (E-1 for 복수) records it.
            int ending = book.IndexOf("E-1");
            StoryProgress after = StoryProgressRules.RecordFinished(book, StoryProgressStore.Load(book),
                new StoryStageResult(ending, StoryAnswer.None));
            StoryProgressStore.Save(after);
            Assert.IsTrue(PvpUnlockRules.IsUnlocked(book));
        }

        [Test]
        public void OldTrainingRecordAlone_StaysLocked()
        {
            StoryBook book = StoryDataTests.LoadBook();
            // The old 수련 save that used to open 비무 (stage 10 and beyond), and no story save.
            ProgressStore.Save(new ProgressData(StageCatalog.StageCount));
            Assert.IsTrue(ProgressRules.IsPvpUnlocked(ProgressStore.Load()), "the old rule would have opened it");
            Assert.IsFalse(PvpUnlockRules.IsUnlocked(book));
            // A story save mid-way (3장) as well: still locked.
            StoryProgressStore.Save(new StoryProgress(book.IndexOf("3-3"), StoryAnswer.Revenge, StoryAnswer.Revenge, StoryAnswer.Revenge));
            Assert.AreEqual(book.IndexOf("3-3"), StoryProgressStore.Load(book).Cleared);
            Assert.IsFalse(PvpUnlockRules.IsUnlocked(book));
        }

        [Test]
        public void LockedLabel_SaysPartOne()
        {
            Assert.AreEqual("1부 스토리 클리어 시 해제", PvpUnlockRules.LockedLabel);
        }
    }
}
