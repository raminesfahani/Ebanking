using System.Text.Json;
using Ebanking.Card.Domain;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Card.Infrastructure;
public sealed class CardDbContext(DbContextOptions<CardDbContext> options) : DbContext(options) {
 public DbSet<BankCard> Items => Set<BankCard>(); public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
 protected override void OnModelCreating(ModelBuilder modelBuilder){base.OnModelCreating(modelBuilder);modelBuilder.Entity<BankCard>().ToTable("BankCard");}
}
public sealed class OutboxWriter(CardDbContext db) : IOutboxWriter {
 public Task AddAsync(IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(new OutboxMessage{Type=e.EventType,Topic=topic,Content=JsonSerializer.Serialize(e,e.GetType()),OccurredOn=e.OccurredAt});return Task.CompletedTask;}
}
public static class DependencyInjection { public static IServiceCollection AddCardInfrastructure(this IServiceCollection services,IConfiguration config){services.AddDbContext<CardDbContext>(o=>o.UseNpgsql(config.GetConnectionString("Database")));services.AddScoped<IOutboxWriter,OutboxWriter>();return services;}}
