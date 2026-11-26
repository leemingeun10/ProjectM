using System.IO;
using UnityEngine;

namespace Game.Client.Save
{
    // The one place that decides where every save file lives. Normally that is the player's
    // persistentDataPath; in verify mode (editor checks) every store reads and writes under
    // VerifyRoot instead, so a check can never touch the player's own saves.
    public static class SaveLocation
    {
#if UNITY_EDITOR
        // Editor-session key: set it before entering Play and the whole Play session runs in
        // verify mode from the first Awake on (a value set after Play starts is too late for
        // screens that load in Awake).
        public const string EditorSessionKey = "ProjectM.VerifySaveRoot";
#endif

        private static string verifyRoot;

        // Raised when the root changes, so caches tied to one folder (e.g. the technique slot
        // migration check) start over.
        public static event System.Action Changed;

        public static string VerifyRoot
        {
            get => verifyRoot;
            set
            {
                string normalized = string.IsNullOrEmpty(value) ? null : Path.GetFullPath(value);
                if (normalized == verifyRoot)
                    return;
                verifyRoot = normalized;
                if (verifyRoot != null)
                    Directory.CreateDirectory(verifyRoot);
                Changed?.Invoke();
            }
        }

        public static bool IsVerifyMode => verifyRoot != null;

        public static string Root => verifyRoot ?? Application.persistentDataPath;

        public static string PathFor(string fileName) => Path.Combine(Root, fileName);

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ApplyEditorSession()
        {
            string root = UnityEditor.SessionState.GetString(EditorSessionKey, "");
            VerifyRoot = root;
            if (IsVerifyMode)
                Debug.Log($"[Save] 확인용 모드: 모든 세이브를 {verifyRoot} 에서 읽고 씁니다.");
        }
#endif
    }
}
