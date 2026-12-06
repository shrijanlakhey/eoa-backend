namespace EoaBackend.Models.Leave;

public class LeaveType
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int MaximumDays { get; set; }

    // public ICollection<LeaveRequest> LeaveRequests { get; set; } = []; // not fixed
}
