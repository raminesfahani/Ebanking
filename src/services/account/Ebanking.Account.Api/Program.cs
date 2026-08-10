using System.Text;
using Ebanking.Account.Domain;
using Ebanking.Account.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Account");
builder.Services.AddAccountInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<AccountDbContext>();
builder.Services.AddKafkaSubscription<LedgerChangedIntegrationEvent>(EventTopics.LedgerChanged);
builder.Services.AddScoped<IEventHandler<LedgerChangedIntegrationEvent>, LedgerPostedBalanceHandler>();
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
    await scope.ServiceProvider.GetRequiredService<AccountDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Account", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/accounts").RequireAuthorization();
g.MapGet("/", async (Guid? customerId, AccountDbContext db) =>
{
    var q = db.Items.AsQueryable();
    if (customerId.HasValue) q = q.Where(x => x.CustomerId == customerId.Value);
    return Results.Ok(await q.OrderByDescending(x => x.CreatedAt).ToListAsync());
});
g.MapPost("/", async (CreateRequest r, AccountDbContext db, IOutboxWriter outbox) =>
{
    var x = new BankAccount(r.CustomerId, r.Type, r.Currency, r.Iban);
    db.Items.Add(x);
    await outbox.AddAsync(new AccountChangedIntegrationEvent(x.Id, x.CustomerId, x.Currency, x.ProjectedBalance, (int)x.Type, x.IsClosed, "Created"), EventTopics.AccountChanged);
    await db.SaveChangesAsync();
    return Results.Created($"/accounts/{x.Id}", x);
});
g.MapGet("/{id:guid}", async (Guid id, AccountDbContext db) =>
    await db.Items.FindAsync(id) is { } x ? Results.Ok(x) : Results.NotFound());
g.MapPost("/{id:guid}/project", async (Guid id, decimal delta, AccountDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    x.Project(delta);
    await outbox.AddAsync(new AccountChangedIntegrationEvent(x.Id, x.CustomerId, x.Currency, x.ProjectedBalance, (int)x.Type, x.IsClosed, "Projected"), EventTopics.AccountChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
app.Run();

record CreateRequest(Guid CustomerId, AccountType Type, string Currency, string? Iban);
public partial class Program { }

sealed class LedgerPostedBalanceHandler(AccountDbContext db) : IEventHandler<LedgerChangedIntegrationEvent>
{
    public async Task HandleAsync(LedgerChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;
        foreach (var line in @event.Lines)
        {
            if (!Guid.TryParse(line.AccountId, out var accountId)) continue;
            var account = await db.Items.FindAsync([accountId], cancellationToken);
            if (account is null) continue;
            var delta = line.Side == 1 ? line.Amount : -line.Amount; // Credit +, Debit -
            account.Project(delta);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
