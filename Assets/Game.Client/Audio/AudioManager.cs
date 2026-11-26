using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Client.Audio
{
    // The one audio player (made by Sound on first use, kept across scenes). Four channels, each
    // routed to its group of GameMixer (Resources): music and ambience crossfade between two
    // sources each; effects and UI play from small pools, at most SoundDef.MaxVoices copies of one
    // ID at a time and never two within SoundRules.SameSoundGap. Named loops (drawing, searching)
    // run on their own sources until stopped. An ID whose SoundBank slot is empty plays nothing.
    public sealed class AudioManager : MonoBehaviour
    {
        private const int EffectVoices = 16;
        private const int UiVoices = 4;

        private AudioMixer mixer;
        private SoundBank bank;
        private AudioMixerGroup musicGroup, ambienceGroup, effectsGroup, uiGroup;

        private Fader music;
        private Fader ambience;
        private readonly List<AudioSource> effectPool = new List<AudioSource>();
        private readonly List<AudioSource> uiPool = new List<AudioSource>();
        private readonly Dictionary<AudioSource, string> playingId = new Dictionary<AudioSource, string>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private readonly Dictionary<string, AudioSource> loops = new Dictionary<string, AudioSource>();
        // Stopped loops still fading out (volume per second), destroyed when silent.
        private readonly List<(AudioSource source, float perSecond)> stopping = new List<(AudioSource, float)>();
        private float duck = 1f;
        private bool ducked;

        public string CurrentMusic => music?.Id;
        public string CurrentAmbience => ambience?.Id;
        public bool IsDucked => ducked;

        // The clock the repeat gap is measured on (tests set their own).
        public System.Func<float> Clock = () => Time.unscaledTime;
        public float MusicDuck => duck;

        // bank: tests pass their own; null = the game's (Resources/SoundBank).
        public static AudioManager Create(SoundBank bankOverride = null)
        {
            var go = new GameObject("AudioManager");
            if (Application.isPlaying)
                DontDestroyOnLoad(go);
            var manager = go.AddComponent<AudioManager>();
            manager.Init(bankOverride);
            return manager;
        }

        private void Init(SoundBank bankOverride)
        {
            mixer = Resources.Load<AudioMixer>("GameMixer");
            bank = bankOverride != null ? bankOverride : Resources.Load<SoundBank>(SoundBank.ResourceName);
            musicGroup = Group("Music");
            ambienceGroup = Group("Ambience");
            effectsGroup = Group("Effects");
            uiGroup = Group("Ui");
            music = new Fader(this, musicGroup, "Music");
            ambience = new Fader(this, ambienceGroup, "Ambience");
            for (int i = 0; i < EffectVoices; i++)
                effectPool.Add(NewSource($"Effect{i}", effectsGroup));
            for (int i = 0; i < UiVoices; i++)
                uiPool.Add(NewSource($"Ui{i}", uiGroup));
            ApplySettings(AudioSettingsStore.Load());
            AudioSettingsStore.Saved += ApplySettings;
        }

        private void OnDestroy() => AudioSettingsStore.Saved -= ApplySettings;

        private AudioMixerGroup Group(string name)
        {
            if (mixer == null)
                return null;
            AudioMixerGroup[] found = mixer.FindMatchingGroups("Master/" + name);
            return found.Length > 0 ? found[0] : null;
        }

        private AudioSource NewSource(string name, AudioMixerGroup group)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = group;
            return source;
        }

        public void ApplySettings(AudioSettingsData data)
        {
            if (mixer == null)
                return;
            float musicDb = SoundRules.ToDecibels(data.music);
            float effectsDb = SoundRules.ToDecibels(data.effects);
            mixer.SetFloat("MusicVolume", musicDb);
            mixer.SetFloat("AmbienceVolume", musicDb);
            mixer.SetFloat("EffectsVolume", effectsDb);
            mixer.SetFloat("UiVolume", effectsDb);
        }

        private bool Clip(string id, out SoundBank.Entry entry)
        {
            entry = default;
            return bank != null && bank.TryGet(id, out entry) && entry.clip != null;
        }

        // ---- one-shots ----

        public bool Play(string id, float volume = 1f)
        {
            if (!Clip(id, out SoundBank.Entry entry))
                return false;
            SoundCatalog.TryGet(id, out SoundDef def);
            int maxVoices = def.MaxVoices > 0 ? def.MaxVoices : 2;
            float now = Clock();
            if (lastPlayed.TryGetValue(id, out float last) && now - last < SoundRules.SameSoundGap)
                return false;

            List<AudioSource> pool = def.Channel == SoundChannel.Ui ? uiPool : effectPool;
            int sounding = 0;
            AudioSource free = null, oldest = null;
            foreach (AudioSource s in pool)
            {
                bool busy = s.isPlaying;
                if (busy && playingId.TryGetValue(s, out string other) && other == id)
                {
                    sounding++;
                    if (oldest == null || s.time > oldest.time)
                        oldest = s;
                }
                if (!busy && free == null)
                    free = s;
            }
            if (sounding >= maxVoices)
                return false;
            if (free == null)
                return false;
            lastPlayed[id] = now;
            playingId[free] = id;
            free.clip = entry.clip;
            free.volume = entry.VolumeFor(Random.value) * volume;
            free.pitch = entry.PitchFor(Random.value);
            free.loop = false;
            free.Play();
            return true;
        }

        // ---- named loops ----

        public void StartLoop(string id)
        {
            if (loops.ContainsKey(id) || !Clip(id, out SoundBank.Entry entry))
                return;
            SoundCatalog.TryGet(id, out SoundDef def);
            AudioSource source = NewSource("Loop " + id, def.Channel == SoundChannel.Ui ? uiGroup : effectsGroup);
            source.clip = entry.clip;
            source.volume = entry.volume;
            source.loop = true;
            source.Play();
            loops[id] = source;
        }

        public void StopLoop(string id)
        {
            if (!loops.TryGetValue(id, out AudioSource source))
                return;
            loops.Remove(id);
            // A quick fade instead of a cut, so lifting the finger mid-stroke does not click.
            if (source != null)
                stopping.Add((source, source.volume / SoundRules.LoopStopSeconds));
        }

        // Loops stopped but not yet silent.
        public int FadingLoops => stopping.Count;

        // ---- music and ambience ----

        public void SetMusic(string id) => music.CrossTo(id, Clip(id, out SoundBank.Entry e) ? e : default);

        public void SetAmbience(string id) => ambience.CrossTo(id, Clip(id, out SoundBank.Entry e) ? e : default);

        public void Duck(bool on) => ducked = on;

        private void Update() => Tick(Time.unscaledDeltaTime);

        public void Tick(float dt)
        {
            float want = ducked ? SoundRules.DuckLevel : 1f;
            duck = Mathf.MoveTowards(duck, want, dt * (1f - SoundRules.DuckLevel) / SoundRules.DuckSeconds);
            music.Tick(dt, duck);
            ambience.Tick(dt, 1f);
            for (int i = stopping.Count - 1; i >= 0; i--)
            {
                (AudioSource source, float perSecond) = stopping[i];
                if (source != null)
                    source.volume = Mathf.MoveTowards(source.volume, 0f, perSecond * dt);
                if (source == null || source.volume <= 0f)
                {
                    if (source != null)
                    {
                        if (Application.isPlaying)
                            Destroy(source.gameObject);
                        else
                            DestroyImmediate(source.gameObject);
                    }
                    stopping.RemoveAt(i);
                }
            }
        }

        // How many copies of id sound right now.
        public int Sounding(string id)
        {
            int n = 0;
            foreach (KeyValuePair<AudioSource, string> p in playingId)
                n += p.Value == id && p.Key.isPlaying ? 1 : 0;
            return n;
        }

        // Two sources: the one fading in and the one fading out.
        private sealed class Fader
        {
            private readonly AudioSource[] sources = new AudioSource[2];
            private readonly float[] levels = new float[2];
            private readonly float[] targets = new float[2];
            private readonly float[] volumes = new float[2];
            private int current;

            public string Id { get; private set; }

            public Fader(AudioManager owner, AudioMixerGroup group, string name)
            {
                for (int i = 0; i < 2; i++)
                {
                    sources[i] = owner.NewSource($"{name}{i}", group);
                    sources[i].loop = true;
                }
            }

            // An empty slot still counts as the current ID (silence), so the next change fades
            // from it like from any other.
            public void CrossTo(string id, SoundBank.Entry entry)
            {
                if (id == Id)
                    return;
                Id = id;
                targets[current] = 0f;
                current = 1 - current;
                AudioSource next = sources[current];
                next.Stop();
                next.clip = entry.clip;
                volumes[current] = entry.clip != null ? entry.volume : 0f;
                levels[current] = 0f;
                targets[current] = entry.clip != null ? 1f : 0f;
                if (entry.clip != null)
                    next.Play();
            }

            public void Tick(float dt, float scale)
            {
                float step = dt / SoundRules.CrossfadeSeconds;
                for (int i = 0; i < 2; i++)
                {
                    levels[i] = Mathf.MoveTowards(levels[i], targets[i], step);
                    sources[i].volume = levels[i] * volumes[i] * scale;
                    if (levels[i] <= 0f && targets[i] <= 0f && sources[i].isPlaying)
                        sources[i].Stop();
                }
            }
        }
    }
}
