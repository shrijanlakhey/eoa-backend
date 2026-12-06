using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Organization.EmployeeDocument;

public class UpdateEmployeeDocumentRequest
{
    [Required, MaxLength(200)]
    public string DocumentName { get; init; } = string.Empty;
}
