using System.Net.Mime;
using System.Text.Json;
using System.Text.Json.Serialization;
using Masar.Application.Common.Exceptions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

// OpenAPI schema for every [ProducesResponseType(4xx)] that names no type.
[assembly: ProducesErrorResponseType(typeof(Masar.Api.Middleware.ProblemEnvelope))]

namespace Masar.Api.Middleware;

/// <summary>The contract's RFC 9457 error envelope (§2).</summary>
public sealed record ProblemEnvelope(
    string Type,
    string Title,
    int Status,
    string Code,
    string Detail,
    IReadOnlyList<ErrorDetail>? Details,
    string CorrelationId);

/// <summary>
/// The only place that builds and serializes <see cref="ProblemEnvelope"/>,
/// so every error looks the same whichever pipeline stage produced it.
/// </summary>
public static class ProblemDetailsWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string GetCorrelationId(HttpContext context) =>
        context.Items.TryGetValue(CorrelationIdMiddleware.ItemsKey, out var id) && id is string correlationId
            ? correlationId
            : context.TraceIdentifier;

    public static Task WriteAsync(
        HttpContext context,
        int status,
        string code,
        string detail,
        IReadOnlyList<ErrorDetail>? details = null,
        CancellationToken ct = default)
    {
        context.Response.StatusCode = status;
        // Passed explicitly: WriteAsJsonAsync otherwise resets it to application/json.
        return context.Response.WriteAsJsonAsync(
            Create(context, status, code, detail, details),
            JsonOptions,
            MediaTypeNames.Application.ProblemJson,
            ct);
    }

    /// <summary>
    /// For UseStatusCodePages: fills in responses that carry only a status,
    /// such as an unknown route (404) or a wrong verb (405).
    /// </summary>
    public static Task WriteForStatusAsync(HttpContext context)
    {
        var status = context.Response.StatusCode;
        var (code, detail) = status switch
        {
            StatusCodes.Status400BadRequest => ("VALIDATION_FAILED", "The request is invalid."),
            StatusCodes.Status401Unauthorized => ("UNAUTHENTICATED", "A valid access token is required."),
            StatusCodes.Status403Forbidden => ("FORBIDDEN", "You are not permitted to access this resource."),
            StatusCodes.Status404NotFound => ("NOT_FOUND", "Resource not found."),
            StatusCodes.Status405MethodNotAllowed =>
                ("METHOD_NOT_ALLOWED", "This HTTP method is not supported for this resource."),
            StatusCodes.Status415UnsupportedMediaType =>
                ("UNSUPPORTED_MEDIA_TYPE", "The request content type is not supported."),
            StatusCodes.Status429TooManyRequests => ("RATE_LIMITED", "Too many requests. Try again later."),
            StatusCodes.Status503ServiceUnavailable =>
                ("DEPENDENCY_UNAVAILABLE", "The service is temporarily unavailable."),
            >= 500 => ("INTERNAL_ERROR", "An unexpected error occurred."),
            _ => ("REQUEST_FAILED", "The request could not be processed."),
        };

        return WriteAsync(context, status, code, detail);
    }

    /// <summary>
    /// [ApiController] rejects a model-binding failure (malformed JSON, type
    /// mismatch) before MediatR's ValidationBehavior or the exception
    /// middleware can see it, so the envelope has to be produced here.
    /// </summary>
    public static IActionResult CreateModelStateResult(ActionContext context)
    {
        var details = context.ModelState
            .SelectMany(entry => (entry.Value?.Errors ?? []).Select(error =>
                new ErrorDetail(JsonNamingPolicy.CamelCase.ConvertName(entry.Key), error.ErrorMessage)))
            .ToList();

        var problem = Create(
            context.HttpContext,
            StatusCodes.Status400BadRequest,
            "VALIDATION_FAILED",
            "One or more fields are invalid.",
            details);

        return new JsonResult(problem, JsonOptions)
        {
            StatusCode = problem.Status,
            ContentType = MediaTypeNames.Application.ProblemJson,
        };
    }

    public static Task WriteChallengeAsync(JwtBearerChallengeContext context)
    {
        // HandleResponse stops the handler from setting the status and the
        // WWW-Authenticate header (required on a 401), so both are set here.
        context.HandleResponse();
        var challenge = JwtBearerDefaults.AuthenticationScheme;
        if (!string.IsNullOrEmpty(context.Error))
        {
            challenge += $" error=\"{context.Error}\"";
            if (!string.IsNullOrEmpty(context.ErrorDescription))
            {
                challenge += $", error_description=\"{context.ErrorDescription}\"";
            }
        }

        context.Response.Headers.Append(HeaderNames.WWWAuthenticate, challenge);
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return WriteForStatusAsync(context.HttpContext);
    }

    public static Task WriteForbiddenAsync(ForbiddenContext context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return WriteForStatusAsync(context.HttpContext);
    }

    private static ProblemEnvelope Create(
        HttpContext context, int status, string code, string detail, IReadOnlyList<ErrorDetail>? details) =>
        new(
            $"https://masar.app/errors/{code.ToLowerInvariant().Replace('_', '-')}",
            code == "VALIDATION_FAILED" ? "Validation Failed" : ReasonPhrases.GetReasonPhrase(status),
            status,
            code,
            detail,
            details is { Count: > 0 } ? details : null,
            GetCorrelationId(context));
}
