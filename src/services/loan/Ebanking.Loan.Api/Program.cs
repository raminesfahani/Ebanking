using System.Text;
using Ebanking.Loan.Domain;
using Ebanking.Loan.Infrastructure;
using Ebanking.BuildingBlocks.EventBus;
using Ebanking.BuildingBlocks.Infrastructure;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.BuildingBlocks.Observability;
using Ebanking.Contracts.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.AddEbankingObservability("Loan");
builder.Services.AddLoanInfrastructure(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddOutboxProcessor<LoanDbContext>();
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
    await scope.ServiceProvider.GetRequiredService<LoanDbContext>().Database.EnsureCreatedAsync();
app.UseCors(); app.UseAuthentication(); app.UseAuthorization(); app.UseEbankingObservability();
app.MapGet("/", () => Results.Ok(new { Service = "Loan", Status = "ok" })).AllowAnonymous();

var g = app.MapGroup("/loans").RequireAuthorization();
g.MapGet("/", async (Guid? customerId, LoanDbContext db) =>
{
    var q = db.Items.AsQueryable();
    if (customerId.HasValue) q = q.Where(x => x.CustomerId == customerId.Value);
    return Results.Ok(await q.OrderByDescending(x => x.CreatedAt).ToListAsync());
});
g.MapPost("/", async (CreateRequest r, LoanDbContext db, IOutboxWriter outbox) =>
{
    var x = new LoanApplication(r.CustomerId, r.Principal, r.Rate, r.Months);
    db.Items.Add(x);
    await outbox.AddAsync(ToEvent(x, "Applied"), EventTopics.LoanChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
g.MapGet("/{id:guid}", async (Guid id, LoanDbContext db) =>
    await db.Items.FindAsync(id) is { } x ? Results.Ok(x) : Results.NotFound());
g.MapPost("/{id:guid}/{action}", async (Guid id, string action, LoanDbContext db, IOutboxWriter outbox) =>
{
    var x = await db.Items.FindAsync(id);
    if (x is null) return Results.NotFound();
    if (action == "approve") x.Approve();
    else if (action == "reject") x.Reject();
    else if (action == "disburse") x.Disburse();
    else return Results.BadRequest();
    await outbox.AddAsync(ToEvent(x, action), EventTopics.LoanChanged);
    await db.SaveChangesAsync();
    return Results.Ok(x);
});
app.Run();

static LoanChangedIntegrationEvent ToEvent(LoanApplication x, string action) =>
    new(x.Id, x.CustomerId, x.Principal, x.AnnualRate, x.TermMonths, (int)x.Status, x.InstallmentAmount, action);

record CreateRequest(Guid CustomerId, decimal Principal, decimal Rate, int Months);
public partial class Program { }
