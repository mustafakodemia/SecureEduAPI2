using Microsoft.EntityFrameworkCore;
using SecureEduApi.Domain.Entities;

namespace SecureEduApi.Data;

/// <summary>
/// EF Core context for the SecureEdu API database. SQL Server is the source of truth for
/// token lifecycle, replay protection, sessions, devices, mappings, keys, audit and
/// security events. Raw JWTs and API key secrets are never stored.
/// </summary>
public sealed class SecureEduDbContext : DbContext
{
    public SecureEduDbContext(DbContextOptions<SecureEduDbContext> options) : base(options)
    {
    }

    public DbSet<Site> Sites => Set<Site>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonMapping> LessonMappings => Set<LessonMapping>();
    public DbSet<VideoSource> VideoSources => Set<VideoSource>();
    public DbSet<PlaybackToken> PlaybackTokens => Set<PlaybackToken>();
    public DbSet<PlaybackSession> PlaybackSessions => Set<PlaybackSession>();
    public DbSet<PlaybackHeartbeat> PlaybackHeartbeats => Set<PlaybackHeartbeat>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<Configuration> Configurations => Set<Configuration>();
    public DbSet<ApplicationLog> ApplicationLogs => Set<ApplicationLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<FailedRequest> FailedRequests => Set<FailedRequest>();
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();
    public DbSet<PlayerVersion> PlayerVersions => Set<PlayerVersion>();
    public DbSet<PluginVersion> PluginVersions => Set<PluginVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("dbo");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SecureEduDbContext).Assembly);
    }
}
