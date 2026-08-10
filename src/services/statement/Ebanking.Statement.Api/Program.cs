using System.Text;
using Ebanking.Statement.Domain;
using Ebanking.Statement.Infrastructure;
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
builder.AddEbankingObservability("Statement");
builder.Services.AddStatementInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<StatementDbContext>();
builder.Services.AddKafkaSubscription<LedgerChangedIntegrationEvent>(EventTopics.LedgerChanged);
builder.Services.AddScoped<IEventHandler<LedgerChangedIntegrationEvent>, LedgerStatementProjectionHandler>();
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
    await scope.ServiceProvider.GetRequiredService<StatementDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Statement", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/statements").RequireAuthorization();
g.MapPost("/projection", async (CreateRequest r, StatementDbContext db, IOutboxWriter outbox) =>
{
    var x = new StatementLine(r.AccountId, r.JournalId, r.Description, r.Debit, r.Credit, r.Balance, r.Currency);
    db.Items.Add(x);
    await outbox.AddAsync(new StatementChangedIntegrationEvent(x.Id, x.AccountId, x.JournalEntryId, x.Description, x.Debit, x.Credit, x.Balance, x.Currency, "Projected"), EventTopics.StatementChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapGet("/{accountId:guid}", async (Guid accountId, DateTimeOffset? from, DateTimeOffset? to, StatementDbContext db) =>
    Results.Ok(await db.Items.Where(x => x.AccountId == accountId && (!from.HasValue || x.BookingDate >= from) && (!to.HasValue || x.BookingDate <= to)).OrderBy(x => x.BookingDate).ToListAsync()));
app.Run();
record CreateRequest(Guid AccountId, Guid JournalId, string Description, decimal Debit, decimal Credit, decimal Balance, string Currency);
public partial class Program { }

sealed class LedgerStatementProjectionHandler(StatementDbContext db, IOutboxWriter outbox) : IEventHandler<LedgerChangedIntegrationEvent>
{
    public async Task HandleAsync(LedgerChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;

        foreach (var line in @event.Lines)
        {
            if (!Guid.TryParse(line.AccountId, out var accountId)) continue;
            var debit = line.Side == 0 ? line.Amount : 0m;
            var credit = line.Side == 1 ? line.Amount : 0m;
            var running = await db.Items.Where(x => x.AccountId == accountId)
                .OrderByDescending(x => x.BookingDate)
                .Select(x => x.Balance)
                .FirstOrDefaultAsync(cancellationToken);
            var balance = running + credit - debit;
            var statement = new StatementLine(accountId, @event.JournalId, $"{@event.Reference} ({@event.Action})", debit, credit, balance, line.Currency);
            db.Items.Add(statement);
            await outbox.AddAsync(
                new StatementChangedIntegrationEvent(statement.Id, statement.AccountId, statement.JournalEntryId, statement.Description, statement.Debit, statement.Credit, statement.Balance, statement.Currency, "Projected"),
                EventTopics.StatementChanged,
                cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
