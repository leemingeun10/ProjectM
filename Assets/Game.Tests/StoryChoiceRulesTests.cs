using Game.Client.Story;
using NUnit.Framework;

namespace Game.Tests
{
    // The four questions and what the final choice offers (StoryChoiceRules).
    public class StoryChoiceRulesTests
    {
        private const StoryAnswer None = StoryAnswer.None;
        private const StoryAnswer R = StoryAnswer.Revenge;
        private const StoryAnswer P = StoryAnswer.Power;
        private const StoryAnswer L = StoryAnswer.Life;

        [Test]
        public void Count_IsHowOftenAnAnswerWasGiven()
        {
            var answers = new[] { R, L, R, R };
            Assert.AreEqual(3, StoryChoiceRules.Count(answers, R));
            Assert.AreEqual(0, StoryChoiceRules.Count(answers, P));
            Assert.AreEqual(1, StoryChoiceRules.Count(answers, L));

            var progress = new StoryProgress(22, R, L, R, R);
            Assert.AreEqual(3, progress.Count(R));
            Assert.AreEqual(0, progress.Count(P));
            Assert.AreEqual(1, progress.Count(L));
        }

        // Only the most frequent answer is offered.
        [TestCase(R, R, R, R, new[] { R })]
        [TestCase(P, P, P, L, new[] { P })]
        [TestCase(L, R, L, P, new[] { L })]
        [TestCase(R, P, P, L, new[] { P })]
        [TestCase(L, L, R, L, new[] { L })]
        public void FinalChoice_OffersOnlyTheMostFrequentAnswer(StoryAnswer q1, StoryAnswer q2, StoryAnswer q3, StoryAnswer q4, StoryAnswer[] expected)
            => CollectionAssert.AreEqual(expected, StoryChoiceRules.FinalOptions(new[] { q1, q2, q3, q4 }));

        // Two answers given twice each are offered together, in the order 복수, 힘, 삶.
        [TestCase(R, R, P, P, new[] { R, P })]
        [TestCase(L, R, L, R, new[] { R, L })]
        [TestCase(P, L, L, P, new[] { P, L })]
        public void FinalChoice_OffersTiedAnswersTogether(StoryAnswer q1, StoryAnswer q2, StoryAnswer q3, StoryAnswer q4, StoryAnswer[] expected)
            => CollectionAssert.AreEqual(expected, StoryChoiceRules.FinalOptions(new[] { q1, q2, q3, q4 }));

        [Test]
        public void FinalChoice_WithNoAnswerAtAll_OffersAllThree()
            => CollectionAssert.AreEqual(new[] { R, P, L }, StoryChoiceRules.FinalOptions(new[] { None, None, None, None }));

        [Test]
        public void FinalChoice_IgnoresUnansweredQuestions()
            => CollectionAssert.AreEqual(new[] { L }, StoryChoiceRules.FinalOptions(new[] { L, None, None, None }));

        [TestCase(R, StoryPath.Sa, "사파", "E-1")]
        [TestCase(P, StoryPath.Ma, "마교", "E-2")]
        [TestCase(L, StoryPath.Jeong, "정파", "E-3")]
        public void FinalAnswer_LeadsToItsPathAndEnding(StoryAnswer answer, StoryPath path, string pathName, string endingId)
        {
            Assert.AreEqual(path, StoryChoiceRules.PathOf(answer));
            Assert.AreEqual(answer, StoryChoiceRules.AnswerOf(path));
            Assert.AreEqual(pathName, StoryChoiceRules.PathName(path));

            StoryBook book = StoryDataTests.LoadBook();
            Assert.AreEqual(endingId, book.stages[book.EndingIndex(answer)].id);
        }

        [Test]
        public void Names_AreTheScriptsWords()
        {
            Assert.AreEqual("복수", StoryChoiceRules.Name(R));
            Assert.AreEqual("힘", StoryChoiceRules.Name(P));
            Assert.AreEqual("삶", StoryChoiceRules.Name(L));
            Assert.IsTrue(StoryChoiceRules.TryParseName("삶", out StoryAnswer parsed));
            Assert.AreEqual(L, parsed);
            Assert.IsFalse(StoryChoiceRules.TryParseName("용서", out _));
        }

        [Test]
        public void Keys_RoundTripAndRejectUnknownWords()
        {
            foreach (StoryAnswer answer in new[] { None, R, P, L })
            {
                Assert.IsTrue(StoryChoiceRules.TryParseKey(StoryChoiceRules.Key(answer), out StoryAnswer back));
                Assert.AreEqual(answer, back);
            }
            foreach (StoryPath path in new[] { StoryPath.None, StoryPath.Sa, StoryPath.Ma, StoryPath.Jeong })
            {
                Assert.IsTrue(StoryChoiceRules.TryParsePathKey(StoryChoiceRules.PathKey(path), out StoryPath back));
                Assert.AreEqual(path, back);
            }
            Assert.IsFalse(StoryChoiceRules.TryParseKey("mercy", out _));
            Assert.IsFalse(StoryChoiceRules.TryParsePathKey("neutral", out _));
            Assert.IsTrue(StoryChoiceRules.TryParseKey(null, out StoryAnswer none));
            Assert.AreEqual(None, none);
        }
    }
}
