namespace Game.Client.Online
{
    // Player-facing words for the connection state.
    public static class OnlineText
    {
        public static string Status(OnlineState state)
        {
            switch (state)
            {
                case OnlineState.Online: return "온라인";
                case OnlineState.Offline: return "오프라인";
                default: return "연결 중…";
            }
        }
    }
}
