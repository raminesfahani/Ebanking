using System.Text;
using Ebanking.Fx.Domain;
using Ebanking.Fx.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Fx");
builder.Services.AddFxInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<FxDbContext>();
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
    await scope.ServiceProvider.GetRequiredService<FxDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Fx", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/fx").RequireAuthorization();
g.MapPost("/", async (CreateRequest r, FxDbContext db, IOutboxWriter outbox) =>
{
    var x = new FxRate(r.From, r.To, r.Rate);
    db.Items.Add(x);
    await outbox.AddAsync(new FxChangedIntegrationEvent(x.Id, "Created"), EventTopics.FxChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapGet("/convert", async (string from, string to, decimal amount, FxDbContext db) =>
    await db.Items.Where(x => x.BaseCurrency == from.ToUpper() && x.QuoteCurrency == to.ToUpper())
        .OrderByDescending(x => x.EffectiveAt).FirstOrDefaultAsync() is { } rate
        ? Results.Ok(new { Amount = rate.Convert(amount), Currency = to.ToUpper() })
        : Results.NotFound());
app.Run();
record CreateRequest(string From, string To, decimal Rate);
public partial class Program { }
