using System.IO;
using Game.Client.Save;
using UnityEditor;
using UnityEngine;

// Tools > 확인용 세이브: while checked, every Play session reads and writes its saves under
// Temp/VerifySave instead of the player's persistentDataPath (see SaveLocation).
public static class VerifySaveMenu
{
    private const string MenuPath = "Tools/확인용 세이브로 Play";

    public static string DefaultRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "VerifySave"));

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        bool on = string.IsNullOrEmpty(SessionState.GetString(SaveLocation.EditorSessionKey, ""));
        SessionState.SetString(SaveLocation.EditorSessionKey, on ? DefaultRoot : "");
        Debug.Log(on ? $"[Save] 다음 Play부터 확인용 세이브 사용: {DefaultRoot}" : "[Save] 확인용 세이브 끔");
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, !string.IsNullOrEmpty(SessionState.GetString(SaveLocation.EditorSessionKey, "")));
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }
}
