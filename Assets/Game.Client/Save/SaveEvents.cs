using System;

namespace Game.Client.Save
{
    // The cloud-synced save files and the key each one has in Cloud Save. Sound settings
    // (audio_settings.json) stay on the device; progress.json is no longer used and is not synced.
    // Cultivation is not in the list: it lives in the server's Protected data ("cultivation"),
    // which the client cannot write, and comes down through the training module.
    public static class SaveKeys
    {
        public const string Story = "storymap";
        // The server's Protected key (not synced by the client).
        public const string Cultivation = "cultivation";
        public const string PvpRecord = "pvp_record";
        public const int SlotCount = 5;

        public static string Slot(int slot) => "technique_slot_" + slot;

        public static string FileName(string key) => key + ".json";

        public static string[] All()
        {
            var keys = new string[2 + SlotCount];
            keys[0] = Story;
            keys[1] = PvpRecord;
            for (int i = 1; i <= SlotCount; i++)
                keys[1 + i] = Slot(i);
            return keys;
        }
    }

    // Raised by the save stores right after a synced file is written on the device, so the cloud
    // sync can upload it. Muted while the sync itself writes files it took from the cloud.
    public static class SaveEvents
    {
        public static event Action<string> Written;

        public static bool Muted { get; set; }

        public static void Raise(string key)
        {
            if (!Muted)
                Written?.Invoke(key);
        }
    }
}
