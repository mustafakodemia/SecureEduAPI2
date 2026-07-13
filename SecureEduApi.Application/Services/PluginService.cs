using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public interface IPluginService
{
    Task<Result<RegisterPluginSiteResponse>> RegisterSiteAsync(RegisterPluginSiteRequest request, string correlationId, CancellationToken ct = default);
    Task<Result<PluginCompatibilityResponse>> CheckCompatibilityAsync(PluginCompatibilityRequest request, CancellationToken ct = default);
}

public sealed class PluginService : IPluginService
{
    private readonly ISiteRepository _sites;
    private readonly IApiKeyRepository _apiKeys;
    private readonly ICryptographyService _crypto;
    private readonly IVersionCompatibilityService _versions;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public PluginService(
        ISiteRepository sites,
        IApiKeyRepository apiKeys,
        ICryptographyService crypto,
        IVersionCompatibilityService versions,
        IAuditService audit,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _sites = sites;
        _apiKeys = apiKeys;
        _crypto = crypto;
        _versions = versions;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<Result<RegisterPluginSiteResponse>> RegisterSiteAsync(RegisterPluginSiteRequest request, string correlationId, CancellationToken ct = default)
    {
        var existing = await _sites.GetBySiteKeyAsync(request.SiteKey, ct);
        if (existing is not null)
        {
            return Result.Failure(ErrorCodes.SiteAlreadyRegistered, "The site is already registered.", 409);
        }

        var site = new Site(Guid.NewGuid(), request.SiteKey, _crypto.Sha256Hash(request.SiteUrl), request.SiteUrl, SiteStatus.Active);
        await _sites.AddAsync(site, ct);

        var secret = _crypto.GenerateSecureToken(32);
        var publicKeyId = "key_public_" + _crypto.Sha256Hash(Guid.NewGuid().ToString()).Substring(0, 12);
        var apiKey = new ApiKey(
            Guid.NewGuid(), site.Id, publicKeyId, _crypto.Sha256Hash(secret), request.SiteKey,
            ClientType.WordPressPlugin, request.SiteKey,
            $"{Scopes.PlaybackIssue} {Scopes.PluginRead} {Scopes.LessonsRead} {Scopes.LessonsWrite}");
        await _apiKeys.AddAsync(apiKey, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        await _audit.RecordAsync("SiteRegistered", AuditSeverity.Info, "Plugin site registered.",
            new AuditContext(apiKeyId: apiKey.Id, correlationId: correlationId), ct);

        return Result.Success(new RegisterPluginSiteResponse(request.SiteKey, "Registered", publicKeyId, secret));
    }

    public async Task<Result<PluginCompatibilityResponse>> CheckCompatibilityAsync(PluginCompatibilityRequest request, CancellationToken ct = default)
    {
        var check = await _versions.CheckPluginAsync(request.PluginVersion, ct);
        return Result.Success(new PluginCompatibilityResponse(
            check.IsSupported, check.IsDeprecated, check.ForceUpdateRequired, check.MinimumSupportedVersion, check.Message));
    }
}
