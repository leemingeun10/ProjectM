namespace Game.Client.Online
{
    // Which Unity Authentication profile and cloud environment the game signs in with.
    //
    // A profile keeps its own session token on the device, so a different profile is a different
    // player account. Verify mode (editor checks, SaveLocation.IsVerifyMode) always uses the
    // "verify" profile: checks get their own test accounts and cloud data and can never sign in
    // as, or write to, the player's real account ("default").
    public static class AuthProfileRules
    {
        public const string PlayerProfile = "default";
        public const string VerifyProfile = "verify";

        // Backend phase 1 only uses the development environment; production is never touched.
        public const string EnvironmentName = "development";

        public static string ProfileFor(bool verifyMode) => verifyMode ? VerifyProfile : PlayerProfile;

        // True when the profile the SDK actually ended up on may be used for cloud calls in this
        // mode. In verify mode only the verify profile is allowed: a mismatch (e.g. the services
        // were initialized earlier with another profile) must block every cloud call.
        public static bool IsSafeProfile(string activeProfile, bool verifyMode)
            => verifyMode ? activeProfile == VerifyProfile : activeProfile == PlayerProfile;
    }
}
