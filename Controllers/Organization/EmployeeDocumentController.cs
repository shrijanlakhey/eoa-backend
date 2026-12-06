using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Organization.Employee;
using EoaBackend.DTOs.Organization.EmployeeDocument;
using EoaBackend.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Organization;

[Authorize]
[ApiController]
[Route("api/employees/{employeeId:guid}/documents")]
public class EmployeeDocumentController(
    ApplicationDbContext dbContext,
    IWebHostEnvironment environment
) : ControllerBase
{
    [Authorize(Policy = PermissionNames.DocumentsRead)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmployeeDocumentResponse>>> GetEmployeeDocuments(
        Guid employeeId
    )
    {
        if (!await dbContext.Employees.AnyAsync(employee => employee.Id == employeeId))
        {
            return NotFound("Employee not found.");
        }
        var employeeDocuments = await dbContext
            .EmployeeDocuments.AsNoTracking()
            .Where(employeeDocuments => employeeDocuments.EmployeeId == employeeId)
            .Select(employeeDocument => new EmployeeDocumentResponse
            {
                Id = employeeDocument.Id,
                DocumentName = employeeDocument.DocumentName,
                DownloadUrl =
                    $"/api/employees/{employeeDocument.EmployeeId}/documents/{employeeDocument.Id}/download",
            })
            .ToListAsync();

        return Ok(employeeDocuments);
    }

    [Authorize(Policy = PermissionNames.DocumentsRead)]
    [HttpGet("{documentId:guid}")]
    public async Task<ActionResult<EmployeeDocumentResponse>> GetEmployeeDocument(
        Guid employeeId,
        Guid documentId
    )
    {
        var document = await dbContext
            .EmployeeDocuments.AsNoTracking()
            .Where(employeeDocument =>
                employeeDocument.EmployeeId == employeeId && employeeDocument.Id == documentId
            )
            .Select(employeeDocument => new EmployeeDocumentResponse
            {
                Id = employeeDocument.Id,
                DocumentName = employeeDocument.DocumentName,
                DownloadUrl =
                    $"/api/employees/{employeeDocument.EmployeeId}/documents/{employeeDocument.Id}/download",
            })
            .SingleOrDefaultAsync();

        if (document is null)
        {
            return NotFound("Employee Document not found.");
        }

        return Ok(document);
    }

    [Authorize(Policy = PermissionNames.DocumentsRead)]
    [HttpGet("{documentId:guid}/download")]
    public async Task<IActionResult> DownloadEmployeeDocument(Guid documentId, Guid employeeId)
    {
        var document = await dbContext.EmployeeDocuments.SingleOrDefaultAsync(employeeDocument =>
            employeeDocument.EmployeeId == employeeId && employeeDocument.Id == documentId
        );

        if (document is null)
        {
            return NotFound("Employee Document not found.");
        }

        var physicalPath = Path.Combine(environment.ContentRootPath, document.FilePath);

        if (!System.IO.File.Exists(physicalPath))
        {
            return NotFound("The document file could not be found.");
        }

        var contentType = "application/octet-stream";
        var extension = Path.GetExtension(document.FilePath);

        if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            contentType = "application/pdf";
        }

        return PhysicalFile(physicalPath, contentType, document.DocumentName);
    }

    [Authorize(Policy = PermissionNames.DocumentsCreate)]
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<EmployeeDocumentResponse>> UploadEmployeeDocument(
        Guid employeeId,
        [FromForm] CreateEmployeeDocumentRequest request
    )
    {
        if (!await dbContext.Employees.AnyAsync(employee => employee.Id == employeeId))
        {
            return NotFound("Employee not found.");
        }

        if (request.File.Length == 0)
        {
            return BadRequest("The uploaded file is emplty.");
        }

        const long maximumFileSize = 10 * 1024 * 1024;

        if (request.File.Length > maximumFileSize)
        {
            return BadRequest("The maximum file size is 10 MB.");
        }

        var documentId = Guid.NewGuid();
        var originalFileName = Path.GetFileName(request.File.FileName);
        var documentName = string.IsNullOrWhiteSpace(request.DocumentName)
            ? originalFileName
            : request.DocumentName;

        var extension = Path.GetExtension(originalFileName);
        var relativePath = Path.Combine(
            "App_data",
            "employee-documents",
            employeeId.ToString("N"),
            $"{documentId:N}{extension}"
        );
        var physicalPath = Path.Combine(environment.ContentRootPath, relativePath);

        Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);

        await using (var stream = System.IO.File.Create(physicalPath))
        {
            await request.File.CopyToAsync(stream);
        }

        var document = new EmployeeDocument
        {
            Id = documentId,
            EmployeeId = employeeId,
            DocumentName = documentName,
            FilePath = relativePath,
        };

        dbContext.EmployeeDocuments.Add(document);
        await dbContext.SaveChangesAsync();

        var response = new EmployeeDocumentResponse
        {
            Id = document.Id,
            EmployeeId = document.EmployeeId,
            DocumentName = document.DocumentName,
            DownloadUrl = $"/api/employees/{employeeId}/documents/{document.Id}/download",
        };

        return CreatedAtAction(
            nameof(GetEmployeeDocument),
            new { employeeId, documentId = document.Id },
            response
        );
    }

    [Authorize(Policy = PermissionNames.DocumentsUpdate)]
    [HttpPut("{documentId:guid}")]
    public async Task<IActionResult> UpdateEmployeeDocument(
        Guid employeeId,
        Guid documentId,
        UpdateEmployeeDocumentRequest request
    )
    {
        var document = await dbContext.EmployeeDocuments.SingleOrDefaultAsync(employeeDocument =>
            employeeDocument.EmployeeId == employeeId && employeeDocument.Id == documentId
        );

        if (document is null)
        {
            return NotFound("Employee document not found.");
        }

        document.DocumentName = request.DocumentName;
        await dbContext.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Policy = PermissionNames.DocumentsDelete)]
    [HttpDelete("{documentId:guid}")]
    public async Task<IActionResult> DeleteEmployeeDocument(Guid documentId, Guid employeeId)
    {
        var document = await dbContext.EmployeeDocuments.SingleOrDefaultAsync(employeeDocument =>
            employeeDocument.Id == documentId && employeeDocument.EmployeeId == employeeId
        );

        if (document is null)
        {
            return NotFound("Employee document not found.");
        }

        var physicalPath = Path.Combine(environment.ContentRootPath, document.FilePath);

        if (System.IO.File.Exists(physicalPath))
        {
            System.IO.File.Delete(physicalPath);
        }

        dbContext.EmployeeDocuments.Remove(document);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
