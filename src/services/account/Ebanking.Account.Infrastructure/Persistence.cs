using System.Text.Json;
using Ebanking.Account.Domain;
using Ebanking.BuildingBlocks.Infrastructure.Outbox;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Account.Infrastructure;
public sealed class AccountDbContext(DbContextOptions<AccountDbContext> options) : DbContext(options) {
 public DbSet<BankAccount> Items => Set<BankAccount>(); public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
 protected override void OnModelCreating(ModelBuilder modelBuilder){base.OnModelCreating(modelBuilder);modelBuilder.Entity<BankAccount>().ToTable("BankAccount");}
}
public sealed class OutboxWriter(AccountDbContext db) : IOutboxWriter {
 public Task AddAsync(IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(new OutboxMessage{Type=e.EventType,Topic=topic,Content=JsonSerializer.Serialize(e,e.GetType()),OccurredOn=e.OccurredAt});return Task.CompletedTask;}
}
public static class DependencyInjection { public static IServiceCollection AddAccountInfrastructure(this IServiceCollection services,IConfiguration config){services.AddDbContext<AccountDbContext>(o=>o.UseNpgsql(config.GetConnectionString("Database")));services.AddScoped<IOutboxWriter,OutboxWriter>();return services;}}
