using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Client.Audio;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Sound
{
    // Tools > Sound > 미리 듣기: every sound ID with its clip, a play button, and a "다시 만들기"
    // mark. Marks are saved to Docs/Sound/RemakeMarks.json, one ID per line in "ids", so the
    // next generation round can read them.
    public sealed class SoundPreviewWindow : EditorWindow
    {
        public const string MarksPath = "Docs/Sound/RemakeMarks.json";

        [Serializable]
        private class Marks
        {
            public List<string> ids = new List<string>();
            public List<string> notes = new List<string>();
        }

        private Marks marks;
        private SoundBank bank;
        private Vector2 scroll;
        private string filter = "";

        [MenuItem("Tools/Sound/미리 듣기")]
        public static void Open() => GetWindow<SoundPreviewWindow>("소리 미리 듣기");

        private void OnEnable()
        {
            bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundTakeProcessor.BankPath);
            marks = LoadMarks();
        }

        public static List<string> MarkedIds() => LoadMarks().ids;

        private static Marks LoadMarks()
        {
            try
            {
                return File.Exists(MarksPath) ? JsonUtility.FromJson<Marks>(File.ReadAllText(MarksPath)) ?? new Marks() : new Marks();
            }
            catch (Exception)
            {
                return new Marks();
            }
        }

        private void SaveMarks()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(MarksPath));
            File.WriteAllText(MarksPath, JsonUtility.ToJson(marks, true));
        }

        private void OnGUI()
        {
            if (bank == null)
            {
                EditorGUILayout.HelpBox($"{SoundTakeProcessor.BankPath}가 없습니다.", MessageType.Warning);
                return;
            }
            int filled = 0;
            foreach (SoundDef d in SoundCatalog.All)
                filled += bank.TryGet(d.Id, out SoundBank.Entry e) && e.clip != null ? 1 : 0;
            EditorGUILayout.LabelField($"채운 칸 {filled} / {SoundCatalog.All.Length} · 다시 만들기 표시 {marks.ids.Count}개 ({MarksPath})");
            filter = EditorGUILayout.TextField("찾기", filter);
            if (GUILayout.Button("모든 소리 멈춤"))
                StopAll();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            SoundChannel? last = null;
            foreach (SoundDef d in SoundCatalog.All)
            {
                if (!string.IsNullOrEmpty(filter) && !d.Id.Contains(filter) && !d.Where.Contains(filter))
                    continue;
                if (last != d.Channel)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField(d.Channel.ToString(), EditorStyles.boldLabel);
                    last = d.Channel;
                }
                bank.TryGet(d.Id, out SoundBank.Entry entry);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(entry.clip == null))
                    {
                        if (GUILayout.Button("▶", GUILayout.Width(28)))
                            Play(entry.clip);
                    }
                    EditorGUILayout.LabelField(d.Id, GUILayout.Width(200));
                    EditorGUILayout.LabelField(entry.clip != null ? $"{entry.clip.name} ({entry.clip.length:F2}s, 볼륨 {entry.volume:F2}, 음높이 ±{entry.pitchJitter:P0})" : "(비어 있음)", GUILayout.MinWidth(220));
                    bool marked = marks.ids.Contains(d.Id);
                    bool now = GUILayout.Toggle(marked, "다시 만들기", GUILayout.Width(90));
                    if (now != marked)
                    {
                        if (now)
                            marks.ids.Add(d.Id);
                        else
                            marks.ids.Remove(d.Id);
                        SaveMarks();
                    }
                }
                EditorGUILayout.LabelField("   " + d.Where, EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        // The editor's own clip preview (as the inspector's play button), reached by reflection.
        private static Type AudioUtil => typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil");

        public static void Play(AudioClip clip)
        {
            if (clip == null)
                return;
            StopAll();
            MethodInfo play = AudioUtil?.GetMethod("PlayPreviewClip", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
            play?.Invoke(null, new object[] { clip, 0, false });
        }

        public static void StopAll()
        {
            AudioUtil?.GetMethod("StopAllPreviewClips", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null);
        }
    }
}
