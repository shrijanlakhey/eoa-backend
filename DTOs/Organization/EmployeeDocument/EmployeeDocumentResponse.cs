namespace EoaBackend.DTOs.Organization.EmployeeDocument;

public class EmployeeDocumentResponse
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public string DocumentName { get; init; } = string.Empty;
    public string DownloadUrl { get; init; } = string.Empty;
}
