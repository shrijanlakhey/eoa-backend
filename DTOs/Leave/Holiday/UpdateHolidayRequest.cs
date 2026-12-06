namespace EoaBackend.DTOs.Leave.Holiday;

public record UpdateHolidayRequest
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public DateOnly Date { get; init; }
}
