using EoaBackend.Models.Organization;

namespace EoaBackend.Models.Leave;

public class LeaveBalance
{
    public Guid Id { get; set; }
    public int TotalDays { get; set; }
    public int UsedDays { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;


}
