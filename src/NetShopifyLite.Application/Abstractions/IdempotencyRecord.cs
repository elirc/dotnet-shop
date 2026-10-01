namespace NetShopifyLite.Application.Abstractions;

public sealed class IdempotencyRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Key { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public Guid ResourceId { get; set; }
    public string? RequestFingerprint { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
