using System;
using System.IO;
using Game.Client.Save;
using UnityEngine;

namespace Game.Client.Audio
{
    // The two volume sliders of the settings popup, 0..1. 배경음 covers music and ambience,
    // 효과음 covers effects and UI.
    [Serializable]
    public struct AudioSettingsData
    {
        public const int CurrentVersion = 1;

        public int version;
        public float music;
        public float effects;

        public static AudioSettingsData Default => new AudioSettingsData { version = CurrentVersion, music = 0.8f, effects = 0.8f };

        public AudioSettingsData Clamped()
        {
            return new AudioSettingsData { version = CurrentVersion, music = Mathf.Clamp01(music), effects = Mathf.Clamp01(effects) };
        }
    }

    // audio_settings.json, in the save folder SaveLocation picks (the verify folder in checks).
    public static class AudioSettingsStore
    {
        public const string FileName = "audio_settings.json";

        public static string FilePath => SaveLocation.PathFor(FileName);

        public static event Action<AudioSettingsData> Saved;

        public static AudioSettingsData Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return AudioSettingsData.Default;
                var data = JsonUtility.FromJson<AudioSettingsData>(File.ReadAllText(FilePath));
                return data.version == AudioSettingsData.CurrentVersion ? data.Clamped() : AudioSettingsData.Default;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Sound] 설정 파일을 읽지 못해 기본값을 씁니다: {e.Message}");
                return AudioSettingsData.Default;
            }
        }

        public static void Save(AudioSettingsData data)
        {
            data = data.Clamped();
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            Saved?.Invoke(data);
        }
    }
}
