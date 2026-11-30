using System;
using System.Threading.Tasks;
using Unity.Services.Core;
using UnityEngine;

namespace Game.Client.Online
{
    // Retries one server call a few times on network-type failures, with a growing pause in
    // between. Cost guard: at most MaxAttempts tries per call, never a tight loop.
    public static class OnlineRetry
    {
        public const int MaxAttempts = 3;
        public const int FirstDelayMs = 1500;

        // Replaced by tests so retries do not wait.
        public static Func<int, Task> Delay = ms => Task.Delay(ms);

        public static async Task<T> RunAsync<T>(Func<Task<T>> call, string what)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    return await call();
                }
                catch (Exception e) when (attempt < MaxAttempts && IsTransient(e))
                {
                    int wait = FirstDelayMs * attempt;
                    Debug.LogWarning($"[Online] {what} 실패 ({attempt}/{MaxAttempts}), {wait}ms 뒤 다시 시도: {e.Message}");
                    await Delay(wait);
                }
            }
        }

        public static async Task RunAsync(Func<Task> call, string what)
        {
            await RunAsync(async () =>
            {
                await call();
                return true;
            }, what);
        }

        // Network trouble, timeouts, an unavailable service and rate limits are worth another
        // try; anything else (bad input, wrong password, a rejected request) is not.
        public static bool IsTransient(Exception e)
        {
            if (e is TransientOnlineException)
                return true;
            if (e is RequestFailedException r)
            {
                return r.ErrorCode == CommonErrorCodes.TransportError
                    || r.ErrorCode == CommonErrorCodes.Timeout
                    || r.ErrorCode == CommonErrorCodes.ServiceUnavailable
                    || r.ErrorCode == CommonErrorCodes.TooManyRequests;
            }
            return false;
        }
    }

    // A failure the fakes in tests (or a backend) mark as worth retrying.
    public class TransientOnlineException : Exception
    {
        public TransientOnlineException(string message) : base(message)
        {
        }
    }
}
