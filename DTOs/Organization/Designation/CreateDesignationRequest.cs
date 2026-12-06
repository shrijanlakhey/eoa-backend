using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Organization.Designation;

public record CreateDesignationRequest
{
    [Required, MaxLength(50)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }
}