using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Abstractions.Persistence;

/// <summary>
/// Persists and reads domain entities. Repositories access data only; they never own
/// business authorization, generate JWTs, or expose raw secrets.
/// </summary>
public interface IRepository<TEntity> where TEntity : class
{
    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);
}

public interface IPlaybackTokenRepository : IRepository<PlaybackToken>
{
    Task<PlaybackToken?> GetByJtiHashAsync(string jtiHash, CancellationToken cancellationToken = default);
    Task<bool> JtiHashExistsAsync(string jtiHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically transitions a token from <see cref="TokenStatus.Issued"/> to
    /// <see cref="TokenStatus.Consumed"/> in a single database statement. This is the core
    /// of replay protection and is safe under horizontal scaling because SQL Server is the
    /// source of truth.
    /// </summary>
    Task<TokenConsumeResult> TryConsumeAsync(string jtiHash, Guid deviceId, DateTime now, CancellationToken cancellationToken = default);
}

public sealed record TokenConsumeResult(bool Consumed, TokenStatus? CurrentStatus);

public interface IPlaybackSessionRepository : IRepository<PlaybackSession>
{
    Task<PlaybackSession?> GetByTokenIdAsync(Guid playbackTokenId, CancellationToken cancellationToken = default);
}

public interface IPlaybackHeartbeatRepository : IRepository<PlaybackHeartbeat>
{
    Task<IReadOnlyList<PlaybackHeartbeat>> GetRecentBySessionAsync(Guid playbackSessionId, int limit, CancellationToken cancellationToken = default);
}

public interface ILessonMappingRepository : IRepository<LessonMapping>
{
    Task<LessonMapping?> GetActiveBySiteAndTutorLessonAsync(string siteKey, string tutorLessonId, CancellationToken cancellationToken = default);
}

public interface IVideoSourceRepository : IRepository<VideoSource>
{
    new Task<VideoSource?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IApiKeyRepository : IRepository<ApiKey>
{
    Task<ApiKey?> GetByPublicKeyIdAsync(string publicKeyId, CancellationToken cancellationToken = default);
}

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByWordPressUserAsync(Guid siteId, string wordPressUserId, CancellationToken cancellationToken = default);
    Task<User> GetOrCreateAsync(Guid siteId, string wordPressUserId, CancellationToken cancellationToken = default);
}

public interface ISiteRepository : IRepository<Site>
{
    Task<Site?> GetBySiteKeyAsync(string siteKey, CancellationToken cancellationToken = default);
}

public interface ICourseRepository : IRepository<Course>
{
    Task<Course?> GetByTutorCourseAsync(Guid siteId, string tutorCourseId, CancellationToken cancellationToken = default);
}

public interface ILessonRepository : IRepository<Lesson>
{
    Task<Lesson?> GetByTutorLessonAsync(Guid siteId, string tutorLessonId, CancellationToken cancellationToken = default);
}

public interface IDeviceRepository : IRepository<Device>
{
    Task<Device?> GetByExternalDeviceIdHashAsync(string externalDeviceIdHash, CancellationToken cancellationToken = default);
    Task<Device> GetOrCreateAsync(string externalDeviceIdHash, string? fingerprintHash, string? platform, string? playerVersion, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Device>> ListAsync(int page, int pageSize, CancellationToken cancellationToken = default);
}

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
}

public interface IConfigurationRepository : IRepository<Configuration>
{
    Task<Configuration?> GetActiveAsync(ConfigurationScope scope, string? siteKey, string configKey, CancellationToken cancellationToken = default);
    Task<Configuration?> GetByScopeKeyAsync(ConfigurationScope scope, string configKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Configuration>> GetRuntimeAsync(CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository : IRepository<AuditLog>
{
    Task<IReadOnlyList<AuditLog>> SearchAsync(string? eventType, Guid? userId, Guid? deviceId, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string? eventType, Guid? userId, Guid? deviceId, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
}

public interface IFailedRequestRepository : IRepository<FailedRequest>
{
    Task<IReadOnlyList<FailedRequest>> SearchAsync(string? failureCode, int? statusCode, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string? failureCode, int? statusCode, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
}

public interface ISecurityEventRepository : IRepository<SecurityEvent>
{
    Task<IReadOnlyList<SecurityEvent>> SearchAsync(SecurityEventType? eventType, SecuritySeverity? severity, SecurityEventStatus? status, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountAsync(SecurityEventType? eventType, SecuritySeverity? severity, SecurityEventStatus? status, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
}

public interface IApplicationLogRepository : IRepository<ApplicationLog>
{
    Task<IReadOnlyList<ApplicationLog>> SearchAsync(string? eventType, string? category, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountAsync(string? eventType, string? category, DateTime? from, DateTime? to, CancellationToken cancellationToken = default);
}

public interface IPlayerVersionRepository : IRepository<PlayerVersion>
{
    Task<PlayerVersion?> GetByVersionAsync(string versionNumber, CancellationToken cancellationToken = default);
}

public interface IPluginVersionRepository : IRepository<PluginVersion>
{
    Task<PluginVersion?> GetByVersionAsync(string versionNumber, CancellationToken cancellationToken = default);
}

/// <summary>
/// Unit of work abstraction over the persistence store. Commits must be atomic so that
/// token consumption and replay protection remain strongly consistent.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
