namespace EoaBackend.DTOs.Organization.Designation;

public record DesignationResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
