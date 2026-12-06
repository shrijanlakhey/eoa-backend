namespace EoaBackend.Models.Leave;

public class Holiday
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateOnly Date { get; set; }
}
