using System.Diagnostics;
using SecureEduApi.Common.Constants;

namespace SecureEduApi.Api.Middleware;

/// <summary>
/// Helpers for propagating a correlation id across the request lifecycle and into responses.
/// The correlation id is the only client-supplied value echoed back in error envelopes.
/// </summary>
internal static class CorrelationContext
{
    private const string ItemsKey = "SecureEdu.CorrelationId";

    public static string GetCorrelationId(this HttpContext context)
    {
        if (context.Items.TryGetValue(ItemsKey, out var value) && value is string id && !string.IsNullOrWhiteSpace(id))
        {
            return id;
        }

        var header = context.Request.Headers[SecureEduConstants.CorrelationIdHeader].ToString();
        if (!string.IsNullOrWhiteSpace(header))
        {
            return header;
        }

        return string.Empty;
    }

    public static string EnsureCorrelationId(this HttpContext context)
    {
        if (context.Items.TryGetValue(ItemsKey, out var value) && value is string id && !string.IsNullOrWhiteSpace(id))
        {
            return id;
        }

        var header = context.Request.Headers[SecureEduConstants.CorrelationIdHeader].ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            header = Activity.Current?.Id ?? Guid.NewGuid().ToString("N");
        }

        context.Items[ItemsKey] = header;
        return header;
    }
}
