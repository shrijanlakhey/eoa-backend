using EoaBackend.Enums.Leave;
using EoaBackend.Models.Organization;

namespace EoaBackend.Models.Leave;

public class LeaveRequest
{
    public Guid Id { get; set; }
    public required string Reason { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public LeaveRequestStatus Status { get; set; } = LeaveRequestStatus.Pending;

    public Guid LeaveTypeId { get; set; }
    public LeaveType LeaveType { get; set; } = null!;

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public string? CancellationReason { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
}
