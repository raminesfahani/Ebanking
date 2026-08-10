using System.Text;
using Ebanking.Notification.Domain;
using Ebanking.Notification.Infrastructure;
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
builder.AddEbankingObservability("Notification");
builder.Services.AddNotificationInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<NotificationDbContext>();
builder.Services.AddKafkaSubscription<PaymentChangedIntegrationEvent>(EventTopics.PaymentChanged);
builder.Services.AddScoped<IEventHandler<PaymentChangedIntegrationEvent>, PaymentNotificationHandler>();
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
    await scope.ServiceProvider.GetRequiredService<NotificationDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Notification", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/notifications").RequireAuthorization();
g.MapPost("/", async (CreateRequest r, NotificationDbContext db, IOutboxWriter outbox, ILoggerFactory lf) =>
{
    var x = new NotificationMessage(r.Recipient, r.Subject, r.Body);
    db.Items.Add(x);
    await db.SaveChangesAsync();
    lf.CreateLogger("ConsoleNotificationProvider").LogInformation("Notification to {Recipient}: {Body}", r.Recipient, r.Body);
    x.MarkSent();
    await outbox.AddAsync(new NotificationChangedIntegrationEvent(x.Id, x.Recipient, x.Subject, (int)x.Status, "Sent"), EventTopics.NotificationChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapGet("/", async (NotificationDbContext db) => Results.Ok(await db.Items.ToListAsync()));
app.Run();
record CreateRequest(string Recipient, string Subject, string Body);
public partial class Program { }

sealed class PaymentNotificationHandler(NotificationDbContext db, IOutboxWriter outbox, ILogger<PaymentNotificationHandler> log)
    : IEventHandler<PaymentChangedIntegrationEvent>
{
    public async Task HandleAsync(PaymentChangedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        if (!await InboxGuard.TryAcceptAsync(db, @event.EventId, @event.EventType, cancellationToken))
            return;
        var subject = $"Payment {@event.Action}";
        var body = $"Transfer {@event.TransferId} {@event.Amount} {@event.Currency} {@event.Source} → {@event.Destination} state={@event.State}";
        var msg = new NotificationMessage("customer@ebank.local", subject, body);
        db.Items.Add(msg);
        await db.SaveChangesAsync(cancellationToken);
        log.LogInformation("{Subject}: {Body}", subject, body);
        msg.MarkSent();
        await outbox.AddAsync(new NotificationChangedIntegrationEvent(msg.Id, msg.Recipient, msg.Subject, (int)msg.Status, "Sent"), EventTopics.NotificationChanged, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
