using System.Text.RegularExpressions;

namespace Masar.Api.Middleware;

/// <summary>
/// Ensures every response carries X-Correlation-Id (contract §1): echoes a
/// valid incoming header back, or mints a new UUID if missing or invalid.
/// Runs first in the pipeline so the exception middleware can read the same ID
/// off HttpContext.Items and put it in the error envelope.
/// </summary>
public partial class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    public const string ItemsKey = "CorrelationId";
    private const int MaxCorrelationIdLength = 64;

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var candidate = context.Request.Headers.TryGetValue(HeaderName, out var existing)
            ? existing.ToString().Trim()
            : null;

        var correlationId = IsValidCorrelationId(candidate)
            ? candidate!
            : Guid.NewGuid().ToString();

        context.Items[ItemsKey] = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        await _next(context);
    }

    private static bool IsValidCorrelationId(string? value) =>
        !string.IsNullOrEmpty(value)
        && value.Length <= MaxCorrelationIdLength
        && SafeCorrelationIdRegex().IsMatch(value);

    [GeneratedRegex("^[a-zA-Z0-9._-]+$")]
    private static partial Regex SafeCorrelationIdRegex();
}
