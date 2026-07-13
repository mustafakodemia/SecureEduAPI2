using FluentAssertions;
using SecureEduApi.Tests.Infrastructure;
using Xunit;

namespace SecureEduApi.Tests;

/// <summary>Lightweight throughput/performance smoke tests for the API host.</summary>
public sealed class PerformanceTests
{
    [Fact]
    public async Task HealthEndpoint_HandlesConcurrentLoad()
    {
        using var factory = new SecureEduApiFactory();
        var client = factory.CreateClient();

        var tasks = Enumerable.Range(0, 64)
            .Select(_ => client.GetAsync("/api/v1/health/live"))
            .ToArray();

        var responses = await Task.WhenAll(tasks);

        responses.Should().OnlyContain(r => r.IsSuccessStatusCode);
    }

    [Fact]
    public async Task VersionEndpoint_SustainsSequentialThroughput()
    {
        using var factory = new SecureEduApiFactory();
        var client = factory.CreateClient();

        for (var i = 0; i < 100; i++)
        {
            var response = await client.GetAsync("/api/v1/version");
            response.EnsureSuccessStatusCode();
        }
    }
}
