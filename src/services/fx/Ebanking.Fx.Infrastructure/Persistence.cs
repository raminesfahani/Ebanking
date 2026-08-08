using System.Text.Json;
using Ebanking.Fx.Domain;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Fx.Infrastructure;
public sealed class FxDbContext(DbContextOptions<FxDbContext> options) : DbContext(options) {
 public DbSet<FxRate> Items => Set<FxRate>(); public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
 protected override void OnModelCreating(ModelBuilder modelBuilder){base.OnModelCreating(modelBuilder);modelBuilder.Entity<FxRate>().ToTable("FxRate");}
}
public sealed class OutboxWriter(FxDbContext db) : IOutboxWriter {
 public Task AddAsync(IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(new OutboxMessage{Type=e.EventType,Topic=topic,Content=JsonSerializer.Serialize(e,e.GetType()),OccurredOn=e.OccurredAt});return Task.CompletedTask;}
}
public static class DependencyInjection { public static IServiceCollection AddFxInfrastructure(this IServiceCollection services,IConfiguration config){services.AddDbContext<FxDbContext>(o=>o.UseNpgsql(config.GetConnectionString("Database")));services.AddScoped<IOutboxWriter,OutboxWriter>();return services;}}
