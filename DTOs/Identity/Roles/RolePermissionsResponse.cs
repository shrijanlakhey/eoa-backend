namespace EoaBackend.DTOs.Identity.Roles;

public record RolePermissionsResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public IReadOnlyList<string> Permissions { get; init; } = [];
}
