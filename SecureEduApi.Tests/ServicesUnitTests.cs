using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.DTOs;
using SecureEduApi.Application.Options;
using SecureEduApi.Application.Services;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using SecureEduApi.Domain.Entities;
using SecureEduApi.Domain.Enums;
using SecureEduApi.Infrastructure.Implementations;
using SecureEduApi.Infrastructure.Caching;
using Xunit;

namespace SecureEduApi.Tests;

/// <summary>Unit tests for the application-layer services using mocked persistence.</summary>
public sealed class ServicesUnitTests
{
    private static Mock<IAuditService> AuditMock()
    {
        var m = new Mock<IAuditService>();
        m.Setup(a => a.RecordAsync(It.IsAny<string>(), It.IsAny<AuditSeverity>(), It.IsAny<string>(), It.IsAny<AuditContext>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return m;
    }

    private static Mock<ISecurityEventService> SecurityMock()
    {
        var m = new Mock<ISecurityEventService>();
        m.Setup(s => s.RecordAsync(It.IsAny<SecurityEventType>(), It.IsAny<SecuritySeverity>(), It.IsAny<string>(), It.IsAny<SecurityEventContext>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return m;
    }

    private static Mock<IFailedRequestService> FailedMock()
    {
        var m = new Mock<IFailedRequestService>();
        m.Setup(f => f.RecordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<FailedRequestContext>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        return m;
    }

    private static Mock<IUnitOfWork> UnitOfWorkMock()
    {
        var m = new Mock<IUnitOfWork>();
        m.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
        return m;
    }

    [Fact]
    public async Task JwtService_IssuesAndValidatesLaunchToken()
    {
        var jwt = new JwtService(
            Options.Create(new JwtOptions { Issuer = "SecureEduApi", Audience = "SecureEduClients", SigningKey = "dev-only-insecure-signing-key-change-me-in-production-32+chars", Algorithm = "HS256" }),
            Options.Create(new SecurityOptions { ClockSkewSeconds = 30 }));

        var now = DateTime.UtcNow;
        var claims = new LaunchTokenClaims("jti1", "sub1", "site1", "lesson1", "course1", now.AddSeconds(-1), now.AddMinutes(5));
        var token = jwt.IssueLaunchToken(claims);
        var result = await jwt.ValidateLaunchTokenAsync(token);

        result.IsValid.Should().BeTrue();
        result.Claims.Should().NotBeNull();
        result.Claims!.Sub.Should().Be("sub1");
    }

    [Fact]
    public async Task ApiKeyAuthenticator_RejectsWrongSecret()
    {
        var secret = "super-secret";
        var key = new ApiKey(Guid.NewGuid(), Guid.NewGuid(), "pub", Sha256(secret), "n", ClientType.WordPressPlugin, "site", Scopes.PlaybackIssue);
        var repo = new Mock<IApiKeyRepository>();
        repo.Setup(r => r.GetByPublicKeyIdAsync("pub", It.IsAny<CancellationToken>())).ReturnsAsync(key);
        var uow = UnitOfWorkMock();

        var auth = new ApiKeyAuthenticator(repo.Object, new CryptographyService(), new SystemClock(), uow.Object);
        (await auth.AuthenticateAsync("pub", secret)).Should().NotBeNull();
        (await auth.AuthenticateAsync("pub", "wrong")).Should().BeNull();
    }

    [Fact]
    public async Task VersionCompatibility_CachesPluginResult()
    {
        var repo = new Mock<IPluginVersionRepository>();
        repo.Setup(r => r.GetByVersionAsync("1.0.0", It.IsAny<CancellationToken>())).ReturnsAsync((PluginVersion?)null);
        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()));

        var svc = new VersionCompatibilityService(repo.Object, new Mock<IPlayerVersionRepository>().Object, cache, Options.Create(new CachingOptions()));
        await svc.CheckPluginAsync("1.0.0");
        await svc.CheckPluginAsync("1.0.0");

        repo.Verify(r => r.GetByVersionAsync("1.0.0", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfigurationService_HidesSensitiveValues()
    {
        var repo = new Mock<IConfigurationRepository>();
        repo.Setup(r => r.GetRuntimeAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new List<Configuration>
        {
            new(Guid.NewGuid(), "PublicKey", ConfigurationScope.Global, ConfigurationValueType.String, false),
            new(Guid.NewGuid(), "SecretKey", ConfigurationScope.Security, ConfigurationValueType.SecretReference, true)
        });

        var svc = new ConfigurationService(repo.Object, new CryptographyService(), AuditMock().Object, UnitOfWorkMock().Object, new SystemClock());
        var items = await svc.GetRuntimeAsync();

        items.Should().HaveCount(2);
        items.Single(i => i.IsSensitive).Value.Should().BeNull();
        items.Single(i => !i.IsSensitive).Value.Should().NotBeNull();
    }

    [Fact]
    public async Task PluginService_RejectsDuplicateSite()
    {
        var sites = new Mock<ISiteRepository>();
        sites.Setup(s => s.GetBySiteKeyAsync("dup", It.IsAny<CancellationToken>())).ReturnsAsync(new Site(Guid.NewGuid(), "dup", null, "https://x", SiteStatus.Active));

        var svc = new PluginService(sites.Object, new Mock<IApiKeyRepository>().Object, new CryptographyService(),
            new Mock<IVersionCompatibilityService>().Object, AuditMock().Object, UnitOfWorkMock().Object, new SystemClock());

        var result = await svc.RegisterSiteAsync(new RegisterPluginSiteRequest("dup", "https://x", "1.0.0", null, null, null, null), "corr");
        result.IsFailure.Should().BeTrue();
        result.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task PlaybackTokenIssuance_DeniesWhenEntitlementMissing()
    {
        var svc = new PlaybackTokenIssuanceService(
            new Mock<IApiKeyAuthenticator>().Object,
            new Mock<ISiteRepository>().Object,
            new Mock<IUserRepository>().Object,
            new Mock<ILessonMappingRepository>().Object,
            new Mock<IPlaybackTokenRepository>().Object,
            new CryptographyService(),
            new Mock<IJwtIssuer>().Object,
            AuditMock().Object,
            new Mock<IVersionCompatibilityService>().Object,
            UnitOfWorkMock().Object,
            new SystemClock(),
            Options.Create(new PlaybackOptions()),
            NullLogger<PlaybackTokenIssuanceService>.Instance);

        var request = new IssuePlaybackTokenRequest("site", "user", "lesson", "course",
            new EntitlementDto("tutor_lms", false, DateTime.UtcNow));
        var result = await svc.IssueAsync(new ApiKey(Guid.NewGuid(), Guid.NewGuid(), "p", "h", "n", ClientType.WordPressPlugin, "s", Scopes.PlaybackIssue), request, "corr", null, null, null);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.EntitlementDenied);
    }

    [Fact]
    public async Task PlaybackInitialization_DetectsReplay()
    {
        var validator = new Mock<IJwtValidator>();
        validator.Setup(v => v.ValidateLaunchTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LaunchTokenValidationResult(true, null, null,
                new LaunchTokenClaims("jti", "sub", "site", "lesson", "course", DateTime.UtcNow.AddSeconds(-1), DateTime.UtcNow.AddMinutes(5)), "jti"));

        var device = new Device(Guid.NewGuid(), "hash", "fp", "Windows", "1.0.0");
        var devices = new Mock<IDeviceRepository>();
        devices.Setup(d => d.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(device);

        var mapping = new LessonMapping(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "lesson", "course", "site", Guid.NewGuid(), false, null);
        var mappings = new Mock<ILessonMappingRepository>();
        mappings.Setup(m => m.GetActiveBySiteAndTutorLessonAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(mapping);

        var tokens = new Mock<IPlaybackTokenRepository>();
        tokens.Setup(t => t.TryConsumeAsync(It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TokenConsumeResult(false, TokenStatus.Consumed));

        var versions = new Mock<IVersionCompatibilityService>();
        versions.Setup(v => v.CheckPlayerAsync(It.IsAny<string>(), It.IsAny<Platform>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VersionCheckResult(true, false, false, null, "ok"));

        var svc = new PlaybackInitializationService(
            validator.Object, tokens.Object, devices.Object, mappings.Object,
            new Mock<IVideoSourceResolver>().Object, new Mock<IPlaybackSessionRepository>().Object,
            new CryptographyService(), new Mock<IJwtIssuer>().Object, versions.Object,
            AuditMock().Object, SecurityMock().Object, FailedMock().Object, UnitOfWorkMock().Object,
            new SystemClock(), Options.Create(new PlaybackOptions()), NullLogger<PlaybackInitializationService>.Instance);

        var result = await svc.InitializeAsync("token", new InitializePlaybackRequest(new PlaybackDeviceDto("d", "fp", "Windows", "1.0.0")), "corr", null, null);

        result.IsFailure.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.PlaybackTokenReplayed);
    }

    [Fact]
    public async Task AdminDeviceService_RejectsInvalidTrust()
    {
        var devices = new Mock<IDeviceRepository>();
        var svc = new AdminDeviceService(devices.Object, AuditMock().Object, UnitOfWorkMock().Object, new SystemClock());
        var result = await svc.UpdateTrustAsync(Guid.NewGuid(), new UpdateDeviceTrustRequest("NotAStatus", null), "corr");
        result.IsFailure.Should().BeTrue();
        result.StatusCode.Should().Be(422);
    }

    private static string Sha256(string input)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
    }
}
