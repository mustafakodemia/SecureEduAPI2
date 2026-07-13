using SecureEduApi.Common.Base;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// A playback session created only after a valid Launch Token is submitted and consumed.
/// One consumed Launch Token may initialize at most one Playback Session.
/// </summary>
public sealed class PlaybackSession : Entity<Guid>, IAggregateRoot
{
    public Guid PlaybackTokenId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? DeviceId { get; private set; }
    public Guid? LessonId { get; private set; }
    public Guid? CourseId { get; private set; }
    public Guid? LessonMappingId { get; private set; }
    public Guid? VideoSourceId { get; private set; }
    public SessionStatus SessionStatus { get; private set; }
    public string? SessionAccessTokenHash { get; private set; }
    public DateTime StartedAt { get; private set; }
    public DateTime? LastHeartbeatAt { get; private set; }
    public DateTime? EndedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int HeartbeatIntervalSeconds { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PlaybackSession()
    {
    }

    public PlaybackSession(
        Guid id, Guid playbackTokenId, Guid userId, Guid? deviceId, Guid? lessonId,
        Guid? courseId, Guid? lessonMappingId, Guid? videoSourceId, DateTime expiresAt,
        int heartbeatIntervalSeconds)
    {
        Id = id;
        PlaybackTokenId = playbackTokenId;
        UserId = userId;
        DeviceId = deviceId;
        LessonId = lessonId;
        CourseId = courseId;
        LessonMappingId = lessonMappingId;
        VideoSourceId = videoSourceId;
        SessionStatus = SessionStatus.Active;
        StartedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt;
        HeartbeatIntervalSeconds = heartbeatIntervalSeconds;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetSessionAccessTokenHash(string hash) => SessionAccessTokenHash = hash;

    public void RecordHeartbeat(DateTime now, int? positionSeconds = null)
    {
        LastHeartbeatAt = now;
        UpdatedAt = now;
    }

    public void TransitionTo(SessionStatus status, DateTime now)
    {
        SessionStatus = status;
        if (status is SessionStatus.Completed or SessionStatus.Expired or SessionStatus.Revoked or SessionStatus.Failed)
        {
            EndedAt = now;
        }

        UpdatedAt = now;
    }

    public bool IsActiveAndUnexpired(DateTime now) =>
        SessionStatus == SessionStatus.Active && ExpiresAt > now;
}

/// <summary>
/// Periodic heartbeat received from the Desktop Player during an active session.
/// </summary>
public sealed class PlaybackHeartbeat : Entity<Guid>, IAggregateRoot
{
    public Guid PlaybackSessionId { get; private set; }
    public long PositionSeconds { get; private set; }
    public string? PlayerState { get; private set; }
    public DateTime ReportedAt { get; private set; }
    public DateTime ReceivedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PlaybackHeartbeat()
    {
    }

    public PlaybackHeartbeat(Guid id, Guid playbackSessionId, long positionSeconds, string? playerState, DateTime reportedAt)
    {
        Id = id;
        PlaybackSessionId = playbackSessionId;
        PositionSeconds = positionSeconds;
        PlayerState = playerState;
        ReportedAt = reportedAt;
        ReceivedAt = DateTime.UtcNow;
        CreatedAt = ReceivedAt;
    }
}

/// <summary>
/// Desktop Player device registration/observation. Identifiers and fingerprints are
/// stored only as hashes; trust state enforces device policy.
/// </summary>
public sealed class Device : Entity<Guid>, IAggregateRoot
{
    public Guid? UserId { get; private set; }
    public Guid? PlayerVersionId { get; private set; }
    public string ExternalDeviceIdHash { get; private set; } = string.Empty;
    public string? FingerprintHash { get; private set; }
    public string? Platform { get; private set; }
    public string? PlayerVersion { get; private set; }
    public DeviceTrustStatus TrustStatus { get; private set; }
    public DateTime FirstSeenAt { get; private set; }
    public DateTime LastSeenAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Device()
    {
    }

    public Device(Guid id, string externalDeviceIdHash, string? fingerprintHash, string? platform, string? playerVersion)
    {
        Id = id;
        ExternalDeviceIdHash = externalDeviceIdHash;
        FingerprintHash = fingerprintHash;
        Platform = platform;
        PlayerVersion = playerVersion;
        TrustStatus = DeviceTrustStatus.Unknown;
        var now = DateTime.UtcNow;
        FirstSeenAt = now;
        LastSeenAt = now;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetTrustStatus(DeviceTrustStatus status)
    {
        TrustStatus = status;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkSeen(string? playerVersion)
    {
        LastSeenAt = DateTime.UtcNow;
        if (playerVersion is not null)
        {
            PlayerVersion = playerVersion;
        }

        UpdatedAt = DateTime.UtcNow;
    }
}
