using System.Collections.Concurrent;
using System.Text.Json;
using Ebanking.SharedKernel.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public static class OutboxMessageFactory
{
    public static OutboxMessage Create(IIntegrationEvent @event, string topic) => new()
    {
        Type = @event.GetType().AssemblyQualifiedName ?? @event.GetType().FullName!,
        Topic = topic,
        Content = JsonSerializer.Serialize(@event, @event.GetType()),
        OccurredOn = @event.OccurredAt,
    };
}

/// <summary>
/// EnsureCreated only creates schema for empty databases. Existing service DBs need
/// additive DDL when InboxMessages (or OutboxMessages) is introduced later.
/// </summary>
public static class OutboxSchema
{
    private static readonly ConcurrentDictionary<string, byte> Ensured = new();

    public static async Task EnsureAsync(DbContext db, CancellationToken ct = default)
    {
        var key = db.GetType().FullName ?? db.GetType().Name;
        if (!Ensured.TryAdd(key, 0)) return;

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "InboxMessages" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "Type" text NOT NULL,
                "ProcessedOn" timestamp with time zone NOT NULL
            );
            CREATE TABLE IF NOT EXISTS "OutboxMessages" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "Type" text NOT NULL,
                "Content" text NOT NULL,
                "Topic" text NOT NULL,
                "OccurredOn" timestamp with time zone NOT NULL,
                "ProcessedOn" timestamp with time zone NULL,
                "Error" text NULL
            );
            """,
            ct);
    }
}

public static class InboxGuard
{
    public static async Task<bool> TryAcceptAsync(DbContext db, Guid eventId, string type, CancellationToken ct = default)
    {
        await OutboxSchema.EnsureAsync(db, ct);
        var set = db.Set<InboxMessage>();
        if (await set.AnyAsync(x => x.Id == eventId, ct))
            return false;
        set.Add(new InboxMessage { Id = eventId, Type = type, ProcessedOn = DateTimeOffset.UtcNow });
        return true;
    }
}
