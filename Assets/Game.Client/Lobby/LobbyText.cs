using Game.Client.Story;

namespace Game.Client.Lobby
{
    // The lobby's words that come from the story save. Pure, so it is tested.
    public static class LobbyText
    {
        // What 이어하기 leads to: the next main stage, the ending once the main story is done, or
        // nothing when everything has been played. number is the stage id ("2-3"), or the
        // chapter's name for the prologue ("서장").
        public static bool NextStage(StoryBook book, StoryProgress progress, out string number, out string title)
        {
            number = title = string.Empty;
            if (book == null)
                return false;
            int index;
            if (progress.Cleared < book.MainCount)
                index = progress.Cleared;
            else if (!progress.EndingCleared && book.EndingIndex(progress.Final) >= 0)
                index = book.EndingIndex(progress.Final);
            else
                return false;
            StoryStage stage = book.stages[index];
            number = stage.id;
            title = stage.name;
            // The prologue shows as its chapter ("서장  설야"), not by its stage number.
            StoryChapter first = book.chapters.Length > 0 ? book.chapters[0] : null;
            if (first != null && stage.ch == first.ch && !string.IsNullOrEmpty(first.label))
            {
                number = first.label;
                if (title.StartsWith(first.label + " "))
                    title = title.Substring(first.label.Length + 1);
            }
            return true;
        }

        // "2장 · 야곡": the chapter the story is in, with its title when it has one.
        public static string ChapterLine(StoryBook book, StoryProgress progress)
        {
            if (book == null)
                return string.Empty;
            StoryChapter chapter = book.Chapter(StoryProgressRules.CurrentChapter(book, progress));
            return string.IsNullOrEmpty(chapter.title) ? chapter.label : $"{chapter.label} · {chapter.title}";
        }
    }
}
