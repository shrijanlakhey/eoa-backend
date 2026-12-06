using System.Text.Json;
using System.Text.Json.Serialization;
using EoaBackend.Auth;
using EoaBackend.Data;
using EoaBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured"
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString))
);
builder
    .Services.AddIdentity<ApplicationUser, ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthorization(options =>
{
    foreach (var permissionName in PermissionNames.All)
    {
        options.AddPolicy(
            permissionName,
            policy => policy.Requirements.Add(new PermissionRequirement(permissionName))
        );
    }
});
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddValidation();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "Frontend",
        policy =>
        {
            policy
                .WithOrigins("http://localhost:5173")
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
    );
});

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer(
        (document, _, _) =>
        {
            var components = document.Components ??= new OpenApiComponents();
            var securitySchemes =
                components.SecuritySchemes ?? new Dictionary<string, IOpenApiSecurityScheme>();

            components.SecuritySchemes = securitySchemes;

            securitySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Description = "Enter your JWT token.",
            };
            return Task.CompletedTask;
        }
    );
});

builder
    .Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)
        )
    );

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// using (var scope = app.Services.CreateScope())
// {
//     var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
//     var roles = new[] { Roles.Admin, Roles.Employee, Roles.Finance, Roles.HR, Roles.Manager };
//     foreach (var roleName in roles)
//     {
//         if (!await roleManager.RoleExistsAsync(roleName))
//         {
//             var result = await roleManager.CreateAsync(new ApplicationRole { Name = roleName });
//             if (!result.Succeeded)
//             {
//                 var errors = string.Join("; ", result.Errors.Select(error => error.Description));
//                 throw new InvalidOperationException(
//                     $"Could not create role '{roleName}': '{errors}'"
//                 );
//             }
//         }
//     }
// }

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    await dbContext.Database.MigrateAsync();
}
await IdentitySeeder.SeedAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
