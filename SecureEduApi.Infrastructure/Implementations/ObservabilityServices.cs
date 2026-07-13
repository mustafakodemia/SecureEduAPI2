using System.Text.Json;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Infrastructure.Implementations;

public sealed class AuditService : IAuditService
{
    private readonly IAuditLogRepository _repo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public AuditService(IAuditLogRepository repo, IUnitOfWork unitOfWork, IClock clock)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task RecordAsync(string eventType, AuditSeverity severity, string message, AuditContext? context = null, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var log = new AuditLog(Guid.NewGuid(), eventType, severity, message, now)
        {
            UserId = context?.userId,
            DeviceId = context?.deviceId,
            PlaybackSessionId = context?.playbackSessionId,
            PlaybackTokenId = context?.playbackTokenId,
            ApiKeyId = context?.apiKeyId,
            ClientIpHash = context?.clientIpHash,
            CorrelationId = context?.correlationId,
            MetadataJson = context?.metadata is null ? null : JsonSerializer.Serialize(context.metadata)
        };
        await _repo.AddAsync(log, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public sealed class SecurityEventService : ISecurityEventService
{
    private readonly ISecurityEventRepository _repo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public SecurityEventService(ISecurityEventRepository repo, IUnitOfWork unitOfWork, IClock clock)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task RecordAsync(SecurityEventType eventType, SecuritySeverity severity, string description, SecurityEventContext? context = null, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var evt = new SecurityEvent(Guid.NewGuid(), eventType, severity, description, now)
        {
            UserId = context?.userId,
            DeviceId = context?.deviceId,
            ApiKeyId = context?.apiKeyId,
            PlaybackTokenId = context?.playbackTokenId,
            FailedRequestId = context?.failedRequestId,
            MetadataJson = context?.metadata is null ? null : JsonSerializer.Serialize(context.metadata)
        };
        await _repo.AddAsync(evt, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public sealed class FailedRequestService : IFailedRequestService
{
    private readonly IFailedRequestRepository _repo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public FailedRequestService(IFailedRequestRepository repo, IUnitOfWork unitOfWork, IClock clock)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task RecordAsync(string endpoint, string httpMethod, int statusCode, string failureCode, string? failureReason = null, FailedRequestContext? context = null, CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var record = new FailedRequest(Guid.NewGuid(), endpoint, httpMethod, statusCode, failureCode, now)
        {
            FailureReason = failureReason,
            UserId = context?.userId,
            DeviceId = context?.deviceId,
            ApiKeyId = context?.apiKeyId,
            ClientIpHash = context?.clientIpHash,
            UserAgentHash = context?.userAgentHash,
            CorrelationId = context?.correlationId
        };
        await _repo.AddAsync(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
