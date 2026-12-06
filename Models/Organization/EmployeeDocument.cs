namespace EoaBackend.Models.Organization;

public class EmployeeDocument
{
    public Guid Id { get; set; }
    public string DocumentName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}