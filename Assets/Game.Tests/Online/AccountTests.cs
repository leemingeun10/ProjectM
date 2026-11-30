using System;
using System.IO;
using System.Threading.Tasks;
using Game.Client.Cultivation;
using Game.Client.Online;
using Game.Client.Save;
using Game.Sim.Cultivation;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.Online
{
    // Username / password on top of the guest account, with fake backends in a verify folder.
    public class AccountTests
    {
        private const string Password = "Test-pass1";

        private string previousRoot;
        private string verifyRoot;
        private Func<int, Task> previousRetryDelay;
        private FakeAuthBackend auth;
        private FakeCloudSaveBackend cloud;
        private FakeTrainingBackend server;

        [SetUp]
        public void SetUp()
        {
            previousRoot = SaveLocation.VerifyRoot;
            verifyRoot = Path.Combine(Path.GetTempPath(), "ProjectM_AccountTest_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = verifyRoot;
            previousRetryDelay = OnlineRetry.Delay;
            OnlineRetry.Delay = _ => Task.CompletedTask;
            OnlineService.Reset();
            CloudSyncService.Reset();
            TrainingGate.Reset();
            AccountService.Reset();
            auth = new FakeAuthBackend();
            OnlineService.Backend = auth;
            cloud = new FakeCloudSaveBackend { Player = () => auth.PlayerId };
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
            AccountService.Reset();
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

        private void Start() => Wait(OnlineStartupWork.RunAllAsync());

        private static void WriteLocal(string key, string text) => File.WriteAllText(SaveLocation.PathFor(SaveKeys.FileName(key)), text);

        private static string Local(string key)
        {
            string path = SaveLocation.PathFor(SaveKeys.FileName(key));
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        // ---- Rules ----

        [Test]
        public void Username_FollowsUnityRules()
        {
            Assert.IsNull(AccountRules.CheckUsername("abc"));
            Assert.IsNull(AccountRules.CheckUsername("a.b-c@d_e"));
            Assert.IsNull(AccountRules.CheckUsername(new string('a', 20)));
            Assert.AreEqual("아이디를 입력하세요.", AccountRules.CheckUsername(""));
            Assert.AreEqual("아이디는 3~20자로 정하세요.", AccountRules.CheckUsername("ab"));
            Assert.AreEqual("아이디는 3~20자로 정하세요.", AccountRules.CheckUsername(new string('a', 21)));
            Assert.AreEqual("아이디에는 영문, 숫자와 . - @ _ 만 쓸 수 있습니다.", AccountRules.CheckUsername("검객123"));
            Assert.IsNotNull(AccountRules.CheckUsername("has space"));
            Assert.IsNotNull(AccountRules.CheckUsername("a+b"));
        }

        [Test]
        public void Password_FollowsUnityRules()
        {
            Assert.IsNull(AccountRules.CheckPassword("Abcdef1!"));
            Assert.IsNull(AccountRules.CheckPassword("Aa1!" + new string('x', 26)));
            Assert.AreEqual("비밀번호를 입력하세요.", AccountRules.CheckPassword(null));
            Assert.AreEqual("비밀번호는 8~30자로 정하세요.", AccountRules.CheckPassword("Ab1!"));
            Assert.AreEqual("비밀번호는 8~30자로 정하세요.", AccountRules.CheckPassword("Aa1!" + new string('x', 27)));
            Assert.AreEqual("비밀번호에 영문 대문자를 하나 이상 넣으세요.", AccountRules.CheckPassword("abcdef1!"));
            Assert.AreEqual("비밀번호에 영문 소문자를 하나 이상 넣으세요.", AccountRules.CheckPassword("ABCDEF1!"));
            Assert.AreEqual("비밀번호에 숫자를 하나 이상 넣으세요.", AccountRules.CheckPassword("Abcdefg!"));
            Assert.AreEqual("비밀번호에 기호(예: ! @ # $)를 하나 이상 넣으세요.", AccountRules.CheckPassword("Abcdefg1"));
            Assert.IsNotNull(AccountRules.CheckPassword("Abc def1!"), "no spaces");
            Assert.IsNotNull(AccountRules.CheckPassword("Abcdef1!한"), "no Hangul");
        }

        [Test]
        public void ServerErrors_AreToldApart()
        {
            // Wrong username or password: the server says which.
            Assert.AreEqual(AccountError.WrongCredentials, AccountRules.Classify(AccountOperation.SignIn, 10002, "Invalid username or password"));
            Assert.AreEqual(AccountError.WrongCredentials, AccountRules.Classify(AccountOperation.SignIn, 51, "WRONG_USERNAME_PASSWORD"));
            // What the development server really sent (title WRONG_USERNAME_PASSWORD, which the
            // SDK passes on as Unknown = 0).
            Assert.AreEqual(AccountError.WrongCredentials, AccountRules.Classify(AccountOperation.SignIn, 0, "Invalid username or password"));
            // Taken username.
            Assert.AreEqual(AccountError.UsernameTaken, AccountRules.Classify(AccountOperation.Create, 10003, "username already exists"));
            Assert.AreEqual(AccountError.UsernameTaken, AccountRules.Classify(AccountOperation.Create, 58, ""));
            // Network.
            Assert.AreEqual(AccountError.Network, AccountRules.Classify(AccountOperation.SignIn, 1, "Network Error: Cannot resolve destination host"));
            Assert.AreEqual(AccountError.Network, AccountRules.Classify(AccountOperation.Create, 2, "timeout"));
            // Everything else is a server problem, never the password.
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.SignIn, 10002, "invalid environment name provided"));
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.SignIn, 10002, null));
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.Create, 10002, "invalid environment name provided"));
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.SignIn, 3, "service unavailable"));
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.SignIn, 50, "too many requests"));
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.SignIn, 0, "unknown"));
            Assert.AreEqual(AccountError.ServerProblem, AccountRules.Classify(AccountOperation.SignIn, 10003, "exists"));

            Assert.AreEqual("아이디 또는 비밀번호가 맞지 않습니다.", AccountRules.Message(AccountError.WrongCredentials));
            Assert.AreEqual("이미 있는 아이디입니다. 다른 아이디를 정하세요.", AccountRules.Message(AccountError.UsernameTaken));
            Assert.AreEqual("네트워크에 연결할 수 없습니다. 연결을 확인하고 다시 시도하세요.", AccountRules.Message(AccountError.Network));
            Assert.AreEqual("서버 문제로 처리하지 못했습니다. 잠시 뒤 다시 시도하세요.", AccountRules.Message(AccountError.ServerProblem));
            foreach (AccountError e in (AccountError[])Enum.GetValues(typeof(AccountError)))
            {
                if (e != AccountError.None)
                    StringAssert.IsMatch("[가-힣]", AccountRules.Message(e), e.ToString());
            }
        }

        // ---- Create ----

        [Test]
        public void Create_KeepsTheGuestPlayerAndItsProgress()
        {
            WriteLocal(SaveKeys.Story, CloudSyncRulesTests.Story(4));
            Start();
            string guest = auth.PlayerId;

            AccountResult r = Result(AccountService.CreateAsync("verify_p1", Password));

            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(guest, auth.PlayerId, "same player: the guest's data is the account's");
            Assert.AreEqual("verify_p1", AccountService.Username);
            Assert.AreEqual(4, CloudSyncRules.StoryRank(cloud.For(guest)[SaveKeys.Story]));
        }

        [Test]
        public void Create_RefusesBadInputBeforeAnyCall()
        {
            Start();
            AccountResult r = Result(AccountService.CreateAsync("ab", Password));
            Assert.IsFalse(r.Ok);
            Assert.AreEqual("아이디는 3~20자로 정하세요.", r.Message);
            AccountResult weak = Result(AccountService.CreateAsync("verify_p1", "password"));
            Assert.IsFalse(weak.Ok);
            CollectionAssert.DoesNotContain(auth.Log, "link verify_p1");
        }

        [Test]
        public void Create_UsernameTaken()
        {
            auth.Accounts["verify_p1"] = ("Other-pass1", "someone");
            Start();
            AccountResult r = Result(AccountService.CreateAsync("verify_p1", Password));
            Assert.AreEqual(AccountError.UsernameTaken, r.Error);
            Assert.AreEqual("이미 있는 아이디입니다. 다른 아이디를 정하세요.", r.Message);
        }

        [Test]
        public void Create_Offline_NeedsOnline()
        {
            OnlineService.ForceOffline = true;
            Start();
            AccountResult r = Result(AccountService.CreateAsync("verify_p1", Password));
            Assert.AreEqual(AccountError.NeedsOnline, r.Error);
        }

        [Test]
        public void Create_OnTheWrongProfile_IsRefused()
        {
            Start();
            auth.ProfileOverride = "default";
            AccountResult r = Result(AccountService.CreateAsync("verify_p1", Password));
            Assert.AreEqual(AccountError.WrongProfile, r.Error);
            CollectionAssert.DoesNotContain(auth.Log, "link verify_p1");
        }

        // ---- Sign in ----

        [Test]
        public void SignIn_OnANewDevice_RestoresProgressAndTraining()
        {
            // The account (player "acc") on another phone: 6 stages, 내공 20.
            auth.Accounts["verify_p1"] = (Password, "acc");
            cloud.For("acc")[SaveKeys.Story] = CloudSyncRulesTests.Story(6);
            server.SetRecord("acc", new CultivationStats(0, 20, 20261129));
            Start(); // this phone: a fresh guest

            AccountResult r = Result(AccountService.SignInAsync("verify_p1", Password));

            Assert.IsTrue(r.Ok, r.Message);
            Assert.IsTrue(r.DeviceChanged);
            Assert.AreEqual("acc", OnlineService.PlayerId);
            Assert.AreEqual(6, CloudSyncRules.StoryRank(Local(SaveKeys.Story)));
            Assert.AreEqual(20, CultivationStore.Load().InternalPower);
        }

        [Test]
        public void SignIn_WithProgressOnTheDevice_MergesTheStoryAndTakesTheAccountsTraining()
        {
            auth.Accounts["verify_p1"] = (Password, "acc");
            cloud.For("acc")[SaveKeys.Story] = CloudSyncRulesTests.Story(3);
            server.SetRecord("acc", new CultivationStats(0, 20, 20261129));
            WriteLocal(SaveKeys.Story, CloudSyncRulesTests.Story(8));
            Start(); // the guest trains on this phone first
            Assert.AreEqual(TrainingOutcomeKind.Trained, Result(TrainingGate.TrainAsync(external: true)).Kind);

            Result(AccountService.SignInAsync("verify_p1", Password));

            Assert.AreEqual(8, CloudSyncRules.StoryRank(Local(SaveKeys.Story)));
            Assert.AreEqual(8, CloudSyncRules.StoryRank(cloud.For("acc")[SaveKeys.Story]));
            // Training belongs to the server record of the signed-in player: the account's.
            CultivationStats local = CultivationStore.Load();
            Assert.AreEqual(0, local.ExternalPower);
            Assert.AreEqual(20, local.InternalPower);
            Assert.AreEqual(10, server.RecordOf("guest-1").ExternalPower, "the guest's own record stays on the server");
        }

        [Test]
        public void SignIn_RefusesAPasswordThatBreaksTheRulesBeforeAnyCall()
        {
            auth.Accounts["verify_p1"] = (Password, "acc");
            Start();
            AccountResult r = Result(AccountService.SignInAsync("verify_p1", "abc"));
            Assert.AreEqual("비밀번호는 8~30자로 정하세요.", r.Message);
            CollectionAssert.DoesNotContain(auth.Log, "signin verify_p1");
            CollectionAssert.DoesNotContain(auth.Log, "signout False");
        }

        [Test]
        public void SignIn_WrongPassword_KeepsTheGuest()
        {
            auth.Accounts["verify_p1"] = (Password, "acc");
            Start();
            string guest = auth.PlayerId;

            AccountResult r = Result(AccountService.SignInAsync("verify_p1", "Wrong-pass1"));

            Assert.AreEqual(AccountError.WrongCredentials, r.Error);
            Assert.AreEqual("아이디 또는 비밀번호가 맞지 않습니다.", r.Message);
            Assert.AreEqual(guest, auth.PlayerId, "the guest is signed in again");
            Assert.AreEqual(OnlineState.Online, OnlineService.State);
        }

        [Test]
        public void SignOut_ThenSignInWithAnEmptyDevice_RestoresEverything()
        {
            // The Play check, with fakes: create the account, train, sign out, empty the device
            // saves, sign in again with the same username.
            WriteLocal(SaveKeys.Story, CloudSyncRulesTests.Story(2));
            Start();
            Assert.IsTrue(Result(AccountService.CreateAsync("verify_p1", Password)).Ok);
            Assert.AreEqual(TrainingOutcomeKind.Trained, Result(TrainingGate.TrainAsync(external: false)).Kind);

            AccountService.SignOut();
            Assert.IsTrue(AccountService.SignedOut);
            Assert.AreEqual(OnlineState.Offline, OnlineService.State);
            Assert.IsFalse(OnlineService.CanUseCloud);
            foreach (string key in SaveKeys.All())
            {
                string path = SaveLocation.PathFor(SaveKeys.FileName(key));
                if (File.Exists(path))
                    File.Delete(path);
            }

            AccountResult r = Result(AccountService.SignInAsync("verify_p1", Password));

            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(2, CloudSyncRules.StoryRank(Local(SaveKeys.Story)));
            Assert.AreEqual(10, CultivationStore.Load().InternalPower);
            Assert.AreEqual(TrainingAvailability.TrainedToday, TrainingGate.Current(CultivationStore.Load()));
        }

        [Test]
        public void Password_IsNeverWrittenToTheSaveFolder()
        {
            Start();
            Result(AccountService.CreateAsync("verify_p1", Password));
            AccountService.SignOut();
            Result(AccountService.SignInAsync("verify_p1", Password));
            foreach (string file in Directory.GetFiles(verifyRoot, "*", SearchOption.AllDirectories))
                StringAssert.DoesNotContain(Password, File.ReadAllText(file), file);
        }

        [Test]
        public void SignOut_IsIgnoredOnTheWrongProfile()
        {
            Start();
            auth.ProfileOverride = "default";
            AccountService.SignOut();
            Assert.IsFalse(AccountService.SignedOut);
            CollectionAssert.DoesNotContain(auth.Log, "signout True");
        }
    }
}
