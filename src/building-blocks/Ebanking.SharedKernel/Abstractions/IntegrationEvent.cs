namespace Ebanking.SharedKernel.Abstractions;

public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
    public string EventType => GetType().Name;
    public int Version { get; init; } = 1;
    public string? CorrelationId { get; init; }
    public string? CausationId { get; init; }
}
