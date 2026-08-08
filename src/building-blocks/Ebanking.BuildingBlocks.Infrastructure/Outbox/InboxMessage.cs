namespace Ebanking.BuildingBlocks.Infrastructure.Outbox;

public sealed class InboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = default!;
    public DateTimeOffset ProcessedOn { get; set; } = DateTimeOffset.UtcNow;
}
