using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.Options;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;
using Microsoft.Extensions.Options;

namespace SecureEduApi.Infrastructure.Implementations;

/// <summary>
/// Checks SecureEdu Connector plugin and Desktop Player version compatibility using
/// API-managed version policy. Results are cached because version policy is read-heavy.
/// </summary>
public sealed class VersionCompatibilityService : IVersionCompatibilityService
{
    private readonly IPluginVersionRepository _pluginVersions;
    private readonly IPlayerVersionRepository _playerVersions;
    private readonly ICache _cache;
    private readonly CachingOptions _caching;

    public VersionCompatibilityService(
        IPluginVersionRepository pluginVersions,
        IPlayerVersionRepository playerVersions,
        ICache cache,
        IOptions<CachingOptions> caching)
    {
        _pluginVersions = pluginVersions;
        _playerVersions = playerVersions;
        _cache = cache;
        _caching = caching.Value;
    }

    public async Task<VersionCheckResult> CheckPluginAsync(string version, CancellationToken cancellationToken = default)
    {
        var key = $"plugin-version:{version}";
        var cached = await _cache.GetAsync<VersionCheckResult>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var policy = await _pluginVersions.GetByVersionAsync(version, cancellationToken);
        var result = policy is null
            ? new VersionCheckResult(false, false, false, null, "Plugin version is not recognized.")
            : new VersionCheckResult(policy.IsSupported, policy.IsDeprecated, policy.ForceUpdateRequired,
                policy.VersionNumber, policy.IsSupported ? "Plugin version is supported." : "Plugin version is not supported.");
        await _cache.SetAsync(key, result, TimeSpan.FromSeconds(_caching.VersionPolicySeconds), cancellationToken);
        return result;
    }

    public async Task<VersionCheckResult> CheckPlayerAsync(string version, Platform platform, CancellationToken cancellationToken = default)
    {
        var key = $"player-version:{version}:{platform}";
        var cached = await _cache.GetAsync<VersionCheckResult>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var policy = await _playerVersions.GetByVersionAsync(version, cancellationToken);
        var result = policy is null
            ? new VersionCheckResult(false, false, false, null, "Player version is not recognized.")
            : new VersionCheckResult(policy.IsSupported, policy.IsDeprecated, policy.ForceUpdateRequired,
                policy.VersionNumber, policy.IsSupported ? "Player version is supported." : "Player version is not supported.");
        await _cache.SetAsync(key, result, TimeSpan.FromSeconds(_caching.VersionPolicySeconds), cancellationToken);
        return result;
    }
}
