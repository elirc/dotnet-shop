using System.Security.Cryptography;
using System.Text.Json;
using NetShopifyLite.Domain.Common;

namespace NetShopifyLite.Application.Abstractions;

public static class RequestIdentity
{
    public static string Fingerprint<T>(T request) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));

    public static void RequireMatch(IdempotencyRecord existing, string fingerprint)
    {
        if (existing.RequestFingerprint is null)
            throw new DomainException("Legacy idempotency record has no request identity; manual reconciliation is required before replay.");
        if (!string.Equals(existing.RequestFingerprint, fingerprint, StringComparison.Ordinal))
            throw new DomainException("This idempotency key was already used for a different request.");
    }
}
