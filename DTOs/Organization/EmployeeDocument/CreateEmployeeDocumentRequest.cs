using System.ComponentModel.DataAnnotations;

namespace EoaBackend.DTOs.Organization.EmployeeDocument;

public class CreateEmployeeDocumentRequest
{
    [MaxLength(200)]
    public string? DocumentName { get; init; }

    [Required]
    public IFormFile File { get; init; } = null!;
}
