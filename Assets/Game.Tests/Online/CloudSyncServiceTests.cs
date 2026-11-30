using System;
using System.IO;
using System.Threading.Tasks;
using Game.Client.Cultivation;
using Game.Client.Online;
using Game.Client.Save;
using Game.Client.Story;
using Game.Sim.Cultivation;
using NUnit.Framework;

namespace Game.Tests.Online
{
    // The cloud save sync over the real save stores in a verify folder, with fake backends.
    public class CloudSyncServiceTests
    {
        private string previousRoot;
        private string verifyRoot;
        private Func<int, Task> previousRetryDelay;
        private Func<int, Task> previousSyncDelay;
        private FakeAuthBackend auth;
        private FakeCloudSaveBackend cloud;
        private TaskCompletionSource<bool> debounce;

        [SetUp]
        public void SetUp()
        {
            previousRoot = SaveLocation.VerifyRoot;
            verifyRoot = Path.Combine(Path.GetTempPath(), "ProjectM_SyncTest_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = verifyRoot;
            previousRetryDelay = OnlineRetry.Delay;
            previousSyncDelay = CloudSyncService.Delay;
            OnlineRetry.Delay = _ => Task.CompletedTask;
            debounce = new TaskCompletionSource<bool>();
            CloudSyncService.Delay = _ => debounce.Task;
            OnlineService.Reset();
            CloudSyncService.Reset();
            OnlineCallCounter.Reset();
            auth = new FakeAuthBackend();
            cloud = new FakeCloudSaveBackend();
            OnlineService.Backend = auth;
            CloudSyncService.Backend = cloud;
            TrainingGate.Reset();
            TrainingGate.Backend = new FakeTrainingBackend();
        }

        [TearDown]
        public void TearDown()
        {
            OnlineService.Reset();
            CloudSyncService.Reset();
            TrainingGate.Reset();
            OnlineRetry.Delay = previousRetryDelay;
            CloudSyncService.Delay = previousSyncDelay;
            SaveLocation.VerifyRoot = previousRoot;
            if (Directory.Exists(verifyRoot))
                Directory.Delete(verifyRoot, true);
        }

        private static void Wait(Task task)
        {
            Assert.IsTrue(task.IsCompleted, "fakes complete synchronously");
            task.GetAwaiter().GetResult();
        }

        private void SignInAndSync()
        {
            Wait(OnlineStartupWork.RunAsync());
        }

        private static string Local(string key)
        {
            string path = SaveLocation.PathFor(SaveKeys.FileName(key));
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private static void WriteLocal(string key, string text)
            => File.WriteAllText(SaveLocation.PathFor(SaveKeys.FileName(key)), text);

        [Test]
        public void NewDevice_RestoresEverythingFromTheCloud()
        {
            cloud.Data[SaveKeys.Story] = CloudSyncRulesTests.Story(6);
            cloud.Data[SaveKeys.Cultivation] = CloudSyncRulesTests.Cultivation(10, 20, 20261130);
            cloud.Data[SaveKeys.PvpRecord] = CloudSyncRulesTests.Pvp(1, 2, 0);
            cloud.Data[SaveKeys.Slot(2)] = CloudSyncRules.SlotEnvelope(4, "{\"slot\":2}");

            SignInAndSync();

            Assert.AreEqual(6, CloudSyncRules.StoryRank(Local(SaveKeys.Story)));
            CultivationStats stats = CultivationStore.Load();
            Assert.AreEqual(10, stats.ExternalPower);
            Assert.AreEqual(20, stats.InternalPower);
            Assert.AreEqual("{\"slot\":2}", Local(SaveKeys.Slot(2)));
            Assert.AreEqual(4, SlotRevisionStore.Get(2));
            Assert.AreEqual(1, cloud.Loads);
            Assert.AreEqual(0, cloud.Saves, "nothing for the cloud to learn");
            Assert.AreEqual(1, OnlineCallCounter.CloudSave);
        }

        [Test]
        public void FirstSync_UploadsTheDeviceSavesInOneCall()
        {
            WriteLocal(SaveKeys.Story, CloudSyncRulesTests.Story(3));
            WriteLocal(SaveKeys.Cultivation, CloudSyncRulesTests.Cultivation(0, 100, 20261127));
            WriteLocal(SaveKeys.Slot(1), "{\"slot\":1}");

            SignInAndSync();

            Assert.AreEqual(1, cloud.Saves);
            CollectionAssert.AreEquivalent(new[] { SaveKeys.Story, SaveKeys.Cultivation, SaveKeys.Slot(1) }, cloud.SavedKeys[0]);
            Assert.IsTrue(CloudSyncRules.TryReadSlotEnvelope(cloud.Data[SaveKeys.Slot(1)], out int rev, out string text));
            Assert.AreEqual(1, rev);
            Assert.AreEqual("{\"slot\":1}", text);
            Assert.AreEqual(2, OnlineCallCounter.CloudSave, "one load, one save");
        }

        [Test]
        public void Sync_NeverLowersTheDeviceProgress()
        {
            WriteLocal(SaveKeys.Story, CloudSyncRulesTests.Story(9));
            cloud.Data[SaveKeys.Story] = CloudSyncRulesTests.Story(2);

            SignInAndSync();

            Assert.AreEqual(9, CloudSyncRules.StoryRank(Local(SaveKeys.Story)));
            Assert.AreEqual(9, CloudSyncRules.StoryRank(cloud.Data[SaveKeys.Story]));
        }

        [Test]
        public void Offline_TouchesNeitherSide()
        {
            OnlineService.ForceOffline = true;
            cloud.Data[SaveKeys.Story] = CloudSyncRulesTests.Story(6);

            SignInAndSync();

            Assert.IsNull(Local(SaveKeys.Story));
            Assert.AreEqual(0, cloud.Loads);
        }

        [Test]
        public void WrongProfile_TouchesNeitherSide()
        {
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex("인증 프로필"));
            auth.ProfileOverride = "default";
            cloud.Data[SaveKeys.Story] = CloudSyncRulesTests.Story(6);

            SignInAndSync();
            Wait(CloudSyncService.SyncAsync());

            Assert.AreEqual(0, cloud.Loads);
            Assert.AreEqual(0, cloud.Saves);
        }

        [Test]
        public void SavesDuringPlay_AreGatheredIntoOneUpload()
        {
            SignInAndSync();
            Assert.AreEqual(0, cloud.Saves);

            CultivationStore.Save(new CultivationStats(10, 0, 20261130));
            WriteLocal(SaveKeys.Story, CloudSyncRulesTests.Story(1));
            SaveEvents.Raise(SaveKeys.Story);
            CultivationStore.Save(new CultivationStats(10, 10, 20261130));
            Assert.AreEqual(0, cloud.Saves, "waiting out the debounce");

            debounce.SetResult(true);
            Wait(CloudSyncService.Pending);

            Assert.AreEqual(1, cloud.Saves);
            CollectionAssert.AreEquivalent(new[] { SaveKeys.Cultivation, SaveKeys.Story }, cloud.SavedKeys[0]);
            Assert.AreEqual(10, CloudSyncRules.ReadCultivation(cloud.Data[SaveKeys.Cultivation]).Value.InternalPower);
        }

        [Test]
        public void SlotSaves_RaiseTheSaveNumber()
        {
            SignInAndSync();
            Assert.AreEqual(0, SlotRevisionStore.Get(3));
            WriteLocal(SaveKeys.Slot(3), "{}");
            SlotRevisionStore.Bump(3);
            SaveEvents.Raise(SaveKeys.Slot(3));
            debounce.SetResult(true);
            Wait(CloudSyncService.Pending);

            Assert.IsTrue(CloudSyncRules.TryReadSlotEnvelope(cloud.Data[SaveKeys.Slot(3)], out int rev, out _));
            Assert.AreEqual(1, rev);
        }

        [Test]
        public void SavesBeforeTheSync_WaitForTheMerge()
        {
            CultivationStore.Save(new CultivationStats(10, 0, 20261130));
            Assert.AreEqual(0, cloud.Saves);
            Assert.AreEqual(0, cloud.Loads);
        }

        [Test]
        public void SoundSettingsAndOldProgress_AreNotSynced()
        {
            CollectionAssert.DoesNotContain(SaveKeys.All(), "audio_settings");
            CollectionAssert.DoesNotContain(SaveKeys.All(), "progress");
            Assert.AreEqual(8, SaveKeys.All().Length);
        }
    }
}
