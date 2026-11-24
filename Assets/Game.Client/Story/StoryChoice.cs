using System;
using System.Collections.Generic;

namespace Game.Client.Story
{
    // The answer to the question asked four times in part 1 ("무엇을 하고 싶은가").
    public enum StoryAnswer
    {
        None,
        Revenge, // 복수
        Power,   // 힘
        Life,    // 삶
    }

    // Where the final choice leads: 복수 -> 사파 (E-1), 힘 -> 마교 (E-2), 삶 -> 정파 (E-3).
    public enum StoryPath
    {
        None,
        Sa,
        Ma,
        Jeong,
    }

    // Rules of the four questions and the final choice. No Unity types.
    public static class StoryChoiceRules
    {
        // Q1 (1-3), Q2 (2-1), Q3 (2-7), Q4 (3-7).
        public const int QuestionCount = 4;

        // The order the options are listed in, in the script and on screen.
        public static readonly IReadOnlyList<StoryAnswer> Options = new[] { StoryAnswer.Revenge, StoryAnswer.Power, StoryAnswer.Life };

        public static int Count(IReadOnlyList<StoryAnswer> answers, StoryAnswer answer)
        {
            int count = 0;
            for (int i = 0; i < answers.Count; i++)
            {
                if (answers[i] == answer)
                    count++;
            }
            return count;
        }

        // What the final choice offers: the answer given most often, or every answer tied for
        // most. Unanswered questions do not count; with no answer at all, all three are offered.
        public static List<StoryAnswer> FinalOptions(IReadOnlyList<StoryAnswer> answers)
        {
            int most = 0;
            foreach (StoryAnswer option in Options)
                most = Math.Max(most, Count(answers, option));

            var offered = new List<StoryAnswer>();
            foreach (StoryAnswer option in Options)
            {
                if (Count(answers, option) == most)
                    offered.Add(option);
            }
            return offered;
        }

        public static StoryPath PathOf(StoryAnswer finalAnswer)
        {
            switch (finalAnswer)
            {
                case StoryAnswer.Revenge: return StoryPath.Sa;
                case StoryAnswer.Power: return StoryPath.Ma;
                case StoryAnswer.Life: return StoryPath.Jeong;
                default: return StoryPath.None;
            }
        }

        public static StoryAnswer AnswerOf(StoryPath path)
        {
            switch (path)
            {
                case StoryPath.Sa: return StoryAnswer.Revenge;
                case StoryPath.Ma: return StoryAnswer.Power;
                case StoryPath.Jeong: return StoryAnswer.Life;
                default: return StoryAnswer.None;
            }
        }

        // The words the script uses: on the option list and as the "복수>" line marks.
        public static string Name(StoryAnswer answer)
        {
            switch (answer)
            {
                case StoryAnswer.Revenge: return "복수";
                case StoryAnswer.Power: return "힘";
                case StoryAnswer.Life: return "삶";
                default: return string.Empty;
            }
        }

        public static string PathName(StoryPath path)
        {
            switch (path)
            {
                case StoryPath.Sa: return "사파";
                case StoryPath.Ma: return "마교";
                case StoryPath.Jeong: return "정파";
                default: return string.Empty;
            }
        }

        public static bool TryParseName(string name, out StoryAnswer answer)
        {
            foreach (StoryAnswer option in Options)
            {
                if (Name(option) == name)
                {
                    answer = option;
                    return true;
                }
            }
            answer = StoryAnswer.None;
            return false;
        }

        // Keys used in the story data and the save file. "" = none.
        public static string Key(StoryAnswer answer)
        {
            switch (answer)
            {
                case StoryAnswer.Revenge: return "revenge";
                case StoryAnswer.Power: return "power";
                case StoryAnswer.Life: return "life";
                default: return string.Empty;
            }
        }

        public static bool TryParseKey(string key, out StoryAnswer answer)
        {
            switch (key ?? string.Empty)
            {
                case "": answer = StoryAnswer.None; return true;
                case "revenge": answer = StoryAnswer.Revenge; return true;
                case "power": answer = StoryAnswer.Power; return true;
                case "life": answer = StoryAnswer.Life; return true;
                default: answer = StoryAnswer.None; return false;
            }
        }

        public static string PathKey(StoryPath path)
        {
            switch (path)
            {
                case StoryPath.Sa: return "sa";
                case StoryPath.Ma: return "ma";
                case StoryPath.Jeong: return "jeong";
                default: return string.Empty;
            }
        }

        public static bool TryParsePathKey(string key, out StoryPath path)
        {
            switch (key ?? string.Empty)
            {
                case "": path = StoryPath.None; return true;
                case "sa": path = StoryPath.Sa; return true;
                case "ma": path = StoryPath.Ma; return true;
                case "jeong": path = StoryPath.Jeong; return true;
                default: path = StoryPath.None; return false;
            }
        }
    }
}
