namespace EoaBackend.DTOs.Leave.LeaveType;

public record LeaveTypeResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int MaximumDays { get; init; }
}
