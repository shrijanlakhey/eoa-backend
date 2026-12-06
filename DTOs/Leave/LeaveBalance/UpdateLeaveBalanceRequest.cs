using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Leave.LeaveBalance;

public record UpdateLeaveBalanceRequest
{
    public int TotalDays { get; init; }
    public int UsedDays { get; init; }

    [Required]
    public required Guid EmployeeId { get; init; }
}
