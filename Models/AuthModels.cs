namespace ChessServer.Models
{    
    public enum LoginResult
    {
        Success,
        UserNotFound,
        InvalidPassword
    }
    public enum AccountCreateResult
    {
        AlreadyExists,
        AllDataFieldsShouldBeFilled
    }

    public class LoginRequest
    {
        public string UserId { get; set; }
        public string Password { get; set; }
    }

    public class LoginResponse
    {
        public LoginResult Result { get; set; }
        public TokenInfo TokenInfo { get; set; }
        public UserClientInfo ClientInfo { get; set; }
        public string Message { get; set; }
    }

    public class TokenInfo
    {
        public string Token { get; set; }
        public DateTime? ExpireTime { get; set; }
    }

    public class UserClientInfo
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
    }

    public class RegisterRequest
    {
        public string UserId { get; set; }
        public string Password { get; set; }
        public string Name { get; set; }
    }

    public class RegisterResponse
    {
        public bool Success { get; set; }
        public AccountCreateResult Result { get; set; }
        public string Message { get; set; }
    }
}