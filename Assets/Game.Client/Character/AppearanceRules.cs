using System;
using System.Collections.Generic;
using Game.Client.Story;

namespace Game.Client.Character
{
    public class AppearanceTableException : Exception
    {
        public AppearanceTableException(string message) : base(message)
        {
        }
    }

    // Which appearance (외형) the character wears for a given story progress. The table is a list
    // of "from this many cleared stages" thresholds, one per appearance; the appearance in use is
    // the last one whose threshold has been reached. No Unity types: the rows that carry names,
    // models and colours live in CharacterAppearanceTable and hand their thresholds to this class.
    //
    // The thresholds are not written down as numbers: a row names the story chapter it belongs
    // to, and its threshold is where that chapter's first stage stands in the story data
    // (ThresholdOfChapter), so the table keeps up when stages are added or removed.
    public static class AppearanceRules
    {
        // The number of cleared stages at which a chapter's first stage is the one to play:
        // that stage's position in the story. An empty label means "from the very start" (0).
        // chapterLabel is a StoryChapter.label ("2장").
        public static int ThresholdOfChapter(StoryBook book, string chapterLabel)
        {
            if (string.IsNullOrEmpty(chapterLabel))
                return 0;
            if (book == null || book.chapters == null || book.stages == null)
                throw new AppearanceTableException("There is no story data to place the appearances by.");

            foreach (StoryChapter chapter in book.chapters)
            {
                if (chapter.label != chapterLabel)
                    continue;
                for (int i = 0; i < book.stages.Length; i++)
                {
                    if (book.stages[i].ch == chapter.ch)
                        return i;
                }
                throw new AppearanceTableException($"The story's chapter \"{chapterLabel}\" has no stages.");
            }
            throw new AppearanceTableException($"The story has no chapter \"{chapterLabel}\".");
        }

        public static int[] Thresholds(StoryBook book, IReadOnlyList<string> chapterLabels)
        {
            if (chapterLabels == null)
                throw new AppearanceTableException("The appearance table is empty.");
            var thresholds = new int[chapterLabels.Count];
            for (int i = 0; i < thresholds.Length; i++)
                thresholds[i] = ThresholdOfChapter(book, chapterLabels[i]);
            return thresholds;
        }

        // A usable table has at least one row, starts at 0 (so a fresh save has an appearance)
        // and rises strictly, row by row.
        public static void Validate(IReadOnlyList<int> fromClearedStages)
        {
            if (fromClearedStages == null || fromClearedStages.Count == 0)
                throw new AppearanceTableException("The appearance table is empty.");
            if (fromClearedStages[0] != 0)
                throw new AppearanceTableException($"The first appearance must start at 0 cleared stages (found {fromClearedStages[0]}).");
            for (int i = 1; i < fromClearedStages.Count; i++)
            {
                if (fromClearedStages[i] <= fromClearedStages[i - 1])
                    throw new AppearanceTableException(
                        $"Appearance rows must be in rising order: row {i} starts at {fromClearedStages[i]}, after {fromClearedStages[i - 1]}.");
            }
        }

        // Index of the row for this progress. A negative count is treated as 0; a count past the
        // last threshold keeps the last row.
        public static int IndexFor(IReadOnlyList<int> fromClearedStages, int clearedStages)
        {
            Validate(fromClearedStages);
            int index = 0;
            for (int i = 1; i < fromClearedStages.Count; i++)
            {
                if (clearedStages >= fromClearedStages[i])
                    index = i;
            }
            return index;
        }
    }
}
