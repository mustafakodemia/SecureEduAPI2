using Microsoft.EntityFrameworkCore;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Data;
using SecureEduApi.Domain.Entities;

using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Infrastructure.Persistence;

public class EfRepository<T> : IRepository<T> where T : class
{
    protected readonly SecureEduDbContext Db;
    public EfRepository(SecureEduDbContext db) => Db = db;
    public Task AddAsync(T entity, CancellationToken ct = default) => Db.AddAsync(entity, ct).AsTask();
    public Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) => Db.FindAsync<T>([id], ct).AsTask();
    public Task UpdateAsync(T entity, CancellationToken ct = default) { Db.Update(entity); return Task.CompletedTask; }
}

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly SecureEduDbContext _db;
    public UnitOfWork(SecureEduDbContext db) => _db = db;
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

public sealed class SiteRepository : EfRepository<Site>, ISiteRepository
{
    public SiteRepository(SecureEduDbContext db) : base(db) { }
    public Task<Site?> GetBySiteKeyAsync(string siteKey, CancellationToken ct = default) =>
        Db.Sites.FirstOrDefaultAsync(s => s.SiteKey == siteKey, ct);
}

public sealed class UserRepository : EfRepository<User>, IUserRepository
{
    public UserRepository(SecureEduDbContext db) : base(db) { }
    public Task<User?> GetByWordPressUserAsync(Guid siteId, string wordPressUserId, CancellationToken ct = default) =>
        Db.Users.FirstOrDefaultAsync(u => u.SiteId == siteId && u.WordPressUserId == wordPressUserId, ct);

    public async Task<User> GetOrCreateAsync(Guid siteId, string wordPressUserId, CancellationToken ct = default)
    {
        var existing = await GetByWordPressUserAsync(siteId, wordPressUserId, ct);
        if (existing is not null) return existing;
        var user = new User(Guid.NewGuid(), siteId, wordPressUserId, UserType.Student);
        await AddAsync(user, ct);
        return user;
    }
}

public sealed class CourseRepository : EfRepository<Course>, ICourseRepository
{
    public CourseRepository(SecureEduDbContext db) : base(db) { }
    public Task<Course?> GetByTutorCourseAsync(Guid siteId, string tutorCourseId, CancellationToken ct = default) =>
        Db.Courses.FirstOrDefaultAsync(c => c.SiteId == siteId && c.TutorCourseId == tutorCourseId, ct);
}

public sealed class LessonRepository : EfRepository<Lesson>, ILessonRepository
{
    public LessonRepository(SecureEduDbContext db) : base(db) { }
    public Task<Lesson?> GetByTutorLessonAsync(Guid siteId, string tutorLessonId, CancellationToken ct = default) =>
        Db.Lessons.FirstOrDefaultAsync(l => l.SiteId == siteId && l.TutorLessonId == tutorLessonId, ct);
}

public sealed class VideoSourceRepository : EfRepository<VideoSource>, IVideoSourceRepository
{
    public VideoSourceRepository(SecureEduDbContext db) : base(db) { }
}

public sealed class ApiKeyRepository : EfRepository<ApiKey>, IApiKeyRepository
{
    public ApiKeyRepository(SecureEduDbContext db) : base(db) { }
    public Task<ApiKey?> GetByPublicKeyIdAsync(string publicKeyId, CancellationToken ct = default) =>
        Db.ApiKeys.FirstOrDefaultAsync(k => k.PublicKeyId == publicKeyId, ct);
}

public sealed class RefreshTokenRepository : EfRepository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(SecureEduDbContext db) : base(db) { }
    public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        Db.RefreshTokens.FirstOrDefaultAsync(r => r.TokenHash == tokenHash, ct);
}

public sealed class PlayerVersionRepository : EfRepository<PlayerVersion>, IPlayerVersionRepository
{
    public PlayerVersionRepository(SecureEduDbContext db) : base(db) { }
    public Task<PlayerVersion?> GetByVersionAsync(string versionNumber, CancellationToken ct = default) =>
        Db.PlayerVersions.FirstOrDefaultAsync(p => p.VersionNumber == versionNumber, ct);
}

public sealed class PluginVersionRepository : EfRepository<PluginVersion>, IPluginVersionRepository
{
    public PluginVersionRepository(SecureEduDbContext db) : base(db) { }
    public Task<PluginVersion?> GetByVersionAsync(string versionNumber, CancellationToken ct = default) =>
        Db.PluginVersions.FirstOrDefaultAsync(p => p.VersionNumber == versionNumber, ct);
}

public sealed class DeviceRepository : EfRepository<Device>, IDeviceRepository
{
    public DeviceRepository(SecureEduDbContext db) : base(db) { }
    public Task<Device?> GetByExternalDeviceIdHashAsync(string externalDeviceIdHash, CancellationToken ct = default) =>
        Db.Devices.FirstOrDefaultAsync(d => d.ExternalDeviceIdHash == externalDeviceIdHash, ct);

    public async Task<Device> GetOrCreateAsync(string externalDeviceIdHash, string? fingerprintHash, string? platform, string? playerVersion, CancellationToken ct = default)
    {
        var existing = await GetByExternalDeviceIdHashAsync(externalDeviceIdHash, ct);
        if (existing is not null) return existing;
        var device = new Device(Guid.NewGuid(), externalDeviceIdHash, fingerprintHash, platform, playerVersion);
        await AddAsync(device, ct);
        return device;
    }

    public async Task<IReadOnlyList<Device>> ListAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var items = await Db.Devices
            .OrderByDescending(d => d.LastSeenAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return items;
    }
}

public sealed class PlaybackHeartbeatRepository : EfRepository<PlaybackHeartbeat>, IPlaybackHeartbeatRepository
{
    public PlaybackHeartbeatRepository(SecureEduDbContext db) : base(db) { }
    public async Task<IReadOnlyList<PlaybackHeartbeat>> GetRecentBySessionAsync(Guid playbackSessionId, int limit, CancellationToken ct = default)
    {
        var items = await Db.PlaybackHeartbeats
            .Where(h => h.PlaybackSessionId == playbackSessionId)
            .OrderByDescending(h => h.ReceivedAt).Take(limit).ToListAsync(ct);
        return items;
    }
}

