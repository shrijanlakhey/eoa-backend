namespace EoaBackend.DTOs.Leave.LeaveBalance;

public record LeaveBalanceResponse
{
    public Guid Id { get; init; }
    public int TotalDays { get; init; }
    public int UsedDays { get; init; }

    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
}
