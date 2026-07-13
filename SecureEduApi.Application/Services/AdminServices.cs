using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using AutoMapper;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public interface IAdminDeviceService
{
    Task<PagedResponse<DeviceSummaryDto>> ListAsync(int page, int pageSize, CancellationToken ct = default);
    Task<Result<DeviceSummaryDto>> UpdateTrustAsync(Guid deviceId, UpdateDeviceTrustRequest request, string correlationId, CancellationToken ct = default);
}

public sealed class AdminDeviceService : IAdminDeviceService
{
    private readonly IDeviceRepository _devices;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public AdminDeviceService(IDeviceRepository devices, IAuditService audit, IUnitOfWork unitOfWork, IClock clock)
    {
        _devices = devices;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<PagedResponse<DeviceSummaryDto>> ListAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var items = await _devices.ListAsync(page, pageSize, ct);
        return new PagedResponse<DeviceSummaryDto>(items.Select(Map).ToList(), page, pageSize, items.Count);
    }

    public async Task<Result<DeviceSummaryDto>> UpdateTrustAsync(Guid deviceId, UpdateDeviceTrustRequest request, string correlationId, CancellationToken ct = default)
    {
        if (!Enum.TryParse<DeviceTrustStatus>(request.TrustStatus, ignoreCase: true, out var status))
        {
            return Result.Failure("DEVICE_TRUST_INVALID", "The trust status is invalid.", 422);
        }

        var device = await _devices.GetByIdAsync(deviceId, ct);
        if (device is null)
        {
            return Result.Failure("DEVICE_NOT_FOUND", "The device was not found.", 404);
        }

        device.SetTrustStatus(status);
        await _devices.UpdateAsync(device, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("DeviceTrustChanged", AuditSeverity.Info, "Device trust state changed.",
            new AuditContext(deviceId: device.Id, correlationId: correlationId), ct);

        return Result.Success(Map(device));
    }

    private static DeviceSummaryDto Map(Device d) => new(
        d.Id.ToString("N"), d.TrustStatus.ToString(), d.Platform, d.PlayerVersion, d.LastSeenAt);
}

public interface IAdminPlayerVersionService
{
    Task<Result<ManagePlayerVersionResponse>> ManageAsync(string versionNumber, ManagePlayerVersionRequest request, string correlationId, CancellationToken ct = default);
}

public sealed class AdminPlayerVersionService : IAdminPlayerVersionService
{
    private readonly IPlayerVersionRepository _playerVersions;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public AdminPlayerVersionService(IPlayerVersionRepository playerVersions, IAuditService audit, IUnitOfWork unitOfWork, IClock clock)
    {
        _playerVersions = playerVersions;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<ManagePlayerVersionResponse>> ManageAsync(string versionNumber, ManagePlayerVersionRequest request, string correlationId, CancellationToken ct = default)
    {
        if (!Enum.TryParse<Platform>(request.Platform, ignoreCase: true, out var platform))
        {
            return Result.Failure(ErrorCodes.VersionPolicyInvalid, "The platform is invalid.", 422);
        }

        if (!Enum.TryParse<ReleaseChannel>(request.ReleaseChannel, ignoreCase: true, out var channel))
        {
            return Result.Failure(ErrorCodes.VersionPolicyInvalid, "The release channel is invalid.", 422);
        }

        var now = _clock.UtcNow;
        var version = await _playerVersions.GetByVersionAsync(versionNumber, ct);
        if (version is null)
        {
            version = new PlayerVersion(Guid.NewGuid(), versionNumber, platform, channel);
            await _playerVersions.AddAsync(version, ct);
        }

        version.Update(request.IsSupported, request.IsDeprecated, request.ForceUpdateRequired, now);
        await _playerVersions.UpdateAsync(version, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("PlayerVersionPolicyChanged", AuditSeverity.Info, "Player version policy changed.",
            new AuditContext(correlationId: correlationId), ct);

        return Result.Success(new ManagePlayerVersionResponse(version.VersionNumber, version.Platform.ToString(), version.IsSupported, now));
    }
}

public interface ILogsService
{
    Task<PagedResponse<AuditLogEntryDto>> SearchAuditAsync(string? eventType, Guid? userId, Guid? deviceId, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResponse<FailedRequestEntryDto>> SearchFailedRequestsAsync(string? failureCode, int? statusCode, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default);
    Task<PagedResponse<SecurityEventEntryDto>> SearchSecurityEventsAsync(string? eventType, string? severity, string? status, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default);
}

public sealed class LogsService : ILogsService
{
    private readonly IAuditLogRepository _auditLogs;
    private readonly IFailedRequestRepository _failedRequests;
    private readonly ISecurityEventRepository _securityEvents;
    private readonly IMapper _mapper;

    public LogsService(IAuditLogRepository auditLogs, IFailedRequestRepository failedRequests, ISecurityEventRepository securityEvents, IMapper mapper)
    {
        _auditLogs = auditLogs;
        _failedRequests = failedRequests;
        _securityEvents = securityEvents;
        _mapper = mapper;
    }

    public async Task<PagedResponse<AuditLogEntryDto>> SearchAuditAsync(string? eventType, Guid? userId, Guid? deviceId, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        var items = await _auditLogs.SearchAsync(eventType, userId, deviceId, from, to, page, pageSize, ct);
        var total = await _auditLogs.CountAsync(eventType, userId, deviceId, from, to, ct);
        return new PagedResponse<AuditLogEntryDto>(_mapper.Map<IReadOnlyList<AuditLogEntryDto>>(items), page, pageSize, total);
    }

    public async Task<PagedResponse<FailedRequestEntryDto>> SearchFailedRequestsAsync(string? failureCode, int? statusCode, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        var items = await _failedRequests.SearchAsync(failureCode, statusCode, from, to, page, pageSize, ct);
        var total = await _failedRequests.CountAsync(failureCode, statusCode, from, to, ct);
        return new PagedResponse<FailedRequestEntryDto>(_mapper.Map<IReadOnlyList<FailedRequestEntryDto>>(items), page, pageSize, total);
    }

    public async Task<PagedResponse<SecurityEventEntryDto>> SearchSecurityEventsAsync(string? eventType, string? severity, string? status, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        SecurityEventType? evt = eventType is null ? null : (Enum.TryParse<SecurityEventType>(eventType, ignoreCase: true, out var e) ? e : null);
        SecuritySeverity? sev = severity is null ? null : (Enum.TryParse<SecuritySeverity>(severity, ignoreCase: true, out var s) ? s : null);
        SecurityEventStatus? sta = status is null ? null : (Enum.TryParse<SecurityEventStatus>(status, ignoreCase: true, out var st) ? st : null);
        var items = await _securityEvents.SearchAsync(evt, sev, sta, from, to, page, pageSize, ct);
        var total = await _securityEvents.CountAsync(evt, sev, sta, from, to, ct);
        return new PagedResponse<SecurityEventEntryDto>(_mapper.Map<IReadOnlyList<SecurityEventEntryDto>>(items), page, pageSize, total);
    }
}

