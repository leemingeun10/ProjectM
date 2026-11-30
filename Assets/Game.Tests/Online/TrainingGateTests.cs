using System;
using System.IO;
using System.Threading.Tasks;
using Game.Client.Cultivation;
using Game.Client.Online;
using Game.Client.Save;
using Game.Sim.Cultivation;
using NUnit.Framework;

namespace Game.Tests.Online
{
    // The daily training through the server (backend phase 1, step 3), with fake backends.
    public class TrainingGateTests
    {
        private string previousRoot;
        private string verifyRoot;
        private Func<int, Task> previousRetryDelay;
        private FakeTrainingBackend server;
        private FakeCloudSaveBackend cloud;

        [SetUp]
        public void SetUp()
        {
            previousRoot = SaveLocation.VerifyRoot;
            verifyRoot = Path.Combine(Path.GetTempPath(), "ProjectM_TrainingTest_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = verifyRoot;
            previousRetryDelay = OnlineRetry.Delay;
            OnlineRetry.Delay = _ => Task.CompletedTask;
            OnlineService.Reset();
            CloudSyncService.Reset();
            TrainingGate.Reset();
            OnlineCallCounter.Reset();
            var auth = new FakeAuthBackend();
            OnlineService.Backend = auth;
            cloud = new FakeCloudSaveBackend();
            CloudSyncService.Backend = cloud;
            server = new FakeTrainingBackend { Player = () => auth.PlayerId };
            TrainingGate.Backend = server;
        }

        [TearDown]
        public void TearDown()
        {
            OnlineService.Reset();
            CloudSyncService.Reset();
            TrainingGate.Reset();
            OnlineRetry.Delay = previousRetryDelay;
            SaveLocation.VerifyRoot = previousRoot;
            if (Directory.Exists(verifyRoot))
                Directory.Delete(verifyRoot, true);
        }

        private static T Result<T>(Task<T> task)
        {
            Assert.IsTrue(task.IsCompleted, "fakes complete synchronously");
            return task.GetAwaiter().GetResult();
        }

        private static void Wait(Task task)
        {
            Assert.IsTrue(task.IsCompleted, "fakes complete synchronously");
            task.GetAwaiter().GetResult();
        }

        private void GoOnline() => Wait(OnlineStartupWork.RunAllAsync());

        [Test]
        public void Availability_Rules()
        {
            var fresh = default(CultivationStats);
            var trained = new CultivationStats(10, 0, 20261130);
            Assert.AreEqual(TrainingAvailability.NeedsOnline, TrainingGate.Availability(false, fresh, 20261130));
            Assert.AreEqual(TrainingAvailability.NeedsOnline, TrainingGate.Availability(false, trained, 20261130));
            Assert.AreEqual(TrainingAvailability.Available, TrainingGate.Availability(true, fresh, 20261130));
            Assert.AreEqual(TrainingAvailability.TrainedToday, TrainingGate.Availability(true, trained, 20261130));
            Assert.AreEqual(TrainingAvailability.Available, TrainingGate.Availability(true, trained, 20261201));
        }

        [Test]
        public void Startup_AsksTheServerForItsDay()
        {
            server.ServerToday = 20261201;
            GoOnline();
            Assert.AreEqual(1, server.StatusCalls);
            Assert.AreEqual(20261201, TrainingGate.ServerToday);
            Assert.AreEqual(20261201, TrainingGate.Today);
        }

        [Test]
        public void Offline_LocksTrainingWithoutCallingTheServer()
        {
            OnlineService.ForceOffline = true;
            GoOnline();

            Assert.AreEqual(TrainingAvailability.NeedsOnline, TrainingGate.Current(CultivationStore.Load()));
            TrainingOutcome outcome = Result(TrainingGate.TrainAsync(external: true));
            Assert.AreEqual(TrainingOutcomeKind.NeedsOnline, outcome.Kind);
            Assert.AreEqual(0, server.TrainCalls);
            Assert.AreEqual(0, CultivationStore.Load().ExternalPower);
        }

        [Test]
        public void Training_TakesTheServerResultIntoTheDeviceSave()
        {
            GoOnline();
            TrainingOutcome outcome = Result(TrainingGate.TrainAsync(external: false));

            Assert.AreEqual(TrainingOutcomeKind.Trained, outcome.Kind);
            Assert.AreEqual(10, outcome.After.InternalPower);
            CultivationStats saved = CultivationStore.Load();
            Assert.AreEqual(10, saved.InternalPower);
            Assert.AreEqual(20261130, saved.LastTrainingDate);
            Assert.AreEqual(TrainingAvailability.TrainedToday, TrainingGate.Current(saved));
            Assert.AreEqual(0, cloud.Saves, "the server stored it; the device does not upload it again");
        }

        [Test]
        public void SecondTrainingTheSameServerDay_IsRefused()
        {
            GoOnline();
            Result(TrainingGate.TrainAsync(external: false));
            TrainingOutcome second = Result(TrainingGate.TrainAsync(external: true));

            Assert.AreEqual(TrainingOutcomeKind.AlreadyTrained, second.Kind);
            Assert.AreEqual(0, CultivationStore.Load().ExternalPower);
            Assert.AreEqual(10, CultivationStore.Load().InternalPower);
        }

        [Test]
        public void ChangingTheDeviceDate_DoesNotOpenAnotherTraining()
        {
            // Trained today on the server; the device's own date says another day (as if the
            // clock were moved). The day shown and judged is the server's.
            GoOnline();
            Result(TrainingGate.TrainAsync(external: false));
            CultivationStore.Save(new CultivationStats(0, 10, 20261129));

            Assert.AreEqual(20261130, TrainingGate.Today);
            TrainingOutcome again = Result(TrainingGate.TrainAsync(external: false));
            Assert.AreEqual(TrainingOutcomeKind.AlreadyTrained, again.Kind);
            Assert.AreEqual(10, CultivationStore.Load().InternalPower);
            Assert.AreEqual(20261130, CultivationStore.Load().LastTrainingDate);
        }

        [Test]
        public void NextServerDay_OpensTrainingAgain()
        {
            GoOnline();
            Result(TrainingGate.TrainAsync(external: false));
            server.ServerToday = 20261201;
            TrainingOutcome next = Result(TrainingGate.TrainAsync(external: false));

            Assert.AreEqual(TrainingOutcomeKind.Trained, next.Kind);
            Assert.AreEqual(20, CultivationStore.Load().InternalPower);
        }

        [Test]
        public void ServerRecord_ReplacesTheDeviceCopyEvenWhenLower()
        {
            // A device copy raised by hand does not survive the next start.
            server.SetRecord("guest-1", new CultivationStats(10, 20, 20261129));
            CultivationStore.Save(new CultivationStats(500, 500, 20261129));
            GoOnline();

            CultivationStats local = CultivationStore.Load();
            Assert.AreEqual(10, local.ExternalPower);
            Assert.AreEqual(20, local.InternalPower);
            Assert.AreEqual(0, server.ImportCalls, "a record exists: nothing to import");
        }

        [Test]
        public void DeviceStats_AreImportedOnceWhenTheServerHasNoRecord()
        {
            CultivationStore.Save(new CultivationStats(0, 100, 20261127));
            GoOnline();

            Assert.AreEqual(1, server.ImportCalls);
            Assert.AreEqual(100, server.Server.InternalPower);
            Assert.AreEqual(100, CultivationStore.Load().InternalPower);
        }

        [Test]
        public void RefusedImport_TheDeviceFollowsTheServer()
        {
            CultivationStore.Save(new CultivationStats(15, 0, 20261127));
            GoOnline();

            Assert.AreEqual(1, server.ImportCalls);
            Assert.IsFalse(server.HasRecord("guest-1"));
            Assert.AreEqual(0, CultivationStore.Load().ExternalPower);
        }

        [Test]
        public void EmptyDevice_ImportsNothing()
        {
            GoOnline();
            Assert.AreEqual(0, server.ImportCalls);
        }

        [Test]
        public void ServerDown_TrainsNothingAndIsNotRetried()
        {
            GoOnline();
            server.Throw = true;
            TrainingOutcome outcome = Result(TrainingGate.TrainAsync(external: true));

            Assert.AreEqual(TrainingOutcomeKind.Failed, outcome.Kind);
            Assert.AreEqual(1, server.TrainCalls);
            Assert.AreEqual(0, CultivationStore.Load().ExternalPower);
        }

        [Test]
        public void ServerCalls_AreCounted()
        {
            GoOnline();
            Result(TrainingGate.TrainAsync(external: true));
            Assert.AreEqual(2, OnlineCallCounter.CloudCode, "status + train");
            Assert.AreEqual(1, OnlineCallCounter.CloudSave, "the sync's load");
        }
    }
}
