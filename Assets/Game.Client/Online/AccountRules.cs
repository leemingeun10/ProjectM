namespace Game.Client.Online
{
    public enum AccountError
    {
        None,
        UsernameTaken,
        WrongCredentials,
        AlreadyLinked,
        NeedsOnline,
        Network,
        TooManyRequests,
        WrongProfile,
        Unknown,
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
                case AccountError.UsernameTaken: return "이미 쓰이는 아이디입니다. 다른 아이디를 정하세요.";
                case AccountError.WrongCredentials: return "아이디 또는 비밀번호가 맞지 않습니다.";
                case AccountError.AlreadyLinked: return "이 계정에는 이미 아이디가 연결되어 있습니다.";
                case AccountError.NeedsOnline: return "온라인일 때만 할 수 있습니다.";
                case AccountError.Network: return "서버에 연결할 수 없습니다. 잠시 뒤 다시 시도하세요.";
                case AccountError.TooManyRequests: return "요청이 너무 많습니다. 잠시 뒤 다시 시도하세요.";
                case AccountError.WrongProfile: return "확인용 모드의 계정 설정이 맞지 않아 진행하지 않았습니다.";
                default: return "처리하지 못했습니다. 잠시 뒤 다시 시도하세요.";
            }
        }

        // Maps an SDK error code (Unity.Services.Core.CommonErrorCodes /
        // Unity.Services.Authentication.AuthenticationErrorCodes) to what the player is told.
        public static AccountError Classify(AccountOperation operation, int errorCode)
        {
            switch (errorCode)
            {
                case 1: // TransportError
                case 2: // Timeout
                case 3: // ServiceUnavailable
                    return AccountError.Network;
                case 50: // TooManyRequests
                    return AccountError.TooManyRequests;
                case 10003: // AccountAlreadyLinked (server ENTITY_EXISTS: the username is in use)
                case 58: // Conflict
                    return operation == AccountOperation.Create ? AccountError.UsernameTaken : AccountError.Unknown;
                case 10002: // InvalidParameters (also a wrong password)
                case 51: // InvalidToken (401)
                case 53: // Forbidden
                case 54: // NotFound
                case 55: // InvalidRequest (400)
                    return operation == AccountOperation.SignIn ? AccountError.WrongCredentials : AccountError.Unknown;
                default:
                    return AccountError.Unknown;
            }
        }

        private static bool IsAsciiLetterOrDigit(char c)
            => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
    }
}
