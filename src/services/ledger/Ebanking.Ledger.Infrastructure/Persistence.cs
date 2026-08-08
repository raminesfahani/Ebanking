using System.Text.Json;
using Ebanking.Ledger.Domain;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Ledger.Infrastructure;
public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options) {
 public DbSet<JournalEntry> Items => Set<JournalEntry>(); public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
 protected override void OnModelCreating(ModelBuilder modelBuilder){base.OnModelCreating(modelBuilder);modelBuilder.Entity<JournalEntry>().ToTable("JournalEntry");modelBuilder.Entity<JournalEntry>().OwnsMany(x=>x.Lines, b=>b.ToTable("JournalLines"));}
}
public sealed class OutboxWriter(LedgerDbContext db) : IOutboxWriter {
 public Task AddAsync(IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(new OutboxMessage{Type=e.EventType,Topic=topic,Content=JsonSerializer.Serialize(e,e.GetType()),OccurredOn=e.OccurredAt});return Task.CompletedTask;}
}
public static class DependencyInjection { public static IServiceCollection AddLedgerInfrastructure(this IServiceCollection services,IConfiguration config){services.AddDbContext<LedgerDbContext>(o=>o.UseNpgsql(config.GetConnectionString("Database")));services.AddScoped<IOutboxWriter,OutboxWriter>();return services;}}
