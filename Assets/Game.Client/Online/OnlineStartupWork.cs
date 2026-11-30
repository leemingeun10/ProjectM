using System;
using System.Collections;
using System.Threading.Tasks;
using Game.Client.Flow;
using UnityEngine;

namespace Game.Client.Online
{
    // The online part of the app-start loading screen: guest sign-in (and, once signed in, the
    // cloud save sync). Waits at most TimeoutSeconds; past that the game starts offline-first and
    // the work finishes in the background.
    public sealed class OnlineStartupWork : IStartupWork
    {
        public const float TimeoutSeconds = 10f;

        public static Func<Task> Work = RunAsync;

        // Sign-in, then (once per player per app session) the cloud save merge.
        public static async Task RunAsync()
        {
            if (!await OnlineService.StartAsync())
                return;
            if (CloudSyncService.IsSynced)
                return;
            await CloudSyncService.SyncAsync();
            await TrainingGate.RefreshStatusAsync();
        }

        public IEnumerator Prepare(Action<float> report)
        {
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
            if (!task.IsCompleted)
                Debug.LogWarning($"[Online] {TimeoutSeconds}초 안에 끝나지 않아 기기 세이브로 먼저 시작합니다.");
            else if (task.IsFaulted)
                Debug.LogWarning($"[Online] 시작 작업 실패: {task.Exception?.GetBaseException().Message}");
            report(1f);
        }
    }
}
