using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Organization.Department;
using EoaBackend.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Organization;

[Authorize]
[ApiController]
[Route("api/departments")]
public class DepartmentController(ApplicationDbContext dbContext) : ControllerBase
{
    [Authorize(Policy = PermissionNames.DepartmentsRead)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<DepartmentResponse>>> GetDepartments()
    {
        var departments = await dbContext
            .Departments.AsNoTracking()
            .Select(department => new DepartmentResponse
            {
                Id = department.Id,
                Name = department.Name,
                Description = department.Description,
            })
            .ToListAsync();

        return Ok(departments);
    }

    [Authorize(Policy = PermissionNames.DepartmentsRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DepartmentResponse>> GetDepartment(Guid id)
    {
        var department = await dbContext
            .Departments.AsNoTracking()
            .Where(department => department.Id == id)
            .Select(department => new DepartmentResponse
            {
                Id = department.Id,
                Name = department.Name,
                Description = department.Description,
            })
            .SingleOrDefaultAsync();

        if (department is null)
        {
            return NotFound("Department not found.");
        }

        return Ok(department);
    }

    [Authorize(Policy = PermissionNames.DepartmentsManage)]
    [HttpPost]
    public async Task<ActionResult<DepartmentResponse>> CreateDepartment(
        CreateDepartmentRequest request
    )
    {
        // var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // if (userId is null)
        // {
        //     return Unauthorized();
        // }

        var department = new Department
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
        };

        dbContext.Departments.Add(department);
        await dbContext.SaveChangesAsync();

        var response = new DepartmentResponse
        {
            Id = department.Id,
            Name = department.Name,
            Description = department.Description,
        };

        return CreatedAtAction(nameof(GetDepartment), new { id = department.Id }, response);
    }

    [Authorize(Policy = PermissionNames.DepartmentsManage)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateDepartment(Guid id, UpdateDepartmentRequest request)
    {
        var department = await dbContext.Departments.SingleOrDefaultAsync(department =>
            department.Id == id
        );

        if (department is null)
        {
            return NotFound("Department not found.");
        }

        department.Name = request.Name;
        department.Description = request.Description;

        await dbContext.SaveChangesAsync();

        return NoContent();
    }

    [Authorize(Policy = PermissionNames.DepartmentsManage)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteDepartment(Guid id)
    {
        var department = await dbContext.Departments.SingleOrDefaultAsync(department =>
            department.Id == id
        );

        if (department is null)
        {
            return NotFound("Department not found.");
        }

        dbContext.Departments.Remove(department);
        await dbContext.SaveChangesAsync();

        return NoContent();
    }
}
