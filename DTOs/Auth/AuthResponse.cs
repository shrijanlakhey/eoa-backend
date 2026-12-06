namespace EoaBackend.DTOs.Auth;

public sealed record AuthResponse(
    Guid UserId,
    string Email,
    IList<string> Roles,
    IList<string> Permissions,
    string Token,
    DateTimeOffset ExpiresAt
);
