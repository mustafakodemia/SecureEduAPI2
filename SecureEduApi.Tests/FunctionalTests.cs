using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SecureEduApi.Tests.Infrastructure;
using Xunit;

namespace SecureEduApi.Tests;

/// <summary>End-to-end functional walk of the SecureEdu Connector launch flow.</summary>
public sealed class FunctionalTests : IClassFixture<SecureEduApiFactory>
{
    private readonly SecureEduApiFactory _factory;

    public FunctionalTests(SecureEduApiFactory factory)
    {
        _factory = factory;
        _factory.Seed();
    }

    [Fact]
    public async Task LaunchFlow_IssuesToken_ThenBuildsLaunchUrl()
    {
        var client = _factory.CreateClient();

        using var issue = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/playback-token")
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
        issue.Headers.Add("X-SecureEdu-Key-Id", SecureEduApiFactory.TestPublicKeyId);
        issue.Headers.Add("X-SecureEdu-Key", SecureEduApiFactory.TestSecret);

        var issueResponse = await client.SendAsync(issue);
        Assert.Equal(HttpStatusCode.OK, issueResponse.StatusCode);
        var issueBody = await issueResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = issueBody.GetProperty("playbackToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        var launchResponse = await client.GetAsync($"/api/v1/launch?token={token}");
        Assert.Equal(HttpStatusCode.OK, launchResponse.StatusCode);
        var launchBody = await launchResponse.Content.ReadFromJsonAsync<JsonElement>();
        var launchUrl = launchBody.GetProperty("launchUrl").GetString();
        Assert.Equal($"secureedu://play?token={token}", launchUrl);
    }
}
