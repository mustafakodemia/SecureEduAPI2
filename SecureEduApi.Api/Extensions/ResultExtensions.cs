using Microsoft.AspNetCore.Mvc;
using SecureEduApi.Common.Constants;
using SecureEduApi.Common.Result;
using System.Text.Json;
using SecureEduApi.Api.Middleware;

namespace SecureEduApi.Api.Extensions;

/// <summary>
/// Maps the application <see cref="Result"/> contract onto HTTP responses using the documented
/// error envelope and problem-friendly status codes. Success bodies are returned verbatim.
/// </summary>
public static class ResultExtensions
{
    public static IActionResult ToActionResult<T>(this Result<T> result, HttpContext context, int successStatusCode = 200)
    {
        if (result.IsSuccess)
        {
            return new JsonResultWithStatus(result.Value, successStatusCode);
        }

        return Failure(result.ErrorCode, result.ErrorMessage, result.StatusCode ?? 400, context);
    }

    public static IActionResult ToActionResult(this Result result, HttpContext context, int successStatusCode = 200)
    {
        if (result.IsSuccess)
        {
            return new StatusCodeResult(successStatusCode);
        }

        return Failure(result.ErrorCode, result.ErrorMessage, result.StatusCode ?? 400, context);
    }

    private static IActionResult Failure(string? code, string? message, int status, HttpContext context)
    {
        var correlationId = context.EnsureCorrelationId();
        var envelope = new
        {
            error = new
            {
                code = code ?? ErrorCodes.InternalError,
                message = message ?? "The request could not be completed.",
                correlationId
            }
        };

        var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        context.Response.ContentType = "application/json";
        context.Response.Headers[SecureEduConstants.CorrelationIdHeader] = correlationId;
        return new ContentResult { StatusCode = status, ContentType = "application/json", Content = json };
    }

    private sealed class JsonResultWithStatus(object? value, int status) : JsonResult(value)
    {
        public override Task ExecuteResultAsync(ActionContext context)
        {
            context.HttpContext.Response.StatusCode = status;
            return base.ExecuteResultAsync(context);
        }
    }
}
