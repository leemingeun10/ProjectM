using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Audio
{
    // How the game asks for a sound: Sound.Play(SoundIds.X), Sound.Music(...), Sound.Ambience(...),
    // Sound.StartLoop/StopLoop, Sound.Duck. Outside Play mode (EditMode tests) nothing is made
    // and nothing plays, but every call is still logged. Every call is logged with whether a clip
    // was there to play (History), so a check without sound files can see which IDs were asked.
    public static class Sound
    {
        public readonly struct Call
        {
            public readonly float Time;
            public readonly string Kind;
            public readonly string Id;
            public readonly bool Heard;

            public Call(float time, string kind, string id, bool heard)
            {
                Time = time;
                Kind = kind;
                Id = id;
                Heard = heard;
            }

            public override string ToString() => $"{Time:F2} {Kind} {Id ?? "(없음)"}{(Heard ? "" : " [빈 칸]")}";
        }

        private const int HistoryLimit = 2000;
        private static readonly List<Call> history = new List<Call>();
        private static AudioManager manager;
        private static string nextBattleMusic;

        public static IReadOnlyList<Call> History => history;

        // Raised for every call (checks and tools listen).
        public static event Action<Call> Called;

        public static void ClearHistory() => history.Clear();

        private static AudioManager Manager
        {
            get
            {
                if (!Application.isPlaying)
                    return null;
                if (manager == null)
                    manager = AudioManager.Create();
                return manager;
            }
        }

        public static AudioManager Current => manager;

        public static void Play(string id, float volume = 1f)
        {
            AudioManager m = Manager;
            bool heard = m != null && m.Play(id, volume);
            Log("play", id, heard);
        }

        public static void PlayAfter(string id, float seconds)
        {
            AudioManager m = Manager;
            if (m == null || seconds <= 0f)
            {
                Play(id);
                return;
            }
            m.StartCoroutine(Delayed(id, seconds));
        }

        private static System.Collections.IEnumerator Delayed(string id, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Play(id);
        }

        public static void StartLoop(string id)
        {
            AudioManager m = Manager;
            m?.StartLoop(id);
            Log("loop", id, HasClip(id));
        }

        public static void StopLoop(string id)
        {
            manager?.StopLoop(id);
            Log("stop", id, true);
        }

        public static void Music(string id)
        {
            AudioManager m = Manager;
            if (m != null && m.CurrentMusic == id)
                return;
            m?.SetMusic(id);
            Log("music", id, HasClip(id));
        }

        public static void Ambience(string id)
        {
            AudioManager m = Manager;
            if (m != null && m.CurrentAmbience == id)
                return;
            m?.SetAmbience(id);
            Log("ambience", id, HasClip(id));
        }

        // Music drops under a cut's lines and comes back after.
        public static void Duck(bool on)
        {
            AudioManager m = Manager;
            if (m != null && m.IsDucked == on)
                return;
            m?.Duck(on);
            Log(on ? "duck" : "unduck", null, true);
        }

        // Live volume change (the settings popup while a slider is dragged).
        public static void Apply(AudioSettingsData data)
        {
            Manager?.ApplySettings(data);
            Log("volume", $"배경음 {data.music:F2} 효과음 {data.effects:F2}", true);
        }

        // The next battle's music (boss / series or normal); taken when the battle screen opens.
        public static void SetNextBattleMusic(string id) => nextBattleMusic = id;

        public static string TakeBattleMusic()
        {
            string id = nextBattleMusic ?? SoundIds.MusicBattle;
            nextBattleMusic = null;
            return id;
        }

        private static SoundBank bank;

        private static bool HasClip(string id)
        {
            if (bank == null)
                bank = Resources.Load<SoundBank>(SoundBank.ResourceName);
            return bank != null && bank.TryGet(id, out SoundBank.Entry e) && e.clip != null;
        }

        private static void Log(string kind, string id, bool heard)
        {
            var call = new Call(Application.isPlaying ? Time.unscaledTime : 0f, kind, id, heard);
            if (history.Count >= HistoryLimit)
                history.RemoveAt(0);
            history.Add(call);
            Called?.Invoke(call);
        }
    }
}
