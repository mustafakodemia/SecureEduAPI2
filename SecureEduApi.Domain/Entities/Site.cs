using SecureEduApi.Common.Base;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// Registered WordPress site or tenant record. The plugin sends <c>siteKey</c> in API
/// requests; the API uses this record to scope API keys, users, courses, lessons,
/// configuration and lesson mappings without reading WordPress databases.
/// </summary>
public sealed class Site : Entity<Guid>, IAggregateRoot
{
    public string SiteKey { get; private set; } = string.Empty;
    public string? SiteUrlHash { get; private set; }
    public string? DisplayName { get; private set; }
    public SiteStatus Status { get; private set; }
    public DateTime RegisteredAt { get; private set; }
    public DateTime? LastSeenAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private Site()
    {
    }

    public Site(Guid id, string siteKey, string? siteUrlHash, string? displayName, SiteStatus status)
    {
        Id = id;
        SetSiteKey(siteKey);
        SiteUrlHash = siteUrlHash;
        DisplayName = displayName;
        Status = status;
        var now = DateTime.UtcNow;
        RegisteredAt = now;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetSiteKey(string siteKey)
    {
        if (string.IsNullOrWhiteSpace(siteKey))
        {
            throw new ArgumentException("SiteKey is required.", nameof(siteKey));
        }

        SiteKey = siteKey;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkSeen() => LastSeenAt = DateTime.UtcNow;

    public void SetStatus(SiteStatus status)
    {
        Status = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == SiteStatus.Deleted)
        {
            DeletedAt = DateTime.UtcNow;
        }
    }
}
