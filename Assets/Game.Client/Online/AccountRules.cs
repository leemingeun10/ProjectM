namespace Game.Client.Online
{
    public enum AccountError
    {
        None,
        // Server answers, told apart (Classify):
        WrongCredentials,
        UsernameTaken,
        Network,
        ServerProblem,
        // Found on the device before any request:
        AlreadyLinked,
        NeedsOnline,
        WrongProfile,
    }

    public enum AccountOperation
    {
        Create,
        SignIn,
    }

    // Username / password rules (Unity Authentication's limits) and the Korean messages shown
    // when something is wrong. Pure functions.
    public static class AccountRules
    {
        public const int UsernameMin = 3;
        public const int UsernameMax = 20;
        public const int PasswordMin = 8;
        public const int PasswordMax = 30;

        // Unity: 3-20 characters, letters and digits and . - @ _ . Null when the username is fine.
        public static string CheckUsername(string username)
        {
            if (string.IsNullOrEmpty(username))
                return "아이디를 입력하세요.";
            if (username.Length < UsernameMin || username.Length > UsernameMax)
                return $"아이디는 {UsernameMin}~{UsernameMax}자로 정하세요.";
            foreach (char c in username)
            {
                if (!IsAsciiLetterOrDigit(c) && c != '.' && c != '-' && c != '@' && c != '_')
                    return "아이디에는 영문, 숫자와 . - @ _ 만 쓸 수 있습니다.";
            }
            return null;
        }

        // Unity: 8-30 characters with at least one upper case letter, one lower case letter, one
        // digit and one symbol. Null when the password is fine.
        public static string CheckPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
                return "비밀번호를 입력하세요.";
            if (password.Length < PasswordMin || password.Length > PasswordMax)
                return $"비밀번호는 {PasswordMin}~{PasswordMax}자로 정하세요.";
            bool upper = false, lower = false, digit = false, symbol = false;
            foreach (char c in password)
            {
                if (c >= 'A' && c <= 'Z') upper = true;
                else if (c >= 'a' && c <= 'z') lower = true;
                else if (c >= '0' && c <= '9') digit = true;
                else if (c > ' ' && c < 127) symbol = true;
                else return "비밀번호에는 영문, 숫자, 기호만 쓸 수 있습니다 (공백·한글 제외).";
            }
            if (!upper) return "비밀번호에 영문 대문자를 하나 이상 넣으세요.";
            if (!lower) return "비밀번호에 영문 소문자를 하나 이상 넣으세요.";
            if (!digit) return "비밀번호에 숫자를 하나 이상 넣으세요.";
            if (!symbol) return "비밀번호에 기호(예: ! @ # $)를 하나 이상 넣으세요.";
            return null;
        }

        public static string Message(AccountError error)
        {
            switch (error)
            {
                case AccountError.None: return "";
                case AccountError.WrongCredentials: return "아이디 또는 비밀번호가 맞지 않습니다.";
                case AccountError.UsernameTaken: return "이미 있는 아이디입니다. 다른 아이디를 정하세요.";
                case AccountError.Network: return "네트워크에 연결할 수 없습니다. 연결을 확인하고 다시 시도하세요.";
                case AccountError.AlreadyLinked: return "이 계정에는 이미 아이디가 연결되어 있습니다.";
                case AccountError.NeedsOnline: return "온라인일 때만 할 수 있습니다.";
                case AccountError.WrongProfile: return "확인용 모드의 계정 설정이 맞지 않아 진행하지 않았습니다.";
                default: return "서버 문제로 처리하지 못했습니다. 잠시 뒤 다시 시도하세요.";
            }
        }

        // Maps an SDK error (code from Unity.Services.Core.CommonErrorCodes /
        // Unity.Services.Authentication.AuthenticationErrorCodes, and the server's detail text)
        // to what the player is told. A bad request is only a wrong username/password when the
        // server says so: INVALID_PARAMETERS also comes back for e.g. an unknown environment,
        // which is a server/setup problem, not the player's password.
        public static AccountError Classify(AccountOperation operation, int errorCode, string detail)
        {
            // The server's WRONG_USERNAME_PASSWORD has no code of its own in the SDK (it arrives
            // as Unknown, 0), so a sign-in failure is read by what the server says first.
            if (operation == AccountOperation.SignIn && errorCode != 1 && errorCode != 2 && MentionsCredentials(detail))
                return AccountError.WrongCredentials;
            switch (errorCode)
            {
                case 1: // TransportError
                case 2: // Timeout
                    return AccountError.Network;
                case 10003: // AccountAlreadyLinked (server ENTITY_EXISTS: the username is in use)
                case 58: // Conflict
                    return operation == AccountOperation.Create ? AccountError.UsernameTaken : AccountError.ServerProblem;
                case 10002: // InvalidParameters
                case 51: // InvalidToken (401)
                case 53: // Forbidden
                case 54: // NotFound
                case 55: // InvalidRequest (400)
                    return operation == AccountOperation.SignIn && MentionsCredentials(detail)
                        ? AccountError.WrongCredentials
                        : AccountError.ServerProblem;
                default:
                    return AccountError.ServerProblem;
            }
        }

        // The server names the username or password when they are what is wrong.
        public static bool MentionsCredentials(string detail)
        {
            if (string.IsNullOrEmpty(detail))
                return false;
            string d = detail.ToLowerInvariant();
            if (d.Contains("environment") || d.Contains("project"))
                return false;
            return d.Contains("password") || d.Contains("username") || d.Contains("credential");
        }

        private static bool IsAsciiLetterOrDigit(char c)
            => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
    }
}
