using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Ebanking.Identity.Domain;
using Ebanking.Identity.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Identity");
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<IdentityDb>();
var secret = builder.Configuration["Jwt:Secret"]!;
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true, ValidateIssuerSigningKey = true,
        ValidIssuer = "ebanking", ValidAudience = "ebanking",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
    await db.Database.EnsureCreatedAsync();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in BankRoles.All)
        if (!await roles.RoleExistsAsync(role))
            await roles.CreateAsync(new IdentityRole(role));
    var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    await Seed(users, "admin@ebank.local", "Admin123!", "Admin");
    await Seed(users, "customer@ebank.local", "Customer123!", "Customer");
}

async Task Seed(UserManager<IdentityUser> users, string email, string password, string role)
{
    if (await users.FindByEmailAsync(email) is null)
    {
        var u = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        if ((await users.CreateAsync(u, password)).Succeeded)
            await users.AddToRoleAsync(u, role);
    }
}

app.MapPost("/identity/register", async (RegisterRequest r, UserManager<IdentityUser> users, IdentityDb db, IOutboxWriter outbox) =>
{
    if (!BankRoles.All.Contains(r.Role)) return Results.BadRequest("Invalid role.");
    var u = new IdentityUser { UserName = r.Email, Email = r.Email };
    var result = await users.CreateAsync(u, r.Password);
    if (!result.Succeeded)
        return Results.ValidationProblem(result.Errors.ToDictionary(x => x.Code, x => new[] { x.Description }));
    await users.AddToRoleAsync(u, r.Role);
    await outbox.AddAsync(new UserRegisteredIntegrationEvent(Guid.Parse(u.Id), u.Email!), EventTopics.UserRegistered);
    await db.SaveChangesAsync();
    return Results.Created($"/identity/users/{u.Id}", new { u.Id, u.Email });
});

app.MapPost("/identity/login", async (LoginRequest r, UserManager<IdentityUser> users) =>
{
    var u = await users.FindByEmailAsync(r.Email);
    if (u is null || !await users.CheckPasswordAsync(u, r.Password)) return Results.Unauthorized();
    var roles = await users.GetRolesAsync(u);
    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, u.Id),
        new(JwtRegisteredClaimNames.Email, u.Email!),
        new(ClaimTypes.Name, u.Email!),
    };
    claims.AddRange(roles.Select(x => new Claim(ClaimTypes.Role, x)));
    var token = new JwtSecurityToken("ebanking", "ebanking", claims, expires: DateTime.UtcNow.AddHours(8),
        signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256));
    return Results.Ok(new { accessToken = new JwtSecurityTokenHandler().WriteToken(token), expiresIn = 28800 });
});

app.MapPost("/identity/mfa-code", async (LoginRequest r, UserManager<IdentityUser> users) =>
{
    var u = await users.FindByEmailAsync(r.Email);
    if (u is null || !await users.CheckPasswordAsync(u, r.Password)) return Results.Unauthorized();
    var code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    return Results.Ok(new { code, expiresIn = 300 });
});

app.MapGet("/", () => Results.Ok(new { Service = "Identity", Status = "ok" }));
app.Run();
record RegisterRequest(string Email, string Password, string Role);
record LoginRequest(string Email, string Password);
public partial class Program { }
