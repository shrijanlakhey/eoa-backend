using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Leave.LeaveRequest;

public record CreateLeaveRequestRequest
{
    [Required, MaxLength(2000)]
    public required string Reason { get; init; }

    [Required]
    public DateOnly StartDate { get; init; }

    [Required]
    public DateOnly EndDate { get; init; }

    [Required]
    public Guid EmployeeId { get; init; }

    [Required]
    public Guid LeaveTypeId { get; init; }
}
