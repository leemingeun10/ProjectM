using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Game.Client.Save;
using UnityEngine;

namespace Game.Client.Online
{
    // Keeps the synced saves (SaveKeys) the same on the device and in Cloud Save.
    //
    // - After sign-in: one load of every key, merge each with CloudSyncRules, write the files the
    //   cloud won, then one save of every key the device won. Two server calls at most.
    // - During play: the stores save to the device first as before and raise SaveEvents; the
    //   changed keys are gathered for DebounceMs and uploaded together in one call.
    // Nothing is sent unless OnlineService.CanUseCloud (signed in on the right profile).
    public static class CloudSyncService
    {
        public const int DebounceMs = 2000;

        private static ICloudSaveBackend backend;
        private static readonly List<string> dirty = new List<string>();
        private static Task flushing;

        public static ICloudSaveBackend Backend
        {
            get => backend ??= new UgsCloudSaveBackend();
            set => backend = value;
        }

        // The player whose data was last merged; uploads wait until the current player has been.
        public static string SyncedPlayerId { get; private set; }

        public static bool IsSynced => SyncedPlayerId != null && SyncedPlayerId == OnlineService.PlayerId;

        // Replaced by tests so the debounce does not wait.
        public static Func<int, Task> Delay = ms => Task.Delay(ms);

        // Raised (on the main thread) after a merge that changed device files, so screens that
        // already read the saves can read them again.
        public static event Action DeviceChanged;

        // What the last merge did, for logs and checks.
        public static string LastReport { get; private set; } = "";

        // Merges device and cloud. Returns true when any device file changed.
        public static async Task<bool> SyncAsync()
        {
            if (!OnlineService.CanUseCloud)
                return false;

            string[] keys = SaveKeys.All();
            Dictionary<string, string> cloud = await OnlineRetry.RunAsync(() =>
            {
                OnlineCallCounter.CountCloudSave($"불러오기 ({keys.Length}개 키)");
                return Backend.LoadAsync(keys);
            }, "클라우드 세이브 불러오기");

            var upload = new Dictionary<string, string>();
            var report = new StringBuilder();
            bool changed = false;
            SaveEvents.Muted = true;
            try
            {
                foreach (string key in keys)
                {
                    cloud.TryGetValue(key, out string cloudText);
                    changed |= MergeOne(key, cloudText, upload, report);
                }
            }
            finally
            {
                SaveEvents.Muted = false;
            }

            if (upload.Count > 0)
                await Upload(upload, "동기화 올리기");

            SyncedPlayerId = OnlineService.PlayerId;
            LastReport = report.Length > 0 ? report.ToString().TrimEnd() : "변경 없음";
            Debug.Log($"[CloudSync] 동기화 완료 (기기 변경 {(changed ? "있음" : "없음")}, 올린 키 {upload.Count}개)\n{LastReport}");
            if (changed)
                DeviceChanged?.Invoke();
            return changed;
        }

        private static bool MergeOne(string key, string cloudText, Dictionary<string, string> upload, StringBuilder report)
        {
            string path = SaveLocation.PathFor(SaveKeys.FileName(key));
            string localText = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;

            int slot = SlotOf(key);
            SyncDecision d;
            if (slot > 0)
                d = CloudSyncRules.MergeSlot(SlotRevisionStore.Get(slot), localText, cloudText);
            else if (key == SaveKeys.Story)
                d = CloudSyncRules.MergeStory(localText, cloudText);
            else
                d = SyncDecision.Nothing();

            if (slot > 0 && d.Revision != SlotRevisionStore.Get(slot))
                SlotRevisionStore.Set(slot, d.Revision);
            if (d.WriteLocal)
            {
                if (d.Text != null)
                    File.WriteAllText(path, d.Text, new UTF8Encoding(false));
                else if (File.Exists(path))
                    File.Delete(path);
                report.AppendLine($"  {key}: 클라우드 → 기기");
            }
            if (d.Upload)
            {
                upload[key] = slot > 0 ? CloudSyncRules.SlotEnvelope(d.Revision, d.Text) : d.Text;
                report.AppendLine($"  {key}: 기기 → 클라우드");
            }
            return d.WriteLocal;
        }

        private static int SlotOf(string key)
        {
            for (int i = 1; i <= SaveKeys.SlotCount; i++)
            {
                if (key == SaveKeys.Slot(i))
                    return i;
            }
            return 0;
        }

        // The cloud value for a key as the device has it now.
        private static string LocalValue(string key)
        {
            string path = SaveLocation.PathFor(SaveKeys.FileName(key));
            string text = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null;
            int slot = SlotOf(key);
            if (slot > 0)
                return CloudSyncRules.SlotEnvelope(SlotRevisionStore.Get(slot), text);
            return text;
        }

        private static void OnWritten(string key)
        {
            if (!OnlineService.CanUseCloud || !IsSynced)
                return; // merged at the next sync instead
            if (Array.IndexOf(SaveKeys.All(), key) < 0)
                return; // server-owned (cultivation, PvP record): never uploaded by the client
            if (!dirty.Contains(key))
                dirty.Add(key);
            flushing ??= FlushLater();
        }

        private static async Task FlushLater()
        {
            try
            {
                await Delay(DebounceMs);
                var values = new Dictionary<string, string>();
                foreach (string key in dirty)
                {
                    string value = LocalValue(key);
                    if (value != null)
                        values[key] = value;
                }
                dirty.Clear();
                if (values.Count > 0 && OnlineService.CanUseCloud && IsSynced)
                    await Upload(values, "저장 올리기");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[CloudSync] 클라우드에 올리지 못했습니다. 다음 시작 때 다시 맞춥니다: {e.Message}");
            }
            finally
            {
                flushing = null;
            }
        }

        // Waits for an upload in progress (checks).
        public static Task Pending => flushing ?? Task.CompletedTask;

        private static Task Upload(Dictionary<string, string> values, string what)
        {
            return OnlineRetry.RunAsync(() =>
            {
                OnlineCallCounter.CountCloudSave($"{what} ({string.Join(", ", values.Keys)})");
                return Backend.SaveAsync(values);
            }, "클라우드 세이브 " + what);
        }

        // After a sign-out: nothing is uploaded until the next player has been merged.
        public static void ForgetPlayer()
        {
            SyncedPlayerId = null;
            dirty.Clear();
        }

        public static void Reset()
        {
            backend = null;
            dirty.Clear();
            flushing = null;
            SyncedPlayerId = null;
            LastReport = "";
            DeviceChanged = null;
            SaveEvents.Written -= OnWritten;
            SaveEvents.Written += OnWritten;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
