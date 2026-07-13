namespace SecureEduApi.Api.Attributes;

/// <summary>
/// Declares the API key scope(s) required to invoke an endpoint. When no scopes are
/// supplied the endpoint only requires a valid API key (authentication).
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class RequireScopeAttribute : Attribute
{
    public IReadOnlyList<string> Scopes { get; }

    public RequireScopeAttribute(params string[] scopes)
    {
        Scopes = scopes ?? Array.Empty<string>();
    }
}
