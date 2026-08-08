using System.Text.Json;
using Ebanking.Audit.Domain;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Audit.Infrastructure;
public sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options) {
 public DbSet<AuditRecord> Items => Set<AuditRecord>(); public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
 protected override void OnModelCreating(ModelBuilder modelBuilder){base.OnModelCreating(modelBuilder);modelBuilder.Entity<AuditRecord>().ToTable("AuditRecord");}
}
public sealed class OutboxWriter(AuditDbContext db) : IOutboxWriter {
 public Task AddAsync(IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(new OutboxMessage{Type=e.EventType,Topic=topic,Content=JsonSerializer.Serialize(e,e.GetType()),OccurredOn=e.OccurredAt});return Task.CompletedTask;}
}
public static class DependencyInjection { public static IServiceCollection AddAuditInfrastructure(this IServiceCollection services,IConfiguration config){services.AddDbContext<AuditDbContext>(o=>o.UseNpgsql(config.GetConnectionString("Database")));services.AddScoped<IOutboxWriter,OutboxWriter>();return services;}}
