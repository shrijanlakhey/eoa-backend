using System.Security.Claims;
using EoaBackend.Data;
using EoaBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Auth;

public sealed class PermissionAuthorizationHandler(ApplicationDbContext dbContext)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement
    )
    {
        var roleNames = context
            .User.Claims.Where(claim => claim.Type == "role" || claim.Type == ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToList();

        if (roleNames.Count == 0)
        {
            return;
        }

        var hasPermission = await dbContext
            .RolePermissions.AsNoTracking()
            .AnyAsync(rolePermission =>
                roleNames.Contains(rolePermission.Role.Name!)
                && rolePermission.Permission.Name == requirement.Permission
                && rolePermission.Permission.IsActive
            );

        if (hasPermission)
        {
            context.Succeed(requirement);
        }
    }
}
