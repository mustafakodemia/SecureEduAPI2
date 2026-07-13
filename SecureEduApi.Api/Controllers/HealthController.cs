using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SecureEduApi.Data;

namespace SecureEduApi.Api.Controllers;

/// <summary>Liveness and readiness probes. Safe for load balancer and orchestrator checks.</summary>
[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    private readonly SecureEduDbContext _db;

    public HealthController(SecureEduDbContext db)
    {
        _db = db;
    }

    [HttpGet("live")]
    [AllowAnonymous]
    public IActionResult Live()
    {
        return Ok(new { status = "Live", checkedAt = DateTime.UtcNow });
    }

    [HttpGet("ready")]
    [AllowAnonymous]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var databaseHealthy = await SafeConnectAsync(cancellationToken);
        var dependencies = new Dictionary<string, string>
        {
            ["database"] = databaseHealthy ? "Healthy" : "Unhealthy"
        };

        var payload = new
        {
            status = databaseHealthy ? "Ready" : "Unavailable",
            dependencies,
            checkedAt = DateTime.UtcNow
        };

        return databaseHealthy
            ? Ok(payload)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }

    private async Task<bool> SafeConnectAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _db.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            return false;
        }
    }
}
