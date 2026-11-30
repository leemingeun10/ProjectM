using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Game.Client.Online;
using Game.Client.Pvp;
using Game.Client.Save;
using Game.Client.Technique;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Pvp;
using Game.Sim.Technique;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Tests.Online
{
    internal sealed class FakePvpServer : IPvpServer
    {
        public string LastEntry;
        public int EntryCalls;
        public int SparCalls;
        public int StatusCalls;
        public PvpEntryResponse NextEntry = new PvpEntryResponse { accepted = true, reason = "ok", name = "청풍 검객 42" };
        public PvpSparResponse NextSpar;
        public PvpStatusResponse NextStatus = new PvpStatusResponse { hasEntry = false, name = "청풍 검객 42" };

        public Task<PvpEntryResponse> SetEntryAsync(string techniqueJson)
        {
            EntryCalls++;
            LastEntry = techniqueJson;
            return Task.FromResult(NextEntry);
        }

        public Task<PvpSparResponse> SparAsync()
        {
            SparCalls++;
            return Task.FromResult(NextSpar);
        }

        public Task<PvpStatusResponse> GetStatusAsync()
        {
            StatusCalls++;
            return Task.FromResult(NextStatus);
        }

        // A battle as the server would answer it: two battle-unit techniques and their judgement.
        public static PvpSparResponse Battle(ulong seedA, ulong seedB, string kind = "player")
        {
            string a = Serialize(AiTechniqueGenerator.Generate(AiDifficulty.Normal, seedA));
            string b = Serialize(AiTechniqueGenerator.Generate(AiDifficulty.Hard, seedB));
            BattleResult r = BattleSimulator.Simulate(TechniqueJsonSerializer.Deserialize(a).steps, TechniqueJsonSerializer.Deserialize(b).steps,
                CombatStats.Default, CombatStats.Default);
            return new PvpSparResponse
            {
                ok = true, reason = "ok", outcome = r.Outcome.ToString(), finalHpA = r.FinalHpA, finalHpB = r.FinalHpB,
                myTechnique = a, opponentTechnique = b, opponentName = "백운 협객 17", opponentKind = kind,
                wins = r.Outcome == BattleOutcome.WinA ? 1 : 0, losses = r.Outcome == BattleOutcome.WinB ? 1 : 0, draws = r.Outcome == BattleOutcome.Draw ? 1 : 0,
            };
        }

        private static string Serialize(IReadOnlyList<TechniqueStep> steps)
        {
            var b = new TechniqueBuilder { InternalPower = int.MaxValue };
            foreach (TechniqueStep s in steps)
                b.TryAddStep(s.IsCounter, s.Stroke, s.RawPoints, s.HiddenTechniqueId, s.HiddenMove);
            return TechniqueJsonSerializer.Serialize(b);
        }
    }

    // 비무 through the server (backend phase 2), with fake backends: no network.
    public class PvpGateTests
    {
        private string previousRoot;
        private string verifyRoot;
        private Func<int, Task> previousRetryDelay;
        private FakePvpServer server;
        private FakeCloudSaveBackend cloud;

        [SetUp]
        public void SetUp()
        {
            previousRoot = SaveLocation.VerifyRoot;
            verifyRoot = Path.Combine(Path.GetTempPath(), "ProjectM_PvpTest_" + Guid.NewGuid().ToString("N"));
            SaveLocation.VerifyRoot = verifyRoot;
            previousRetryDelay = OnlineRetry.Delay;
            OnlineRetry.Delay = _ => Task.CompletedTask;
            OnlineService.Reset();
            CloudSyncService.Reset();
            TrainingGate.Reset();
            PvpGate.Reset();
            OnlineCallCounter.Reset();
            OnlineService.Backend = new FakeAuthBackend();
            cloud = new FakeCloudSaveBackend();
            CloudSyncService.Backend = cloud;
            TrainingGate.Backend = new FakeTrainingBackend();
            server = new FakePvpServer();
            PvpGate.Server = server;
        }

        [TearDown]
        public void TearDown()
        {
            OnlineService.Reset();
            CloudSyncService.Reset();
            TrainingGate.Reset();
            PvpGate.Reset();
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

        private static void SaveSlot(int slot)
        {
            var b = new TechniqueBuilder();
            foreach (TechniqueStep s in AiTechniqueGenerator.Generate(AiDifficulty.Easy, 7UL))
                b.TryAddStep(s.IsCounter, s.Stroke, s.RawPoints);
            TechniqueSlotStore.Save(slot, b);
        }

        [Test]
        public void Offline_EverythingIsLockedAndNothingIsSent()
        {
            OnlineService.ForceOffline = true;
            GoOnline();
            SaveSlot(1);

            Assert.IsFalse(PvpGate.CanSpar);
            Assert.IsFalse(Result(PvpGate.SetEntryAsync(1)).accepted);
            Assert.AreEqual(PvpFailure.NeedsOnline, Result(PvpGate.SparAsync()).failure);
            Wait(PvpGate.RefreshStatusAsync());
            Assert.AreEqual(0, server.EntryCalls + server.SparCalls + server.StatusCalls);
        }

        [Test]
        public void SetEntry_SendsTheSlotAsSaved()
        {
            GoOnline();
            SaveSlot(2);
            (bool accepted, string message) = Result(PvpGate.SetEntryAsync(2));

            Assert.IsTrue(accepted);
            Assert.AreEqual(File.ReadAllText(TechniqueSlotStore.GetFilePath(2)), server.LastEntry);
            Assert.IsTrue(PvpGate.HasEntry);
            Assert.AreEqual("청풍 검객 42", PvpGate.EntryName);
            StringAssert.Contains("청풍 검객 42", message);
        }

        [Test]
        public void SetEntry_RefusalsAreExplainedInKorean()
        {
            GoOnline();
            SaveSlot(1);
            foreach (string reason in new[] { "too_long", "counter_limit", "turn_count", "hidden_cost", "hidden_shape", "out_of_frame", "unreadable", "busy" })
            {
                server.NextEntry = new PvpEntryResponse { accepted = false, reason = reason };
                (bool accepted, string message) = Result(PvpGate.SetEntryAsync(1));
                Assert.IsFalse(accepted, reason);
                StringAssert.IsMatch("[가-힣]", message, reason);
            }
            Assert.AreEqual("길이 제한(12cm)을 넘는 획이 있습니다.", PvpGate.EntryRefusal("too_long"));
            Assert.AreEqual("카운터는 2번까지만 쓸 수 있습니다.", PvpGate.EntryRefusal("counter_limit"));
        }

        [Test]
        public void SetEntry_EmptySlot_SendsNothing()
        {
            GoOnline();
            Assert.IsFalse(Result(PvpGate.SetEntryAsync(4)).accepted);
            Assert.AreEqual(0, server.EntryCalls);
        }

        [Test]
        public void Spar_ReplaysTheServersTwoTechniques_AndAgrees()
        {
            GoOnline();
            for (ulong seed = 1; seed <= 8; seed++)
            {
                server.NextSpar = FakePvpServer.Battle(seed, seed * 31);
                (PvpMatch match, PvpFailure failure) = Result(PvpGate.SparAsync());
                Assert.AreEqual(PvpFailure.None, failure);
                Assert.IsTrue(match.ReplayMatchesServer, $"seed {seed}");
                Assert.AreEqual(server.NextSpar.outcome, match.Replay.Outcome.ToString());
                Assert.AreEqual(10, match.MySteps.Count);
                Assert.AreEqual("백운 협객 17", match.OpponentName);
            }
            Assert.AreEqual(8, server.SparCalls);
            Assert.AreEqual(8, OnlineCallCounter.CloudCode - 1, "8 battles (+ the training status)");
        }

        [Test]
        public void Spar_AReplayThatDisagrees_KeepsTheServersResult()
        {
            GoOnline();
            PvpSparResponse r = FakePvpServer.Battle(3, 9);
            r.finalHpB = r.finalHpB + 7;
            r.outcome = r.outcome == "WinA" ? "WinB" : "WinA";
            server.NextSpar = r;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("재생 결과가 서버와 다릅니다"));

            (PvpMatch match, _) = Result(PvpGate.SparAsync());

            Assert.IsFalse(match.ReplayMatchesServer);
            Assert.AreEqual(r.outcome, match.ServerOutcome.ToString());
        }

        [Test]
        public void Spar_WithoutAnEntry()
        {
            GoOnline();
            server.NextSpar = new PvpSparResponse { ok = false, reason = "no_entry" };
            Assert.AreEqual(PvpFailure.NoEntry, Result(PvpGate.SparAsync()).failure);
            Assert.IsFalse(PvpGate.HasEntry);
            Assert.IsTrue(PvpGate.StatusKnown);
        }

        [Test]
        public void Record_ComesFromTheServer_AndIsNeverUploaded()
        {
            File.WriteAllText(LocalFakePvpBackend.FilePath, PvpJsonSerializer.Serialize(new PvpRecord(40, 0, 0)));
            GoOnline();
            Assert.AreEqual(0, cloud.Saves, "the device's old record is not taken up");

            server.NextStatus = new PvpStatusResponse { hasEntry = true, name = "x", wins = 0, losses = 0, draws = 0 };
            Wait(PvpGate.RefreshStatusAsync());
            Assert.AreEqual(0, PvpGate.CachedRecord().Wins, "server record starts from 0");

            server.NextSpar = FakePvpServer.Battle(5, 11);
            Result(PvpGate.SparAsync());
            PvpRecord cached = PvpGate.CachedRecord();
            Assert.AreEqual(1, cached.Wins + cached.Losses + cached.Draws);
            Assert.AreEqual(0, cloud.Saves);
            Assert.IsFalse(cloud.Data.ContainsKey(SaveKeys.PvpRecord));
        }

        [Test]
        public void Status_IsOneCall()
        {
            GoOnline();
            server.NextStatus = new PvpStatusResponse { hasEntry = true, name = "유수 낭인 33", wins = 2, losses = 1, draws = 0 };
            Wait(PvpGate.RefreshStatusAsync());
            Assert.AreEqual(1, server.StatusCalls);
            Assert.IsTrue(PvpGate.HasEntry);
            Assert.AreEqual(2, PvpGate.CachedRecord().Wins);
        }
    }
}
