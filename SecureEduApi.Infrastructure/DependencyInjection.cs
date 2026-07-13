using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Application.Options;
using SecureEduApi.Data;
using SecureEduApi.Infrastructure.Caching;
using SecureEduApi.Infrastructure.Implementations;
using SecureEduApi.Infrastructure.Options;
using SecureEduApi.Infrastructure.Persistence;

namespace SecureEduApi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SecureEduDb")
            ?? throw new InvalidOperationException("ConnectionStrings:SecureEduDb is required.");

        // Only register the DbContext if none is present. This is a no-op in production
        // (exactly one registration) but allows test hosts to substitute an isolated
        // provider (e.g. EF Core InMemory) without ending up with two EF providers.
        if (!services.Any(d => d.ServiceType == typeof(SecureEduDbContext)))
        {
            services.AddDbContext<SecureEduDbContext>(options =>
                options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
        }

        services.AddMemoryCache();

        // Cross-cutting infrastructure
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICryptographyService, CryptographyService>();
        services.AddScoped<ICache, MemoryCacheService>();
        services.AddScoped<IJwtIssuer, JwtService>();
        services.AddScoped<IJwtValidator, JwtService>();
        services.AddScoped<IVideoSourceResolver, VideoSourceResolver>();
        services.AddScoped<IApiKeyAuthenticator, ApiKeyAuthenticator>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<ISecurityEventService, SecurityEventService>();
        services.AddScoped<IFailedRequestService, FailedRequestService>();
        services.AddScoped<IVersionCompatibilityService, VersionCompatibilityService>();

        // Persistence
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ISiteRepository, SiteRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<ILessonRepository, LessonRepository>();
        services.AddScoped<ILessonMappingRepository, LessonMappingRepository>();
        services.AddScoped<IVideoSourceRepository, VideoSourceRepository>();
        services.AddScoped<IPlaybackTokenRepository, PlaybackTokenRepository>();
        services.AddScoped<IPlaybackSessionRepository, PlaybackSessionRepository>();
        services.AddScoped<IPlaybackHeartbeatRepository, PlaybackHeartbeatRepository>();
        services.AddScoped<IDeviceRepository, DeviceRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
        services.AddScoped<IConfigurationRepository, ConfigurationRepository>();
        services.AddScoped<IApplicationLogRepository, ApplicationLogRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IFailedRequestRepository, FailedRequestRepository>();
        services.AddScoped<ISecurityEventRepository, SecurityEventRepository>();
        services.AddScoped<IPlayerVersionRepository, PlayerVersionRepository>();
        services.AddScoped<IPluginVersionRepository, PluginVersionRepository>();

        // Options
        services.AddOptionsWithValidation<JwtOptions>(configuration, JwtOptions.SectionName);
        services.AddOptionsWithValidation<PlaybackOptions>(configuration, PlaybackOptions.SectionName);
        services.AddOptionsWithValidation<SecurityOptions>(configuration, SecurityOptions.SectionName);
        services.AddOptionsWithValidation<RateLimitingOptions>(configuration, RateLimitingOptions.SectionName);
        services.AddOptionsWithValidation<CachingOptions>(configuration, CachingOptions.SectionName);
        services.AddOptionsWithValidation<VideoSourcesOptions>(configuration, VideoSourcesOptions.SectionName);
        services.AddOptionsWithValidation<WordPressOptions>(configuration, WordPressOptions.SectionName);

        // Fail fast on insecure JWT settings (placeholder keys, short signing keys,
        // missing issuer/audience) before the host finishes starting.
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        return services;
    }

    private static void AddOptionsWithValidation<TOptions>(this IServiceCollection services, IConfiguration configuration, string section)
        where TOptions : class
    {
        services.AddOptions<TOptions>()
            .Bind(configuration.GetSection(section))
            .ValidateOnStart();
    }
}

