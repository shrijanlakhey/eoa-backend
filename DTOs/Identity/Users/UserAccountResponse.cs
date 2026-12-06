namespace EoaBackend.DTOs.Identity.Users;

public record UserAccountResponse
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public IReadOnlyList<string> Roles { get; init; } = [];
    public bool IsActive { get; init; }

    public Guid? EmployeeId { get; init; }
    public string? EmployeeCode { get; init; }
    public string? EmployeeName { get; init; }
    public string? DepartmentName { get; init; }
}
