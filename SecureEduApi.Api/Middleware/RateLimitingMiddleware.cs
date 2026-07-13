using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using SecureEduApi.Application.Options;
using SecureEduApi.Common.Constants;
using System.Text.Json;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Lightweight sliding-window rate limiter using the BCL <see cref="System.Threading.RateLimiting"/>
/// primitives. Limiters are created per (route template, client key) so that stricter limits can
/// apply to sensitive endpoints. Thread-safe for concurrent requests.
/// </summary>
public sealed class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly RateLimitingOptions _options;
    private readonly ConcurrentDictionary<string, SlidingWindowRateLimiter> _limiters = new();
    private readonly ConcurrentDictionary<string, SlidingWindowRateLimiter> _policyLimiters = new();
    private const int MaxPerClientLimiters = 5000;

    public RateLimitingMiddleware(RequestDelegate next, IOptions<RateLimitingOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_options.Enabled)
        {
            await _next(context);
            return;
        }

        var policy = ResolvePolicy(context.Request.Path);
        var clientKey = ResolveClientKey(context);
        var limiter = GetLimiter(policy, clientKey);

        using var lease = await limiter.AcquireAsync(1, context.RequestAborted);
        if (!lease.IsAcquired)
        {
            var retryAfter = (int)policy.windowSeconds;
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = retryAfter.ToString();
            context.Response.ContentType = "application/json";
            var correlationId = context.EnsureCorrelationId();
            context.Response.Headers[SecureEduConstants.CorrelationIdHeader] = correlationId;
            var envelope = new
            {
                error = new
                {
                    code = "RATE_LIMIT_EXCEEDED",
                    message = "Too many requests. Please retry later.",
                    correlationId
                }
            };
            await context.Response.WriteAsync(JsonSerializer.Serialize(envelope, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            }));
            return;
        }

        await _next(context);
    }

    private (string name, int permitLimit, int windowSeconds) ResolvePolicy(PathString path)
    {
        var value = path.Value ?? string.Empty;
        if (value.Contains("/auth/playback-token", StringComparison.OrdinalIgnoreCase))
        {
            return ("token-issuance", _options.TokenIssuancePermitLimit, _options.TokenIssuanceWindowSeconds);
        }

        if (value.Contains("/playback/initialize", StringComparison.OrdinalIgnoreCase))
        {
            return ("playback-init", _options.PlaybackInitPermitLimit, _options.PlaybackInitWindowSeconds);
        }

        return ("general", _options.GeneralPermitLimit, _options.GeneralWindowSeconds);
    }

    private SlidingWindowRateLimiter GetLimiter((string name, int permitLimit, int windowSeconds) policy, string clientKey)
    {
        var limiterKey = $"{policy.name}:{clientKey}";
        // Under normal load each client gets a dedicated limiter. Once the dictionary
        // reaches capacity (many distinct clients/IPs) we fall back to a per-policy limiter
        // so memory stays bounded while still enforcing the stricter route policies.
        if (_limiters.Count < MaxPerClientLimiters)
        {
            return _limiters.GetOrAdd(limiterKey, _ =>
                new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = policy.permitLimit,
                    Window = TimeSpan.FromSeconds(policy.windowSeconds),
                    SegmentsPerWindow = 4,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit = 0
                }));
        }

        return _policyLimiters.GetOrAdd(policy.name, _ =>
            new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
            {
                PermitLimit = policy.permitLimit,
                Window = TimeSpan.FromSeconds(policy.windowSeconds),
                SegmentsPerWindow = 4,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
    }

    private static string ResolveClientKey(HttpContext context)
    {
        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        var ip = !string.IsNullOrWhiteSpace(forwarded)
            ? forwarded.Split(',')[0].Trim()
            : context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var keyId = context.Request.Headers[SecureEduConstants.ApiKeyIdHeader].ToString();
        return $"{ip}|{keyId}";
    }
}
