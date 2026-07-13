using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SecureEduApi.Tests.Infrastructure;
using Xunit;

namespace SecureEduApi.Tests;

/// <summary>
/// HTTP-level integration tests against the real API host with an isolated InMemory database.
/// Covers health, version, plugin compatibility and playback-token issuance (the documented
/// SecureEdu Connector launch contract).
/// </summary>
public sealed class ApiIntegrationTests : IClassFixture<SecureEduApiFactory>
{
    private readonly SecureEduApiFactory _factory;
    private readonly HttpClient _client;

    public ApiIntegrationTests(SecureEduApiFactory factory)
    {
        _factory = factory;
        _factory.Seed();
        _client = _factory.CreateClient();
    }

    private void UseApiKey(HttpRequestMessage request)
    {
        request.Headers.Add("X-SecureEdu-Key-Id", SecureEduApiFactory.TestPublicKeyId);
        request.Headers.Add("X-SecureEdu-Key", SecureEduApiFactory.TestSecret);
    }

    [Fact]
    public async Task HealthLive_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/v1/health/live");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthReady_ReturnsOk_WithDatabase()
    {
        var response = await _client.GetAsync("/api/v1/health/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Ready", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Version_ReturnsApiVersion()
    {
        var response = await _client.GetAsync("/api/v1/version");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("v1", body.GetProperty("apiVersion").GetString());
    }

    [Fact]
    public async Task Launch_WithToken_ReturnsLaunchUrl()
    {
        var response = await _client.GetAsync("/api/v1/launch?token=abc.def.ghi");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.StartsWith("secureedu://play?token=", body.GetProperty("launchUrl").GetString());
    }

    [Fact]
    public async Task PluginCompatibility_WithValidKey_ReturnsOk()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/plugin/compatibility")
        {
            Content = JsonContent.Create(new
            {
                siteKey = SecureEduApiFactory.TestSiteKey,
                pluginVersion = "1.0.0"
            })
        };
        UseApiKey(request);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PluginCompatibility_WithoutKey_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/plugin/compatibility", new
        {
            siteKey = SecureEduApiFactory.TestSiteKey,
            pluginVersion = "1.0.0"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PlaybackToken_Issuance_WithValidKey_ReturnsToken()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/playback-token")
        {
            Content = JsonContent.Create(new
            {
                siteKey = SecureEduApiFactory.TestSiteKey,
                wordPressUserId = SecureEduApiFactory.TestWordPressUserId,
                tutorLessonId = SecureEduApiFactory.TestTutorLessonId,
                tutorCourseId = SecureEduApiFactory.TestTutorCourseId,
                entitlement = new { source = "tutor_lms", isAllowed = true, checkedAt = DateTime.UtcNow }
            })
        };
        UseApiKey(request);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("playbackToken").GetString()));
        Assert.StartsWith("secureedu://play?token=", body.GetProperty("launchUrl").GetString());
    }

    [Fact]
    public async Task PlaybackToken_Issuance_WithInvalidKey_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/playback-token")
        {
            Content = JsonContent.Create(new
            {
                siteKey = SecureEduApiFactory.TestSiteKey,
                wordPressUserId = SecureEduApiFactory.TestWordPressUserId,
                tutorLessonId = SecureEduApiFactory.TestTutorLessonId,
                tutorCourseId = SecureEduApiFactory.TestTutorCourseId,
                entitlement = new { source = "tutor_lms", isAllowed = true, checkedAt = DateTime.UtcNow }
            })
        };
        request.Headers.Add("X-SecureEdu-Key-Id", "bad");
        request.Headers.Add("X-SecureEdu-Key", "bad");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
