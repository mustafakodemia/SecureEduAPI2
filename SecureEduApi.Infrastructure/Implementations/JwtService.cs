using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;

namespace SecureEduApi.Infrastructure.Implementations;

/// <summary>
/// Issues and validates Launch Tokens and session-scoped JWTs. Launch Tokens carry only
/// safe lesson identity (no video URLs, source references, or personal data). Session tokens
/// are scoped to a single playback session and are rejected by the initialization endpoint.
/// </summary>
public sealed class JwtService : IJwtIssuer, IJwtValidator
{
    private readonly JwtOptions _jwt;
    private readonly SecurityOptions _security;

    public JwtService(IOptions<JwtOptions> jwt, IOptions<SecurityOptions> security)
    {
        _jwt = jwt.Value;
        _security = security.Value;
    }

    private SigningCredentials Credentials => new(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey)),
        _jwt.Algorithm);

    public string IssueLaunchToken(LaunchTokenClaims claims)
    {
        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            NotBefore = now.AddSeconds(-1),
            Expires = claims.ExpiresAt,
            SigningCredentials = Credentials,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Iss, _jwt.Issuer),
                new Claim(JwtRegisteredClaimNames.Aud, _jwt.Audience),
                new Claim(JwtRegisteredClaimNames.Sub, claims.Sub),
                new Claim(JwtRegisteredClaimNames.Jti, claims.Jti),
                new Claim(JwtRegisteredClaimNames.Iat, Epoch(claims.IssuedAt), ClaimValueTypes.Integer64),
                new Claim(JwtRegisteredClaimNames.Exp, Epoch(claims.ExpiresAt), ClaimValueTypes.Integer64),
                new Claim("purpose", SecureEduConstants.LaunchTokenPurpose),
                new Claim("lessonId", claims.LessonId ?? string.Empty),
                new Claim("siteKey", claims.SiteKey),
                new Claim("courseId", claims.CourseId ?? string.Empty)
            })
        };
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityTokenHandler().CreateToken(descriptor));
    }

    public string IssueSessionToken(SessionTokenClaims claims)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            NotBefore = claims.IssuedAt.AddSeconds(-1),
            Expires = claims.ExpiresAt,
            SigningCredentials = Credentials,
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, claims.Sub),
                new Claim(JwtRegisteredClaimNames.Jti, claims.Jti),
                new Claim(JwtRegisteredClaimNames.Iat, Epoch(claims.IssuedAt), ClaimValueTypes.Integer64),
                new Claim(JwtRegisteredClaimNames.Exp, Epoch(claims.ExpiresAt), ClaimValueTypes.Integer64),
                new Claim("purpose", SecureEduConstants.SessionTokenPurpose),
                new Claim("sessionId", claims.SessionId.ToString("N")),
                new Claim("lessonId", claims.LessonId ?? string.Empty)
            })
        };
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityTokenHandler().CreateToken(descriptor));
    }

    public Task<LaunchTokenValidationResult> ValidateLaunchTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var (principal, error) = Validate(token, SecureEduConstants.LaunchTokenPurpose);
        if (principal is null)
        {
            return Task.FromResult(new LaunchTokenValidationResult(false, error.code, error.message, null, string.Empty));
        }

        var jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value ?? string.Empty;
        var claims = new LaunchTokenClaims(
            jti,
            principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? string.Empty,
            principal.FindFirst("siteKey")?.Value ?? string.Empty,
            principal.FindFirst("lessonId")?.Value,
            principal.FindFirst("courseId")?.Value,
            FromEpoch(principal.FindFirst(JwtRegisteredClaimNames.Iat)?.Value),
            FromEpoch(principal.FindFirst(JwtRegisteredClaimNames.Exp)?.Value));
        return Task.FromResult(new LaunchTokenValidationResult(true, null, null, claims, jti));
    }

    public Task<SessionTokenValidationResult> ValidateSessionTokenAsync(string token, Guid expectedSessionId, CancellationToken cancellationToken = default)
    {
        var (principal, error) = Validate(token, SecureEduConstants.SessionTokenPurpose);
        if (principal is null)
        {
            return Task.FromResult(new SessionTokenValidationResult(false, error.code, error.message, null));
        }

        var sessionClaim = principal.FindFirst("sessionId")?.Value;
        if (!Guid.TryParse(sessionClaim, out var sessionId) || sessionId != expectedSessionId)
        {
            return Task.FromResult(new SessionTokenValidationResult(false, ErrorCodes.SessionAccessForbidden, "The session token does not match the requested session.", null));
        }

        var claims = new SessionTokenClaims(
            principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value ?? string.Empty,
            principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value ?? string.Empty,
            sessionId,
            principal.FindFirst("lessonId")?.Value,
            FromEpoch(principal.FindFirst(JwtRegisteredClaimNames.Iat)?.Value),
            FromEpoch(principal.FindFirst(JwtRegisteredClaimNames.Exp)?.Value));
        return Task.FromResult(new SessionTokenValidationResult(true, null, null, claims));
    }

    private (ClaimsPrincipal? Principal, (string code, string message) Error) Validate(string token, string expectedPurpose)
    {
        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = _jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = _jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(_security.ClockSkewSeconds),
            RequireExpirationTime = true,
            ValidAlgorithms = new[] { _jwt.Algorithm }
        };

        try
        {
            var principal = handler.ValidateToken(token, parameters, out _);
            var purpose = principal.FindFirst("purpose")?.Value;
            if (purpose != expectedPurpose)
            {
                return (null, (ErrorCodes.PlaybackTokenInvalid, "The token purpose is not valid for this endpoint."));
            }

            return (principal, default);
        }
        catch (SecurityTokenExpiredException)
        {
            return (null, (ErrorCodes.PlaybackTokenExpired, "The token has expired."));
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            return (null, (ErrorCodes.PlaybackTokenInvalid, "The token signature is invalid."));
        }
        catch (SecurityTokenException)
        {
            return (null, (ErrorCodes.PlaybackTokenInvalid, "The token is invalid."));
        }
    }

    private static string Epoch(DateTime value) => ((DateTimeOffset)value).ToUnixTimeSeconds().ToString();
    private static DateTime FromEpoch(string? value) =>
        value is null ? DateTime.MinValue : DateTimeOffset.FromUnixTimeSeconds(long.Parse(value)).UtcDateTime;
}
