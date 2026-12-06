namespace EoaBackend.DTOs.Organization.EmploymentType;

public record EmploymentTypeResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
