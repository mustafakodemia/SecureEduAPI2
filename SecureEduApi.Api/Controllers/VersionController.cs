using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Common.Constants;

namespace SecureEduApi.Api.Controllers;

/// <summary>Public version and build metadata. Safe to expose; no secrets.</summary>
[ApiController]
[Route("api/v1/version")]
public sealed class VersionController : ControllerBase
{
    private readonly IHostEnvironment _environment;

    public VersionController(IHostEnvironment environment)
    {
        _environment = environment;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Get()
    {
        var assembly = typeof(VersionController).Assembly;
        var version = assembly.GetName().Version?.ToString() ?? "1.0.0";
        return Ok(new
        {
            product = "SecureEdu API",
            apiVersion = SecureEduConstants.ApiVersion,
            buildVersion = version,
            environment = _environment.EnvironmentName,
            timestamp = DateTime.UtcNow
        });
    }
}
