using SecureEduApi.Common.Base;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Domain.Entities;

/// <summary>
/// API-side user reference mapped from external WordPress identity. Does not replace
/// WordPress users; it provides stable API-owned relationships for tokens, sessions,
/// devices, audit logs and security events.
/// </summary>
public sealed class User : Entity<Guid>, IAggregateRoot
{
    public Guid SiteId { get; private set; }
    public string WordPressUserId { get; private set; } = string.Empty;
    public string? WooCommerceCustomerId { get; private set; }
    public string? EmailHash { get; private set; }
    public string? DisplayName { get; private set; }
    public UserType UserType { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTime? LastSeenAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private User()
    {
    }

    public User(Guid id, Guid siteId, string wordPressUserId, UserType userType)
    {
        Id = id;
        SiteId = siteId;
        WordPressUserId = wordPressUserId;
        UserType = userType;
        Status = UserStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetStatus(UserStatus status)
    {
        Status = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == UserStatus.Deleted)
        {
            DeletedAt = DateTime.UtcNow;
        }
    }

    public void MarkSeen() => LastSeenAt = DateTime.UtcNow;
}

/// <summary>
/// API-side course reference mapped from Tutor LMS course identity.
/// </summary>
public sealed class Course : Entity<Guid>, IAggregateRoot
{
    public Guid SiteId { get; private set; }
    public string TutorCourseId { get; private set; } = string.Empty;
    public string? CourseKey { get; private set; }
    public string? TitleHash { get; private set; }
    public CourseStatus CourseStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    private Course()
    {
    }

    public Course(Guid id, Guid siteId, string tutorCourseId)
    {
        Id = id;
        SiteId = siteId;
        TutorCourseId = tutorCourseId;
        CourseStatus = CourseStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetStatus(CourseStatus status)
    {
        CourseStatus = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == CourseStatus.Archived)
        {
            ArchivedAt = DateTime.UtcNow;
        }
    }
}

/// <summary>
/// API-side lesson reference mapped from Tutor LMS lesson identity. Lesson ID is the
/// permanent communication object between WordPress and SecureEdu API.
/// </summary>
public sealed class Lesson : Entity<Guid>, IAggregateRoot
{
    public Guid SiteId { get; private set; }
    public Guid CourseId { get; private set; }
    public string TutorLessonId { get; private set; } = string.Empty;
    public string TutorCourseId { get; private set; } = string.Empty;
    public string? LessonKey { get; private set; }
    public LessonStatus LessonStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    private Lesson()
    {
    }

    public Lesson(Guid id, Guid siteId, Guid courseId, string tutorLessonId, string tutorCourseId)
    {
        Id = id;
        SiteId = siteId;
        CourseId = courseId;
        TutorLessonId = tutorLessonId;
        TutorCourseId = tutorCourseId;
        LessonStatus = LessonStatus.Active;
        var now = DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void SetStatus(LessonStatus status)
    {
        LessonStatus = status;
        UpdatedAt = DateTime.UtcNow;
        if (status == LessonStatus.Archived)
        {
            ArchivedAt = DateTime.UtcNow;
        }
    }
}
