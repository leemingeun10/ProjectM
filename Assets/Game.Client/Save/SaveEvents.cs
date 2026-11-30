using System;

namespace Game.Client.Save
{
    // The cloud-synced save files and the key each one has in Cloud Save. Sound settings
    // (audio_settings.json) stay on the device; progress.json is no longer used and is not synced.
    // Cultivation and the PvP record are not in the list: the server owns them (Protected data,
    // which the client cannot write) and they come down through the module's answers.
    public static class SaveKeys
    {
        public const string Story = "storymap";
        // The server's Protected key (not synced by the client).
        public const string Cultivation = "cultivation";
        // The server's Protected key (not synced by the client).
        public const string PvpRecord = "pvp_record";
        public const int SlotCount = 5;

        public static string Slot(int slot) => "technique_slot_" + slot;

        public static string FileName(string key) => key + ".json";

        public static string[] All()
        {
            var keys = new string[1 + SlotCount];
            keys[0] = Story;
            for (int i = 1; i <= SlotCount; i++)
                keys[i] = Slot(i);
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
