using Ebanking.BuildingBlocks.Infrastructure.Outbox;using Microsoft.AspNetCore.Identity;using Microsoft.AspNetCore.Identity.EntityFrameworkCore;using Microsoft.EntityFrameworkCore;using Microsoft.Extensions.Configuration;using Microsoft.Extensions.DependencyInjection;
namespace Ebanking.Identity.Infrastructure;
public sealed class IdentityDb(DbContextOptions<IdentityDb> o):IdentityDbContext<IdentityUser>(o){public DbSet<OutboxMessage> OutboxMessages=>Set<OutboxMessage>(); public DbSet<InboxMessage> InboxMessages=>Set<InboxMessage>();}
public static class DependencyInjection{public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection s,IConfiguration c){s.AddDbContext<IdentityDb>(o=>o.UseNpgsql(c.GetConnectionString("Database")));s.AddIdentityCore<IdentityUser>(o=>{o.Password.RequiredLength=8;o.User.RequireUniqueEmail=true;}).AddRoles<IdentityRole>().AddEntityFrameworkStores<IdentityDb>();s.AddScoped<IOutboxWriter, OutboxWriter>();return s;}}
public sealed class OutboxWriter(IdentityDb db) : IOutboxWriter {
 public Task AddAsync(Ebanking.SharedKernel.Abstractions.IIntegrationEvent e,string topic,CancellationToken ct=default){db.OutboxMessages.Add(OutboxMessageFactory.Create(e,topic));return Task.CompletedTask;}
}
