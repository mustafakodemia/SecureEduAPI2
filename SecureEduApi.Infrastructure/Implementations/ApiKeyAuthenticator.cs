using System.Security.Cryptography;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Common.Constants;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;

namespace SecureEduApi.Infrastructure.Implementations;

/// <summary>
/// Validates plugin/system API key authentication using the documented headers. The raw
/// secret is never stored; only its hash is compared using a fixed-time comparison.
/// Authentication failures do not reveal whether the public key, secret, or site exists.
/// </summary>
public sealed class ApiKeyAuthenticator : IApiKeyAuthenticator
{
    private readonly IApiKeyRepository _apiKeys;
    private readonly ICryptographyService _crypto;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;

    public ApiKeyAuthenticator(IApiKeyRepository apiKeys, ICryptographyService crypto, IClock clock, IUnitOfWork unitOfWork)
    {
        _apiKeys = apiKeys;
        _crypto = crypto;
        _clock = clock;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApiKey?> AuthenticateAsync(string publicKeyId, string secret, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(publicKeyId) || string.IsNullOrWhiteSpace(secret))
        {
            return null;
        }

        var key = await _apiKeys.GetByPublicKeyIdAsync(publicKeyId, cancellationToken);
        if (key is null)
        {
            return null;
        }

        var providedHash = _crypto.Sha256Hash(secret);
        var stored = Convert.FromHexString(key.KeyHash);
        var provided = Convert.FromHexString(providedHash);
        if (stored.Length != provided.Length || !CryptographicOperations.FixedTimeEquals(stored, provided))
        {
            return null;
        }

        if (key.Status != ApiKeyStatus.Active)
        {
            return null;
        }

        if (key.ExpiresAt is { } expires && expires <= _clock.UtcNow)
        {
            return null;
        }

        key.MarkUsed();
        await _apiKeys.UpdateAsync(key, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return key;
    }
}
