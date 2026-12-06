namespace EoaBackend.DTOs.Organization.EmploymentType;

public record UpdateEmploymentTypeRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}