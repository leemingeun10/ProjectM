using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Client.Online;

namespace Game.Tests.Online
{
    // In-memory IAuthBackend: no network. Every method completes synchronously, so tests can read
    // a task's result straight away.
    internal sealed class FakeAuthBackend : IAuthBackend
    {
        public string InitializedProfile;
        public string InitializedEnvironment;
        public int InitializeCalls;
        public int AnonymousSignIns;
        // Forces ActiveProfile to this value whatever was asked for (a misconfigured SDK).
        public string ProfileOverride;
        // Number of anonymous sign-ins that throw before one succeeds; FailWith decides how.
        public int FailSignIns;
        public Func<Exception> FailWith = () => new TransientOnlineException("network down");
        public string NextPlayerId = "guest-1";

        // username -> (password, player id): accounts known to the fake server.
        public readonly Dictionary<string, (string password, string playerId)> Accounts = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Log = new List<string>();

        public string ActiveProfile => ProfileOverride ?? InitializedProfile;
        public bool IsSignedIn { get; private set; }
        public string PlayerId { get; private set; }
        public string Username { get; private set; }

        public Task InitializeAsync(string profile, string environment)
        {
            InitializeCalls++;
            InitializedProfile = profile;
            InitializedEnvironment = environment;
            return Task.CompletedTask;
        }

        public Task SignInAnonymouslyAsync()
        {
            AnonymousSignIns++;
            Log.Add("anonymous");
            if (FailSignIns > 0)
            {
                FailSignIns--;
                return Task.FromException(FailWith());
            }
            IsSignedIn = true;
            PlayerId = NextPlayerId;
            return Task.CompletedTask;
        }

        public Task AddUsernamePasswordAsync(string username, string password)
        {
            Log.Add("link " + username);
            if (!IsSignedIn)
                return Task.FromException(new InvalidOperationException("not signed in"));
            if (Accounts.ContainsKey(username))
                return Task.FromException(new FakeAuthException(FakeAuthError.UsernameTaken));
            Accounts[username] = (password, PlayerId);
            Username = username;
            return Task.CompletedTask;
        }

        public Task SignInWithUsernamePasswordAsync(string username, string password)
        {
            Log.Add("signin " + username);
            if (!Accounts.TryGetValue(username, out var account) || account.password != password)
                return Task.FromException(new FakeAuthException(FakeAuthError.WrongCredentials));
            IsSignedIn = true;
            PlayerId = account.playerId;
            Username = username;
            return Task.CompletedTask;
        }

        public void SignOut(bool clearCredentials)
        {
            Log.Add("signout " + clearCredentials);
            IsSignedIn = false;
            PlayerId = null;
            Username = null;
        }
    }

    internal enum FakeAuthError
    {
        UsernameTaken,
        WrongCredentials,
    }

    internal sealed class FakeAuthException : Exception
    {
        public readonly FakeAuthError Error;

        public FakeAuthException(FakeAuthError error) : base(error.ToString())
        {
            Error = error;
        }
    }
}
