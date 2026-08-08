using System.Text.Json;
using Ebanking.Payment.Domain;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Payment.Infrastructure;
public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options) {
 public DbSet<Transfer> Items => Set<Transfer>(); public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
 protected override void OnModelCreating(ModelBuilder modelBuilder){base.OnModelCreating(modelBuilder);modelBuilder.Entity<Transfer>().ToTable("Transfer");}
}
public sealed class OutboxWriter(PaymentDbContext db) : IOutboxWriter {
 public Task AddAsync(IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(new OutboxMessage{Type=e.EventType,Topic=topic,Content=JsonSerializer.Serialize(e,e.GetType()),OccurredOn=e.OccurredAt});return Task.CompletedTask;}
}
public static class DependencyInjection { public static IServiceCollection AddPaymentInfrastructure(this IServiceCollection services,IConfiguration config){services.AddDbContext<PaymentDbContext>(o=>o.UseNpgsql(config.GetConnectionString("Database")));services.AddScoped<IOutboxWriter,OutboxWriter>();return services;}}
