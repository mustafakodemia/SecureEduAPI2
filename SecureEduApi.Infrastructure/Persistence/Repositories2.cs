using Microsoft.EntityFrameworkCore;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Data;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Infrastructure.Persistence;

public sealed class PlaybackTokenRepository : EfRepository<PlaybackToken>, IPlaybackTokenRepository
{
    public PlaybackTokenRepository(SecureEduDbContext db) : base(db) { }

    public Task<PlaybackToken?> GetByJtiHashAsync(string jtiHash, CancellationToken ct = default) =>
        Db.PlaybackTokens.FirstOrDefaultAsync(t => t.TokenJtiHash == jtiHash, ct);

    public Task<bool> JtiHashExistsAsync(string jtiHash, CancellationToken ct = default) =>
        Db.PlaybackTokens.AnyAsync(t => t.TokenJtiHash == jtiHash, ct);

    /// <summary>
    /// Atomically consumes a token. Because <see cref="PlaybackToken.TokenStatus"/> is a
    /// concurrency token, the UPDATE ... WHERE TokenStatus='Issued' statement affects at most
    /// one row. This is safe under horizontal scaling; SQL Server is the source of truth.
    /// </summary>
    public async Task<TokenConsumeResult> TryConsumeAsync(string jtiHash, Guid deviceId, DateTime now, CancellationToken ct = default)
    {
        var rows = await Db.PlaybackTokens
            .Where(t => t.TokenJtiHash == jtiHash && t.TokenStatus == TokenStatus.Issued)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.TokenStatus, TokenStatus.Consumed)
                .SetProperty(t => t.DeviceId, deviceId)
                .SetProperty(t => t.ConsumedAt, now)
                .SetProperty(t => t.UpdatedAt, now), ct);

        if (rows > 0)
        {
            return new TokenConsumeResult(true, TokenStatus.Consumed);
        }

        var current = await Db.PlaybackTokens
            .Where(t => t.TokenJtiHash == jtiHash)
            .Select(t => t.TokenStatus)
            .FirstOrDefaultAsync(ct);
        return new TokenConsumeResult(false, current);
    }
}

public sealed class PlaybackSessionRepository : EfRepository<PlaybackSession>, IPlaybackSessionRepository
{
    public PlaybackSessionRepository(SecureEduDbContext db) : base(db) { }
    public Task<PlaybackSession?> GetByTokenIdAsync(Guid playbackTokenId, CancellationToken ct = default) =>
        Db.PlaybackSessions.FirstOrDefaultAsync(s => s.PlaybackTokenId == playbackTokenId, ct);
}

public sealed class LessonMappingRepository : EfRepository<LessonMapping>, ILessonMappingRepository
{
    public LessonMappingRepository(SecureEduDbContext db) : base(db) { }
    public Task<LessonMapping?> GetActiveBySiteAndTutorLessonAsync(string siteKey, string tutorLessonId, CancellationToken ct = default) =>
        Db.LessonMappings.FirstOrDefaultAsync(m =>
            m.SiteKey == siteKey && m.TutorLessonId == tutorLessonId && m.MappingStatus == MappingStatus.Active, ct);
}

public sealed class ConfigurationRepository : EfRepository<Configuration>, IConfigurationRepository
{
    public ConfigurationRepository(SecureEduDbContext db) : base(db) { }

    public Task<Configuration?> GetActiveAsync(ConfigurationScope scope, string? siteKey, string configKey, CancellationToken ct = default) =>
        Db.Configurations.FirstOrDefaultAsync(c =>
            c.Scope == scope && c.ConfigKey == configKey && c.IsActive &&
            (c.SiteKey == siteKey || (siteKey == null && c.SiteKey == null)), ct);

    public Task<Configuration?> GetByScopeKeyAsync(ConfigurationScope scope, string configKey, CancellationToken ct = default) =>
        Db.Configurations.FirstOrDefaultAsync(c => c.Scope == scope && c.ConfigKey == configKey, ct);

    public async Task<IReadOnlyList<Configuration>> GetRuntimeAsync(CancellationToken ct = default)
    {
        var items = await Db.Configurations.Where(c => c.IsActive).ToListAsync(ct);
        return items;
    }
}

public sealed class AuditLogRepository : EfRepository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(SecureEduDbContext db) : base(db) { }

    public async Task<IReadOnlyList<AuditLog>> SearchAsync(string? eventType, Guid? userId, Guid? deviceId, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        var query = Db.AuditLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(eventType)) query = query.Where(a => a.EventType == eventType);
        if (userId is not null) query = query.Where(a => a.UserId == userId);
        if (deviceId is not null) query = query.Where(a => a.DeviceId == deviceId);
        if (from is not null) query = query.Where(a => a.OccurredAt >= from);
        if (to is not null) query = query.Where(a => a.OccurredAt <= to);
        var items = await query.OrderByDescending(a => a.OccurredAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return items;
    }

    public Task<int> CountAsync(string? eventType, Guid? userId, Guid? deviceId, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = Db.AuditLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(eventType)) query = query.Where(a => a.EventType == eventType);
        if (userId is not null) query = query.Where(a => a.UserId == userId);
        if (deviceId is not null) query = query.Where(a => a.DeviceId == deviceId);
        if (from is not null) query = query.Where(a => a.OccurredAt >= from);
        if (to is not null) query = query.Where(a => a.OccurredAt <= to);
        return query.CountAsync(ct);
    }
}

public sealed class FailedRequestRepository : EfRepository<FailedRequest>, IFailedRequestRepository
{
    public FailedRequestRepository(SecureEduDbContext db) : base(db) { }

    public async Task<IReadOnlyList<FailedRequest>> SearchAsync(string? failureCode, int? statusCode, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        var query = Db.FailedRequests.AsQueryable();
        if (!string.IsNullOrWhiteSpace(failureCode)) query = query.Where(f => f.FailureCode == failureCode);
        if (statusCode is not null) query = query.Where(f => f.StatusCode == statusCode);
        if (from is not null) query = query.Where(f => f.OccurredAt >= from);
        if (to is not null) query = query.Where(f => f.OccurredAt <= to);
        var items = await query.OrderByDescending(f => f.OccurredAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return items;
    }

    public Task<int> CountAsync(string? failureCode, int? statusCode, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = Db.FailedRequests.AsQueryable();
        if (!string.IsNullOrWhiteSpace(failureCode)) query = query.Where(f => f.FailureCode == failureCode);
        if (statusCode is not null) query = query.Where(f => f.StatusCode == statusCode);
        if (from is not null) query = query.Where(f => f.OccurredAt >= from);
        if (to is not null) query = query.Where(f => f.OccurredAt <= to);
        return query.CountAsync(ct);
    }
}

public sealed class SecurityEventRepository : EfRepository<SecurityEvent>, ISecurityEventRepository
{
    public SecurityEventRepository(SecureEduDbContext db) : base(db) { }

    public async Task<IReadOnlyList<SecurityEvent>> SearchAsync(SecurityEventType? eventType, SecuritySeverity? severity, SecurityEventStatus? status, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        var query = Db.SecurityEvents.AsQueryable();
        if (eventType is not null) query = query.Where(s => s.EventType == eventType);
        if (severity is not null) query = query.Where(s => s.Severity == severity);
        if (status is not null) query = query.Where(s => s.Status == status);
        if (from is not null) query = query.Where(s => s.DetectedAt >= from);
        if (to is not null) query = query.Where(s => s.DetectedAt <= to);
        var items = await query.OrderByDescending(s => s.DetectedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return items;
    }

    public Task<int> CountAsync(SecurityEventType? eventType, SecuritySeverity? severity, SecurityEventStatus? status, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = Db.SecurityEvents.AsQueryable();
        if (eventType is not null) query = query.Where(s => s.EventType == eventType);
        if (severity is not null) query = query.Where(s => s.Severity == severity);
        if (status is not null) query = query.Where(s => s.Status == status);
        if (from is not null) query = query.Where(s => s.DetectedAt >= from);
        if (to is not null) query = query.Where(s => s.DetectedAt <= to);
        return query.CountAsync(ct);
    }
}
