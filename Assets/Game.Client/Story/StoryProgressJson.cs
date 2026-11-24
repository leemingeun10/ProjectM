using System;
using UnityEngine;

namespace Game.Client.Story
{
    public class StoryProgressException : Exception
    {
        public StoryProgressException(string message) : base(message)
        {
        }
    }

    // storymap.json schema v2:
    //   { "version": 2, "cleared": 0, "answers": ["", "", "", ""], "ending": "", "endingCleared": false }
    // answers: "" | "revenge" | "power" | "life" for Q1..Q4. ending: "" | "sa" | "ma" | "jeong",
    // the path the final choice led to.
    // v1 ({ version, cleared, flag }) counted the 15 stages of the old story, which no longer
    // exist: a v1 file is read as a fresh save.
    public static class StoryProgressJson
    {
        public const int CurrentVersion = 2;
        public const int ObsoleteVersion = 1;

        [Serializable]
        private class Dto
        {
            public int version;
            public int cleared;
            public string[] answers;
            public string ending;
            public bool endingCleared;
        }

        public static string Serialize(StoryProgress progress)
        {
            var answers = new string[StoryChoiceRules.QuestionCount];
            for (int i = 0; i < answers.Length; i++)
                answers[i] = StoryChoiceRules.Key(progress.Answer(i));
            return JsonUtility.ToJson(new Dto
            {
                version = CurrentVersion,
                cleared = progress.Cleared,
                answers = answers,
                ending = StoryChoiceRules.PathKey(progress.Path),
                endingCleared = progress.EndingCleared,
            }, true);
        }

        // Anything a play-through could not have produced means a corrupt or tampered file.
        // obsolete: the file was a v1 save, returned as a fresh one.
        public static StoryProgress Deserialize(string json, StoryBook book, out bool obsolete)
        {
            obsolete = false;
            if (string.IsNullOrEmpty(json))
                throw new StoryProgressException("Story progress JSON is empty.");

            Dto dto;
            try
            {
                dto = JsonUtility.FromJson<Dto>(json);
            }
            catch (ArgumentException e)
            {
                throw new StoryProgressException("Invalid story progress JSON: " + e.Message);
            }

            if (dto == null)
                throw new StoryProgressException("Invalid story progress JSON: no root object.");
            if (dto.version == ObsoleteVersion)
            {
                obsolete = true;
                return default;
            }
            if (dto.version != CurrentVersion)
                throw new StoryProgressException($"Unsupported story progress version {dto.version} (supported: {CurrentVersion}).");
            if (dto.answers == null || dto.answers.Length != StoryChoiceRules.QuestionCount)
                throw new StoryProgressException($"\"answers\" must have {StoryChoiceRules.QuestionCount} entries.");

            var answers = new StoryAnswer[StoryChoiceRules.QuestionCount];
            for (int i = 0; i < answers.Length; i++)
            {
                if (!StoryChoiceRules.TryParseKey(dto.answers[i], out answers[i]))
                    throw new StoryProgressException($"Unknown answer \"{dto.answers[i]}\".");
            }
            if (!StoryChoiceRules.TryParsePathKey(dto.ending, out StoryPath path))
                throw new StoryProgressException($"Unknown ending \"{dto.ending}\".");

            var progress = new StoryProgress(dto.cleared, answers[0], answers[1], answers[2], answers[3],
                StoryChoiceRules.AnswerOf(path), dto.endingCleared);
            if (!StoryProgressRules.IsConsistent(book, progress, out string problem))
                throw new StoryProgressException(problem);
            return progress;
        }
    }
}
