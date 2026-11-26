using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Client.Audio
{
    // The file slot of every sound ID (Assets/Audio/Resources/SoundBank.asset). A slot left empty
    // plays nothing; dropping a generated clip into it is all it takes to hear it.
    [CreateAssetMenu(menuName = "ProjectM/Sound Bank", fileName = "SoundBank")]
    public class SoundBank : ScriptableObject
    {
        public const string ResourceName = "SoundBank";

        [Serializable]
        public struct Entry
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            // Each play varies by up to this much (0.05-0.1 = +-5-10%), so an ID that shares its
            // clip with another, or one heard often, does not sound like a copy.
            [Range(0f, 0.2f)] public float pitchJitter;
            [Range(0f, 0.3f)] public float volumeJitter;

            // r1, r2 in [0, 1) (random numbers): the pitch and the volume of one play.
            public float PitchFor(float r) => 1f + pitchJitter * (2f * r - 1f);

            public float VolumeFor(float r) => Mathf.Clamp01(volume * (1f - volumeJitter * r));
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<string, Entry> byId;

        public IReadOnlyList<Entry> Entries => entries;

        public bool TryGet(string id, out Entry entry)
        {
            if (byId == null || byId.Count != entries.Count)
            {
                byId = new Dictionary<string, Entry>();
                foreach (Entry e in entries)
                {
                    if (!string.IsNullOrEmpty(e.id))
                        byId[e.id] = e;
                }
            }
            if (id != null && byId.TryGetValue(id, out entry))
                return true;
            entry = default;
            return false;
        }

        // Fills (or adds) one slot (the editor's take processor).
        public void SetSlot(string id, AudioClip clip, float volume, float pitchJitter, float volumeJitter)
        {
            var entry = new Entry { id = id, clip = clip, volume = volume, pitchJitter = pitchJitter, volumeJitter = volumeJitter };
            int at = entries.FindIndex(e => e.id == id);
            if (at >= 0)
                entries[at] = entry;
            else
                entries.Add(entry);
            byId = null;
        }

        // Adds a slot (empty, full volume) for every catalog ID that has none; keeps the rest.
        // Returns how many were added.
        public int AddMissing(IEnumerable<string> ids)
        {
            int added = 0;
            var have = new HashSet<string>();
            foreach (Entry e in entries)
                have.Add(e.id);
            foreach (string id in ids)
            {
                if (have.Add(id))
                {
                    entries.Add(new Entry { id = id, clip = null, volume = 1f });
                    added++;
                }
            }
            byId = null;
            return added;
        }
    }
}
