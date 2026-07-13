using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using SecureEduApi.Application.Options;

namespace SecureEduApi.Infrastructure.Options;

/// <summary>
/// Validates JWT settings at startup. Rejects missing issuer/audience/algorithm, keys that
/// are too short, or placeholder development keys in production environments. This enforces
/// the "reject insecure production settings at startup" rule from the security contract.
/// </summary>
public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    private readonly IHostEnvironment _environment;
    private const string DevPlaceholder = "dev-only-insecure-signing-key-change-me-in-production-32+chars";

    public JwtOptionsValidator(IHostEnvironment environment) => _environment = environment;

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            failures.Add("Jwt:SigningKey is required.");
        }
        else if (options.SigningKey.Length < 32)
        {
            failures.Add("Jwt:SigningKey must be at least 32 characters for production use.");
        }
        else if (_environment.IsProduction() &&
                 (options.SigningKey == DevPlaceholder ||
                  options.SigningKey.Contains("change-me", StringComparison.OrdinalIgnoreCase) ||
                  options.SigningKey.Contains("dev-only", StringComparison.OrdinalIgnoreCase)))
        {
            failures.Add("Jwt:SigningKey must not be a development placeholder in production.");
        }

        if (string.IsNullOrWhiteSpace(options.Algorithm))
        {
            failures.Add("Jwt:Algorithm is required.");
        }

        if (options.LaunchTokenMinutes <= 0)
        {
            failures.Add("Jwt:LaunchTokenMinutes must be greater than zero.");
        }

        if (options.SessionTokenMinutes <= 0)
        {
            failures.Add("Jwt:SessionTokenMinutes must be greater than zero.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
