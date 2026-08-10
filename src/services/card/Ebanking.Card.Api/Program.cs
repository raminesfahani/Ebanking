using System.Text;
using Ebanking.Card.Domain;
using Ebanking.Card.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Card");
builder.Services.AddCardInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<CardDbContext>();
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
    await scope.ServiceProvider.GetRequiredService<CardDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Card", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/cards").RequireAuthorization();
g.MapGet("/", async (Guid? accountId, CardDbContext db) =>
    Results.Ok(await db.Items.Where(x => !accountId.HasValue || x.AccountId == accountId).OrderByDescending(x => x.CreatedAt).ToListAsync()));
g.MapPost("/", async (IssueRequest r, CardDbContext db, IOutboxWriter outbox) =>
{
    var x = new BankCard(r.AccountId);
    db.Items.Add(x);
    await outbox.AddAsync(new CardChangedIntegrationEvent(x.Id, x.AccountId, x.MaskedPan, (int)x.Status, "Issued"), EventTopics.CardChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapPost("/{id:guid}/block", async (Guid id, CardDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    x.Block();
    await outbox.AddAsync(new CardChangedIntegrationEvent(x.Id, x.AccountId, x.MaskedPan, (int)x.Status, "Blocked"), EventTopics.CardChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapPost("/{id:guid}/unblock", async (Guid id, CardDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    x.Unblock();
    await outbox.AddAsync(new CardChangedIntegrationEvent(x.Id, x.AccountId, x.MaskedPan, (int)x.Status, "Unblocked"), EventTopics.CardChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
app.Run();
record IssueRequest(Guid AccountId);
public partial class Program { }
