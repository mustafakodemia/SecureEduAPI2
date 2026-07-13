using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Common.Exceptions;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Application.Services;

public sealed class ConfigurationService : IConfigurationService
{
    private readonly IConfigurationRepository _config;
    private readonly ICryptographyService _crypto;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public ConfigurationService(
        IConfigurationRepository config,
        ICryptographyService crypto,
        IAuditService audit,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _config = config;
        _crypto = crypto;
        _audit = audit;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<IReadOnlyList<RuntimeConfigurationEntry>> GetRuntimeAsync(CancellationToken ct = default)
    {
        var items = await _config.GetRuntimeAsync(ct);
        var result = new List<RuntimeConfigurationEntry>(items.Count);
        foreach (var c in items)
        {
            if (c.IsSensitive)
            {
                result.Add(new RuntimeConfigurationEntry(
                    c.Scope.ToString(), c.ConfigKey, c.ValueType.ToString(), null, true));
                continue;
            }

            object? value = c.ConfigValuePlain switch
            {
                null => null,
                _ when c.ValueType == ConfigurationValueType.Number && int.TryParse(c.ConfigValuePlain, out var i) => i,
                _ when c.ValueType == ConfigurationValueType.Boolean && bool.TryParse(c.ConfigValuePlain, out var b) => b,
                _ => c.ConfigValuePlain
            };
            result.Add(new RuntimeConfigurationEntry(
                c.Scope.ToString(), c.ConfigKey, c.ValueType.ToString(), value, false));
        }

        return result;
    }

    public async Task UpdateAsync(string scope, string configKey, UpdateConfigurationRequest request, Guid? updatedByUserId, CancellationToken ct = default)
    {
        if (!Enum.TryParse<ConfigurationScope>(scope, ignoreCase: true, out var configurationScope))
        {
            throw new DomainException("CONFIGURATION_SCOPE_INVALID", "The configuration scope is invalid.");
        }

        var existing = await _config.GetByScopeKeyAsync(configurationScope, configKey, ct);
        var now = _clock.UtcNow;
        if (existing is null)
        {
            existing = new Configuration(Guid.NewGuid(), configKey, configurationScope, ConfigurationValueType.String, request.Value is not null);
            await _config.AddAsync(existing, ct);
        }

        string? plain = request.Value;
        string? encrypted = null;
        if (existing.IsSensitive && request.Value is not null)
        {
            encrypted = _crypto.Sha256Hash(request.Value); // sensitive values are encrypted / secret-reference only
            plain = null;
        }

        existing.Update(plain, encrypted, request.IsActive ?? existing.IsActive, updatedByUserId);
        await _config.UpdateAsync(existing, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        await _audit.RecordAsync("ConfigChanged", AuditSeverity.Info, "Runtime configuration changed.",
            new AuditContext(userId: updatedByUserId, correlationId: null), ct);
    }
}



