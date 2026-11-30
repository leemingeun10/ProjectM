using System;
using System.IO;
using System.Threading.Tasks;
using Game.Client.Online;
using Game.Client.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Online
{
    // Guest sign-in (backend phase 1, step 1), with a fake backend: no network in EditMode.
    public class OnlineServiceTests
    {
        private string previousRoot;
        private string verifyRoot;
        private Func<int, Task> previousDelay;

        [SetUp]
        public void SetUp()
        {
            previousRoot = SaveLocation.VerifyRoot;
            previousDelay = OnlineRetry.Delay;
            OnlineRetry.Delay = _ => Task.CompletedTask;
            OnlineService.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            OnlineService.Reset();
            OnlineRetry.Delay = previousDelay;
            SaveLocation.VerifyRoot = previousRoot;
            if (verifyRoot != null && Directory.Exists(verifyRoot))
                Directory.Delete(verifyRoot, true);
            verifyRoot = null;
        }

        private void EnterVerifyMode()
        {
            verifyRoot = Path.Combine(Path.GetTempPath(), "ProjectM_OnlineTest_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = verifyRoot;
        }

        private static bool Run(Task<bool> task)
        {
            Assert.IsTrue(task.IsCompleted, "the fake backend completes synchronously");
            return task.GetAwaiter().GetResult();
        }

        [Test]
        public void ProfileRules_VerifyModeUsesItsOwnProfile()
        {
            Assert.AreEqual("verify", AuthProfileRules.ProfileFor(true));
            Assert.AreEqual("default", AuthProfileRules.ProfileFor(false));
            Assert.AreNotEqual(AuthProfileRules.ProfileFor(true), AuthProfileRules.ProfileFor(false));
            Assert.AreEqual("development", AuthProfileRules.EnvironmentName);
        }

        [Test]
        public void ProfileRules_VerifyModeRejectsEveryOtherProfile()
        {
            Assert.IsTrue(AuthProfileRules.IsSafeProfile("verify", verifyMode: true));
            Assert.IsFalse(AuthProfileRules.IsSafeProfile("default", verifyMode: true));
            Assert.IsFalse(AuthProfileRules.IsSafeProfile(null, verifyMode: true));
            Assert.IsFalse(AuthProfileRules.IsSafeProfile("", verifyMode: true));
            Assert.IsTrue(AuthProfileRules.IsSafeProfile("default", verifyMode: false));
            Assert.IsFalse(AuthProfileRules.IsSafeProfile("verify", verifyMode: false));
        }

        [Test]
        public void VerifyMode_SignsInOnTheVerifyProfileInDevelopment()
        {
            EnterVerifyMode();
            var fake = new FakeAuthBackend();
            OnlineService.Backend = fake;

            Assert.IsTrue(Run(OnlineService.StartAsync()));
            Assert.AreEqual("verify", fake.InitializedProfile);
            Assert.AreEqual("development", fake.InitializedEnvironment);
            Assert.AreEqual(OnlineState.Online, OnlineService.State);
            Assert.IsTrue(OnlineService.CanUseCloud);
        }

        [Test]
        public void PlayerMode_SignsInOnTheDefaultProfile()
        {
            SaveLocation.VerifyRoot = null;
            var fake = new FakeAuthBackend();
            OnlineService.Backend = fake;

            Assert.IsTrue(Run(OnlineService.StartAsync()));
            Assert.AreEqual("default", fake.InitializedProfile);
            Assert.AreEqual(1, fake.AnonymousSignIns);
        }

        [Test]
        public void VerifyMode_OnAnotherProfile_NeverSignsInAndBlocksCloud()
        {
            EnterVerifyMode();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("인증 프로필"));
            var fake = new FakeAuthBackend { ProfileOverride = "default" };
            OnlineService.Backend = fake;

            Assert.IsFalse(Run(OnlineService.StartAsync()));
            Assert.AreEqual(0, fake.AnonymousSignIns);
            Assert.AreEqual(OnlineState.Offline, OnlineService.State);
            Assert.IsFalse(OnlineService.CanUseCloud);
        }

        [Test]
        public void CanUseCloud_TurnsOffWhenTheProfileChangesUnderneath()
        {
            EnterVerifyMode();
            var fake = new FakeAuthBackend();
            OnlineService.Backend = fake;
            Run(OnlineService.StartAsync());
            Assert.IsTrue(OnlineService.CanUseCloud);

            fake.ProfileOverride = "default";
            Assert.IsFalse(OnlineService.CanUseCloud);
        }

        [Test]
        public void ForceOffline_SkipsTheSignIn()
        {
            var fake = new FakeAuthBackend();
            OnlineService.Backend = fake;
            OnlineService.ForceOffline = true;

            Assert.IsFalse(Run(OnlineService.StartAsync()));
            Assert.AreEqual(0, fake.InitializeCalls);
            Assert.AreEqual(OnlineState.Offline, OnlineService.State);
            Assert.IsFalse(OnlineService.CanUseCloud);
        }

        [Test]
        public void SignInFailure_GoesOfflineAfterThreeTries()
        {
            var fake = new FakeAuthBackend { FailSignIns = 10 };
            OnlineService.Backend = fake;

            Assert.IsFalse(Run(OnlineService.StartAsync()));
            Assert.AreEqual(OnlineRetry.MaxAttempts, fake.AnonymousSignIns);
            Assert.AreEqual(OnlineState.Offline, OnlineService.State);
        }

        [Test]
        public void TransientFailure_IsRetriedThenSucceeds()
        {
            var fake = new FakeAuthBackend { FailSignIns = 2 };
            OnlineService.Backend = fake;

            Assert.IsTrue(Run(OnlineService.StartAsync()));
            Assert.AreEqual(3, fake.AnonymousSignIns);
            Assert.AreEqual(OnlineState.Online, OnlineService.State);
        }

        [Test]
        public void NonTransientFailure_IsNotRetried()
        {
            var fake = new FakeAuthBackend { FailSignIns = 1, FailWith = () => new InvalidOperationException("bad request") };
            OnlineService.Backend = fake;

            Assert.IsFalse(Run(OnlineService.StartAsync()));
            Assert.AreEqual(1, fake.AnonymousSignIns);
        }

        [Test]
        public void StartAsync_SignsInOncePerSession()
        {
            var fake = new FakeAuthBackend();
            OnlineService.Backend = fake;
            Task<bool> first = OnlineService.StartAsync();
            Task<bool> second = OnlineService.StartAsync();

            Assert.AreSame(first, second);
            Assert.AreEqual(1, fake.AnonymousSignIns);
        }

        [Test]
        public void Changed_IsRaisedOnEveryStateChange()
        {
            var fake = new FakeAuthBackend();
            OnlineService.Backend = fake;
            int changes = 0;
            OnlineService.Changed += () => changes++;
            Run(OnlineService.StartAsync());

            Assert.AreEqual(2, changes, "Connecting, then Online");
        }

        [Test]
        public void StatusWords()
        {
            Assert.AreEqual("온라인", OnlineText.Status(OnlineState.Online));
            Assert.AreEqual("오프라인", OnlineText.Status(OnlineState.Offline));
            Assert.AreEqual("연결 중…", OnlineText.Status(OnlineState.Connecting));
        }
    }
}
