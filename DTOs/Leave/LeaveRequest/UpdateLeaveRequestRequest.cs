using System.ComponentModel.DataAnnotations;
using EoaBackend.Enums.Leave;

namespace EoaBackend.DTOs.Leave.LeaveRequest;

public record UpdateLeaveRequestRequest
{
    [Required, MaxLength(2000)]
    public required string Reason { get; init; }

    [Required]
    public DateOnly StartDate { get; init; }

    [Required]
    public DateOnly EndDate { get; init; }

    [Required]
    public Guid LeaveTypeId { get; init; }

    public LeaveRequestStatus Status { get; init; }

    public string? CancellationReason { get; set; }

    public DateTimeOffset? CanceledAt { get; set; }
}
