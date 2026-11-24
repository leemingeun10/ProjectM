using System;
using System.Collections.Generic;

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
    public static class AppearanceRules
    {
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
