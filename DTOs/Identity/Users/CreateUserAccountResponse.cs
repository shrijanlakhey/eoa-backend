namespace EoaBackend.DTOs.Identity.Users;

public record CreateUserAccountResponse
{
    public UserAccountResponse Account { get; init; } = null!;
    public string? TemporaryPassword { get; init; }
}
