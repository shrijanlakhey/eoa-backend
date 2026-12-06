namespace EoaBackend.DTOs.Leave.Holiday;

public record HolidayResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateOnly Date { get; init; }
}
