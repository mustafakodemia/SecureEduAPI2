using SecureEduApi.Common.Base;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// API key used by the SecureEdu Connector plugin and trusted system clients. The raw
/// secret is never stored; only a strong hash (<see cref="KeyHash"/>) and the public id.
/// </summary>
public sealed class ApiKey : Entity<Guid>, IAggregateRoot
{
    public Guid SiteId { get; private set; }
    public Guid? PluginVersionId { get; private set; }
    public string PublicKeyId { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ClientType ClientType { get; private set; }
    public string SiteKey { get; private set; } = string.Empty;
    public string Scopes { get; private set; } = string.Empty;
    public ApiKeyStatus Status { get; private set; }
    public DateTime? LastUsedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private ApiKey()
    {
    }

    public ApiKey(
        Guid id, Guid siteId, string publicKeyId, string keyHash, string name,
        ClientType clientType, string siteKey, string scopes)
    {
        Id = id;
        SiteId = siteId;
        PublicKeyId = publicKeyId;
        KeyHash = keyHash;
        Name = name;
        ClientType = clientType;
        SiteKey = siteKey;
        Scopes = scopes;
        Status = ApiKeyStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void MarkUsed() => LastUsedAt = DateTime.UtcNow;

    public void SetStatus(ApiKeyStatus status)
    {
        Status = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == ApiKeyStatus.Revoked || status == ApiKeyStatus.Suspended)
        {
            RevokedAt = DateTime.UtcNow;
        }
    }

    public bool HasScope(string scope) =>
        Status == ApiKeyStatus.Active &&
        (Scopes ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Contains(scope, StringComparer.Ordinal);
}

/// <summary>
/// Refresh token metadata. The raw refresh token is never stored; only a hash.
/// </summary>
public sealed class RefreshToken : Entity<Guid>, IAggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public Guid? ApiKeyId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public ApiKeyStatus Status { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private RefreshToken()
    {
    }

    public RefreshToken(Guid id, Guid userId, string tokenHash, DateTime issuedAt, DateTime expiresAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        IssuedAt = issuedAt;
        ExpiresAt = expiresAt;
        Status = ApiKeyStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Revoke(string? replacedByTokenHash = null)
    {
        Status = ApiKeyStatus.Revoked;
        RevokedAt = DateTime.UtcNow;
        ReplacedByTokenHash = replacedByTokenHash;
        UpdatedAt = DateTime.UtcNow;
    }
}
