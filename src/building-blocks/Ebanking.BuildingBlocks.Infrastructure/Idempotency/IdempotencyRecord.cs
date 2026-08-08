namespace Ebanking.BuildingBlocks.Infrastructure.Idempotency;

public sealed class IdempotencyRecord
{
    public string Key { get; set; } = default!;
    public string RequestHash { get; set; } = default!;
    public string ResponseBody { get; set; } = default!;
    public int StatusCode { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
