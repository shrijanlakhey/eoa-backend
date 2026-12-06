namespace EoaBackend.DTOs.Organization.Employee;

public record EmployeeResponse
{
    public Guid Id { get; init; }
    public string? EmployeeCode { get; init; }
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public DateOnly HireDate { get; init; }

    public Guid? UserId { get; init; }

    public Guid DepartmentId { get; init; }
    public string DepartmentName { get; init; } = string.Empty;

    public Guid DesignationId { get; init; }
    public string DesignationName { get; init; } = string.Empty;

    public Guid EmploymentTypeId { get; init; }
    public string EmploymentTypeName { get; init; } = string.Empty;
}
