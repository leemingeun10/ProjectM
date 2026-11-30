using System.Threading.Tasks;

namespace Game.Client.Online
{
    // The sign-in side of Unity Gaming Services, behind an interface so EditMode tests use a fake
    // and never touch the network. UgsAuthBackend is the real one.
    public interface IAuthBackend
    {
        // Initializes the services once with this profile and environment (later calls switch
        // the profile if needed).
        Task InitializeAsync(string profile, string environment);

        // The profile the SDK is really on after InitializeAsync.
        string ActiveProfile { get; }

        bool IsSignedIn { get; }
        string PlayerId { get; }

        // The username linked to this player, or null for a guest (anonymous) account.
        string Username { get; }

        // Guest sign-in. With a session token on the device this signs the same player in again
        // (also one that has a username linked), so the SDK keeps the login, not our code.
        Task SignInAnonymouslyAsync();

        // Links a username and password to the signed-in player (same player id).
        Task AddUsernamePasswordAsync(string username, string password);

        Task SignInWithUsernamePasswordAsync(string username, string password);

        // clearCredentials: also forget the session token, so the next start is a new guest.
        void SignOut(bool clearCredentials);
    }
}
