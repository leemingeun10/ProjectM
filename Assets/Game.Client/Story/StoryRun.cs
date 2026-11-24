using System;
using System.Collections.Generic;
using Game.Sim.Battle;
using Game.Sim.Technique;

namespace Game.Client.Story
{
    public enum StoryStepKind
    {
        // Narration or a spoken line, with its illustration.
        Line,
        Blackout,
        // A notice card standing in for a tutorial.
        Tutorial,
        // One battle of the stage's (the only one, or a round of the 2-5 series).
        Battle,
        // Shown after losing a stage that must be won: start over or leave.
        Lost,
        // One of the four questions.
        Choice,
        FinalChoice,
    }

    public readonly struct StoryStep
    {
        public readonly StoryStepKind Kind;
        // The script entry being shown (for Lost: the battle's).
        public readonly StoryEntry Entry;

        public StoryStep(StoryStepKind kind, StoryEntry entry)
        {
            Kind = kind;
            Entry = entry;
        }
    }

    // One play-through of a stage, without any UI or Unity type: the stage's entries in the
    // script's order. After a question, only the lines of the given answer are shown. The UI
    // shows Current and calls the method matching it.
    //
    // A cleared stage is replayed with the answers given the first time: its question and the
    // final choice are skipped, and the lines of the saved answer follow.
    public class StoryRun
    {
        private readonly StoryAnswer[] answers;
        private int position;
        private bool lost;

        public StoryStage Stage { get; }
        // 0-based position in StoryBook.stages.
        public int StageIndex { get; }
        // The stage was already cleared when this run began.
        public bool IsReplay { get; }
        // The answer to the stage's question: the saved one on a replay, else the one picked in
        // this run (None until then, or if the stage asks nothing).
        public StoryAnswer Answer { get; private set; }
        public StoryAnswer Final { get; private set; }
        // 0-based battle of the stage being fought (the round of a series).
        public int BattleRound { get; private set; }
        // A series (2-5) is fought with one technique: the one its first round was started with,
        // kept until the series ends or is lost. Null when the coming battle picks its own (a
        // single battle, a series' first round, a new attempt after a loss).
        public IReadOnlyList<TechniqueStep> SeriesTechnique { get; private set; }

        public StoryRun(StoryStage stage, int stageIndex, StoryProgress progress, bool isReplay)
        {
            Stage = stage ?? throw new ArgumentNullException(nameof(stage));
            StageIndex = stageIndex;
            IsReplay = isReplay;
            answers = progress.Answers;
            if (isReplay)
            {
                if (stage.question != 0)
                    Answer = progress.Answer(stage.QuestionIndex);
                if (stage.HasFinalChoice)
                    Final = progress.Final;
            }
            else if (stage.question != 0)
            {
                // Not answered yet as far as this run goes, whatever an unfinished earlier
                // attempt left behind.
                answers[stage.QuestionIndex] = StoryAnswer.None;
            }
            SkipHidden();
        }

        public bool IsFinished => position >= Stage.steps.Length;

        public StoryStep Current
        {
            get
            {
                if (IsFinished)
                    throw new InvalidOperationException("The stage is finished.");
                StoryEntry entry = Stage.steps[position];
                return new StoryStep(lost ? StoryStepKind.Lost : KindOf(entry), entry);
            }
        }

        // What finishing this run records (StoryProgressRules.RecordFinished).
        public StoryStageResult Result => new StoryStageResult(StageIndex, Answer, Final);

        public int BattleCount => Stage.BattleCount;

        public StoryBattle CurrentBattle => Stage.battles[BattleRound];

        // 1-based position among the stage's entries, and their number (for a progress readout).
        public int EntryNumber => Math.Min(position + 1, Stage.steps.Length);
        public int EntryTotal => Stage.steps.Length;

        // What the final choice offers: the most frequent of the four answers, ties together.
        public List<StoryAnswer> FinalOptions => StoryChoiceRules.FinalOptions(answers);

        // Tap through a line, a blackout or a tutorial card.
        public void Next()
        {
            Require(StoryStepKind.Line, StoryStepKind.Blackout, StoryStepKind.Tutorial);
            Advance();
        }

        // A stage that clears regardless (1-7, 2-2) moves on whatever the outcome. Otherwise a win
        // moves on to the next battle of the stage, or past the battle step after the last one;
        // a loss or a draw fails the stage (the Lost step).
        public void ReportBattle(BattleOutcome outcome)
        {
            Require(StoryStepKind.Battle);
            if (Stage.Clear == StoryClearRule.Always)
            {
                Advance();
                return;
            }
            if (outcome != BattleOutcome.WinA)
            {
                lost = true;
                return;
            }
            if (BattleRound + 1 < BattleCount)
            {
                BattleRound++;
                return;
            }
            Advance();
        }

        // The technique the current battle is being started with. Only a series' first round
        // keeps it, for the rounds after it.
        public void HoldTechnique(IReadOnlyList<TechniqueStep> steps)
        {
            Require(StoryStepKind.Battle);
            if (steps == null)
                throw new ArgumentNullException(nameof(steps));
            if (BattleCount > 1 && BattleRound == 0)
                SeriesTechnique = steps;
        }

        // From the Lost step back to the stage's first battle: a series starts over, and its
        // technique is picked again.
        public void Retry()
        {
            Require(StoryStepKind.Lost);
            lost = false;
            BattleRound = 0;
            SeriesTechnique = null;
        }

        public void Choose(StoryAnswer answer)
        {
            Require(StoryStepKind.Choice);
            if (answer == StoryAnswer.None)
                throw new ArgumentException("A choice must pick an answer.", nameof(answer));
            Answer = answer;
            answers[Stage.QuestionIndex] = answer;
            Advance();
        }

        public void ChooseFinal(StoryAnswer answer)
        {
            Require(StoryStepKind.FinalChoice);
            if (!FinalOptions.Contains(answer))
                throw new ArgumentException($"\"{answer}\" is not among the final choice's options.", nameof(answer));
            Final = answer;
            Advance();
        }

        private void Advance()
        {
            position++;
            SkipHidden();
        }

        // Skips what this run does not show: lines of another answer, and on a replay the
        // question and the final choice that were already answered.
        private void SkipHidden()
        {
            while (position < Stage.steps.Length && IsHidden(Stage.steps[position]))
                position++;
        }

        private bool IsHidden(StoryEntry entry)
        {
            switch (entry.Kind)
            {
                case StoryEntryKind.Choice:
                    return Answer != StoryAnswer.None;
                case StoryEntryKind.FinalChoice:
                    return Final != StoryAnswer.None;
                default:
                    StoryAnswer branch = entry.Branch;
                    return branch != StoryAnswer.None && branch != Answer;
            }
        }

        private static StoryStepKind KindOf(StoryEntry entry)
        {
            switch (entry.Kind)
            {
                case StoryEntryKind.Blackout: return StoryStepKind.Blackout;
                case StoryEntryKind.Tutorial: return StoryStepKind.Tutorial;
                case StoryEntryKind.Battle: return StoryStepKind.Battle;
                case StoryEntryKind.Choice: return StoryStepKind.Choice;
                case StoryEntryKind.FinalChoice: return StoryStepKind.FinalChoice;
                default: return StoryStepKind.Line;
            }
        }

        private void Require(params StoryStepKind[] kinds)
        {
            if (IsFinished)
                throw new InvalidOperationException("The stage is finished.");
            StoryStepKind current = Current.Kind;
            if (Array.IndexOf(kinds, current) < 0)
                throw new InvalidOperationException($"Expected a {kinds[0]} step, but the current step is {current}.");
        }
    }
}
