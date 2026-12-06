using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Identity.Roles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Identity;

[Authorize]
[ApiController]
[Route("api/permissions")]
public class PermissionsController(ApplicationDbContext dbContext) : ControllerBase
{
    [Authorize(Policy = PermissionNames.RolesManage)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PermissionResponse>>> GetPermissions()
    {
        var permissions = await dbContext
            .Permissions.AsNoTracking()
            .Where(permission => permission.IsActive)
            .OrderBy(permission => permission.Name)
            .Select(permission => new PermissionResponse
            {
                Id = permission.Id,
                Name = permission.Name,
                Description = permission.Description,
            })
            .ToListAsync();

        return Ok(permissions);
    }
}
