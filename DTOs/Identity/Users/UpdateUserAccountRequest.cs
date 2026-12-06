using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Identity.Users;

public record UpdateUserAccountRequest
{
    [Required, MinLength(1)]
    public string[] Roles { get; init; } = [];
    public bool IsActive { get; init; }
}
