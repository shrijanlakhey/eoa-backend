using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Leave.LeaveType;

public record CraeteLeaveTypeRequest
{
    [Required, MaxLength(50)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    public int MaximumDays { get; init; }
}
