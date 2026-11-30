using System;
using Game.Sim.Cultivation;
using Game.Sim.Pvp;
using UnityEngine;

namespace Game.Client.Online
{
    // What to do with one save after comparing the device copy with the cloud copy.
    // Text is the merged content (for a slot, null = the slot is empty/deleted).
    public readonly struct SyncDecision
    {
        public readonly bool WriteLocal;
        public readonly bool Upload;
        public readonly string Text;
        // Technique slots only: the revision both sides should end up with.
        public readonly int Revision;

        public SyncDecision(bool writeLocal, bool upload, string text, int revision = 0)
        {
            WriteLocal = writeLocal;
            Upload = upload;
            Text = text;
            Revision = revision;
        }

        public static SyncDecision Nothing(int revision = 0) => new SyncDecision(false, false, null, revision);

        public bool IsNothing => !WriteLocal && !Upload;
    }

    // The merge rules for the cloud save, as pure functions over the file texts. The one rule
    // behind all of them: progress never goes down.
    // - Story: the side with more cleared stages (counting the ending) wins; a tie keeps the device.
    // - Cultivation and PvP record: each number takes the larger of the two sides.
    // - Technique slots: the side with the larger save number (SlotRevisionStore) wins; a tie
    //   with different contents keeps the device copy and gives it a new, larger number.
    // A missing or unreadable copy counts as nothing, so a device with no saves takes everything
    // from the cloud (a new phone) and a cloud with nothing takes everything from the device.
    public static class CloudSyncRules
    {
        // ---- Story ------------------------------------------------------------------------------

        [Serializable]
        private class StoryDto
        {
            public int version;
            public int cleared;
            public bool endingCleared;
        }

        // Cleared stages, plus one for the ending; null for a missing or unreadable file.
        // An old v1 save reads as a fresh one (rank 0), as StoryProgressStore does.
        public static int? StoryRank(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            StoryDto dto;
            try
            {
                dto = JsonUtility.FromJson<StoryDto>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
            if (dto == null)
                return null;
            if (dto.version == 1)
                return 0;
            if (dto.version != 2 || dto.cleared < 0)
                return null;
            return dto.cleared + (dto.endingCleared ? 1 : 0);
        }

        public static SyncDecision MergeStory(string local, string cloud)
        {
            int? localRank = StoryRank(local);
            int? cloudRank = StoryRank(cloud);
            if (localRank == null && cloudRank == null)
                return SyncDecision.Nothing();
            if (localRank == null || (cloudRank != null && cloudRank > localRank))
                return new SyncDecision(true, false, cloud);
            if (cloudRank == null || localRank > cloudRank)
                return new SyncDecision(false, true, local);
            return SameText(local, cloud) ? SyncDecision.Nothing() : new SyncDecision(false, true, local);
        }

        // ---- Cultivation ------------------------------------------------------------------------

        public static CultivationStats? ReadCultivation(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                return CultivationJsonSerializer.Deserialize(json).stats;
            }
            catch (CultivationJsonException)
            {
                return null;
            }
        }

        public static CultivationStats MaxOf(CultivationStats a, CultivationStats b)
            => new CultivationStats(Math.Max(a.ExternalPower, b.ExternalPower), Math.Max(a.InternalPower, b.InternalPower),
                Math.Max(a.LastTrainingDate, b.LastTrainingDate));

        public static SyncDecision MergeCultivation(string local, string cloud)
        {
            CultivationStats? l = ReadCultivation(local);
            CultivationStats? c = ReadCultivation(cloud);
            if (l == null && c == null)
                return SyncDecision.Nothing();
            CultivationStats merged = l == null ? c.Value : c == null ? l.Value : MaxOf(l.Value, c.Value);
            return new SyncDecision(l == null || !Same(l.Value, merged), c == null || !Same(c.Value, merged),
                CultivationJsonSerializer.Serialize(merged));
        }

        private static bool Same(CultivationStats a, CultivationStats b)
            => a.ExternalPower == b.ExternalPower && a.InternalPower == b.InternalPower && a.LastTrainingDate == b.LastTrainingDate;

        // ---- PvP record -------------------------------------------------------------------------

        public static PvpRecord? ReadPvp(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
            try
            {
                return PvpJsonSerializer.Deserialize(json).Item2;
            }
            catch (PvpJsonException)
            {
                return null;
            }
        }

        public static SyncDecision MergePvp(string local, string cloud)
        {
            PvpRecord? l = ReadPvp(local);
            PvpRecord? c = ReadPvp(cloud);
            if (l == null && c == null)
                return SyncDecision.Nothing();
            PvpRecord merged = l == null ? c.Value : c == null ? l.Value
                : new PvpRecord(Math.Max(l.Value.Wins, c.Value.Wins), Math.Max(l.Value.Losses, c.Value.Losses), Math.Max(l.Value.Draws, c.Value.Draws));
            return new SyncDecision(l == null || !Same(l.Value, merged), c == null || !Same(c.Value, merged),
                PvpJsonSerializer.Serialize(merged));
        }

        private static bool Same(PvpRecord a, PvpRecord b) => a.Wins == b.Wins && a.Losses == b.Losses && a.Draws == b.Draws;

        // ---- Technique slots --------------------------------------------------------------------

        // The cloud copy of a slot: its save number and the slot file's text, or deleted.
        [Serializable]
        private class SlotEnvelopeDto
        {
            public int version = 1;
            public int rev;
            public bool deleted;
            public string data;
        }

        public static string SlotEnvelope(int revision, string text)
            => JsonUtility.ToJson(new SlotEnvelopeDto { rev = revision, deleted = text == null, data = text ?? "" });

        public static bool TryReadSlotEnvelope(string envelope, out int revision, out string text)
        {
            revision = 0;
            text = null;
            if (string.IsNullOrWhiteSpace(envelope))
                return false;
            SlotEnvelopeDto dto;
            try
            {
                dto = JsonUtility.FromJson<SlotEnvelopeDto>(envelope);
            }
            catch (ArgumentException)
            {
                return false;
            }
            if (dto == null || dto.version != 1 || dto.rev < 0 || (!dto.deleted && string.IsNullOrEmpty(dto.data)))
                return false;
            revision = dto.rev;
            text = dto.deleted ? null : dto.data;
            return true;
        }

        // localText null = no slot file. A slot file saved before the sync existed has number 0;
        // it counts as 1, so it can never lose to an empty slot of number 0 on the other side.
        public static SyncDecision MergeSlot(int localRevision, string localText, string cloudEnvelope)
        {
            int local = localText != null ? Math.Max(localRevision, 1) : localRevision;
            if (!TryReadSlotEnvelope(cloudEnvelope, out int cloud, out string cloudText))
            {
                if (localText == null && local == 0)
                    return SyncDecision.Nothing();
                return new SyncDecision(false, true, localText, local);
            }

            if (cloud > local)
                return new SyncDecision(!SameText(localText, cloudText), false, cloudText, cloud);
            if (local > cloud)
                return new SyncDecision(false, true, localText, local);
            if (SameText(localText, cloudText))
                return SyncDecision.Nothing(local);
            return new SyncDecision(false, true, localText, local + 1);
        }

        // Line endings and trailing blanks do not make two saves different.
        public static bool SameText(string a, string b)
        {
            if (a == null || b == null)
                return a == null && b == null;
            return a.Replace("\r\n", "\n").Trim() == b.Replace("\r\n", "\n").Trim();
        }
    }
}
