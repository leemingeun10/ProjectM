using System;
using Game.Client.Story;
using NUnit.Framework;

namespace Game.Tests
{
    // Story save rules (which stages are open, what a finished stage records) and the
    // storymap.json format (v2).
    public class StoryProgressTests
    {
        private const StoryAnswer None = StoryAnswer.None;
        private const StoryAnswer R = StoryAnswer.Revenge;
        private const StoryAnswer P = StoryAnswer.Power;
        private const StoryAnswer L = StoryAnswer.Life;

        private static StoryBook book;

        [OneTimeSetUp]
        public void LoadBook() => book = StoryDataTests.LoadBook();

        private static int Index(string id) => book.IndexOf(id);

        // A save that has cleared everything up to (not including) the given stage, answering
        // every question on the way as told.
        private static StoryProgress Before(string id, StoryAnswer q1 = R, StoryAnswer q2 = R, StoryAnswer q3 = R, StoryAnswer q4 = R)
        {
            int cleared = Index(id);
            return new StoryProgress(cleared,
                cleared > Index("1-3") ? q1 : None,
                cleared > Index("2-1") ? q2 : None,
                cleared > Index("2-7") ? q3 : None,
                cleared > Index("3-7") ? q4 : None);
        }

        [Test]
        public void FreshSave_ThePrologueIsCurrentAndTheRestLocked()
        {
            var progress = default(StoryProgress);
            Assert.AreEqual(StoryStageState.Current, StoryProgressRules.StateOf(book, progress, Index("0-0")));
            Assert.AreEqual(StoryStageState.Locked, StoryProgressRules.StateOf(book, progress, Index("1-1")));
            Assert.IsTrue(StoryProgressRules.CanPlay(book, progress, Index("0-0")));
            Assert.IsFalse(StoryProgressRules.CanPlay(book, progress, Index("1-1")));
            Assert.AreEqual(0, StoryProgressRules.ClearedTotal(progress));
            Assert.AreEqual(1, StoryProgressRules.CurrentChapter(book, progress));
        }

        [Test]
        public void StateOf_SplitsClearedCurrentAndLocked()
        {
            StoryProgress progress = Before("1-3");
            Assert.AreEqual(StoryStageState.Cleared, StoryProgressRules.StateOf(book, progress, Index("1-2")));
            Assert.AreEqual(StoryStageState.Current, StoryProgressRules.StateOf(book, progress, Index("1-3")));
            Assert.AreEqual(StoryStageState.Locked, StoryProgressRules.StateOf(book, progress, Index("1-4")));
            Assert.IsFalse(StoryProgressRules.CanPlay(book, progress, -1));
            Assert.IsFalse(StoryProgressRules.CanPlay(book, progress, book.StageCount));
        }

        [Test]
        public void FinishingTheCurrentStage_MovesOnByOne()
        {
            StoryProgress progress = Before("1-1");
            Assert.IsTrue(StoryProgressRules.IsFirstClear(book, progress, Index("1-1")));
            StoryProgress after = StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(Index("1-1")));
            Assert.AreEqual(Index("1-1") + 1, after.Cleared);
            Assert.AreEqual(StoryStageState.Current, StoryProgressRules.StateOf(book, after, Index("1-2")));
        }

        [TestCase("1-3", 0)]
        [TestCase("2-1", 1)]
        [TestCase("2-7", 2)]
        public void FinishingAStageWithAQuestion_KeepsItsAnswer(string id, int question)
        {
            StoryProgress progress = Before(id);
            StoryProgress after = StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(Index(id), L));
            Assert.AreEqual(L, after.Answer(question));
            for (int q = question + 1; q < StoryChoiceRules.QuestionCount; q++)
                Assert.AreEqual(None, after.Answer(q), $"Q{q + 1} is not asked yet");
            Assert.AreEqual(1, after.Count(L));
            Assert.AreEqual(question, after.Count(R));
        }

        [Test]
        public void FinishingAStageWithAQuestion_WithoutAnAnswer_Throws()
            => Assert.Throws<InvalidOperationException>(() => StoryProgressRules.RecordFinished(book, Before("1-3"), new StoryStageResult(Index("1-3"))));

        [Test]
        public void TheFinalChoice_IsSavedWithItsPath_AndOpensOnlyItsEnding()
        {
            // 복수 twice, 삶 once before 3-7; 삶 at Q4 makes it a tie the player settles for 삶.
            StoryProgress progress = Before("3-7", R, R, L);
            StoryProgress after = StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(Index("3-7"), L, L));
            Assert.AreEqual(book.MainCount, after.Cleared);
            Assert.AreEqual(L, after.Q4);
            Assert.AreEqual(L, after.Final);
            Assert.AreEqual(StoryPath.Jeong, after.Path);
            Assert.IsFalse(after.EndingCleared);

            Assert.AreEqual(StoryStageState.Locked, StoryProgressRules.StateOf(book, after, Index("E-1")));
            Assert.AreEqual(StoryStageState.Locked, StoryProgressRules.StateOf(book, after, Index("E-2")));
            Assert.AreEqual(StoryStageState.Current, StoryProgressRules.StateOf(book, after, Index("E-3")));
            Assert.AreEqual(Index("E-3"), StoryProgressRules.EndingToPlay(book, after));
            Assert.AreEqual(5, StoryProgressRules.CurrentChapter(book, after));
            Assert.AreEqual(22, StoryProgressRules.ClearedTotal(after));

            StoryProgress done = StoryProgressRules.RecordFinished(book, after, new StoryStageResult(Index("E-3")));
            Assert.IsTrue(done.EndingCleared);
            Assert.AreEqual(StoryStageState.Cleared, StoryProgressRules.StateOf(book, done, Index("E-3")));
            Assert.AreEqual(StoryStageState.Locked, StoryProgressRules.StateOf(book, done, Index("E-1")));
            Assert.AreEqual(-1, StoryProgressRules.EndingToPlay(book, done));
            Assert.AreEqual(23, StoryProgressRules.ClearedTotal(done));
            Assert.AreEqual(book.PlayCount, StoryProgressRules.ClearedTotal(done));
        }

        [TestCase(R, StoryPath.Sa, "E-1")]
        [TestCase(P, StoryPath.Ma, "E-2")]
        [TestCase(L, StoryPath.Jeong, "E-3")]
        public void EachFinalAnswer_OpensItsOwnEnding(StoryAnswer answer, StoryPath path, string endingId)
        {
            StoryProgress after = StoryProgressRules.RecordFinished(book, Before("3-7", answer, answer, answer),
                new StoryStageResult(Index("3-7"), answer, answer));
            Assert.AreEqual(path, after.Path);
            Assert.AreEqual(Index(endingId), StoryProgressRules.EndingToPlay(book, after));
        }

        [Test]
        public void AFinalAnswerThatWasNotOffered_Throws()
        {
            // 복수 four times: only 복수 is offered.
            Assert.Throws<InvalidOperationException>(() => StoryProgressRules.RecordFinished(book, Before("3-7"),
                new StoryStageResult(Index("3-7"), R, L)));
        }

        [Test]
        public void ReplayingAClearedStage_ChangesNothing_EvenWithAnotherAnswer()
        {
            StoryProgress progress = Before("2-3", R, P);
            foreach (string id in new[] { "1-1", "1-3", "2-1" })
            {
                Assert.IsFalse(StoryProgressRules.IsFirstClear(book, progress, Index(id)), id);
                StoryProgress after = StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(Index(id), L, L));
                Assert.AreEqual(progress.Cleared, after.Cleared, id);
                CollectionAssert.AreEqual(new[] { R, P, None, None }, after.Answers, id);
                Assert.AreEqual(None, after.Final, id);
            }
        }

        [Test]
        public void ReplayingTheFinalChoiceOrTheEnding_ChangesNothing()
        {
            var done = new StoryProgress(book.MainCount, R, R, P, P, P, true);
            StoryProgress a = StoryProgressRules.RecordFinished(book, done, new StoryStageResult(Index("3-7"), R, R));
            StoryProgress b = StoryProgressRules.RecordFinished(book, done, new StoryStageResult(Index("E-2")));
            foreach (StoryProgress after in new[] { a, b })
            {
                Assert.AreEqual(P, after.Final);
                Assert.AreEqual(P, after.Q4);
                Assert.IsTrue(after.EndingCleared);
                Assert.AreEqual(book.MainCount, after.Cleared);
            }
        }

        [Test]
        public void FinishingALockedOrMissingStage_Throws()
        {
            StoryProgress progress = Before("1-3");
            Assert.Throws<InvalidOperationException>(() => StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(Index("1-4"))));
            Assert.Throws<InvalidOperationException>(() => StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(-1)));
            Assert.Throws<InvalidOperationException>(() => StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(Index("E-1"))));
            // An ending the final choice did not pick stays shut.
            var chosen = new StoryProgress(book.MainCount, R, R, R, R, R);
            Assert.Throws<InvalidOperationException>(() => StoryProgressRules.RecordFinished(book, chosen, new StoryStageResult(Index("E-3"))));
        }

        [Test]
        public void CurrentChapter_FollowsTheNextStage()
        {
            Assert.AreEqual(1, StoryProgressRules.CurrentChapter(book, default));
            Assert.AreEqual(2, StoryProgressRules.CurrentChapter(book, Before("1-1")));
            Assert.AreEqual(3, StoryProgressRules.CurrentChapter(book, Before("2-1")));
            Assert.AreEqual(4, StoryProgressRules.CurrentChapter(book, Before("3-7")));
            Assert.AreEqual(5, StoryProgressRules.CurrentChapter(book, new StoryProgress(book.MainCount, R, R, R, R, R, true)));
        }

        [Test]
        public void Json_RoundTripsEveryField()
        {
            var saves = new[]
            {
                default,
                Before("1-4", L),
                Before("3-1", L, P, R),
                new StoryProgress(book.MainCount, L, P, R, P, P, false),
                new StoryProgress(book.MainCount, L, L, R, R, R, true),
                new StoryProgress(book.MainCount, L, L, L, L, L, true),
            };
            foreach (StoryProgress save in saves)
            {
                string json = StoryProgressJson.Serialize(save);
                StringAssert.Contains("\"version\": 2", json);
                StoryProgress back = StoryProgressJson.Deserialize(json, book, out bool obsolete);
                Assert.IsFalse(obsolete);
                Assert.AreEqual(save.Cleared, back.Cleared);
                CollectionAssert.AreEqual(save.Answers, back.Answers);
                Assert.AreEqual(save.Final, back.Final);
                Assert.AreEqual(save.Path, back.Path);
                Assert.AreEqual(save.EndingCleared, back.EndingCleared);
            }
        }

        [Test]
        public void Json_WritesTheAnswersAndTheResultByName()
        {
            string json = StoryProgressJson.Serialize(new StoryProgress(book.MainCount, L, P, R, P, P, true));
            StringAssert.Contains("\"life\"", json);
            StringAssert.Contains("\"power\"", json);
            StringAssert.Contains("\"revenge\"", json);
            StringAssert.Contains("\"ending\": \"ma\"", json);
            StringAssert.Contains("\"endingCleared\": true", json);
        }

        // The old story's saves counted its 15 stages: they start over.
        [TestCase("{\"version\":1,\"cleared\":0,\"flag\":\"\"}")]
        [TestCase("{\"version\":1,\"cleared\":7,\"flag\":\"\"}")]
        [TestCase("{\"version\":1,\"cleared\":15,\"flag\":\"jeong\"}")]
        [TestCase("{\"version\":1,\"cleared\":15,\"flag\":\"sa\"}")]
        public void Json_AnOldVersionSave_StartsFromTheBeginning(string json)
        {
            StoryProgress progress = StoryProgressJson.Deserialize(json, book, out bool obsolete);
            Assert.IsTrue(obsolete);
            Assert.AreEqual(0, progress.Cleared);
            CollectionAssert.AreEqual(new[] { None, None, None, None }, progress.Answers);
            Assert.AreEqual(None, progress.Final);
            Assert.IsFalse(progress.EndingCleared);
        }

        [TestCase("{\"version\":3,\"cleared\":0,\"answers\":[\"\",\"\",\"\",\"\"],\"ending\":\"\",\"endingCleared\":false}", TestName = "Json_Rejects_AnUnknownVersion")]
        [TestCase("{\"cleared\":0,\"answers\":[\"\",\"\",\"\",\"\"],\"ending\":\"\"}", TestName = "Json_Rejects_NoVersion")]
        [TestCase("{\"version\":2,\"cleared\":23,\"answers\":[\"life\",\"life\",\"life\",\"life\"],\"ending\":\"jeong\"}", TestName = "Json_Rejects_ClearedPastTheMainLine")]
        [TestCase("{\"version\":2,\"cleared\":-1,\"answers\":[\"\",\"\",\"\",\"\"],\"ending\":\"\"}", TestName = "Json_Rejects_NegativeCleared")]
        [TestCase("{\"version\":2,\"cleared\":0,\"answers\":[\"\",\"\",\"\"],\"ending\":\"\"}", TestName = "Json_Rejects_ThreeAnswers")]
        [TestCase("{\"version\":2,\"cleared\":4,\"answers\":[\"mercy\",\"\",\"\",\"\"],\"ending\":\"\"}", TestName = "Json_Rejects_AnUnknownAnswer")]
        [TestCase("{\"version\":2,\"cleared\":4,\"answers\":[\"\",\"\",\"\",\"\"],\"ending\":\"\"}", TestName = "Json_Rejects_AClearedQuestionWithoutAnAnswer")]
        [TestCase("{\"version\":2,\"cleared\":2,\"answers\":[\"life\",\"\",\"\",\"\"],\"ending\":\"\"}", TestName = "Json_Rejects_AnAnswerToAQuestionNotReached")]
        [TestCase("{\"version\":2,\"cleared\":22,\"answers\":[\"life\",\"life\",\"life\",\"life\"],\"ending\":\"\"}", TestName = "Json_Rejects_AllClearedWithoutAFinalChoice")]
        [TestCase("{\"version\":2,\"cleared\":22,\"answers\":[\"life\",\"life\",\"life\",\"life\"],\"ending\":\"sa\"}", TestName = "Json_Rejects_AFinalChoiceThatWasNotOffered")]
        [TestCase("{\"version\":2,\"cleared\":22,\"answers\":[\"life\",\"life\",\"life\",\"life\"],\"ending\":\"neutral\"}", TestName = "Json_Rejects_AnUnknownEnding")]
        [TestCase("{\"version\":2,\"cleared\":5,\"answers\":[\"life\",\"\",\"\",\"\"],\"ending\":\"jeong\"}", TestName = "Json_Rejects_AnEndingBeforeTheFinalChoice")]
        [TestCase("{\"version\":2,\"cleared\":5,\"answers\":[\"life\",\"\",\"\",\"\"],\"ending\":\"\",\"endingCleared\":true}", TestName = "Json_Rejects_AnEndingClearedBeforeTheFinalChoice")]
        [TestCase("not json", TestName = "Json_Rejects_Garbage")]
        [TestCase("", TestName = "Json_Rejects_AnEmptyFile")]
        public void Json_RejectsBadFiles(string json)
        {
            Assert.Throws<StoryProgressException>(() => StoryProgressJson.Deserialize(json, book, out _));
        }
    }
}
