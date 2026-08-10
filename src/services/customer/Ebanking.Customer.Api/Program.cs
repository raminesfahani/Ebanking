using System.Text;
using Ebanking.Customer.Domain;
using Ebanking.Customer.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Customer");
builder.Services.AddCustomerInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<CustomerDbContext>();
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
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<CustomerDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Customer", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/customers").RequireAuthorization();
g.MapGet("/", async (Guid? userId, CustomerDbContext db) =>
    Results.Ok(await db.Items.Where(x => !userId.HasValue || x.UserId == userId).OrderByDescending(x => x.CreatedAt).ToListAsync()));
g.MapPost("/", async (CreateRequest r, CustomerDbContext db, IOutboxWriter outbox) =>
{
    var x = new CustomerProfile(r.UserId, r.FullName, r.NationalId);
    db.Items.Add(x);
    await outbox.AddAsync(new CustomerChangedIntegrationEvent(x.Id, x.UserId, x.FullName, (int)x.KycStatus, "Created"), EventTopics.CustomerChanged);
    await db.SaveChangesAsync();
    return Results.Created($"/customers/{x.Id}", x);
});
g.MapGet("/{id:guid}", async (Guid id, CustomerDbContext db) =>
    await db.Items.FindAsync(id) is { } x ? Results.Ok(x) : Results.NotFound());
g.MapPut("/{id:guid}/kyc", async (Guid id, KycRequest body, CustomerDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    x.SetKyc(body.Status);
    await outbox.AddAsync(new CustomerChangedIntegrationEvent(x.Id, x.UserId, x.FullName, (int)x.KycStatus, "KycUpdated"), EventTopics.CustomerChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
app.Run();
record CreateRequest(Guid UserId, string FullName, string NationalId);
record KycRequest(KycStatus Status);
public partial class Program { }
