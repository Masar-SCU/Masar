using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Masar.Api.Caching;

/// <summary>
/// Sends a strong <c>ETag</c> on a successful GET and answers a matching
/// <c>If-None-Match</c> with <c>304 Not Modified</c> (docs/07-api-contract.md §1).
/// </summary>
/// <remarks>
/// The tag hashes the JSON body, serialized with the same options MVC writes
/// it with, so equal bodies always share a tag and any change to the body
/// changes it: strong validation needs byte-for-byte equality.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class StrongETagAttribute : Attribute, IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        var http = context.HttpContext;
        if (!HttpMethods.IsGet(http.Request.Method)
            || context.Result is not ObjectResult { Value: { } value } result
            || (result.StatusCode ?? StatusCodes.Status200OK) != StatusCodes.Status200OK)
        {
            await next();
            return;
        }

        var json = http.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
        var body = JsonSerializer.SerializeToUtf8Bytes(value, result.DeclaredType ?? value.GetType(), json);
        var etag = new EntityTagHeaderValue($"\"{Convert.ToBase64String(SHA256.HashData(body))}\"");

        http.Response.Headers.ETag = etag.ToString();

        // If-None-Match uses weak comparison (RFC 9110 §13.1.2): W/"x" matches "x".
        var ifNoneMatch = http.Request.GetTypedHeaders().IfNoneMatch;
        if (ifNoneMatch.Any(tag => tag.Equals(EntityTagHeaderValue.Any) || tag.Compare(etag, useStrongComparison: false)))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status304NotModified);
        }

        await next();
    }
}
