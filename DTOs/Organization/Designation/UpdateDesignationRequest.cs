namespace EoaBackend.DTOs.Organization.Designation;

public record UpdateDesignationRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}