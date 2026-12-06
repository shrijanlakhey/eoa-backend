using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Organization.Department;

public record CreateDepartmentRequest
{
    [Required, MaxLength(50)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }
}
