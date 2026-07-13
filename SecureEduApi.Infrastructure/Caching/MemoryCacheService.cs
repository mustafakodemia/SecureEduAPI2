using Microsoft.Extensions.Caching.Memory;
using SecureEduApi.Application.Abstractions;

namespace SecureEduApi.Infrastructure.Caching;

/// <summary>
/// In-memory implementation of <see cref="ICache"/>. Suitable for single-node deployments.
/// Replay denial, version policy and configuration reads are safe to cache here, but the
/// database remains the source of truth for token consumption.
/// </summary>
public sealed class MemoryCacheService : ICache
{
    private readonly IMemoryCache _memoryCache;

    public MemoryCacheService(IMemoryCache memoryCache)
    {
        _memoryCache = memoryCache;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        _memoryCache.TryGetValue(key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? absoluteExpiration = null, CancellationToken cancellationToken = default) where T : class
    {
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = absoluteExpiration ?? TimeSpan.FromMinutes(5),
            Size = 1
        };
        _memoryCache.Set(key, value, options);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _memoryCache.Remove(key);
        return Task.CompletedTask;
    }
}
