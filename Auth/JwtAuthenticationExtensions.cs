using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EoaBackend.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EoaBackend.Auth;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var jwtSettings = configuration.GetSection("Jwt");
        var keyValue = jwtSettings["Key"];

        if (string.IsNullOrWhiteSpace(keyValue))
        {
            throw new InvalidOperationException("JWT key is not configured");
        }

        var key = Encoding.UTF8.GetBytes(keyValue);

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings["Issuer"],
                    ValidAudience = jwtSettings["Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = JwtRegisteredClaimNames.Name,
                    RoleClaimType = "role",
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var subject = context
                            .Principal?.FindFirst(JwtRegisteredClaimNames.Sub)
                            ?.Value ?? context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value; 
                            
                        if (!Guid.TryParse(subject, out var userId))
                        {
                            context.Fail("Invalid token subject.");
                            return;
                        }

                        var db =
                            context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();

                        var isActive = await db
                            .Users.AsNoTracking()
                            .AnyAsync(user => user.Id == userId && user.IsActive);

                        if (!isActive)
                        {
                            context.Fail("This account has been deactivated.");
                        }
                    },
                };
            });

        return services;
    }
}
