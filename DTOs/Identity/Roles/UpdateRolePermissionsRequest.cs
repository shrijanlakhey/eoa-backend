using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Identity.Roles;

public record UpdateRolePermissionsRequest
{
    [Required]
    public string[] Permissions { get; init; } = [];
}
