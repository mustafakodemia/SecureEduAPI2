using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using SecureEduApi.Api.Middleware;
using SecureEduApi.Application.Abstractions;
using SecureEduApi.Application.Mapping;
using SecureEduApi.Application.Services;
using SecureEduApi.Data;
using SecureEduApi.Infrastructure;
using FluentValidation;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Core MVC + OpenAPI
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SecureEdu API",
        Version = "v1",
        Description = "Security authority for SecureEdu playback. Issues and validates playback JWTs, enforces replay protection, and exposes safe runtime configuration."
    });

    // JWT bearer (playback/session) security scheme
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Playback/session JWT issued by the SecureEdu API."
    });

    // API key (plugin/admin) security scheme
    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = "X-SecureEdu-Key",
        Description = "SecureEdu Connector API key secret (paired with X-SecureEdu-Key-Id)."
    });

    var bearer = new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() },
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" } }, Array.Empty<string>() }
    };
    c.AddSecurityRequirement(bearer);
});

// Infrastructure (DbContext, repositories, caching, crypto, JWT, version policy)
builder.Services.AddInfrastructure(builder.Configuration);

// Application services (CQRS-style handlers / orchestration services)
builder.Services.AddAutoMapper(typeof(MappingProfiles).Assembly);
builder.Services.AddValidatorsFromAssembly(typeof(MappingProfiles).Assembly);
builder.Services.AddScoped<IPlaybackTokenIssuanceService, PlaybackTokenIssuanceService>();
builder.Services.AddScoped<IPlaybackInitializationService, PlaybackInitializationService>();
builder.Services.AddScoped<IPlaybackSessionService, PlaybackSessionService>();
builder.Services.AddScoped<IPlaybackDeliveryService, PlaybackDeliveryService>();
builder.Services.AddScoped<IConfigurationService, ConfigurationService>();
builder.Services.AddScoped<IAdminDeviceService, AdminDeviceService>();
builder.Services.AddScoped<IAdminPlayerVersionService, AdminPlayerVersionService>();
builder.Services.AddScoped<ILogsService, LogsService>();
builder.Services.AddScoped<IPluginService, PluginService>();
builder.Services.AddScoped<ILessonMappingService, LessonMappingService>();

// Health checks (ready = database + self)
builder.Services.AddHealthChecks()
    .AddDbContextCheck<SecureEduDbContext>("database", tags: new[] { "ready" });

// JWT bearer is documented for Swagger only; actual playback auth is enforced in services.
// No authentication middleware is registered, so APIs stay anonymous-by-default and are
// gated explicitly by the API-key authentication + scope authorization middleware.

var app = builder.Build();

// ---- HTTP pipeline (outer -> inner) ----
app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseMiddleware<SecurityMiddleware>();
app.UseMiddleware<RateLimitingMiddleware>();
app.UseMiddleware<LoggingMiddleware>();

if (app.Environment.IsDevelopment() || builder.Configuration.GetValue("Swagger:Enabled", true))
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "SecureEdu API v1"));
    app.MapOpenApi();
}

// Routing must run before the authentication/authorization middleware so that
// endpoint metadata (RequireScopeAttribute) is available for scope enforcement.
app.UseRouting();
app.UseMiddleware<ApiKeyAuthenticationMiddleware>();
app.UseMiddleware<AuthorizationMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
