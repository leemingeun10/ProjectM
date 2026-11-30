using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Core.Environments;

namespace Game.Client.Online
{
    // IAuthBackend over the Unity Authentication SDK.
    public sealed class UgsAuthBackend : IAuthBackend
    {
        public async Task InitializeAsync(string profile, string environment)
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                InitializationOptions options = new InitializationOptions()
                    .SetEnvironmentName(environment)
                    .SetProfile(profile);
                await UnityServices.InitializeAsync(options);
                return;
            }

            // Already initialized (e.g. a retry after a failed start): make sure of the profile.
            while (UnityServices.State == ServicesInitializationState.Initializing)
                await Task.Yield();
            if (AuthenticationService.Instance.Profile != profile)
            {
                if (AuthenticationService.Instance.IsSignedIn)
                    AuthenticationService.Instance.SignOut();
                AuthenticationService.Instance.SwitchProfile(profile);
            }
        }

        public string ActiveProfile => UnityServices.State == ServicesInitializationState.Initialized
            ? AuthenticationService.Instance.Profile
            : null;

        public bool IsSignedIn => UnityServices.State == ServicesInitializationState.Initialized
            && AuthenticationService.Instance.IsSignedIn;

        public string PlayerId => IsSignedIn ? AuthenticationService.Instance.PlayerId : null;

        public string Username => IsSignedIn ? AuthenticationService.Instance.PlayerInfo?.Username : null;

        public Task SignInAnonymouslyAsync() => AuthenticationService.Instance.SignInAnonymouslyAsync();

        public Task AddUsernamePasswordAsync(string username, string password)
            => AuthenticationService.Instance.AddUsernamePasswordAsync(username, password);

        public Task SignInWithUsernamePasswordAsync(string username, string password)
            => AuthenticationService.Instance.SignInWithUsernamePasswordAsync(username, password);

        public void SignOut(bool clearCredentials) => AuthenticationService.Instance.SignOut(clearCredentials);
    }
}
