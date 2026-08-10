using System.Text;
using Ebanking.Ledger.Domain;
using Ebanking.Ledger.Infrastructure;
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
builder.AddEbankingObservability("Ledger");
builder.Services.AddLedgerInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<LedgerDbContext>();
builder.Services.AddKafkaSubscription<PaymentChangedIntegrationEvent>(EventTopics.PaymentChanged);
builder.Services.AddScoped<IEventHandler<PaymentChangedIntegrationEvent>, PaymentSettlementHandler>();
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
    await scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Ledger", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/ledger").RequireAuthorization();
g.MapGet("/", async (LedgerDbContext db) =>
    Results.Ok(await db.Items.Include(x => x.Lines).OrderByDescending(x => x.CreatedAt).ToListAsync()));
g.MapPost("/", async (PostRequest r, LedgerDbContext db, IOutboxWriter outbox) =>
{
    var x = new JournalEntry(r.Reference, r.Lines.Select(l => new JournalLine(l.AccountId, l.Side, l.Amount, l.Currency)));
    x.Post();
    db.Items.Add(x);
    await outbox.AddAsync(ToEvent(x, "Posted"), EventTopics.LedgerChanged);
    await db.SaveChangesAsync();
    return Results.Created($"/ledger/{x.Id}", x);
});
g.MapGet("/{id:guid}", async (Guid id, LedgerDbContext db) =>
    await db.Items.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id) is { } x ? Results.Ok(x) : Results.NotFound());
g.MapGet("/balances/{accountId}", async (string accountId, LedgerDbContext db) =>
    Results.Ok(await db.Items.Where(x => x.Posted).SelectMany(x => x.Lines).Where(x => x.AccountId == accountId)
        .GroupBy(x => x.Currency)
        .Select(x => new { x.Key, Balance = x.Sum(y => y.Side == EntrySide.Credit ? y.Amount : -y.Amount) })
        .ToListAsync()));
app.Run();

static LedgerChangedIntegrationEvent ToEvent(JournalEntry x, string action) =>
    new(x.Id, x.Reference, x.Lines.Select(l => new LedgerLineDto(l.AccountId, (int)l.Side, l.Amount, l.Currency)).ToList(), action);

record LineRequest(string AccountId, EntrySide Side, decimal Amount, string Currency);
record PostRequest(string Reference, List<LineRequest> Lines);
public partial class Program { }

sealed class PaymentSettlementHandler(LedgerDbContext db, IOutboxWriter outbox) : IEventHandler<PaymentChangedIntegrationEvent>
{
    public async Task HandleAsync(PaymentChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;
        // Settle exactly once when payment reaches Posted (state=3)
        if (@event.State != 3 && !string.Equals(@event.Action, "Posted", StringComparison.OrdinalIgnoreCase))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var reference = $"TRF-{@event.TransferId:N}"[..20];
        if (await db.Items.AnyAsync(x => x.Reference == reference, cancellationToken))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        var journal = new JournalEntry(reference, [
            new JournalLine(@event.Source, EntrySide.Debit, @event.Amount, @event.Currency),
            new JournalLine(@event.Destination, EntrySide.Credit, @event.Amount, @event.Currency),
        ]);
        journal.Post();
        db.Items.Add(journal);
        await outbox.AddAsync(
            new LedgerChangedIntegrationEvent(
                journal.Id,
                journal.Reference,
                journal.Lines.Select(l => new LedgerLineDto(l.AccountId, (int)l.Side, l.Amount, l.Currency)).ToList(),
                "Posted"),
            EventTopics.LedgerChanged,
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
