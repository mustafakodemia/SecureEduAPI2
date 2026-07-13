using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using SecureEduApi.Data;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;
using System.Security.Cryptography;
using System.Text;

namespace SecureEduApi.Tests.Infrastructure;

/// <summary>
/// Test host that swaps the SQL Server DbContext for an isolated EF Core InMemory database
/// and seeds the minimum data required to exercise the documented flows.
/// </summary>
public sealed class SecureEduApiFactory : WebApplicationFactory<Program>
{
    public const string TestSiteKey = "wp-site-001";
    public const string TestPublicKeyId = "test-key-id";
    public const string TestSecret = "test-secret";
    public const string TestTutorLessonId = "lesson-1";
    public const string TestTutorCourseId = "course-1";
    public const string TestWordPressUserId = "wp-user-1";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Run as Development so the documented dev signing key / HTTPS-localhost
        // exceptions apply; production hardening (placeholder-key rejection) is
        // still enforced when the host runs in Production.
        builder.UseEnvironment(Environments.Development);

        // ConfigureTestServices runs after Program's AddInfrastructure. Strip the SQL Server
        // EF provider (including every provider-specific service descriptor) and the real
        // DbContext, then register an isolated InMemory database so tests never touch SQL Server.
        builder.ConfigureTestServices(services =>
        {
            foreach (var descriptor in services
                .Where(d => (d.ServiceType?.FullName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) ?? false)
                         || (d.ImplementationType?.FullName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList())
            {
                services.Remove(descriptor);
            }

            services.RemoveAll<DbContextOptions<SecureEduDbContext>>();
            services.RemoveAll<DbContext>();
            services.RemoveAll<SecureEduDbContext>();

            // Register the DbContext with an explicit InMemory options instance so no SQL
            // Server provider extension is ever attached to the resolved options.
            var inMemoryOptions = new DbContextOptionsBuilder<SecureEduDbContext>()
                .UseInMemoryDatabase("SecureEduApiTests")
                .Options;
            services.AddScoped<SecureEduDbContext>(_ => new SecureEduDbContext(inMemoryOptions));
        });
    }

    public void Seed()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SecureEduDbContext>();
        if (db.Sites.Any())
        {
            return;
        }

        var site = new Site(Guid.NewGuid(), TestSiteKey, Sha256("https://learning.example"), "https://learning.example", SiteStatus.Active);
        db.Sites.Add(site);

        var videoSource = new VideoSource(Guid.NewGuid(), "vs-1", "encrypted-source-reference");
        db.VideoSources.Add(videoSource);

        var course = new Course(Guid.NewGuid(), site.Id, TestTutorCourseId);
        db.Courses.Add(course);

        var lesson = new Lesson(Guid.NewGuid(), site.Id, course.Id, TestTutorLessonId, TestTutorCourseId);
        db.Lessons.Add(lesson);

        var mapping = new LessonMapping(
            Guid.NewGuid(), site.Id, course.Id, lesson.Id, TestTutorLessonId, TestTutorCourseId,
            TestSiteKey, videoSource.Id, false, null);
        db.LessonMappings.Add(mapping);

        var apiKey = new ApiKey(
            Guid.NewGuid(), site.Id, TestPublicKeyId, Sha256(TestSecret), "Test Key",
            ClientType.WordPressPlugin, TestSiteKey,
            string.Join(' ', new[]
            {
                SecureEduApi.Common.Constants.Scopes.PlaybackIssue,
                SecureEduApi.Common.Constants.Scopes.PluginRead,
                SecureEduApi.Common.Constants.Scopes.ConfigurationRead,
                SecureEduApi.Common.Constants.Scopes.ConfigurationWrite,
                SecureEduApi.Common.Constants.Scopes.DevicesRead,
                SecureEduApi.Common.Constants.Scopes.DevicesWrite,
                SecureEduApi.Common.Constants.Scopes.VersionsWrite,
                SecureEduApi.Common.Constants.Scopes.LogsRead,
                SecureEduApi.Common.Constants.Scopes.SecurityEventsRead,
                SecureEduApi.Common.Constants.Scopes.TokenRevoke
            }));
        db.ApiKeys.Add(apiKey);

        db.SaveChanges();
    }

    private static string Sha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
