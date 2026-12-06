using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Leave.LeaveBalance;

public record CreateLeaveBalanceRequest
{
    public int TotalDays { get; init; }

    // public int UsedDays { get; init; }

    [Required]
    public required Guid EmployeeId { get; init; }
}
