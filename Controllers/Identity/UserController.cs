using System.Security.Cryptography;
using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Identity.Users;
using EoaBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EoaBackend.Controllers.Identity;

[Authorize]
[ApiController]
[Route("api/users")]
public class UserController(
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    ApplicationDbContext dbContext
) : ControllerBase
{
    private static readonly string[] AssignableRoles =
    [
        Roles.Admin,
        Roles.Employee,
        Roles.Manager,
        Roles.HR,
        Roles.Finance,
    ];

    [Authorize(Policy = PermissionNames.UsersRead)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserAccountResponse>>> GetUsers()
    {
        var users = await dbContext.Users.AsNoTracking().OrderBy(user => user.Email).ToListAsync();

        var links = await dbContext
            .Employees.AsNoTracking()
            .Where(employee => employee.UserId != null)
            .Select(employee => new
            {
                UserId = employee.UserId!.Value,
                employee.Id,
                employee.EmployeeCode,
                Name = employee.FirstName + " " + employee.LastName,
                DepartmentName = employee.Department.Name,
            })
            .ToDictionaryAsync(link => link.UserId);

        var roleRows = await dbContext
            .UserRoles.Join(
                dbContext.Roles,
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => new { userRole.UserId, role.Name }
            )
            .ToListAsync();

        var rolesByUser = roleRows
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(row => row.Name!).OrderBy(name => name).ToList()
            );

        var result = users.Select(user =>
        {
            links.TryGetValue(user.Id, out var link);
            rolesByUser.TryGetValue(user.Id, out var roles);

            return new UserAccountResponse
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                Roles = roles ?? [],
                IsActive = user.IsActive,
                EmployeeId = link?.Id,
                EmployeeCode = link?.EmployeeCode,
                EmployeeName = link?.Name,
                DepartmentName = link?.DepartmentName,
            };
        });

        return Ok(result);
    }

    [Authorize(Policy = PermissionNames.UsersRead)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserAccountResponse>> GetUser(Guid id)
    {
        var account = await FindAccountAsync(id);
        return account is null ? NotFound("User account not found.") : Ok(account);
    }

    [Authorize(Policy = PermissionNames.UsersCreate)]
    public async Task<ActionResult<CreateUserAccountResponse>> CreateUser(
        CreateUserAccountRequest request
    )
    {
        if (request.EmployeeId == Guid.Empty)
        {
            return BadRequest("Select an employee.");
        }

        var roles = request.Roles.Distinct().ToArray();

        var employee = await dbContext.Employees.SingleOrDefaultAsync(employee =>
            employee.Id == request.EmployeeId
        );

        if (employee is null)
        {
            return NotFound("Employee not found.");
        }

        if (employee.UserId is not null)
        {
            return Conflict("That employee already has a login account.");
        }

        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            return Conflict($"Email '{request.Email}' is already registered.");
        }

        var invalidRoles = roles.Where(role => !AssignableRoles.Contains(role)).ToArray();
        if (invalidRoles.Length > 0)
        {
            return BadRequest($"Unknown role(s): {string.Join(", ", invalidRoles)}.");
        }

        if (!await CanAssignRolesAsync(roles))
        {
            return Forbid();
        }

        var temporaryPassword = string.IsNullOrWhiteSpace(request.Password)
            ? GenerateTemporaryPassword()
            : null;
        var password = request.Password ?? temporaryPassword!;

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            IsActive = true,
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return BadRequest(createResult.Errors.Select(error => error.Description));
        }

        var roleResult = await userManager.AddToRolesAsync(user, roles);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return BadRequest(roleResult.Errors.Select(error => error.Description));
        }

        employee.UserId = user.Id;

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        var account =
            await FindAccountAsync(user.Id)
            ?? throw new InvalidOperationException("Created account could not be reloaded.");

        return CreatedAtAction(
            nameof(GetUser),
            new { id = user.Id },
            new CreateUserAccountResponse
            {
                Account = account,
                TemporaryPassword = temporaryPassword,
            }
        );
    }

    [Authorize(Policy = PermissionNames.UsersUpdate)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, UpdateUserAccountRequest request)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return NotFound("User account not found.");
        }

        var roles = request.Roles.Distinct().ToArray();
        var invalidRoles = roles.Where(role => !AssignableRoles.Contains(role)).ToArray();
        if (invalidRoles.Length > 0)
        {
            return BadRequest($"Unknown role(s): {string.Join(", ", invalidRoles)}.");
        }

        if (!await CanAssignRolesAsync(roles))
        {
            return Forbid();
        }

        var currentUserId = userManager.GetUserId(User);
        var isSelf = string.Equals(
            currentUserId,
            id.ToString(),
            StringComparison.OrdinalIgnoreCase
        );

        if (isSelf && !request.IsActive)
        {
            return BadRequest("You cannot deactivate your own account.");
        }

        var currentRoles = await userManager.GetRolesAsync(user);

        if (isSelf && currentRoles.Contains(Roles.Admin) && !roles.Contains(Roles.Admin))
        {
            return BadRequest("You cannot remove your own Administrator role.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var toRemove = currentRoles.Except(roles).ToArray();
        var toAdd = roles.Except(currentRoles).ToArray();

        if (toRemove.Length > 0)
        {
            var result = await userManager.RemoveFromRolesAsync(user, toRemove);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                return BadRequest(result.Errors.Select(error => error.Description));
            }
        }

        if (toAdd.Length > 0)
        {
            var result = await userManager.AddToRolesAsync(user, toAdd);
            if (!result.Succeeded)
            {
                await transaction.RollbackAsync();
                return BadRequest(result.Errors.Select(error => error.Description));
            }
        }
        if (user.IsActive != request.IsActive)
        {
            user.IsActive = request.IsActive;
            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return BadRequest(updateResult.Errors.Select(error => error.Description));
            }
        }

        if (!request.IsActive)
        {
            await RevokeRefreshTokensAsync(user.Id);
        }

        await transaction.CommitAsync();
        return NoContent();
    }

    [Authorize(Policy = PermissionNames.UsersResetPassword)]
    [HttpPost("{id:guid}/reset-password")]
    public async Task<ActionResult<ResetPasswordResponse>> ResetPassword(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return NotFound("User account not found.");
        }

        var temporaryPassword = GenerateTemporaryPassword();
        var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await userManager.ResetPasswordAsync(user, resetToken, temporaryPassword);

        if (!resetResult.Succeeded)
        {
            return BadRequest(resetResult.Errors.Select(error => error.Description));
        }

        await RevokeRefreshTokensAsync(user.Id);

        return Ok(new ResetPasswordResponse(temporaryPassword));
    }

    [Authorize(Policy = PermissionNames.UsersDelete)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
        {
            return NotFound("User account not found.");
        }

        if (
            string.Equals(
                userManager.GetUserId(User),
                id.ToString(),
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return BadRequest("You cannot delete your own account.");
        }

        var linkedEmployee = await dbContext.Employees.SingleOrDefaultAsync(employee =>
            employee.UserId == id
        );

        if (linkedEmployee is not null)
        {
            linkedEmployee.UserId = null;
            await dbContext.SaveChangesAsync();
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description));
        }

        return NoContent();
    }

    private async Task<UserAccountResponse?> FindAccountAsync(Guid id)
    {
        var user = await userManager
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == id);

        if (user is null)
        {
            return null;
        }

        var link = await dbContext
            .Employees.AsNoTracking()
            .Where(employee => employee.UserId == id)
            .Select(employee => new
            {
                employee.Id,
                employee.EmployeeCode,
                Name = employee.FirstName + " " + employee.LastName,
                DepartmentName = employee.Department.Name,
            })
            .SingleOrDefaultAsync();

        var roles = await userManager.GetRolesAsync(user);

        return new UserAccountResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            Roles = roles.OrderBy(role => role).ToList(),
            IsActive = user.IsActive,
            EmployeeId = link?.Id,
            EmployeeCode = link?.EmployeeCode,
            EmployeeName = link?.Name,
            DepartmentName = link?.DepartmentName,
        };
    }

    private async Task<bool> CanAssignRolesAsync(IEnumerable<string> roles)
    {
        var elevated = roles.Where(role => role != Roles.Employee).ToArray();

        if (elevated.Length == 0)
        {
            return true;
        }

        var result = await authorizationService.AuthorizeAsync(User, PermissionNames.RolesManage);

        return result.Succeeded;
    }

    private async Task RevokeRefreshTokensAsync(Guid userId)
    {
        var activeTokens = await dbContext
            .RefreshTokens.Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync();

        if (activeTokens.Count == 0)
        {
            return;
        }

        foreach (var token in activeTokens)
        {
            token.RevokedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync();
    }

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lower = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "2456789";
        const string symbols = "!@$%^&*";

        var all = upper + lower + digits + symbols;

        var chars = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)],
        };

        while (chars.Count < 12)
        {
            chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);
        }

        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string([.. chars]);
    }
}
