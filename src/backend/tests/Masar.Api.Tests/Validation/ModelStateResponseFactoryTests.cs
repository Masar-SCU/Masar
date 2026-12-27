using System.Text.Json;
using FluentAssertions;
using Masar.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace Masar.Api.Tests.Validation;

public class ModelStateResponseFactoryTests
{
    [Fact]
    public void CreateModelStateResult_WithErrors_ReturnsProblemDetailsBadRequest()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Items[CorrelationIdMiddleware.ItemsKey] = "corr-val-factory-123";

        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor(),
            new ModelStateDictionary()
        );

        actionContext.ModelState.AddModelError("hoursPerWeek", "Must be between 1 and 20.");
        actionContext.ModelState.AddModelError("academicYear", "Academic year is required.");

        // Act
        var actionResult = ProblemDetailsWriter.CreateModelStateResult(actionContext);

        // Assert
        var result = actionResult.Should().BeOfType<JsonResult>().Subject;
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.ContentType.Should().Be("application/problem+json");

        var json = JsonSerializer.Serialize(result.Value, (JsonSerializerOptions)result.SerializerSettings!);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        root.GetProperty("type").GetString().Should().Be("https://masar.app/errors/validation-failed");
        root.GetProperty("title").GetString().Should().Be("Validation Failed");
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("code").GetString().Should().Be("VALIDATION_FAILED");
        root.GetProperty("detail").GetString().Should().Be("One or more fields are invalid.");
        root.GetProperty("correlationId").GetString().Should().Be("corr-val-factory-123");

        var details = root.GetProperty("details");
        details.GetArrayLength().Should().Be(2);

        var errorFields = details.EnumerateArray()
            .Select(e => (Field: e.GetProperty("field").GetString(), Message: e.GetProperty("message").GetString()))
            .ToList();

        errorFields.Should().Contain((Field: "hoursPerWeek", Message: "Must be between 1 and 20."));
        errorFields.Should().Contain((Field: "academicYear", Message: "Academic year is required."));
    }
}
