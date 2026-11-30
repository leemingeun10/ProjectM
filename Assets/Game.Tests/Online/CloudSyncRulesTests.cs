using Game.Client.Online;
using Game.Sim.Cultivation;
using Game.Sim.Pvp;
using NUnit.Framework;

namespace Game.Tests.Online
{
    // The cloud save merge rules (backend phase 1, step 2): progress never goes down.
    public class CloudSyncRulesTests
    {
        internal static string Story(int cleared, bool ending = false, string q1 = "")
            => "{\"version\":2,\"cleared\":" + cleared + ",\"answers\":[\"" + q1 + "\",\"\",\"\",\"\"],\"ending\":\"\",\"endingCleared\":" + (ending ? "true" : "false") + "}";

        internal static string Cultivation(int ext, int inner, int date)
            => CultivationJsonSerializer.Serialize(new CultivationStats(ext, inner, date));

        internal static string Pvp(int w, int l, int d) => PvpJsonSerializer.Serialize(new PvpRecord(w, l, d));

        // ---- Story ----

        [Test]
        public void StoryRank_CountsClearedStagesAndTheEnding()
        {
            Assert.AreEqual(5, CloudSyncRules.StoryRank(Story(5)));
            Assert.AreEqual(6, CloudSyncRules.StoryRank(Story(5, ending: true)));
            Assert.AreEqual(0, CloudSyncRules.StoryRank("{\"version\":1,\"cleared\":9,\"flag\":0}"), "old v1 save reads as fresh");
            Assert.IsNull(CloudSyncRules.StoryRank(null));
            Assert.IsNull(CloudSyncRules.StoryRank("not json"));
            Assert.IsNull(CloudSyncRules.StoryRank("{\"version\":7,\"cleared\":1}"));
            Assert.IsNull(CloudSyncRules.StoryRank("{\"version\":2,\"cleared\":-1}"));
        }

        [Test]
        public void Story_MoreProgressWins_EitherWay()
        {
            SyncDecision cloudAhead = CloudSyncRules.MergeStory(Story(2), Story(7));
            Assert.IsTrue(cloudAhead.WriteLocal);
            Assert.IsFalse(cloudAhead.Upload);
            Assert.AreEqual(Story(7), cloudAhead.Text);

            SyncDecision deviceAhead = CloudSyncRules.MergeStory(Story(7), Story(2));
            Assert.IsFalse(deviceAhead.WriteLocal);
            Assert.IsTrue(deviceAhead.Upload);
            Assert.AreEqual(Story(7), deviceAhead.Text);
        }

        [Test]
        public void Story_TheEndingCountsAsOneMore()
        {
            SyncDecision d = CloudSyncRules.MergeStory(Story(20), Story(20, ending: true));
            Assert.IsTrue(d.WriteLocal);
        }

        [Test]
        public void Story_NewDeviceTakesTheCloud_EmptyCloudTakesTheDevice()
        {
            SyncDecision newPhone = CloudSyncRules.MergeStory(null, Story(4));
            Assert.IsTrue(newPhone.WriteLocal);
            Assert.AreEqual(Story(4), newPhone.Text);

            SyncDecision firstUpload = CloudSyncRules.MergeStory(Story(4), null);
            Assert.IsTrue(firstUpload.Upload);
            Assert.IsFalse(firstUpload.WriteLocal);

            Assert.IsTrue(CloudSyncRules.MergeStory(null, null).IsNothing);
        }

        [Test]
        public void Story_UnreadableSideCountsAsNothing()
        {
            Assert.IsTrue(CloudSyncRules.MergeStory("{broken", Story(3)).WriteLocal);
            Assert.IsTrue(CloudSyncRules.MergeStory(Story(3), "{broken").Upload);
        }

        [Test]
        public void Story_TieKeepsTheDevice()
        {
            Assert.IsTrue(CloudSyncRules.MergeStory(Story(3), Story(3)).IsNothing);
            Assert.IsTrue(CloudSyncRules.MergeStory(Story(3).Replace(",", ",\n") + "\n", Story(3).Replace(",", ",\r\n")).IsNothing, "line endings only");
            SyncDecision differentAnswers = CloudSyncRules.MergeStory(Story(3, q1: "power"), Story(3, q1: "life"));
            Assert.IsFalse(differentAnswers.WriteLocal);
            Assert.IsTrue(differentAnswers.Upload);
        }

        // ---- Cultivation ----

        [Test]
        public void Cultivation_EachNumberTakesTheLarger()
        {
            SyncDecision d = CloudSyncRules.MergeCultivation(Cultivation(30, 10, 20261128), Cultivation(20, 40, 20261130));
            Assert.IsTrue(d.WriteLocal);
            Assert.IsTrue(d.Upload);
            CultivationStats merged = CloudSyncRules.ReadCultivation(d.Text).Value;
            Assert.AreEqual(30, merged.ExternalPower);
            Assert.AreEqual(40, merged.InternalPower);
            Assert.AreEqual(20261130, merged.LastTrainingDate);
        }

        [Test]
        public void Cultivation_NeverGoesDown()
        {
            SyncDecision d = CloudSyncRules.MergeCultivation(Cultivation(50, 50, 20261130), Cultivation(0, 0, 0));
            Assert.IsFalse(d.WriteLocal);
            Assert.IsTrue(d.Upload);
            Assert.IsTrue(CloudSyncRules.MergeCultivation(Cultivation(5, 5, 20261101), Cultivation(5, 5, 20261101)).IsNothing);
        }

        [Test]
        public void Cultivation_RestoredFromTheCloudOnANewDevice()
        {
            SyncDecision d = CloudSyncRules.MergeCultivation(null, Cultivation(10, 0, 20261130));
            Assert.IsTrue(d.WriteLocal);
            Assert.IsFalse(d.Upload);
            Assert.AreEqual(10, CloudSyncRules.ReadCultivation(d.Text).Value.ExternalPower);
        }

        // ---- PvP ----

        [Test]
        public void Pvp_EachCountTakesTheLarger()
        {
            SyncDecision d = CloudSyncRules.MergePvp(Pvp(3, 1, 0), Pvp(2, 4, 1));
            PvpRecord merged = CloudSyncRules.ReadPvp(d.Text).Value;
            Assert.AreEqual(3, merged.Wins);
            Assert.AreEqual(4, merged.Losses);
            Assert.AreEqual(1, merged.Draws);
            Assert.IsTrue(d.WriteLocal);
            Assert.IsTrue(d.Upload);
            Assert.IsTrue(CloudSyncRules.MergePvp(null, null).IsNothing);
        }

        // ---- Technique slots ----

        [Test]
        public void SlotEnvelope_RoundTrips()
        {
            string env = CloudSyncRules.SlotEnvelope(4, "{\"version\":1}");
            Assert.IsTrue(CloudSyncRules.TryReadSlotEnvelope(env, out int rev, out string text));
            Assert.AreEqual(4, rev);
            Assert.AreEqual("{\"version\":1}", text);

            Assert.IsTrue(CloudSyncRules.TryReadSlotEnvelope(CloudSyncRules.SlotEnvelope(5, null), out rev, out text));
            Assert.AreEqual(5, rev);
            Assert.IsNull(text, "deleted slot");

            Assert.IsFalse(CloudSyncRules.TryReadSlotEnvelope("garbage", out _, out _));
            Assert.IsFalse(CloudSyncRules.TryReadSlotEnvelope(null, out _, out _));
        }

        [Test]
        public void Slot_LargerSaveNumberWins()
        {
            SyncDecision cloudNewer = CloudSyncRules.MergeSlot(2, "A", CloudSyncRules.SlotEnvelope(5, "B"));
            Assert.IsTrue(cloudNewer.WriteLocal);
            Assert.AreEqual("B", cloudNewer.Text);
            Assert.AreEqual(5, cloudNewer.Revision);

            SyncDecision deviceNewer = CloudSyncRules.MergeSlot(6, "A", CloudSyncRules.SlotEnvelope(5, "B"));
            Assert.IsTrue(deviceNewer.Upload);
            Assert.IsFalse(deviceNewer.WriteLocal);
            Assert.AreEqual("A", deviceNewer.Text);
            Assert.AreEqual(6, deviceNewer.Revision);
        }

        [Test]
        public void Slot_NewerDeleteWins()
        {
            SyncDecision d = CloudSyncRules.MergeSlot(2, "A", CloudSyncRules.SlotEnvelope(3, null));
            Assert.IsTrue(d.WriteLocal);
            Assert.IsNull(d.Text);
        }

        [Test]
        public void Slot_NewDeviceTakesTheCloudSlot()
        {
            SyncDecision d = CloudSyncRules.MergeSlot(0, null, CloudSyncRules.SlotEnvelope(3, "B"));
            Assert.IsTrue(d.WriteLocal);
            Assert.AreEqual("B", d.Text);
            Assert.AreEqual(3, d.Revision);
        }

        [Test]
        public void Slot_FileFromBeforeTheSyncNeverLosesToAnEmptySlot()
        {
            SyncDecision d = CloudSyncRules.MergeSlot(0, "A", CloudSyncRules.SlotEnvelope(0, null));
            Assert.IsFalse(d.WriteLocal);
            Assert.IsTrue(d.Upload);
            Assert.AreEqual(1, d.Revision);

            SyncDecision first = CloudSyncRules.MergeSlot(0, "A", null);
            Assert.IsTrue(first.Upload);
            Assert.AreEqual(1, first.Revision);
        }

        [Test]
        public void Slot_TieWithDifferentContentKeepsTheDeviceWithANewNumber()
        {
            SyncDecision d = CloudSyncRules.MergeSlot(3, "A", CloudSyncRules.SlotEnvelope(3, "B"));
            Assert.IsFalse(d.WriteLocal);
            Assert.IsTrue(d.Upload);
            Assert.AreEqual(4, d.Revision);

            Assert.IsTrue(CloudSyncRules.MergeSlot(3, "A", CloudSyncRules.SlotEnvelope(3, "A")).IsNothing);
            Assert.IsTrue(CloudSyncRules.MergeSlot(0, null, null).IsNothing);
        }
    }
}
