using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Game.Client.Save
{
    // Device-only bookkeeping for the cloud sync (cloud_sync.json): a number per technique slot
    // that goes up on every save or delete of that slot. When the device and the cloud disagree,
    // the side with the larger number wins (CloudSyncRules.MergeSlot). Not synced itself.
    public static class SlotRevisionStore
    {
        private const string FileName = "cloud_sync.json";

        [Serializable]
        private class Dto
        {
            public int version = 1;
            public int[] slotRevisions = new int[SaveKeys.SlotCount];
        }

        public static string FilePath => SaveLocation.PathFor(FileName);

        public static int Get(int slot)
        {
            Dto dto = Load();
            return slot >= 1 && slot <= dto.slotRevisions.Length ? dto.slotRevisions[slot - 1] : 0;
        }

        public static void Set(int slot, int revision)
        {
            Dto dto = Load();
            if (slot < 1 || slot > dto.slotRevisions.Length)
                return;
            dto.slotRevisions[slot - 1] = Math.Max(0, revision);
            File.WriteAllText(FilePath, JsonUtility.ToJson(dto, true), new UTF8Encoding(false));
        }

        // Called on every save or delete of the slot; returns the new number.
        public static int Bump(int slot)
        {
            int next = Get(slot) + 1;
            Set(slot, next);
            return next;
        }

        private static Dto Load()
        {
            string path = FilePath;
            if (File.Exists(path))
            {
                try
                {
                    Dto dto = JsonUtility.FromJson<Dto>(File.ReadAllText(path, Encoding.UTF8));
                    if (dto != null && dto.slotRevisions != null && dto.slotRevisions.Length == SaveKeys.SlotCount)
                        return dto;
                }
                catch (ArgumentException e)
                {
                    Debug.LogWarning($"[CloudSync] {FileName}을 읽을 수 없어 0부터 셉니다: {e.Message}");
                }
            }
            return new Dto();
        }
    }
}
