namespace EoaBackend.DTOs.Identity.Roles;

public record PermissionResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
}
