namespace EoaBackend.DTOs.Organization.Department;

public record UpdateDepartmentRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}
