using System.Text;
using Ebanking.Fraud.Domain;
using Ebanking.Fraud.Infrastructure;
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
builder.AddEbankingObservability("Fraud");
builder.Services.AddFraudInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<FraudDbContext>();
builder.Services.AddKafkaSubscription<PaymentChangedIntegrationEvent>(EventTopics.PaymentChanged);
builder.Services.AddScoped<IEventHandler<PaymentChangedIntegrationEvent>, PaymentRiskHandler>();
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
    await scope.ServiceProvider.GetRequiredService<FraudDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Fraud", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/fraud").RequireAuthorization();
g.MapGet("/", async (FraudDbContext db) => Results.Ok(await db.Items.OrderByDescending(x => x.CreatedAt).ToListAsync()));
g.MapPost("/assess", async (AssessRequest r, FraudDbContext db, IOutboxWriter outbox) =>
{
    var x = new RiskAssessment(r.TransferId, r.Amount);
    db.Items.Add(x);
    await outbox.AddAsync(new FraudChangedIntegrationEvent(x.Id, x.TransferId, x.Amount, x.Score, (int)x.Decision, "Assessed"), EventTopics.FraudChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapGet("/{id:guid}", async (Guid id, FraudDbContext db) =>
    await db.Items.FindAsync(id) is { } x ? Results.Ok(x) : Results.NotFound());
app.Run();
record AssessRequest(Guid TransferId, decimal Amount);
public partial class Program { }

sealed class PaymentRiskHandler(FraudDbContext db, IOutboxWriter outbox) : IEventHandler<PaymentChangedIntegrationEvent>
{
    public async Task HandleAsync(PaymentChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;
        // Auto-assess when payment enters RiskCheck (state=1)
        if (@event.State != 1 && !string.Equals(@event.Action, "RiskCheck", StringComparison.OrdinalIgnoreCase))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }
        if (await db.Items.AnyAsync(x => x.TransferId == @event.TransferId, cancellationToken))
        {
            await db.SaveChangesAsync(cancellationToken);
            return;
        }
        var assessment = new RiskAssessment(@event.TransferId, @event.Amount);
        db.Items.Add(assessment);
        await outbox.AddAsync(
            new FraudChangedIntegrationEvent(assessment.Id, assessment.TransferId, assessment.Amount, assessment.Score, (int)assessment.Decision, "Assessed"),
            EventTopics.FraudChanged,
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
