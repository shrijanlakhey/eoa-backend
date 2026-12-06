using EoaBackend.Data;
using EoaBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Auth;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var rolePermissions = new Dictionary<string, string[]>
        {
            [Roles.Employee] = [PermissionNames.EmployeesRead, PermissionNames.DocumentsRead],

            [Roles.Manager] =
            [
                PermissionNames.EmployeesRead,
                PermissionNames.EmployeesCreate,
                PermissionNames.EmployeesUpdate,
                PermissionNames.DocumentsRead,
                PermissionNames.DocumentsCreate,
                PermissionNames.DocumentsUpdate,
                PermissionNames.DocumentsDelete,
                PermissionNames.DepartmentsRead,
                PermissionNames.DesignationsRead,
                PermissionNames.EmploymentTypesRead,
            ],

            [Roles.HR] =
            [
                PermissionNames.UsersRead,
                PermissionNames.UsersCreate,
                PermissionNames.UsersResetPassword,
                PermissionNames.EmployeesRead,
                PermissionNames.EmployeesCreate,
                PermissionNames.EmployeesUpdate,
                PermissionNames.EmployeesDelete,
                PermissionNames.DocumentsRead,
                PermissionNames.DocumentsCreate,
                PermissionNames.DocumentsUpdate,
                PermissionNames.DocumentsDelete,
                PermissionNames.DepartmentsRead,
                PermissionNames.DesignationsRead,
                PermissionNames.EmploymentTypesRead,
            ],

            [Roles.Finance] = [PermissionNames.EmployeesRead],
            [Roles.Admin] = PermissionNames.All,
        };

        foreach (var roleName in rolePermissions.Keys)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new ApplicationRole { Name = roleName });

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        result.Errors.Select(error => error.Description)
                    );

                    throw new InvalidOperationException(
                        $"Could not create role '{roleName}: {errors}'"
                    );
                }
            }
        }

        var existingPermissions = await dbContext.Permissions.ToDictionaryAsync(permission =>
            permission.Name
        );

        foreach (var permissionName in PermissionNames.All)
        {
            if (!existingPermissions.ContainsKey(permissionName))
            {
                var permission = new Permission
                {
                    Id = Guid.NewGuid(),
                    Name = permissionName,
                    IsActive = true,
                };

                dbContext.Permissions.Add(permission);
                existingPermissions[permissionName] = permission;
            }
        }

        await dbContext.SaveChangesAsync();

        var hasRolePermissionAssignments = await dbContext.RolePermissions.AnyAsync();

        if (!hasRolePermissionAssignments)
        {
            var roles = await roleManager
                .Roles.Where(role => role.Name != null)
                .ToDictionaryAsync(role => role.Name!);

            foreach (var rolePermission in rolePermissions)
            {
                var role = roles[rolePermission.Key];

                foreach (var permissionName in rolePermission.Value)
                {
                    var permission = existingPermissions[permissionName];

                    dbContext.RolePermissions.Add(
                        new RolePermission { RoleId = role.Id, PermissionId = permission.Id }
                    );
                }
            }

            await dbContext.SaveChangesAsync();
        }
        // var roles = await roleManager
        //     .Roles.Where(role => role.Name != null)
        //     .ToDictionaryAsync(role => role.Name!);

        // var existingAssignments = await dbContext
        //     .RolePermissions.Select(rolePermission => new
        //     {
        //         rolePermission.RoleId,
        //         rolePermission.PermissionId,
        //     })
        //     .ToListAsync();

        // var assignmentSet = existingAssignments
        //     .Select(assignment => (assignment.RoleId, assignment.PermissionId))
        //     .ToHashSet();

        // foreach (var rolePermission in rolePermissions)
        // {
        //     var role = roles[rolePermission.Key];

        //     foreach (var permissionName in rolePermission.Value)
        //     {
        //         var permission = existingPermissions[permissionName];

        //         if (assignmentSet.Add((role.Id, permission.Id)))
        //         {
        //             dbContext.RolePermissions.Add(
        //                 new RolePermission { RoleId = role.Id, PermissionId = permission.Id }
        //             );
        //         }
        //     }
        // }
        // await dbContext.SaveChangesAsync();
        await SeedAdminAsync(scope.ServiceProvider);
    }

    private static async Task SeedAdminAsync(IServiceProvider services)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Admin email and password not configured.");
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
            };

            var createResult = await userManager.CreateAsync(admin, password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    createResult.Errors.Select(error => error.Description)
                );

                throw new InvalidOperationException($"Could not create admin account: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, Roles.Admin);

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    roleResult.Errors.Select(error => error.Description)
                );

                throw new InvalidOperationException($"Could not assign Admin role: {errors}");
            }
        }
    }
}
