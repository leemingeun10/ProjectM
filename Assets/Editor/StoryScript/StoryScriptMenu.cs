using System.IO;
using System.Text;
using Game.Client.Story;
using UnityEditor;
using UnityEngine;

namespace StoryScript
{
    // Tools > Story > Convert Part 1 Script: reads the script and rewrites the story data.
    // The data is never edited by hand; change the script (or StoryPart1Setup) and convert again.
    public static class StoryScriptMenu
    {
        [MenuItem("Tools/Story/Convert Part 1 Script")]
        public static void ConvertPart1()
        {
            string json = Convert(File.ReadAllText(StoryPart1Setup.ScriptPath, Encoding.UTF8));
            File.WriteAllText(StoryPart1Setup.JsonPath, json, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(StoryPart1Setup.JsonPath);
            Debug.Log($"[Story] {StoryPart1Setup.ScriptPath} -> {StoryPart1Setup.JsonPath}");
        }

        // Script text in, story JSON out. The result is parsed once more with the game's own
        // checks (StoryBook.Parse), so a file that the game would reject is never written.
        public static string Convert(string script)
        {
            StoryBook book = StoryBookBuilder.Build(StoryScriptParser.Parse(script));
            string json = StoryBookBuilder.ToJson(book);
            StoryBook.Parse(json);
            return json;
        }
    }
}
