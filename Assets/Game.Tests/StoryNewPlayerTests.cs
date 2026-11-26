using Game.Client.Lobby;
using Game.Client.Story;
using NUnit.Framework;

namespace Game.Tests
{
    // A player starting from nothing: 서장 is the way in (its 스토리 tab card and 이어하기), 1장
    // opens once 0-0 is cleared, and 이어하기 then leads to 1-1. 서장 and 종장 cards play their
    // stage straight away.
    public class StoryNewPlayerTests
    {
        private const int Prologue = 1;
        private const int Chapter1 = 2;

        private static StoryBook Book() => StoryDataTests.LoadBook();

        private static StoryProgress ClearStage(StoryBook book, StoryProgress progress, int index)
            => StoryProgressRules.RecordFinished(book, progress, new StoryStageResult(index, default, default));

        [Test]
        public void NewSave_OnlyThePrologueIsOpen()
        {
            StoryBook book = Book();
            StoryProgress fresh = default;
            Assert.AreEqual("서장", book.Chapter(Prologue).label);
            Assert.IsTrue(StoryChapterRules.IsOpen(book, fresh, Prologue));
            foreach (StoryChapter chapter in book.chapters)
            {
                if (chapter.ch != Prologue)
                    Assert.IsFalse(StoryChapterRules.IsOpen(book, fresh, chapter.ch), chapter.label);
            }
        }

        [Test]
        public void NewSave_PrologueCardAndContinue_PlayZeroZero()
        {
            StoryBook book = Book();
            StoryProgress fresh = default;
            int stage = StoryChapterRules.StageToPlay(book, fresh, Prologue);
            Assert.AreEqual("0-0", book.stages[stage].id);
            Assert.IsTrue(StoryProgressRules.IsFirstClear(book, fresh, stage), "a first play, not a replay");

            Assert.IsTrue(LobbyText.NextStage(book, fresh, out string number, out string title));
            Assert.AreEqual("서장", number);
            Assert.AreEqual("설야", title);
        }

        [Test]
        public void ClearingThePrologue_OpensChapter1_AndContinueLeadsTo1_1()
        {
            StoryBook book = Book();
            StoryProgress after = ClearStage(book, default, StoryChapterRules.StageToPlay(book, default, Prologue));

            Assert.AreEqual(1, after.Cleared);
            Assert.IsTrue(StoryChapterRules.IsOpen(book, after, Prologue));
            Assert.IsTrue(StoryChapterRules.IsOpen(book, after, Chapter1));
            Assert.IsFalse(StoryChapterRules.IsOpen(book, after, Chapter1 + 1));
            Assert.AreEqual(Chapter1, StoryProgressRules.CurrentChapter(book, after));

            Assert.IsTrue(LobbyText.NextStage(book, after, out string number, out _));
            Assert.AreEqual("1-1", number);
        }

        [Test]
        public void ClearedPrologue_CardReplaysIt_WithoutChangingProgress()
        {
            StoryBook book = Book();
            StoryProgress after = ClearStage(book, default, 0);
            int stage = StoryChapterRules.StageToPlay(book, after, Prologue);
            Assert.AreEqual(0, stage);
            Assert.IsTrue(StoryProgressRules.CanPlay(book, after, stage));
            Assert.IsFalse(StoryProgressRules.IsFirstClear(book, after, stage), "a replay");
            StoryProgress again = ClearStage(book, after, stage);
            Assert.AreEqual(after.Cleared, again.Cleared);
        }

        [Test]
        public void EndingCard_LockedUntilTheMainStoryIsDone_ThenPlaysTheChosenEnding()
        {
            StoryBook book = Book();
            int ending = book.chapters[book.chapters.Length - 1].ch;
            Assert.AreEqual("종장", book.Chapter(ending).label);

            var midway = new StoryProgress(book.IndexOf("2-3"), StoryAnswer.Revenge, StoryAnswer.Revenge);
            Assert.IsFalse(StoryChapterRules.IsOpen(book, midway, ending));
            Assert.AreEqual(-1, StoryChapterRules.StageToPlay(book, midway, ending));

            foreach (StoryAnswer final in new[] { StoryAnswer.Revenge, StoryAnswer.Power, StoryAnswer.Life })
            {
                var done = new StoryProgress(book.MainCount, final, final, final, final, final);
                Assert.IsTrue(StoryChapterRules.IsOpen(book, done, ending), final.ToString());
                int stage = StoryChapterRules.StageToPlay(book, done, ending);
                Assert.AreEqual(book.EndingIndex(final), stage, final.ToString());
                Assert.IsTrue(StoryProgressRules.IsFirstClear(book, done, stage));

                StoryProgress cleared = done.WithEndingCleared(true);
                Assert.AreEqual(stage, StoryChapterRules.StageToPlay(book, cleared, ending), "replayed once cleared");
                Assert.IsFalse(StoryProgressRules.IsFirstClear(book, cleared, stage));
            }
        }

        [Test]
        public void MidStory_ChaptersUpToTheCurrentOneAreOpen()
        {
            StoryBook book = Book();
            var midway = new StoryProgress(book.IndexOf("2-3"), StoryAnswer.Revenge, StoryAnswer.Revenge);
            int current = StoryProgressRules.CurrentChapter(book, midway);
            foreach (StoryChapter chapter in book.chapters)
                Assert.AreEqual(chapter.ch <= current, StoryChapterRules.IsOpen(book, midway, chapter.ch), chapter.label);
        }
    }
}
