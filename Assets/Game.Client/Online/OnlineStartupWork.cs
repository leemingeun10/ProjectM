using System;
using System.Collections;
using System.Diagnostics;
using System.Threading.Tasks;
using Game.Client.Flow;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Client.Online
{
    // The online part of the app-start loading screen.
    //
    // The loading screen waits only for what the first screens read: sign-in and the cloud save
    // merge (story, slots). The server's training status (and other server reads) run behind,
    // after the loading screen; their results reach open screens through the store events
    // (CultivationStore.Saved, CloudSyncService.DeviceChanged). If the waited part takes longer
    // than TimeoutSeconds the game starts from the device saves and the merge lands later the
    // same way.
    public sealed class OnlineStartupWork : IStartupWork
    {
        public const float TimeoutSeconds = 15f;

        public static Func<Task> Work = RunAsync;
        public static Func<Task> Background = RunBackgroundAsync;

        // Timings of the last start, for the log and the checks (ms; -1 = not run).
        public static long SyncMs { get; private set; } = -1;
        public static long StatusMs { get; private set; } = -1;
        public static long WaitedMs { get; private set; } = -1;
        public static bool TimedOut { get; private set; }

        // The background part of the last start (checks wait on it).
        public static Task BackgroundTask { get; private set; } = Task.CompletedTask;

        // Sign-in, then (once per player per app session) the cloud save merge.
        public static async Task RunAsync()
        {
            if (!await OnlineService.StartAsync())
                return;
            if (CloudSyncService.IsSynced)
                return;
            var watch = Stopwatch.StartNew();
            await CloudSyncService.SyncAsync();
            SyncMs = watch.ElapsedMilliseconds;
        }

        // Both parts in a row (tests, and a sign-in to another account).
        public static async Task RunAllAsync()
        {
            await RunAsync();
            await Background();
        }

        // Server reads nothing on the first screens waits for.
        public static async Task RunBackgroundAsync()
        {
            if (!OnlineService.CanUseCloud)
                return;
            var watch = Stopwatch.StartNew();
            try
            {
                await TrainingGate.RefreshStatusAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Online] 단련 상태를 받지 못했습니다: {e.Message}");
            }
            StatusMs = watch.ElapsedMilliseconds;
            Debug.Log($"[Online] 시작 시간(뒤에서): 단련 상태 {StatusMs}ms");
        }

        public IEnumerator Prepare(Action<float> report)
        {
            var total = Stopwatch.StartNew();
            Task task;
            try
            {
                task = Work();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Online] 시작 작업 실패: {e.Message}");
                yield break;
            }

            float start = Time.realtimeSinceStartup;
            while (!task.IsCompleted && Time.realtimeSinceStartup - start < TimeoutSeconds)
            {
                report(Mathf.Clamp01((Time.realtimeSinceStartup - start) / TimeoutSeconds) * 0.9f);
                yield return null;
            }
            WaitedMs = total.ElapsedMilliseconds;
            TimedOut = !task.IsCompleted;
            if (TimedOut)
                Debug.LogWarning($"[Online] {TimeoutSeconds}초 안에 끝나지 않아 기기 세이브로 먼저 시작합니다. 끝나면 열린 화면에 반영합니다.");
            else if (task.IsFaulted)
                Debug.LogWarning($"[Online] 시작 작업 실패: {task.Exception?.GetBaseException().Message}");
            Debug.Log($"[Online] 시작 시간(로딩): 초기화 {OnlineService.InitMs}ms, 로그인 {OnlineService.SignInMs}ms, 동기화 {SyncMs}ms, 로딩에서 기다린 시간 {WaitedMs}ms");

            // The rest runs after the merge, without holding the loading screen.
            BackgroundTask = ContinueInBackground(task);
            report(1f);
        }

        private static async Task ContinueInBackground(Task waited)
        {
            try
            {
                await waited;
            }
            catch
            {
                return;
            }
            await Background();
        }

        public static void ResetTimings()
        {
            SyncMs = -1;
            StatusMs = -1;
            WaitedMs = -1;
            TimedOut = false;
            BackgroundTask = Task.CompletedTask;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => ResetTimings();
    }
}
