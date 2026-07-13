using SecureEduApi.Common.Base;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// API-controlled protected video source reference. Real media locations stay encrypted
/// here and are never exposed to WordPress, browser, logs or unauthorized clients.
/// </summary>
public sealed class VideoSource : Entity<Guid>, IAggregateRoot
{
    public string ProviderKey { get; private set; } = string.Empty;
    public string SourceReferenceEncrypted { get; private set; } = string.Empty;
    public string? SourceHash { get; private set; }
    public string? ContentType { get; private set; }
    public long? DurationSeconds { get; private set; }
    public long? SizeBytes { get; private set; }
    public string? EncryptionMode { get; private set; }
    public string? StorageRegion { get; private set; }
    public SourceStatus SourceStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    private VideoSource()
    {
    }

    public VideoSource(Guid id, string providerKey, string sourceReferenceEncrypted)
    {
        Id = id;
        ProviderKey = providerKey;
        SourceReferenceEncrypted = sourceReferenceEncrypted;
        SourceStatus = SourceStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetStatus(SourceStatus status)
    {
        SourceStatus = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == SourceStatus.Archived)
        {
            ArchivedAt = DateTime.UtcNow;
        }
    }
}

/// <summary>
/// Maps a site, Tutor LMS lesson/course, API lesson and protected video source into an
/// authorized playback mapping. This is the primary bridge between the plugin contract
/// and API-controlled media resolution.
/// </summary>
public sealed class LessonMapping : Entity<Guid>, IAggregateRoot
{
    public Guid SiteId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid LessonId { get; private set; }
    public string TutorLessonId { get; private set; } = string.Empty;
    public string TutorCourseId { get; private set; } = string.Empty;
    public string SiteKey { get; private set; } = string.Empty;
    public Guid VideoSourceId { get; private set; }
    public MappingStatus MappingStatus { get; private set; }
    public bool RequiresDeviceTrust { get; private set; }
    public int? MaxConcurrentSessions { get; private set; }
    public DateTime? AvailableFromAt { get; private set; }
    public DateTime? AvailableUntilAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    private LessonMapping()
    {
    }

    public LessonMapping(
        Guid id, Guid siteId, Guid courseId, Guid lessonId, string tutorLessonId,
        string tutorCourseId, string siteKey, Guid videoSourceId, bool requiresDeviceTrust,
        int? maxConcurrentSessions)
    {
        Id = id;
        SiteId = siteId;
        CourseId = courseId;
        LessonId = lessonId;
        TutorLessonId = tutorLessonId;
        TutorCourseId = tutorCourseId;
        SiteKey = siteKey;
        VideoSourceId = videoSourceId;
        RequiresDeviceTrust = requiresDeviceTrust;
        MaxConcurrentSessions = maxConcurrentSessions;
        MappingStatus = MappingStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Update(Guid videoSourceId, bool requiresDeviceTrust, int? maxConcurrentSessions)
    {
        VideoSourceId = videoSourceId;
        RequiresDeviceTrust = requiresDeviceTrust;
        MaxConcurrentSessions = maxConcurrentSessions;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetStatus(MappingStatus status)
    {
        MappingStatus = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == MappingStatus.Archived)
        {
            ArchivedAt = DateTime.UtcNow;
        }
    }

    public bool IsActiveNow(DateTime now) =>
        MappingStatus == MappingStatus.Active &&
        (AvailableFromAt is null || AvailableFromAt <= now) &&
        (AvailableUntilAt is null || AvailableUntilAt >= now);
}
