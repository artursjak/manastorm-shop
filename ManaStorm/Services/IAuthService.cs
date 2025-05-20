public interface IAuthService
{
    Task<AuthResult> Login(string username, string password);
    Task<AuthResult> Register(string username, string email, string password);
    Task Logout();
}

public class AuthResult
{
    public bool Success { get; set; }
    public string Token { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
