using EoaBackend.Enums.Leave;

namespace EoaBackend.DTOs.Leave.LeaveRequest;

public record LeaveRequestResponse
{
    public Guid Id { get; init; }
    public string Reason { get; init; } = string.Empty;
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }
    public LeaveRequestStatus Status { get; init; }
    public Guid LeaveTypeId { get; init; }
    public string LeaveTypeName { get; init; } = string.Empty;

    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
}
