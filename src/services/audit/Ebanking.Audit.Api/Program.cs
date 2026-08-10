using System.Text;
using System.Text.Json;
using Ebanking.Audit.Domain;
using Ebanking.Audit.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.EventBus.Abstractions;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Audit");
builder.Services.AddAuditInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<AuditDbContext>();
builder.Services.AddKafkaSubscription<CustomerChangedIntegrationEvent>(EventTopics.CustomerChanged);
builder.Services.AddKafkaSubscription<AccountChangedIntegrationEvent>(EventTopics.AccountChanged);
builder.Services.AddKafkaSubscription<LedgerChangedIntegrationEvent>(EventTopics.LedgerChanged);
builder.Services.AddKafkaSubscription<PaymentChangedIntegrationEvent>(EventTopics.PaymentChanged);
builder.Services.AddKafkaSubscription<CardChangedIntegrationEvent>(EventTopics.CardChanged);
builder.Services.AddKafkaSubscription<FraudChangedIntegrationEvent>(EventTopics.FraudChanged);
builder.Services.AddKafkaSubscription<LoanChangedIntegrationEvent>(EventTopics.LoanChanged);
builder.Services.AddKafkaSubscription<StatementChangedIntegrationEvent>(EventTopics.StatementChanged);
builder.Services.AddKafkaSubscription<UserRegisteredIntegrationEvent>(EventTopics.UserRegistered);
builder.Services.AddScoped<IEventHandler<CustomerChangedIntegrationEvent>, AuditMirrorHandler<CustomerChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<AccountChangedIntegrationEvent>, AuditMirrorHandler<AccountChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<LedgerChangedIntegrationEvent>, AuditMirrorHandler<LedgerChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<PaymentChangedIntegrationEvent>, AuditMirrorHandler<PaymentChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<CardChangedIntegrationEvent>, AuditMirrorHandler<CardChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<FraudChangedIntegrationEvent>, AuditMirrorHandler<FraudChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<LoanChangedIntegrationEvent>, AuditMirrorHandler<LoanChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<StatementChangedIntegrationEvent>, AuditMirrorHandler<StatementChangedIntegrationEvent>>();
builder.Services.AddScoped<IEventHandler<UserRegisteredIntegrationEvent>, AuditMirrorHandler<UserRegisteredIntegrationEvent>>();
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
    await scope.ServiceProvider.GetRequiredService<AuditDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Audit", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/audit").RequireAuthorization();
g.MapPost("/", async (CreateRequest r, AuditDbContext db, IOutboxWriter outbox) =>
{
    var prev = await db.Items.OrderByDescending(x => x.CreatedAt).Select(x => x.Hash).FirstOrDefaultAsync() ?? "";
    var x = new AuditRecord(r.Actor, r.Action, r.Resource, r.Data, prev);
    db.Items.Add(x);
    await outbox.AddAsync(new AuditChangedIntegrationEvent(x.Id, x.Actor, x.Action, x.Resource, "Created"), EventTopics.AuditChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapGet("/", async (AuditDbContext db) => Results.Ok(await db.Items.OrderBy(x => x.CreatedAt).ToListAsync()));
app.Run();
record CreateRequest(string Actor, string Action, string Resource, string Data);
public partial class Program { }

sealed class AuditMirrorHandler<TEvent>(AuditDbContext db) : IEventHandler<TEvent> where TEvent : class, IIntegrationEvent
{
    public async Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;
        var prev = await db.Items.OrderByDescending(x => x.CreatedAt).Select(x => x.Hash).FirstOrDefaultAsync(cancellationToken) ?? "";
        var data = JsonSerializer.Serialize(@event, @event.GetType());
        db.Items.Add(new AuditRecord("system", @event.EventType, @event.EventId.ToString("N"), data, prev));
        await db.SaveChangesAsync(cancellationToken);
    }
}
