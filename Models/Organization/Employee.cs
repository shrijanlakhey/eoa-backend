using EoaBackend.Models.Identity;
using EoaBackend.Models.Leave;

namespace EoaBackend.Models.Organization;

public class Employee
{
    public Guid Id { get; set; }

    public string? EmployeeCode { get; set; }
    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }

    public Guid DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public Guid DesignationId { get; set; }
    public Designation Designation { get; set; } = null!;

    public Guid EmploymentTypeId { get; set; }
    public EmploymentType EmploymentType { get; set; } = null!;

    public ICollection<LeaveBalance> LeaveBalances { get; set; } = [];

    public ICollection<EmployeeDocument> Documents { get; set; } = [];

    public ICollection<LeaveRequest> LeaveRequests { get; set; } = [];
}
