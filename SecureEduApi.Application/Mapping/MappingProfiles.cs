using AutoMapper;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Mapping;

public sealed class MappingProfiles : Profile
{
    public MappingProfiles()
    {
        CreateMap<PlaybackSession, PlaybackSessionResponse>()
            .ForCtorParam("playbackSessionId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("lessonId", o => o.MapFrom(s => s.LessonId.HasValue ? s.LessonId.Value.ToString("N") : string.Empty))
            .ForCtorParam("sessionStatus", o => o.MapFrom(s => s.SessionStatus.ToString()));

        CreateMap<LessonMapping, LessonMappingResponse>()
            .ForCtorParam("lessonMappingId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("mappingStatus", o => o.MapFrom(s => s.MappingStatus.ToString()));

        CreateMap<LessonMapping, CreateLessonMappingResponse>()
            .ForCtorParam("lessonMappingId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("mappingStatus", o => o.MapFrom(s => s.MappingStatus.ToString()));

        CreateMap<LessonMapping, UpdateLessonMappingResponse>()
            .ForCtorParam("lessonMappingId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("mappingStatus", o => o.MapFrom(s => s.MappingStatus.ToString()));

        CreateMap<LessonMapping, DisableLessonMappingResponse>()
            .ForCtorParam("lessonMappingId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("mappingStatus", o => o.MapFrom(s => s.MappingStatus.ToString()));

        CreateMap<AuditLog, AuditLogEntryDto>()
            .ForCtorParam("auditLogId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("severity", o => o.MapFrom(s => s.Severity.ToString()));

        CreateMap<FailedRequest, FailedRequestEntryDto>()
            .ForCtorParam("failedRequestId", o => o.MapFrom(s => s.Id.ToString("N")));

        CreateMap<SecurityEvent, SecurityEventEntryDto>()
            .ForCtorParam("securityEventId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("eventType", o => o.MapFrom(s => s.EventType.ToString()))
            .ForCtorParam("severity", o => o.MapFrom(s => s.Severity.ToString()))
            .ForCtorParam("status", o => o.MapFrom(s => s.Status.ToString()));

        CreateMap<Device, DeviceSummaryDto>()
            .ForCtorParam("deviceId", o => o.MapFrom(s => s.Id.ToString("N")))
            .ForCtorParam("trustStatus", o => o.MapFrom(s => s.TrustStatus.ToString()));

        CreateMap<PlayerVersion, ManagePlayerVersionResponse>()
            .ForCtorParam("versionNumber", o => o.MapFrom(s => s.VersionNumber))
            .ForCtorParam("platform", o => o.MapFrom(s => s.Platform.ToString()));
    }
}
