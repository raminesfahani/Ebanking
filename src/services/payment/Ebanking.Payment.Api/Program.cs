using System.Text;
using Ebanking.Payment.Domain;
using Ebanking.Payment.Infrastructure;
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
builder.AddEbankingObservability("Payment");
builder.Services.AddPaymentInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<PaymentDbContext>();
builder.Services.AddKafkaSubscription<FraudChangedIntegrationEvent>(EventTopics.FraudChanged);
builder.Services.AddScoped<IEventHandler<FraudChangedIntegrationEvent>, FraudDecisionHandler>();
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
    await scope.ServiceProvider.GetRequiredService<PaymentDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Payment", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/payments").RequireAuthorization();
g.MapGet("/", async (PaymentDbContext db) => Results.Ok(await db.Items.OrderByDescending(x => x.CreatedAt).ToListAsync()));
g.MapPost("/", async (CreateRequest r, PaymentDbContext db, IOutboxWriter outbox) =>
{
    var x = new Transfer(r.Source, r.Destination, r.Amount, r.Currency, r.Rail);
    db.Items.Add(x);
    await outbox.AddAsync(ToEvent(x, "Requested"), EventTopics.PaymentChanged);
    await db.SaveChangesAsync();
    return Results.Created($"/payments/{x.Id}", x);
});
g.MapGet("/{id:guid}", async (Guid id, PaymentDbContext db) =>
    await db.Items.FindAsync(id) is { } x ? Results.Ok(x) : Results.NotFound());
g.MapPost("/{id:guid}/advance", async (Guid id, PaymentDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    string action;
    if (x.State == TransferState.Requested) { x.BeginRiskCheck(); action = "RiskCheck"; }
    else if (x.State == TransferState.RiskCheck) { x.Reserve(); action = "Reserved"; }
    else if (x.State == TransferState.Reserved) { x.MarkPosted(); action = "Posted"; }
    else if (x.State == TransferState.Posted) { x.Complete(); action = "Completed"; }
    else return Results.BadRequest();
    await outbox.AddAsync(ToEvent(x, action), EventTopics.PaymentChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapPost("/{id:guid}/fail", async (Guid id, FailRequest r, PaymentDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    x.Fail(r.Reason ?? "Failed");
    await outbox.AddAsync(ToEvent(x, "Failed"), EventTopics.PaymentChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
app.Run();

static PaymentChangedIntegrationEvent ToEvent(Transfer x, string action) =>
    new(x.Id, x.SourceAccount, x.DestinationAccount, x.Amount, x.Currency, (int)x.Rail, (int)x.State, action, x.FailureReason);

record CreateRequest(string Source, string Destination, decimal Amount, string Currency, PaymentRail Rail);
record FailRequest(string? Reason);
public partial class Program { }

sealed class FraudDecisionHandler(PaymentDbContext db, IOutboxWriter outbox) : IEventHandler<FraudChangedIntegrationEvent>
{
    public async Task HandleAsync(FraudChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;
        // Decision: 0 Approve, 1 Review, 2 Reject
        if (@event.Decision != 2) { await db.SaveChangesAsync(cancellationToken); return; }
        var transfer = await db.Items.FindAsync([@event.TransferId], cancellationToken);
        if (transfer is null || transfer.State is TransferState.Completed or TransferState.Failed)
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }
        transfer.Fail($"Fraud rejected (score={@event.Score})");
        await outbox.AddAsync(ToEvent(transfer, "Failed"), EventTopics.PaymentChanged, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    static PaymentChangedIntegrationEvent ToEvent(Transfer x, string action) =>
        new(x.Id, x.SourceAccount, x.DestinationAccount, x.Amount, x.Currency, (int)x.Rail, (int)x.State, action, x.FailureReason);
}
