using System;
using System.Collections.Generic;

namespace Game.Client.Story
{
    public enum StoryStageState
    {
        Cleared,
        // The next stage to play.
        Current,
        Locked,
    }

    // Story progress, kept apart from the 수련 save (progress.json). default = fresh save.
    //   Cleared        how many stages of the main line (0-0 ... 3-7), counted from the first,
    //                  have been finished
    //   Answer(0..3)   what was answered to Q1..Q4 the first time each was asked
    //   Final          what the final choice picked; it names the ending and the path
    //   EndingCleared  the ending that Final leads to has been finished
    public readonly struct StoryProgress
    {
        public readonly int Cleared;
        public readonly StoryAnswer Q1;
        public readonly StoryAnswer Q2;
        public readonly StoryAnswer Q3;
        public readonly StoryAnswer Q4;
        public readonly StoryAnswer Final;
        public readonly bool EndingCleared;

        public StoryProgress(int cleared, StoryAnswer q1 = StoryAnswer.None, StoryAnswer q2 = StoryAnswer.None,
            StoryAnswer q3 = StoryAnswer.None, StoryAnswer q4 = StoryAnswer.None,
            StoryAnswer final = StoryAnswer.None, bool endingCleared = false)
        {
            Cleared = cleared;
            Q1 = q1;
            Q2 = q2;
            Q3 = q3;
            Q4 = q4;
            Final = final;
            EndingCleared = endingCleared;
        }

        // questionIndex: 0 = Q1 ... 3 = Q4.
        public StoryAnswer Answer(int questionIndex)
        {
            switch (questionIndex)
            {
                case 0: return Q1;
                case 1: return Q2;
                case 2: return Q3;
                case 3: return Q4;
                default: throw new ArgumentOutOfRangeException(nameof(questionIndex), questionIndex, "Questions are 0..3.");
            }
        }

        public StoryAnswer[] Answers => new[] { Q1, Q2, Q3, Q4 };

        // How often an answer was given to the four questions (0..4).
        public int Count(StoryAnswer answer) => StoryChoiceRules.Count(Answers, answer);

        // 사파 / 마교 / 정파, once the final choice is made.
        public StoryPath Path => StoryChoiceRules.PathOf(Final);

        public StoryProgress WithCleared(int cleared) => new StoryProgress(cleared, Q1, Q2, Q3, Q4, Final, EndingCleared);

        public StoryProgress WithAnswer(int questionIndex, StoryAnswer answer)
        {
            StoryAnswer[] a = Answers;
            if (questionIndex < 0 || questionIndex >= a.Length)
                throw new ArgumentOutOfRangeException(nameof(questionIndex), questionIndex, "Questions are 0..3.");
            a[questionIndex] = answer;
            return new StoryProgress(Cleared, a[0], a[1], a[2], a[3], Final, EndingCleared);
        }

        public StoryProgress WithFinal(StoryAnswer final) => new StoryProgress(Cleared, Q1, Q2, Q3, Q4, final, EndingCleared);

        public StoryProgress WithEndingCleared(bool cleared) => new StoryProgress(Cleared, Q1, Q2, Q3, Q4, Final, cleared);
    }

    // What finishing one play-through of a stage (StoryRun) leaves to record.
    public readonly struct StoryStageResult
    {
        // 0-based position in StoryBook.stages.
        public readonly int StageIndex;
        // The answer given to the stage's question; None if it asks none.
        public readonly StoryAnswer Answer;
        // The final choice; None unless the stage holds it.
        public readonly StoryAnswer Final;

        public StoryStageResult(int stageIndex, StoryAnswer answer = StoryAnswer.None, StoryAnswer final = StoryAnswer.None)
        {
            StageIndex = stageIndex;
            Answer = answer;
            Final = final;
        }
    }

    // Which stages can be played and what finishing one records. No Unity types.
    // Stage indices are 0-based positions in StoryBook.stages: the main line first, in order,
    // then the three endings, of which only the one the final choice picked is ever open.
    public static class StoryProgressRules
    {
        public static StoryStageState StateOf(StoryBook book, StoryProgress progress, int stageIndex)
        {
            StoryStage stage = book.stages[stageIndex];
            if (stage.IsEnding)
            {
                if (progress.Cleared < book.MainCount || progress.Final != stage.EndingAnswer)
                    return StoryStageState.Locked;
                return progress.EndingCleared ? StoryStageState.Cleared : StoryStageState.Current;
            }

            return stageIndex < progress.Cleared ? StoryStageState.Cleared
                : stageIndex == progress.Cleared ? StoryStageState.Current
                : StoryStageState.Locked;
        }

        // Cleared stages can be replayed; the current one can be played; the rest are locked.
        public static bool CanPlay(StoryBook book, StoryProgress progress, int stageIndex)
            => stageIndex >= 0 && stageIndex < book.StageCount && StateOf(book, progress, stageIndex) != StoryStageState.Locked;

        public static bool IsFirstClear(StoryBook book, StoryProgress progress, int stageIndex)
            => stageIndex >= 0 && stageIndex < book.StageCount && StateOf(book, progress, stageIndex) == StoryStageState.Current;

        // Finishing the current stage moves progress on and keeps the answers given in it.
        // Replaying a cleared stage changes nothing, whatever the run reports: the answers given
        // the first time stand. Finishing a stage that could not have been played is a caller bug.
        public static StoryProgress RecordFinished(StoryBook book, StoryProgress progress, StoryStageResult result)
        {
            int stageIndex = result.StageIndex;
            if (!CanPlay(book, progress, stageIndex))
                throw new InvalidOperationException($"Story stage {stageIndex} cannot be finished (cleared: {progress.Cleared} of {book.MainCount}).");
            if (!IsFirstClear(book, progress, stageIndex))
                return progress;

            StoryStage stage = book.stages[stageIndex];
            if (stage.IsEnding)
                return progress.WithEndingCleared(true);

            if (stage.question != 0)
            {
                if (result.Answer == StoryAnswer.None)
                    throw new InvalidOperationException($"Stage {stage.id} asks a question, but no answer was given.");
                progress = progress.WithAnswer(stage.QuestionIndex, result.Answer);
            }
            if (stage.HasFinalChoice)
            {
                if (!StoryChoiceRules.FinalOptions(progress.Answers).Contains(result.Final))
                    throw new InvalidOperationException($"Stage {stage.id}: \"{result.Final}\" is not among the final choice's options.");
                progress = progress.WithFinal(result.Final);
            }
            return progress.WithCleared(progress.Cleared + 1);
        }

        // The ending to play right after its first clear of the final-choice stage; -1 otherwise.
        public static int EndingToPlay(StoryBook book, StoryProgress progress)
        {
            if (progress.Cleared < book.MainCount || progress.EndingCleared)
                return -1;
            return book.EndingIndex(progress.Final);
        }

        // Stages finished out of the 23 of one play-through (the main line and one ending).
        public static int ClearedTotal(StoryProgress progress) => progress.Cleared + (progress.EndingCleared ? 1 : 0);

        // The chapter to open the map on: the next stage's (the ending's once it is open).
        public static int CurrentChapter(StoryBook book, StoryProgress progress)
        {
            if (progress.Cleared >= book.MainCount)
            {
                int ending = book.EndingIndex(progress.Final);
                return book.stages[ending >= 0 ? ending : book.MainCount - 1].ch;
            }
            return book.stages[Math.Max(progress.Cleared, 0)].ch;
        }

        // A save is usable only if it could have been reached by playing: every question of a
        // cleared stage answered, none of a later one, and a final choice that was on offer.
        public static bool IsConsistent(StoryBook book, StoryProgress progress, out string problem)
        {
            int main = book.MainCount;
            if (progress.Cleared < 0 || progress.Cleared > main)
            {
                problem = $"cleared out of range: {progress.Cleared} (expected 0..{main}).";
                return false;
            }

            bool finalMade = false;
            for (int i = 0; i < main; i++)
            {
                StoryStage stage = book.stages[i];
                bool cleared = i < progress.Cleared;
                if (stage.question != 0 && (progress.Answer(stage.QuestionIndex) != StoryAnswer.None) != cleared)
                {
                    problem = $"the answer to Q{stage.question} does not match the cleared count {progress.Cleared}.";
                    return false;
                }
                if (stage.HasFinalChoice && cleared)
                    finalMade = true;
            }

            if ((progress.Final != StoryAnswer.None) != finalMade)
            {
                problem = "the final choice does not match the cleared count.";
                return false;
            }
            if (finalMade && !StoryChoiceRules.FinalOptions(progress.Answers).Contains(progress.Final))
            {
                problem = "the final choice was not among its options.";
                return false;
            }
            if (progress.EndingCleared && !finalMade)
            {
                problem = "an ending is cleared without the final choice.";
                return false;
            }

            problem = null;
            return true;
        }
    }
}
