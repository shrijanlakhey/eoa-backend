using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Auth;

public sealed record RegisterRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required, MinLength(8)]
    public required string Password { get; init; }
}
