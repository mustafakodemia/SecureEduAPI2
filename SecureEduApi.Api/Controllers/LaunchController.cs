using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Api.Extensions;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;

namespace SecureEduApi.Api.Controllers;

/// <summary>
/// Builds the fixed Desktop Player launch deep link from a playback JWT. The only allowed
/// launch format is secureedu://play?token=JWT. No video URLs or internals are exposed.
/// </summary>
[ApiController]
[Route("api/v1/launch")]
public sealed class LaunchController : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Launch([FromQuery] string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return ApiResponses.From(Result.Failure(ErrorCodes.ValidationFailed, "A token is required.", 400), HttpContext);
        }

        var launchUrl = $"{SecureEduConstants.LaunchScheme}://{SecureEduConstants.LaunchAuthority}?{SecureEduConstants.LaunchTokenParameter}={token}";
        return Ok(new { launchUrl, token = (string?)null });
    }
}
