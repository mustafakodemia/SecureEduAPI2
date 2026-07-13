using SecureEduApi.Common.Base;
using SecureEduApi.Common.Exceptions;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// Metadata for a short-lived Launch Token (JWT). The raw JWT is never stored; only the
/// hash of its <c>jti</c> claim. Replay protection is enforced by the atomic transition
/// from <see cref="TokenStatus.Issued"/> to <see cref="TokenStatus.Consumed"/>.
/// </summary>
public sealed class PlaybackToken : Entity<Guid>, IAggregateRoot
{
    public string TokenJtiHash { get; private set; } = string.Empty;
    public Guid UserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public Guid SiteId { get; private set; }
    public Guid? CourseId { get; private set; }
    public Guid? LessonId { get; private set; }
    public Guid? LessonMappingId { get; private set; }
    public string Issuer { get; private set; } = string.Empty;
    public string Audience { get; private set; } = string.Empty;
    public TokenStatus TokenStatus { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public DateTime? NotBeforeAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? ConsumedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevocationReason { get; private set; }
    public Guid? IssuedByApiKeyId { get; private set; }
    public string? ClientIpHash { get; private set; }
    public string? UserAgentHash { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PlaybackToken()
    {
    }

    public PlaybackToken(
        Guid id, string tokenJtiHash, Guid userId, Guid siteId, Guid? courseId,
        Guid? lessonId, Guid? lessonMappingId, string issuer, string audience,
        DateTime issuedAt, DateTime? notBeforeAt, DateTime expiresAt, Guid? issuedByApiKeyId,
        string? clientIpHash, string? userAgentHash, string? correlationId)
    {
        Id = id;
        TokenJtiHash = tokenJtiHash;
        UserId = userId;
        SiteId = siteId;
        CourseId = courseId;
        LessonId = lessonId;
        LessonMappingId = lessonMappingId;
        Issuer = issuer;
        Audience = audience;
        TokenStatus = TokenStatus.Issued;
        IssuedAt = issuedAt;
        NotBeforeAt = notBeforeAt;
        ExpiresAt = expiresAt;
        IssuedByApiKeyId = issuedByApiKeyId;
        ClientIpHash = clientIpHash;
        UserAgentHash = userAgentHash;
        CorrelationId = correlationId;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    /// <summary>
    /// Atomically consume the token for a single playback session. Throws a domain
    /// exception when the token cannot be consumed (replay, expiry, revocation, etc.).
    /// The caller is responsible for the database transaction that makes this atomic.
    /// </summary>
    public void Consume(Guid deviceId, DateTime now)
    {
        if (TokenStatus == TokenStatus.Consumed)
        {
            throw new DomainException(
                "PLAYBACK_TOKEN_REPLAYED",
                "The playback token has already been used.");
        }

        if (TokenStatus == TokenStatus.Revoked)
        {
            throw new DomainException(
                "PLAYBACK_TOKEN_INVALID",
                "The playback token is no longer valid.");
        }

        if (TokenStatus == TokenStatus.Rejected || TokenStatus == TokenStatus.Failed)
        {
            throw new DomainException(
                "PLAYBACK_TOKEN_INVALID",
                "The playback token could not be validated.");
        }

        if (ExpiresAt <= now)
        {
            TokenStatus = TokenStatus.Expired;
            UpdatedAt = now;
            throw new DomainException(
                "PLAYBACK_TOKEN_EXPIRED",
                "The playback token has expired.");
        }

        DeviceId = deviceId;
        TokenStatus = TokenStatus.Consumed;
        ConsumedAt = now;
        UpdatedAt = now;
    }

    public void Revoke(string reason, DateTime now)
    {
        if (TokenStatus == TokenStatus.Consumed && ConsumedAt is not null)
        {
            throw new DomainException(
                "TOKEN_ALREADY_REVOKED",
                "The playback token has already been consumed.");
        }

        TokenStatus = TokenStatus.Revoked;
        RevocationReason = reason;
        RevokedAt = now;
        UpdatedAt = now;
    }

    public bool IsInAcceptableStateForConsumption(DateTime now) =>
        TokenStatus == TokenStatus.Issued && ExpiresAt > now;
}
