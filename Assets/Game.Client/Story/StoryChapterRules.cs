using System.Collections.Generic;

namespace Game.Client.Story
{
    // The 스토리 tab's chapter cards. Pure, so it is tested.
    public static class StoryChapterRules
    {
        // The first chapter (서장) is always open; a later one once the story has reached it
        // (1장 after 0-0, 종장 once the main story is done).
        public static bool IsOpen(StoryBook book, StoryProgress progress, int ch)
        {
            if (book == null || book.chapters.Length == 0)
                return false;
            return ch == book.chapters[0].ch || ch <= StoryProgressRules.CurrentChapter(book, progress);
        }

        // The stage a card plays straight away for a chapter without a walkable map (서장, 종장):
        // the chapter's stage still to play, or its first one again (a replay that changes nothing)
        // once all are cleared. 종장: the ending of the final choice, once the main story is done.
        // -1 when there is none to play.
        public static int StageToPlay(StoryBook book, StoryProgress progress, int ch)
        {
            if (book == null)
                return -1;
            List<int> stages = book.StageIndicesOf(ch);
            if (stages.Count == 0)
                return -1;
            if (book.stages[stages[0]].IsEnding)
            {
                if (progress.Cleared < book.MainCount)
                    return -1;
                int ending = book.EndingIndex(progress.Final);
                return ending >= 0 && book.stages[ending].ch == ch ? ending : -1;
            }
            foreach (int index in stages)
            {
                if (StoryProgressRules.IsFirstClear(book, progress, index))
                    return index;
            }
            return StoryProgressRules.CanPlay(book, progress, stages[0]) ? stages[0] : -1;
        }
    }
}
