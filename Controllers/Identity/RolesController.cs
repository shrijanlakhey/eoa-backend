using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Identity.Roles;
using EoaBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Identity;

[Authorize]
[ApiController]
[Route("api/roles")]
public class RolesController(ApplicationDbContext dbContext) : ControllerBase
{
    [Authorize(Policy = PermissionNames.RolesManage)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RolePermissionsResponse>>> GetRoles()
    {
        var roles = await dbContext
            .Roles.AsNoTracking()
            .OrderBy(role => role.Name)
            .Select(role => new { role.Id, role.Name })
            .ToListAsync();

        var rows = await dbContext
            .RolePermissions.AsNoTracking()
            .Where(rolePermission => rolePermission.Permission.IsActive)
            .Select(rolePermission => new
            {
                rolePermission.RoleId,
                Permission = rolePermission.Permission.Name,
            })
            .ToListAsync();

        var permissionsByRole = rows.GroupBy(row => row.RoleId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => row.Permission).OrderBy(name => name).ToList()
            );

        return Ok(
            roles.Select(role => new RolePermissionsResponse
            {
                Id = role.Id,
                Name = role.Name!,
                Permissions = permissionsByRole.GetValueOrDefault(role.Id, []),
            })
        );
    }

    [Authorize(Policy = PermissionNames.PermissionsManage)]
    [HttpPut("{id:guid}/permissions")]
    public async Task<ActionResult<RolePermissionsResponse>> UpdateRolePermissions(
        Guid id,
        UpdateRolePermissionsRequest request
    )
    {
        var role = await dbContext.Roles.SingleOrDefaultAsync(role => role.Id == id);
        if (role is null)
        {
            return NotFound("Role not found.");
        }

        var requestedNames = request
            .Permissions.Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var permissions = await dbContext
            .Permissions.Where(permission =>
                permission.IsActive && requestedNames.Contains(permission.Name)
            )
            .ToListAsync();

        var resolvedNames = permissions
            .Select(permission => permission.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var unknownNames = requestedNames.Where(name => !resolvedNames.Contains(name)).ToArray();

        if (unknownNames.Length > 0)
        {
            return BadRequest(
                $"Unknown or inactive permission(s): {string.Join(", ", unknownNames)}."
            );
        }

        if (role.Name == Roles.Admin)
        {
            var required = new[] { PermissionNames.RolesManage, PermissionNames.PermissionsManage };

            var missing = required.Where(name => !resolvedNames.Contains(name)).ToArray();
            if (missing.Length > 0)
            {
                return BadRequest(
                    $"The Admin role must keep the following permission(s): {string.Join(", ", missing)}"
                );
            }
        }

        var existingLinks = await dbContext
            .RolePermissions.Where(link => link.RoleId == role.Id)
            .ToListAsync();

        var existingPermissionIds = existingLinks.Select(link => link.PermissionId).ToHashSet();

        var requestedPermissionIds = permissions.Select(permission => permission.Id).ToHashSet();

        var linksToRemove = existingLinks
            .Where(link => !requestedPermissionIds.Contains(link.PermissionId))
            .ToList();

        var linksToAdd = permissions
            .Where(permission => !existingPermissionIds.Contains(permission.Id))
            .Select(permission => new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permission.Id,
            })
            .ToList();

        if (linksToRemove.Count > 0)
        {
            dbContext.RolePermissions.RemoveRange(linksToRemove);
        }

        if (linksToAdd.Count > 0)
        {
            dbContext.RolePermissions.AddRange(linksToAdd);
        }

        await dbContext.SaveChangesAsync();

        return Ok(
            new RolePermissionsResponse
            {
                Id = role.Id,
                Name = role.Name!,
                Permissions = permissions
                    .Select(permission => permission.Name)
                    .OrderBy(name => name)
                    .ToList(),
            }
        );
    }
}
