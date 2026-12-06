using EoaBackend.Models.Identity;

namespace EoaBackend.Auth;

public interface ITokenService
{
    (string Token, DateTimeOffset ExpiresAt) CreateAccessToken(
        ApplicationUser user,
        IEnumerable<string> roles
    );
    (string Token, DateTimeOffset ExpiresAt) CreateRefreshToken();
    string HashToken(string Token);
}
