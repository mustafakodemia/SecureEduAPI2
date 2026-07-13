using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public interface ILessonMappingService
{
    Task<Result<LessonMappingResponse>> GetMappingAsync(string siteKey, string tutorLessonId, CancellationToken ct = default);
    Task<Result<CreateLessonMappingResponse>> CreateAsync(CreateLessonMappingRequest request, Guid? updatedByUserId, string correlationId, CancellationToken ct = default);
    Task<Result<UpdateLessonMappingResponse>> UpdateAsync(Guid lessonMappingId, UpdateLessonMappingRequest request, string correlationId, CancellationToken ct = default);
    Task<Result<DisableLessonMappingResponse>> DisableAsync(Guid lessonMappingId, DisableLessonMappingRequest request, string correlationId, CancellationToken ct = default);
}

public sealed class LessonMappingService : ILessonMappingService
{
    private readonly ILessonMappingRepository _mappings;
    private readonly ISiteRepository _sites;
    private readonly ICourseRepository _courses;
    private readonly ILessonRepository _lessons;
    private readonly IVideoSourceRepository _videoSources;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public LessonMappingService(
        ILessonMappingRepository mappings,
        ISiteRepository sites,
        ICourseRepository courses,
        ILessonRepository lessons,
        IVideoSourceRepository videoSources,
        IAuditService audit,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _mappings = mappings;
        _sites = sites;
        _courses = courses;
        _lessons = lessons;
        _videoSources = videoSources;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<LessonMappingResponse>> GetMappingAsync(string siteKey, string tutorLessonId, CancellationToken ct = default)
    {
        var mapping = await _mappings.GetActiveBySiteAndTutorLessonAsync(siteKey, tutorLessonId, ct);
        if (mapping is null)
        {
            return Result.Failure(ErrorCodes.LessonMappingNotFound, "No active lesson mapping exists.", 404);
        }

        return Result.Success(new LessonMappingResponse(
            mapping.Id.ToString("N"), mapping.SiteKey, mapping.TutorLessonId, mapping.TutorCourseId,
            mapping.MappingStatus.ToString(), mapping.RequiresDeviceTrust, mapping.MaxConcurrentSessions));
    }

    public async Task<Result<CreateLessonMappingResponse>> CreateAsync(CreateLessonMappingRequest request, Guid? updatedByUserId, string correlationId, CancellationToken ct = default)
    {
        var site = await _sites.GetBySiteKeyAsync(request.SiteKey, ct);
        if (site is null)
        {
            return Result.Failure(ErrorCodes.PluginApiKeyInvalid, "The site is not registered.", 404);
        }

        var existing = await _mappings.GetActiveBySiteAndTutorLessonAsync(request.SiteKey, request.TutorLessonId, ct);
        if (existing is not null)
        {
            return Result.Failure(ErrorCodes.LessonMappingDuplicate, "A lesson mapping already exists.", 409);
        }

        var videoSource = await _videoSources.GetByIdAsync(Guid.Parse(request.VideoSourceId), ct);
        if (videoSource is null)
        {
            return Result.Failure(ErrorCodes.VideoSourceNotFound, "The video source was not found.", 404);
        }

        Course? course = null;
        if (!string.IsNullOrWhiteSpace(request.TutorCourseId))
        {
            course = await _courses.GetByTutorCourseAsync(site.Id, request.TutorCourseId, ct);
        }

        var lesson = await _lessons.GetByTutorLessonAsync(site.Id, request.TutorLessonId, ct);
        if (lesson is null)
        {
            return Result.Failure(ErrorCodes.LessonMappingInvalid, "The lesson reference was not found.", 422);
        }

        var mapping = new LessonMapping(
            Guid.NewGuid(), site.Id, course?.Id ?? lesson.CourseId, lesson.Id, request.TutorLessonId,
            request.TutorCourseId ?? lesson.TutorCourseId, request.SiteKey, videoSource.Id,
            request.RequiresDeviceTrust, request.MaxConcurrentSessions);
        await _mappings.AddAsync(mapping, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("LessonMappingCreated", AuditSeverity.Info, "Lesson mapping created.",
            new AuditContext(userId: updatedByUserId, correlationId: correlationId), ct);

        return Result.Success(new CreateLessonMappingResponse(mapping.Id.ToString("N"), mapping.MappingStatus.ToString(), _clock.UtcNow));
    }

    public async Task<Result<UpdateLessonMappingResponse>> UpdateAsync(Guid lessonMappingId, UpdateLessonMappingRequest request, string correlationId, CancellationToken ct = default)
    {
        var mapping = await _mappings.GetByIdAsync(lessonMappingId, ct);
        if (mapping is null)
        {
            return Result.Failure(ErrorCodes.LessonMappingNotFound, "The lesson mapping was not found.", 404);
        }

        if (request.VideoSourceId is not null)
        {
            var videoSource = await _videoSources.GetByIdAsync(Guid.Parse(request.VideoSourceId), ct);
            if (videoSource is null)
            {
                return Result.Failure(ErrorCodes.VideoSourceNotFound, "The video source was not found.", 404);
            }
        }

        mapping.Update(
            request.VideoSourceId is not null ? Guid.Parse(request.VideoSourceId) : mapping.VideoSourceId,
            request.RequiresDeviceTrust ?? mapping.RequiresDeviceTrust,
            request.MaxConcurrentSessions ?? mapping.MaxConcurrentSessions);

        if (request.MappingStatus is not null && Enum.TryParse<MappingStatus>(request.MappingStatus, ignoreCase: true, out var status))
        {
            mapping.SetStatus(status);
        }

        await _mappings.UpdateAsync(mapping, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("LessonMappingUpdated", AuditSeverity.Info, "Lesson mapping updated.",
            new AuditContext(correlationId: correlationId), ct);

        return Result.Success(new UpdateLessonMappingResponse(mapping.Id.ToString("N"), mapping.MappingStatus.ToString(), _clock.UtcNow));
    }

    public async Task<Result<DisableLessonMappingResponse>> DisableAsync(Guid lessonMappingId, DisableLessonMappingRequest request, string correlationId, CancellationToken ct = default)
    {
        var mapping = await _mappings.GetByIdAsync(lessonMappingId, ct);
        if (mapping is null)
        {
            return Result.Failure(ErrorCodes.LessonMappingNotFound, "The lesson mapping was not found.", 404);
        }

        if (mapping.MappingStatus == MappingStatus.Disabled)
        {
            return Result.Failure(ErrorCodes.LessonMappingAlreadyDisabled, "The lesson mapping is already disabled.", 409);
        }

        mapping.SetStatus(MappingStatus.Disabled);
        await _mappings.UpdateAsync(mapping, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("LessonMappingDisabled", AuditSeverity.Info, "Lesson mapping disabled.",
            new AuditContext(correlationId: correlationId), ct);

        return Result.Success(new DisableLessonMappingResponse(mapping.Id.ToString("N"), mapping.MappingStatus.ToString(), _clock.UtcNow));
    }
}



