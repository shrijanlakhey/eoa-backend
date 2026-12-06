using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Organization.EmploymentType;

public record CreateEmploymentTypeRequest
{
    [Required, MaxLength(50)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }
}