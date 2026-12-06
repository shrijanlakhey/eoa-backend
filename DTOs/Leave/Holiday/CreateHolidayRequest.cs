using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Leave.Holiday;

public record CreateHolidayRequest
{
    [Required, MaxLength(50)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    public DateOnly Date { get; init; }
}
