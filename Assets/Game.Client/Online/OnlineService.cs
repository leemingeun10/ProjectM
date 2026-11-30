using System;
using System.Threading.Tasks;
using Game.Client.Save;
using UnityEngine;

namespace Game.Client.Online
{
    public enum OnlineState
    {
        NotStarted,
        Connecting,
        Online,
        Offline,
    }

    // The app's connection to Unity Gaming Services: guest sign-in at start, and the state the
    // rest of the game asks before any cloud call. Failing or offline is normal: the game then
    // carries on with the device saves.
    public static class OnlineService
    {
#if UNITY_EDITOR
        // Editor-session key for checks: set it (to "1") before entering Play and the sign-in is
        // skipped as if the network were down.
        public const string ForceOfflineSessionKey = "ProjectM.ForceOffline";
#endif

        private static IAuthBackend backend;
        private static Task<bool> starting;

        public static IAuthBackend Backend
        {
            get => backend ??= new UgsAuthBackend();
            set => backend = value;
        }

        public static OnlineState State { get; private set; } = OnlineState.NotStarted;

        // The profile asked for at start (see AuthProfileRules).
        public static string Profile { get; private set; }

        // When set, StartAsync goes straight to Offline (checks of the offline path).
        public static bool ForceOffline { get; set; }

        public static bool IsOnline => State == OnlineState.Online;

        public static string PlayerId => IsOnline ? Backend.PlayerId : null;

        // How long the last start took, for the start-up timing log (ms; -1 = not run).
        public static long InitMs { get; private set; } = -1;
        public static long SignInMs { get; private set; } = -1;

        // Raised on every state change (on the main thread).
        public static event Action Changed;

        // True only when signed in on the profile this mode is allowed to use. Every cloud call
        // checks this first, so verify mode can never reach the player's real account.
        public static bool CanUseCloud
            => IsOnline && Backend.IsSignedIn && AuthProfileRules.IsSafeProfile(Backend.ActiveProfile, SaveLocation.IsVerifyMode);

        // Signs in once per app session; later calls return the same task.
        public static Task<bool> StartAsync()
        {
            if (starting == null)
                starting = Start();
            return starting;
        }

        private static async Task<bool> Start()
        {
            bool verify = SaveLocation.IsVerifyMode;
            Profile = AuthProfileRules.ProfileFor(verify);
            SetState(OnlineState.Connecting);
            if (ForceOffline)
            {
                Debug.Log("[Online] 오프라인 흉내: 로그인을 건너뜁니다.");
                SetState(OnlineState.Offline);
                return false;
            }

            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                await Backend.InitializeAsync(Profile, AuthProfileRules.EnvironmentName);
                InitMs = watch.ElapsedMilliseconds;
                watch.Restart();
                if (!AuthProfileRules.IsSafeProfile(Backend.ActiveProfile, verify))
                {
                    Debug.LogError($"[Online] 인증 프로필이 '{Backend.ActiveProfile}'라서 로그인하지 않습니다 (필요: '{Profile}').");
                    SetState(OnlineState.Offline);
                    return false;
                }

                if (!Backend.IsSignedIn)
                    await OnlineRetry.RunAsync(() => Backend.SignInAnonymouslyAsync(), "게스트 로그인");
                SignInMs = watch.ElapsedMilliseconds;

                Debug.Log($"[Online] 로그인 완료 (프로필 {Backend.ActiveProfile}, 환경 {AuthProfileRules.EnvironmentName}, "
                    + $"{(Backend.Username != null ? "아이디 " + Backend.Username : "게스트")}, 플레이어 {Backend.PlayerId})");
                SetState(OnlineState.Online);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Online] 로그인 실패, 기기 세이브로 진행합니다: {e.Message}");
                SetState(OnlineState.Offline);
                return false;
            }
        }

        // The signed-in player changed without a state change (a username was linked).
        public static void NotifyChanged() => Changed?.Invoke();

        internal static void SetState(OnlineState state)
        {
            if (State == state)
                return;
            State = state;
            Changed?.Invoke();
        }

        // Tests and the start of each Play session.
        public static void Reset()
        {
            backend = null;
            starting = null;
            State = OnlineState.NotStarted;
            Profile = null;
            ForceOffline = false;
            InitMs = -1;
            SignInMs = -1;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Reset();
#if UNITY_EDITOR
            ForceOffline = UnityEditor.SessionState.GetString(ForceOfflineSessionKey, "") == "1";
            if (ForceOffline)
                Debug.Log("[Online] 확인용 오프라인 모드입니다.");
#endif
        }
    }
}
