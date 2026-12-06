using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Organization.Designation;
using EoaBackend.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Organization;

[Authorize]
[ApiController]
[Route("api/designations")]
public class DesignationController(ApplicationDbContext dbContext) : ControllerBase
{
    [Authorize(Policy = PermissionNames.DesignationsRead)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DesignationResponse>>> GetDesignations()
    {
        var designations = await dbContext
            .Designations.AsNoTracking()
            .Select(designation => new DesignationResponse
            {
                Id = designation.Id,
                Name = designation.Name,
                Description = designation.Description,
            })
            .ToListAsync();

        return Ok(designations);
    }

    [Authorize(Policy = PermissionNames.DesignationsRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DesignationResponse>> GetDesignation(Guid id)
    {
        var designation = await dbContext
            .Designations.AsNoTracking()
            .Where(designation => designation.Id == id)
            .Select(designation => new DesignationResponse
            {
                Id = designation.Id,
                Name = designation.Name,
                Description = designation.Description,
            })
            .SingleOrDefaultAsync();

        if (designation is null)
        {
            return NotFound("Designation not found.");
        }

        return Ok(designation);
    }

    [Authorize(Policy = PermissionNames.DesignationsManage)]
    [HttpPost]
    public async Task<ActionResult<DesignationResponse>> CreateDesignation(
        CreateDesignationRequest request
    )
    {
        var designation = new Designation
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
        };

        dbContext.Designations.Add(designation);
        await dbContext.SaveChangesAsync();

        var response = new DesignationResponse
        {
            Id = designation.Id,
            Name = designation.Name,
            Description = designation.Description,
        };

        return CreatedAtAction(nameof(GetDesignation), new { id = designation.Id }, response);
    }

    [Authorize(Policy = PermissionNames.DesignationsManage)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateDesignation(Guid id, UpdateDesignationRequest request)
    {
        var designation = await dbContext.Designations.SingleOrDefaultAsync(designation =>
            designation.Id == id
        );

        if (designation is null)
        {
            return NotFound("Designation not found.");
        }

        designation.Name = request.Name;
        designation.Description = request.Description;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Policy = PermissionNames.DesignationsManage)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDesignation(Guid id)
    {
        var designation = await dbContext.Designations.SingleOrDefaultAsync(designation =>
            designation.Id == id
        );

        if (designation is null)
        {
            return NotFound("Designation not found.");
        }

        dbContext.Designations.Remove(designation);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
