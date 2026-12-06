using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Organization.Employee;

public record CreateEmployeeRequest
{
    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    [Required, MaxLength(10)]
    public required string Phone { get; init; }

    public DateOnly HireDate { get; init; }

    [Required]
    public required Guid DepartmentId { get; init; }

    [Required]
    public required Guid DesignationId { get; init; }

    [Required]
    public required Guid EmploymentTypeId { get; init; }
}
