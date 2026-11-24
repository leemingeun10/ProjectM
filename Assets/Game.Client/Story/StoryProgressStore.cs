using System.IO;
using System.Text;
using UnityEngine;

namespace Game.Client.Story
{
    // File I/O for the story save (storymap.json), separate from progress.json so the 수련 record
    // and the 비무 unlock are never touched by the story.
    public static class StoryProgressStore
    {
        private const string FileName = "storymap.json";

        // When set, the save is read from and written to this path instead (editor checks).
        public static string PathOverride;

        public static string FilePath => string.IsNullOrEmpty(PathOverride)
            ? Path.Combine(Application.persistentDataPath, FileName)
            : PathOverride;

        // Missing file = fresh save. So is a save of the old story (v1): its stages are gone.
        // A corrupt/unsupported file is reported and treated as fresh. Either way the file stays
        // on disk untouched until the next Save overwrites it.
        public static StoryProgress Load(StoryBook book)
        {
            string path = FilePath;
            if (!File.Exists(path))
                return default;

            try
            {
                StoryProgress progress = StoryProgressJson.Deserialize(File.ReadAllText(path, Encoding.UTF8), book, out bool obsolete);
                if (obsolete)
                    Debug.Log($"[Story] 예전 스토리의 진행 파일이라 처음부터 시작합니다 ({path}).");
                return progress;
            }
            catch (StoryProgressException e)
            {
                Debug.LogError($"[Story] 스토리 진행 파일을 읽을 수 없어 처음부터 시작합니다 ({path}): {e.Message}");
                return default;
            }
        }

        public static void Save(StoryProgress progress)
        {
            File.WriteAllText(FilePath, StoryProgressJson.Serialize(progress), new UTF8Encoding(false));
            Debug.Log($"[Story] 저장 완료 (클리어 {progress.Cleared}, 답 {progress.Q1}/{progress.Q2}/{progress.Q3}/{progress.Q4}, 결과 {progress.Path}): {FilePath}");
        }
    }
}
