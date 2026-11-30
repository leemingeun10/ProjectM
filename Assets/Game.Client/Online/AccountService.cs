using System;
using System.Threading.Tasks;
using Game.Client.Save;
using Unity.Services.Core;
using UnityEngine;

namespace Game.Client.Online
{
    // A backend that already knows what went wrong (e.g. the test fake) throws this.
    public class AccountException : Exception
    {
        public readonly AccountError Error;

        public AccountException(AccountError error) : base(error.ToString())
        {
            Error = error;
        }
    }

    public readonly struct AccountResult
    {
        public readonly AccountError Error;
        public readonly string Message;
        // True when the sign-in brought another player's data onto the device (the screens
        // should start over from the merged saves).
        public readonly bool DeviceChanged;

        public AccountResult(AccountError error, string message, bool deviceChanged = false)
        {
            Error = error;
            Message = message;
            DeviceChanged = deviceChanged;
        }

        public bool Ok => Error == AccountError.None && Message == null;

        public static AccountResult Success(bool deviceChanged = false) => new AccountResult(AccountError.None, null, deviceChanged);

        public static AccountResult Fail(AccountError error) => new AccountResult(error, AccountRules.Message(error));

        public static AccountResult Invalid(string message) => new AccountResult(AccountError.None, message);
    }

    // Username / password on top of the guest account. The password only passes through to the
    // SDK: it is never stored, logged or kept by this code; staying signed in is the SDK's
    // session token. Every call checks the profile like the cloud calls do, so verify mode only
    // ever creates or uses test accounts on the "verify" profile.
    public static class AccountService
    {
        public static bool IsSignedIn => OnlineService.IsOnline && OnlineService.Backend.IsSignedIn;

        // The linked username, or null for a guest (or when signed out).
        public static string Username => IsSignedIn ? OnlineService.Backend.Username : null;

        // Signed out by the player this session (offline until the next sign-in).
        public static bool SignedOut { get; private set; }

        // "계정 만들기": link a username and password to the signed-in guest. The player id stays
        // the same, so everything the guest has (device and cloud) becomes the account's.
        public static async Task<AccountResult> CreateAsync(string username, string password)
        {
            string invalid = AccountRules.CheckUsername(username) ?? AccountRules.CheckPassword(password);
            if (invalid != null)
                return AccountResult.Invalid(invalid);
            if (!OnlineService.CanUseCloud)
                return AccountResult.Fail(ProfileProblem() ? AccountError.WrongProfile : AccountError.NeedsOnline);
            if (OnlineService.Backend.Username != null)
                return AccountResult.Fail(AccountError.AlreadyLinked);

            try
            {
                await OnlineService.Backend.AddUsernamePasswordAsync(username, password);
            }
            catch (Exception e)
            {
                return Failure(AccountOperation.Create, e);
            }
            Debug.Log($"[Account] 아이디 연결 완료: {username} (플레이어 {OnlineService.PlayerId})");
            OnlineService.NotifyChanged();
            return AccountResult.Success();
        }

        // "로그인" (e.g. on another phone): sign in to the account, then merge the device's saves
        // with the account's cloud saves by the never-lose-progress rules and upload the result.
        // If the sign-in fails, the previous guest is signed in again from its session token.
        public static async Task<AccountResult> SignInAsync(string username, string password)
        {
            // Same rules as when the account was made: a password that breaks them cannot be
            // right, so it is refused here without a request.
            string invalid = AccountRules.CheckUsername(username) ?? AccountRules.CheckPassword(password);
            if (invalid != null)
                return AccountResult.Invalid(invalid);
            IAuthBackend auth = OnlineService.Backend;
            if (auth.ActiveProfile == null)
                return AccountResult.Fail(AccountError.NeedsOnline);
            if (!AuthProfileRules.IsSafeProfile(auth.ActiveProfile, SaveLocation.IsVerifyMode))
                return AccountResult.Fail(AccountError.WrongProfile);

            bool wasSignedIn = auth.IsSignedIn;
            if (wasSignedIn)
                auth.SignOut(clearCredentials: false);
            try
            {
                await auth.SignInWithUsernamePasswordAsync(username, password);
            }
            catch (Exception e)
            {
                AccountResult failed = Failure(AccountOperation.SignIn, e);
                if (wasSignedIn)
                    await RestorePreviousAsync();
                return failed;
            }

            SignedOut = false;
            Debug.Log($"[Account] 로그인 완료: {username} (플레이어 {auth.PlayerId})");
            OnlineService.SetState(OnlineState.Online);
            OnlineService.NotifyChanged();
            bool changed = false;
            try
            {
                changed = await CloudSyncService.SyncAsync();
                await TrainingGate.RefreshStatusAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Account] 로그인 후 동기화 실패, 다음 시작 때 다시 맞춥니다: {e.Message}");
            }
            return AccountResult.Success(changed);
        }

        // "로그아웃": forgets the session token, so the next start is a new guest unless the player
        // signs in again. The device saves stay as they are.
        public static void SignOut()
        {
            IAuthBackend auth = OnlineService.Backend;
            if (auth.ActiveProfile == null || !AuthProfileRules.IsSafeProfile(auth.ActiveProfile, SaveLocation.IsVerifyMode))
                return;
            if (auth.IsSignedIn)
                auth.SignOut(clearCredentials: true);
            SignedOut = true;
            CloudSyncService.ForgetPlayer();
            Debug.Log("[Account] 로그아웃했습니다.");
            OnlineService.SetState(OnlineState.Offline);
        }

        private static async Task RestorePreviousAsync()
        {
            try
            {
                await OnlineService.Backend.SignInAnonymouslyAsync();
                OnlineService.SetState(OnlineState.Online);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Account] 이전 계정으로 돌아가지 못했습니다: {e.Message}");
                OnlineService.SetState(OnlineState.Offline);
            }
        }

        private static bool ProfileProblem()
            => OnlineService.IsOnline && !AuthProfileRules.IsSafeProfile(OnlineService.Backend.ActiveProfile, SaveLocation.IsVerifyMode);

        private static AccountResult Failure(AccountOperation operation, Exception e)
        {
            AccountError error = e is RequestFailedException r ? AccountRules.Classify(operation, r.ErrorCode, r.Message) : ClassifyOther(operation, e);
            // The message never carries the password (the SDK's messages do not include it).
            Debug.LogWarning($"[Account] {(operation == AccountOperation.Create ? "아이디 연결" : "로그인")} 실패 ({error}): {e.Message}");
            return AccountResult.Fail(error);
        }

        private static AccountError ClassifyOther(AccountOperation operation, Exception e)
        {
            if (e is AccountException a)
                return a.Error;
            return e is TransientOnlineException ? AccountError.Network : AccountError.ServerProblem;
        }

        public static void Reset() => SignedOut = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset();
    }
}
