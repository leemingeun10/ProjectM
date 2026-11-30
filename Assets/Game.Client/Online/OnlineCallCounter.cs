using UnityEngine;

namespace Game.Client.Online
{
    // Counts the billable server calls (Cloud Code and Cloud Save) made in this app session and
    // logs each one, so a Play check can report how many it made. Sign-in calls are not counted.
    public static class OnlineCallCounter
    {
        public static int CloudSave { get; private set; }
        public static int CloudCode { get; private set; }
        public static int Total => CloudSave + CloudCode;

        public static void CountCloudSave(string what)
        {
            CloudSave++;
            Debug.Log($"[Online] 서버 호출 #{Total} (Cloud Save): {what}");
        }

        public static void CountCloudCode(string what)
        {
            CloudCode++;
            Debug.Log($"[Online] 서버 호출 #{Total} (Cloud Code): {what}");
        }

        public static void Reset()
        {
            CloudSave = 0;
            CloudCode = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
