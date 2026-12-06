using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Identity.Users;

public record CreateUserAccountRequest
{
    [Required]
    public Guid EmployeeId { get; init; }

    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(1)]
    public string[] Roles { get; init; } = [];

    [MinLength(8)]
    public string? Password { get; init; }
}
