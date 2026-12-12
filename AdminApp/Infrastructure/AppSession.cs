using AdminApp.Models;

namespace AdminApp.Infrastructure;

/// <summary>Thông tin phiên đăng nhập hiện tại (token JWT, người dùng, vai trò).</summary>
public sealed class AppSession
{
    public string? Token { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public UserInfo? User { get; private set; }

    public bool IsLoggedIn => Token != null && User != null;
    public bool IsAdmin => User?.Role == Roles.Admin;

    public void Start(LoginResponse response)
    {
        Token = response.Token;
        ExpiresAt = response.ExpiresAt;
        User = response.User;
    }

    public void Clear()
    {
        Token = null;
        ExpiresAt = null;
        User = null;
    }
}
