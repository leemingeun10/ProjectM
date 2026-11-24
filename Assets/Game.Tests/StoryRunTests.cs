using System;
using System.Collections.Generic;
using Game.Client.Story;
using Game.Sim.Battle;
using Game.Sim.Technique;
using NUnit.Framework;

namespace Game.Tests
{
    // StoryRun: a stage's entries in the script's order, the battle rules (must-win, forced loss,
    // the 2-5 series), the choices and how a cleared stage is shown again.
    public class StoryRunTests
    {
        private const StoryAnswer None = StoryAnswer.None;
        private const StoryAnswer R = StoryAnswer.Revenge;
        private const StoryAnswer P = StoryAnswer.Power;
        private const StoryAnswer L = StoryAnswer.Life;

        private static StoryBook book;

        [OneTimeSetUp]
        public void LoadBook() => book = StoryDataTests.LoadBook();

        private static StoryRun Start(string id, StoryProgress progress = default, bool replay = false)
        {
            int index = book.IndexOf(id);
            return new StoryRun(book.stages[index], index, progress, replay);
        }

        // Taps through lines, blackouts and tutorial cards; returns the texts passed.
        private static List<string> TapThrough(StoryRun run)
        {
            var shown = new List<string>();
            while (!run.IsFinished)
            {
                StoryStepKind kind = run.Current.Kind;
                if (kind != StoryStepKind.Line && kind != StoryStepKind.Blackout && kind != StoryStepKind.Tutorial)
                    break;
                shown.Add(run.Current.Entry.text);
                run.Next();
            }
            return shown;
        }

        // Plays a stage to its end, winning every battle and answering as told; returns the
        // kind of every step met, in order.
        private static List<StoryStepKind> PlayThrough(StoryRun run, StoryAnswer answer = L, StoryAnswer final = None)
        {
            var kinds = new List<StoryStepKind>();
            while (!run.IsFinished)
            {
                StoryStepKind kind = run.Current.Kind;
                kinds.Add(kind);
                switch (kind)
                {
                    case StoryStepKind.Battle: run.ReportBattle(BattleOutcome.WinA); break;
                    case StoryStepKind.Choice: run.Choose(answer); break;
                    case StoryStepKind.FinalChoice: run.ChooseFinal(final != None ? final : run.FinalOptions[0]); break;
                    default: run.Next(); break;
                }
            }
            return kinds;
        }

        // ---- Order ----

        [Test]
        public void EveryStage_ShowsItsEntriesInTheScriptsOrder()
        {
            foreach (StoryStage stage in book.stages)
            {
                if (stage.question != 0)
                    continue; // answer lines are checked on their own below
                StoryRun run = Start(stage.id);
                var seen = new List<StoryEntry>();
                while (!run.IsFinished)
                {
                    seen.Add(run.Current.Entry);
                    if (run.Current.Kind == StoryStepKind.Battle)
                    {
                        for (int round = 0; round < stage.BattleCount; round++)
                            run.ReportBattle(BattleOutcome.WinA);
                    }
                    else
                        run.Next();
                }
                CollectionAssert.AreEqual(stage.steps, seen, stage.id);
            }
        }

        [Test]
        public void OneOne_HasItsTutorialCardBattleAndBlackoutWhereTheScriptPutsThem()
        {
            // 1-1: thirteen lines, the tutorial card, two lines, the battle, six lines, the
            // blackout, three lines.
            var expected = new List<StoryStepKind>();
            void Add(StoryStepKind kind, int count) { for (int i = 0; i < count; i++) expected.Add(kind); }
            Add(StoryStepKind.Line, 13);
            Add(StoryStepKind.Tutorial, 1);
            Add(StoryStepKind.Line, 2);
            Add(StoryStepKind.Battle, 1);
            Add(StoryStepKind.Line, 6);
            Add(StoryStepKind.Blackout, 1);
            Add(StoryStepKind.Line, 3);
            CollectionAssert.AreEqual(expected, PlayThrough(Start("1-1")));
        }

        [Test]
        public void StoryStage_HasNoBattle()
        {
            StoryRun run = Start("1-2");
            CollectionAssert.DoesNotContain(PlayThrough(run), StoryStepKind.Battle);
            Assert.IsTrue(run.IsFinished);
        }

        [Test]
        public void ABlackout_ComesBeforeTheLinesThatFollowItInTheScript()
        {
            // 0-0 ends: "아홉." [암전] "열은 세지 못했다." ...
            StoryRun run = Start("0-0");
            string previous = null;
            while (run.Current.Kind != StoryStepKind.Blackout)
            {
                previous = run.Current.Entry.text;
                run.Next();
            }
            Assert.AreEqual("아홉.", previous);
            Assert.AreEqual("암전", run.Current.Entry.text);
            run.Next();
            Assert.AreEqual("열은 세지 못했다.", run.Current.Entry.text);
        }

        // ---- Battles ----

        [Test]
        public void Win_MovesOnToTheLinesAfterTheBattle()
        {
            StoryRun run = Start("1-4");
            TapThrough(run);
            Assert.AreEqual(StoryStepKind.Battle, run.Current.Kind);
            Assert.AreEqual("흑사방 졸개", run.CurrentBattle.enemy);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreEqual(StoryStepKind.Line, run.Current.Kind);
            Assert.AreEqual("둘이 엎어지고 나서야 꼬리는 제 발을 내려다보았다.", run.Current.Entry.text);
            TapThrough(run);
            Assert.IsTrue(run.IsFinished);
        }

        [TestCase(BattleOutcome.WinB)]
        [TestCase(BattleOutcome.Draw)]
        public void LosingAStageThatMustBeWon_ShowsDefeatAndRetryReturnsToTheBattle(BattleOutcome outcome)
        {
            StoryRun run = Start("1-6");
            TapThrough(run);
            run.ReportBattle(outcome);
            Assert.AreEqual(StoryStepKind.Lost, run.Current.Kind);
            Assert.IsFalse(run.IsFinished);

            run.Retry();
            Assert.AreEqual(StoryStepKind.Battle, run.Current.Kind);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreEqual(StoryStepKind.Line, run.Current.Kind);
            TapThrough(run);
            Assert.IsTrue(run.IsFinished);
        }

        // 1-7 (쓰러진다) and 2-2 (진 것으로 처리) clear whatever happens in the fight.
        [TestCase("1-7", BattleOutcome.WinA)]
        [TestCase("1-7", BattleOutcome.WinB)]
        [TestCase("1-7", BattleOutcome.Draw)]
        [TestCase("2-2", BattleOutcome.WinA)]
        [TestCase("2-2", BattleOutcome.WinB)]
        [TestCase("2-2", BattleOutcome.Draw)]
        public void ForcedLoss_MovesOnWhateverTheOutcome(string id, BattleOutcome outcome)
        {
            StoryRun run = Start(id);
            Assert.AreEqual(StoryStageKind.Loss, run.Stage.Kind);
            TapThrough(run);
            Assert.AreEqual(StoryStepKind.Battle, run.Current.Kind);
            run.ReportBattle(outcome);
            Assert.AreEqual(StoryStepKind.Line, run.Current.Kind);
            TapThrough(run);
            Assert.IsTrue(run.IsFinished);
        }

        [Test]
        public void ForcedLosses_ShowTheirOwnOutcomeWord()
        {
            Assert.AreEqual("기절", StoryDataTests.Stage(book, "1-7").outcomeLabel);
            Assert.AreEqual("패배", StoryDataTests.Stage(book, "2-2").outcomeLabel);
        }

        // ---- The 2-5 series ----

        [Test]
        public void Series_IsThreeBattlesInARow_AndClearsOnlyAfterTheThirdWin()
        {
            StoryRun run = Start("2-5");
            Assert.AreEqual(3, run.BattleCount);
            TapThrough(run);

            string[] names = { "십이호", "구호", "사호" };
            for (int round = 0; round < 3; round++)
            {
                Assert.AreEqual(StoryStepKind.Battle, run.Current.Kind, $"round {round + 1}");
                Assert.AreEqual(round, run.BattleRound);
                Assert.AreEqual(names[round], run.CurrentBattle.enemy);
                Assert.IsFalse(run.IsFinished);
                run.ReportBattle(BattleOutcome.WinA);
            }

            // Only now do the lines after the series come.
            Assert.AreEqual(StoryStepKind.Line, run.Current.Kind);
            Assert.AreEqual("마지막 대련이 끝난 밤, 다들 돌아간 연무장에 칠호가 남아 있었다.", run.Current.Entry.text);
            TapThrough(run);
            Assert.IsTrue(run.IsFinished);
        }

        [TestCase(0, BattleOutcome.WinB)]
        [TestCase(1, BattleOutcome.WinB)]
        [TestCase(2, BattleOutcome.WinB)]
        [TestCase(1, BattleOutcome.Draw)]
        public void Series_LosingAnyRound_FailsTheStage_AndRetryStartsFromTheFirstRound(int losingRound, BattleOutcome outcome)
        {
            StoryRun run = Start("2-5");
            TapThrough(run);
            for (int round = 0; round < losingRound; round++)
                run.ReportBattle(BattleOutcome.WinA);
            Assert.AreEqual(losingRound, run.BattleRound);

            run.ReportBattle(outcome);
            Assert.AreEqual(StoryStepKind.Lost, run.Current.Kind);
            Assert.IsFalse(run.IsFinished);

            run.Retry();
            Assert.AreEqual(StoryStepKind.Battle, run.Current.Kind);
            Assert.AreEqual(0, run.BattleRound, "a new attempt starts from the first round");
            Assert.AreEqual("십이호", run.CurrentBattle.enemy);

            // Earlier wins do not carry over: all three have to be won again.
            run.ReportBattle(BattleOutcome.WinA);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreEqual(StoryStepKind.Battle, run.Current.Kind);
            Assert.AreEqual(2, run.BattleRound);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreEqual(StoryStepKind.Line, run.Current.Kind);
        }

        [Test]
        public void Series_IsFoughtWithTheTechniqueOfItsFirstRound()
        {
            var first = new List<TechniqueStep>();
            var other = new List<TechniqueStep>();
            StoryRun run = Start("2-5");
            TapThrough(run);
            Assert.IsNull(run.SeriesTechnique, "the first round picks");

            run.HoldTechnique(first);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreSame(first, run.SeriesTechnique, "round 2 does not pick again");
            run.HoldTechnique(other);
            Assert.AreSame(first, run.SeriesTechnique, "a later round does not replace it");
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreSame(first, run.SeriesTechnique, "round 3 does not pick again");
            run.HoldTechnique(first);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreEqual(StoryStepKind.Line, run.Current.Kind);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void Series_ANewAttemptPicksItsTechniqueAgain(int losingRound)
        {
            var first = new List<TechniqueStep>();
            var second = new List<TechniqueStep>();
            StoryRun run = Start("2-5");
            TapThrough(run);
            run.HoldTechnique(first);
            for (int round = 0; round < losingRound; round++)
                run.ReportBattle(BattleOutcome.WinA);
            run.ReportBattle(BattleOutcome.WinB);
            Assert.AreSame(first, run.SeriesTechnique, "kept until the player retries");

            run.Retry();
            Assert.IsNull(run.SeriesTechnique, "the new attempt picks again");
            run.HoldTechnique(second);
            run.ReportBattle(BattleOutcome.WinA);
            Assert.AreSame(second, run.SeriesTechnique);
        }

        [Test]
        public void ASingleBattle_HoldsNoTechnique_SoEveryAttemptPicks()
        {
            StoryRun run = Start("1-6");
            TapThrough(run);
            run.HoldTechnique(new List<TechniqueStep>());
            Assert.IsNull(run.SeriesTechnique);
            run.ReportBattle(BattleOutcome.WinB);
            run.Retry();
            Assert.IsNull(run.SeriesTechnique);
        }

        [Test]
        public void HoldTechnique_OnlyAtABattle_AndNeedsATechnique()
        {
            StoryRun run = Start("2-5");
            Assert.Throws<InvalidOperationException>(() => run.HoldTechnique(new List<TechniqueStep>()));
            TapThrough(run);
            Assert.Throws<ArgumentNullException>(() => run.HoldTechnique(null));
        }

        [Test]
        public void Series_EachRoundHasItsOwnOpponentPower()
        {
            StoryStage stage = StoryDataTests.Stage(book, "2-5");
            for (int round = 0; round < 3; round++)
            {
                Assert.Greater(stage.battles[round].enemyPowerPermille, 0, $"round {round + 1}");
                Assert.AreEqual(CombatPowerRules.StatsForPower(stage.battles[round].enemyPowerPermille).InternalPower,
                    stage.EnemyStats(round).InternalPower, $"round {round + 1}");
            }
        }

        // ---- The four questions ----

        private static readonly Dictionary<string, Dictionary<StoryAnswer, string[]>> AnswerLines = new Dictionary<string, Dictionary<StoryAnswer, string[]>>
        {
            { "1-3", new Dictionary<StoryAnswer, string[]>
                {
                    { R, new[] { "갚을 게 있어. 누군지는 몰라. 매화 냄새가 났어.", "노팔의 손가락이 멎었다.", "……그래. 그럴 것 같더라." } },
                    { P, new[] { "세지고 싶어. 다시는 안 차이게.", "하긴, 맞고 다니면 그 생각부터 나지. 근데 그게 해도 해도 모자라다더라." } },
                    { L, new[] { "살고 싶어. 그냥. 안 굶고.", "야, 그게 제일 어려운 거다. 나는 사십 년째 하는데도 이 꼴이야." } },
                } },
            { "2-1", new Dictionary<StoryAnswer, string[]>
                {
                    { R, new[] { "그 사람.", "잘됐네요. 나도 그 사람한테 볼일이 있거든요. 칼은 내가 줄게요." } },
                    { P, new[] { "세지는 거.", "아버지 검이 딱 한 획이었어요. 그 반쪽이 지금 네 이마에 있고요. 나머지 반쪽은 내가 같이 찾아 줄게요." } },
                    { L, new[] { "아저씨랑 여기서 나가는 거.", "그건 공짜로는 안 돼요. 일 하나만 해 줘요. 그러면 둘 다 내보내 줄게요." } },
                } },
            { "2-7", new Dictionary<StoryAnswer, string[]>
                {
                    { R, new[] { "시키지 않아도 가.", "그럴 줄 알았어요." } },
                    { P, new[] { "그 사람한테 나머지 반이 있어?", "가 보면 알아요." } },
                    { L, new[] { "베면 정말 놔줘?", "한 말은 지켜요. 양양에서도 약값 안 받는다고 하고 안 받았잖아요." } },
                } },
            { "3-7", new Dictionary<StoryAnswer, string[]>
                {
                    { R, new[] { "당신 목.", "그럴 만하오. 다만 그냥은 못 주겠소. 그 친구 아들이 얼마나 컸는지는 보고 싶으니." } },
                    { P, new[] { "아버지의 검. 나머지 반쪽.", "……그 검을 탐내던 자가 하나 있었소. 지금 그자와 똑같은 소리를 하는구려." } },
                    { L, new[] { "모르겠어. 내려가서 밥 먹는 거. 저 애랑.", "……네 아비도 꼭 그런 소리를 했소." } },
                } },
        };

        // The line the script goes on with after each question's answers, whatever was answered.
        private static readonly Dictionary<string, string> LineAfterAnswers = new Dictionary<string, string>
        {
            { "1-3", "아무튼 잘 생각해 둬라. 살다 보면 누가 또 묻는다, 그거." },
            { "2-1", "오늘부터는 십삼호라고 부를게요." },
            { "2-7", "묵야는 꼬리에게 봉서 하나를 주었다. 그리고 꼬리가 돌아선 사이, 칠호의 손에도 하나를 쥐여 주었다." },
            { "3-7", "뽑으시오." },
        };

        // Moves a run to its question, winning any battle on the way.
        private static void GoToChoice(StoryRun run)
        {
            while (run.Current.Kind != StoryStepKind.Choice)
            {
                if (run.Current.Kind == StoryStepKind.Battle)
                    run.ReportBattle(BattleOutcome.WinA);
                else
                    run.Next();
            }
        }

        [Test]
        public void AfterAQuestion_OnlyTheLinesOfTheGivenAnswerFollow(
            [Values("1-3", "2-1", "2-7", "3-7")] string id,
            [Values(R, P, L)] StoryAnswer answer)
        {
            StoryRun run = Start(id);
            GoToChoice(run);
            Assert.AreEqual(None, run.Answer);
            run.Choose(answer);
            Assert.AreEqual(answer, run.Answer);

            var shown = new List<string>();
            while (run.Current.Entry.text != LineAfterAnswers[id])
            {
                Assert.AreEqual(answer, run.Current.Entry.Branch, "a line of another answer was shown");
                shown.Add(run.Current.Entry.text);
                run.Next();
            }
            CollectionAssert.AreEqual(AnswerLines[id][answer], shown);
            Assert.AreEqual(None, run.Current.Entry.Branch);

            // And none of the other answers' lines turn up later in the stage.
            while (!run.IsFinished)
            {
                StoryEntry entry = run.Current.Entry;
                Assert.IsTrue(entry.Branch == None || entry.Branch == answer, entry.text);
                if (run.Current.Kind == StoryStepKind.Battle)
                    run.ReportBattle(BattleOutcome.WinA);
                else if (run.Current.Kind == StoryStepKind.FinalChoice)
                    run.ChooseFinal(run.FinalOptions[0]);
                else
                    run.Next();
            }
        }

        [Test]
        public void TheQuestion_ComesWhereTheScriptPutsIt()
        {
            // 1-3: 노팔 names the three kinds, then the choice.
            StoryRun run = Start("1-3");
            string previous = null;
            while (run.Current.Kind != StoryStepKind.Choice)
            {
                previous = run.Current.Entry.text;
                run.Next();
            }
            Assert.AreEqual("갚을 게 있는 놈. 세지고 싶은 놈. 그냥 살고 싶은 놈.", previous);
            Assert.AreEqual("선택 Q1: 복수 / 힘 / 삶", run.Current.Entry.text);
        }

        [Test]
        public void Choice_MustPickAnAnswer()
        {
            StoryRun run = Start("1-3");
            GoToChoice(run);
            Assert.Throws<ArgumentException>(() => run.Choose(None));
        }

        [Test]
        public void Result_CarriesTheAnswerOfTheStage()
        {
            StoryRun run = Start("2-1", new StoryProgress(book.IndexOf("2-1"), R));
            PlayThrough(run, P);
            Assert.AreEqual(book.IndexOf("2-1"), run.Result.StageIndex);
            Assert.AreEqual(P, run.Result.Answer);
            Assert.AreEqual(None, run.Result.Final);

            // A stage without a question reports none.
            StoryRun plain = Start("1-2");
            PlayThrough(plain);
            Assert.AreEqual(None, plain.Result.Answer);
        }

        // ---- The final choice ----

        private static StoryRun AtFinalChoice(StoryAnswer q1, StoryAnswer q2, StoryAnswer q3, StoryAnswer q4)
        {
            StoryRun run = Start("3-7", new StoryProgress(book.IndexOf("3-7"), q1, q2, q3));
            GoToChoice(run);
            run.Choose(q4);
            while (run.Current.Kind != StoryStepKind.FinalChoice)
            {
                if (run.Current.Kind == StoryStepKind.Battle)
                    run.ReportBattle(BattleOutcome.WinA);
                else
                    run.Next();
            }
            return run;
        }

        [TestCase(R, R, R, R, new[] { R })]
        [TestCase(L, P, L, L, new[] { L })]
        [TestCase(R, P, L, P, new[] { P })]
        [TestCase(P, P, P, R, new[] { P })]
        public void FinalChoice_ShowsOnlyTheMostFrequentAnswer(StoryAnswer q1, StoryAnswer q2, StoryAnswer q3, StoryAnswer q4, StoryAnswer[] expected)
            => CollectionAssert.AreEqual(expected, AtFinalChoice(q1, q2, q3, q4).FinalOptions);

        [TestCase(R, R, L, L, new[] { R, L })]
        [TestCase(P, R, R, P, new[] { R, P })]
        [TestCase(L, P, L, P, new[] { P, L })]
        public void FinalChoice_ShowsTiedAnswersTogether(StoryAnswer q1, StoryAnswer q2, StoryAnswer q3, StoryAnswer q4, StoryAnswer[] expected)
            => CollectionAssert.AreEqual(expected, AtFinalChoice(q1, q2, q3, q4).FinalOptions);

        [Test]
        public void FinalChoice_CountsTheAnswerJustGivenToQ4()
        {
            // 복수 once, 삶 twice before 3-7: answering 복수 at Q4 makes it a tie.
            CollectionAssert.AreEqual(new[] { L }, AtFinalChoice(R, L, L, L).FinalOptions);
            CollectionAssert.AreEqual(new[] { R, L }, AtFinalChoice(R, L, L, R).FinalOptions);
        }

        [Test]
        public void FinalChoice_ComesAfterTheCountOfTwo_AndEndsTheStage()
        {
            StoryRun run = Start("3-7", new StoryProgress(book.IndexOf("3-7"), L, L, L));
            string previous = null;
            while (run.Current.Kind != StoryStepKind.FinalChoice)
            {
                if (run.Current.Kind == StoryStepKind.Battle)
                    run.ReportBattle(BattleOutcome.WinA);
                else if (run.Current.Kind == StoryStepKind.Choice)
                    run.Choose(L);
                else
                {
                    previous = run.Current.Entry.text;
                    run.Next();
                }
            }
            Assert.AreEqual("둘.", previous);
            run.ChooseFinal(L);
            Assert.IsTrue(run.IsFinished, "the ending is its own stage");
            Assert.AreEqual(L, run.Result.Answer);
            Assert.AreEqual(L, run.Result.Final);
        }

        [Test]
        public void FinalChoice_RefusesAnAnswerThatIsNotOffered()
        {
            StoryRun run = AtFinalChoice(R, R, R, L);
            CollectionAssert.AreEqual(new[] { R }, run.FinalOptions);
            Assert.Throws<ArgumentException>(() => run.ChooseFinal(L));
            Assert.Throws<ArgumentException>(() => run.ChooseFinal(None));
            run.ChooseFinal(R);
            Assert.AreEqual(R, run.Final);
        }

        [TestCase(R, "E-1")]
        [TestCase(P, "E-2")]
        [TestCase(L, "E-3")]
        public void TheFinalChoice_LeadsToItsEnding(StoryAnswer answer, string endingId)
        {
            StoryRun run = AtFinalChoice(answer, answer, answer, answer);
            run.ChooseFinal(answer);
            StoryProgress progress = StoryProgressRules.RecordFinished(book,
                new StoryProgress(book.IndexOf("3-7"), answer, answer, answer), run.Result);
            int ending = StoryProgressRules.EndingToPlay(book, progress);
            Assert.AreEqual(endingId, book.stages[ending].id);

            // The ending plays through and closes the story.
            var endingRun = new StoryRun(book.stages[ending], ending, progress, false);
            PlayThrough(endingRun);
            Assert.IsTrue(StoryProgressRules.RecordFinished(book, progress, endingRun.Result).EndingCleared);
        }

        // ---- Seeing a cleared stage again ----

        [Test]
        public void Replay_DoesNotAskAgain_AndShowsTheLinesOfTheFirstAnswer(
            [Values("1-3", "2-1", "2-7")] string id,
            [Values(R, P, L)] StoryAnswer saved)
        {
            var progress = new StoryProgress(book.IndexOf("3-1"),
                id == "1-3" ? saved : R, id == "2-1" ? saved : R, id == "2-7" ? saved : R);
            StoryRun run = Start(id, progress, replay: true);
            Assert.AreEqual(saved, run.Answer);

            var texts = new List<string>();
            while (!run.IsFinished)
            {
                Assert.AreNotEqual(StoryStepKind.Choice, run.Current.Kind, "a cleared stage does not ask again");
                texts.Add(run.Current.Entry.text);
                if (run.Current.Kind == StoryStepKind.Battle)
                    run.ReportBattle(BattleOutcome.WinA);
                else
                    run.Next();
            }
            foreach (KeyValuePair<StoryAnswer, string[]> lines in AnswerLines[id])
            {
                foreach (string line in lines.Value)
                    Assert.AreEqual(lines.Key == saved, texts.Contains(line), line);
            }
            CollectionAssert.Contains(texts, LineAfterAnswers[id]);
        }

        [Test]
        public void Replay_OfTheFinalStage_AsksNeitherQuestionNorFinalChoice()
        {
            var progress = new StoryProgress(book.MainCount, R, P, P, L, P, true);
            StoryRun run = Start("3-7", progress, replay: true);
            List<StoryStepKind> kinds = PlayThrough(run);
            CollectionAssert.DoesNotContain(kinds, StoryStepKind.Choice);
            CollectionAssert.DoesNotContain(kinds, StoryStepKind.FinalChoice);
            Assert.AreEqual(L, run.Answer);
            Assert.AreEqual(P, run.Final);
        }

        [Test]
        public void Replay_CannotChangeTheSavedAnswers()
        {
            var progress = new StoryProgress(book.MainCount, R, P, P, L, P, true);
            foreach (string id in new[] { "1-3", "2-1", "2-7", "3-7", "E-2" })
            {
                StoryRun run = Start(id, progress, replay: true);
                PlayThrough(run);
                StoryProgress after = StoryProgressRules.RecordFinished(book, progress, run.Result);
                CollectionAssert.AreEqual(progress.Answers, after.Answers, id);
                Assert.AreEqual(progress.Final, after.Final, id);
                Assert.AreEqual(progress.Cleared, after.Cleared, id);
                Assert.AreEqual(progress.EndingCleared, after.EndingCleared, id);
            }
        }

        [Test]
        public void AFirstAttempt_AsksEvenIfAnEarlierAttemptWasLeftHalfway()
        {
            // Leaving a stage early records nothing, so the next attempt starts unanswered.
            StoryRun first = Start("1-3");
            GoToChoice(first);
            first.Choose(R);

            StoryRun second = Start("1-3");
            GoToChoice(second);
            Assert.AreEqual(None, second.Answer);
            second.Choose(L);
            Assert.AreEqual(L, second.Result.Answer);
        }

        // ---- Misuse ----

        [Test]
        public void WrongStepCalls_Throw()
        {
            StoryRun run = Start("1-4");
            Assert.Throws<InvalidOperationException>(() => run.ReportBattle(BattleOutcome.WinA));
            Assert.Throws<InvalidOperationException>(() => run.Retry());
            Assert.Throws<InvalidOperationException>(() => run.Choose(L));
            Assert.Throws<InvalidOperationException>(() => run.ChooseFinal(L));
            TapThrough(run);
            Assert.Throws<InvalidOperationException>(() => run.Next());

            PlayThrough(run);
            Assert.Throws<InvalidOperationException>(() => run.Next());
            Assert.Throws<InvalidOperationException>(() => { StoryStep unused = run.Current; });
        }
    }
}
