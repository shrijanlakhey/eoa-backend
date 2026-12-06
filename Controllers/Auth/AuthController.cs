using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.DTOs.Auth;
using EoaBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EoaBackend.Controllers.Auth;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    ITokenService tokenService,
    ApplicationDbContext dbContext,
    IOptions<JwtSettings> jwtOptions
) : ControllerBase
{
    private const string RefreshTokenCookie = "refresh_token";
    private readonly JwtSettings jwtSettings = jwtOptions.Value;

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            return BadRequest(new[] { $"Email '{request.Email}' is already registered" });
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            IsActive = true,
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description));
        }

        var roleResult = await userManager.AddToRoleAsync(user, Roles.Employee);
        if (!roleResult.Succeeded)
        {
            return BadRequest(roleResult.Errors.Select(error => error.Description));
        }

        return Ok($"User '{request.Email}' registered successfully.");
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            return BadRequest("Invalid email or password");
        }

        if (!user.IsActive)
        {
            return BadRequest("This account has been deactivated.");
        }
        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetPermissionsAsync(roles);
        var accessToken = tokenService.CreateAccessToken(user, roles);
        var refreshToken = tokenService.CreateRefreshToken();

        await SaveRefreshToken(user, refreshToken.Token, refreshToken.ExpiresAt);
        SetRefreshTokenCookie(refreshToken.Token);

        return Ok(
            new AuthResponse(
                user.Id,
                user.Email!,
                roles,
                permissions,
                accessToken.Token,
                accessToken.ExpiresAt
            )
        );
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh()
    {
        if (!Request.Cookies.TryGetValue(RefreshTokenCookie, out var rawRefreshToken))
        {
            return Unauthorized();
        }

        var tokenHash = tokenService.HashToken(rawRefreshToken);
        var storedToken = await dbContext
            .RefreshTokens.Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash);

        if (storedToken is null || !storedToken.IsActive)
        {
            DeleteRefreshTokenCookie();
            return Unauthorized();
        }

        var roles = await userManager.GetRolesAsync(storedToken.User);
        var permissions = await GetPermissionsAsync(roles);
        var newAccessToken = tokenService.CreateAccessToken(storedToken.User, roles);
        var newRefreshToken = tokenService.CreateRefreshToken();
        var newRefreshTokenHash = tokenService.HashToken(newRefreshToken.Token);

        storedToken.RevokedAt = DateTimeOffset.UtcNow;
        storedToken.ReplacedByTokenHash = newRefreshTokenHash;

        dbContext.RefreshTokens.Add(
            new RefreshToken
            {
                UserId = storedToken.UserId,
                TokenHash = newRefreshTokenHash,
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = newRefreshToken.ExpiresAt,
            }
        );

        await dbContext.SaveChangesAsync();

        SetRefreshTokenCookie(newRefreshToken.Token);

        return Ok(
            new AuthResponse(
                storedToken.User.Id,
                storedToken.User.Email!,
                roles,
                permissions,
                newAccessToken.Token,
                newAccessToken.ExpiresAt
            )
        );
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (Request.Cookies.TryGetValue(RefreshTokenCookie, out var rawRefreshToken))
        {
            var tokenHash = tokenService.HashToken(rawRefreshToken);
            var storedToken = await dbContext.RefreshTokens.SingleOrDefaultAsync(token =>
                token.TokenHash == tokenHash
            );

            if (storedToken is not null && storedToken.RevokedAt is null)
            {
                storedToken.RevokedAt = DateTimeOffset.UtcNow;
                await dbContext.SaveChangesAsync();
            }
        }
        DeleteRefreshTokenCookie();

        return NoContent();
    }

    private async Task SaveRefreshToken(
        ApplicationUser user,
        string rawToken,
        DateTimeOffset expiresAt
    )
    {
        dbContext.RefreshTokens.Add(
            new RefreshToken
            {
                UserId = user.Id,
                TokenHash = tokenService.HashToken(rawToken),
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = expiresAt,
            }
        );

        await dbContext.SaveChangesAsync();
    }

    private void SetRefreshTokenCookie(string token)
    {
        Response.Cookies.Append(
            RefreshTokenCookie,
            token,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.None,
                Expires = DateTimeOffset.UtcNow.AddDays(jwtSettings.RefreshTokenDays),
                Path = "/api/auth",
            }
        );
    }

    private void DeleteRefreshTokenCookie()
    {
        Response.Cookies.Delete(
            RefreshTokenCookie,
            new CookieOptions
            {
                Secure = true,
                SameSite = SameSiteMode.None,
                Path = "/api/auth",
            }
        );
    }

    private async Task<IList<string>> GetPermissionsAsync(IList<string> roles)
    {
        if (roles.Count == 0)
        {
            return [];
        }

        return await dbContext
            .RolePermissions.AsNoTracking()
            .Where(rolePermission =>
                roles.Contains(rolePermission.Role.Name!) && rolePermission.Permission.IsActive
            )
            .Select(rolePermission => rolePermission.Permission.Name)
            .Distinct()
            .ToListAsync();
    }
}
