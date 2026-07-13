using System.Security.Cryptography;
using System.Text;
using SecureEduApi.Application.Abstractions;

namespace SecureEduApi.Infrastructure.Implementations;

/// <summary>
/// Cryptographic helpers for hashing (jti, device ids, API key secrets, IP addresses)
/// and secure token generation. Uses SHA-256 and cryptographically random bytes.
/// Thread-safe for concurrent use.
/// </summary>
public sealed class CryptographyService : ICryptographyService
{
    public string Sha256Hash(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public string GenerateSecureToken(int byteLength = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteLength);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
