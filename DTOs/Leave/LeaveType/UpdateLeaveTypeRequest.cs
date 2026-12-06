using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Leave.LeaveType;

public record UpdateLeaveTypeRequest
{
    public required string Name { get; init; }

    public string? Description { get; init; }

    public int MaximumDays { get; init; }
}
