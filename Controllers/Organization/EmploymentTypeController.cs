using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Organization.EmploymentType;
using EoaBackend.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Organization;

[Authorize]
[ApiController]
[Route("api/employment-types")]
public class EmploymentTypeController(ApplicationDbContext dbContext) : ControllerBase
{
    [Authorize(Policy = PermissionNames.EmploymentTypesRead)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmploymentTypeResponse>>> GetEmploymentTypes()
    {
        var employmentTypes = await dbContext
            .EmploymentTypes.AsNoTracking()
            .Select(employmentType => new EmploymentTypeResponse
            {
                Id = employmentType.Id,
                Name = employmentType.Name,
                Description = employmentType.Description,
            })
            .ToListAsync();

        return Ok(employmentTypes);
    }

    [Authorize(Policy = PermissionNames.EmploymentTypesRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmploymentTypeResponse>> GetEmploymentType(Guid id)
    {
        var employmentType = await dbContext
            .EmploymentTypes.AsNoTracking()
            .Where(employmentType => employmentType.Id == id)
            .Select(employmentType => new EmploymentTypeResponse
            {
                Id = employmentType.Id,
                Name = employmentType.Name,
                Description = employmentType.Description,
            })
            .SingleOrDefaultAsync();

        if (employmentType is null)
        {
            return NotFound("Employee type not found.");
        }

        return Ok(employmentType);
    }

    [Authorize(Policy = PermissionNames.EmploymentTypesManage)]
    [HttpPost]
    public async Task<ActionResult<EmploymentTypeResponse>> CreateEmploymentType(
        CreateEmploymentTypeRequest request
    )
    {
        var employmentType = new EmploymentType
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
        };

        dbContext.EmploymentTypes.Add(employmentType);
        await dbContext.SaveChangesAsync();

        var response = new EmploymentTypeResponse
        {
            Id = employmentType.Id,
            Name = employmentType.Name,
            Description = employmentType.Description,
        };

        return CreatedAtAction(nameof(GetEmploymentType), new { id = employmentType.Id }, response);
    }

    [Authorize(Policy = PermissionNames.EmploymentTypesManage)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateEmploymentType(
        Guid id,
        UpdateEmploymentTypeRequest request
    )
    {
        var employmentType = await dbContext.EmploymentTypes.SingleOrDefaultAsync(employmentType =>
            employmentType.Id == id
        );

        if (employmentType is null)
        {
            return NotFound("Employee type not found.");
        }

        employmentType.Name = request.Name;
        employmentType.Description = request.Description;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Policy = PermissionNames.EmploymentTypesManage)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteEmploymentType(Guid id)
    {
        var employmentType = await dbContext.EmploymentTypes.SingleOrDefaultAsync(employmentType =>
            employmentType.Id == id
        );

        if (employmentType is null)
        {
            return NotFound("Employee type not found.");
        }

        dbContext.EmploymentTypes.Remove(employmentType);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
