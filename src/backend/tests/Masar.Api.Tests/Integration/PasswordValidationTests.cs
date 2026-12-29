using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>Through HTTP on purpose: calling a validator directly cannot show that the pipeline runs it.</summary>
public class PasswordValidationTests : StudentApiTestBase
{
    private const string Email = "student@ci.suez.edu.eg";

    [Fact]
    public async Task ResetPassword_EnforcesPasswordRules_AndARejectedAttemptKeepsTheTokenUsable()
    {
        using var student = await SignInStudentAsync(Email);
        await Anonymous.PostAsJsonAsync("/api/auth/forgot-password", new { email = Email });
        var token = Factory.Emails.PasswordResets.Single().Token;

        foreach (var invalid in new[] { "a", new string('a', 73), new string('م', 37) })
        {
            await AssertInvalidAsync(await ResetAsync(token, invalid), "newPassword");
        }

        var longestArabic = new string('م', 36);
        (await ResetAsync(token, longestArabic)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Anonymous.PostAsJsonAsync("/api/auth/login", new { email = Email, password = longestArabic }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OtherPasswordEndpoints_EnforceTheirLimits()
    {
        using var student = await SignInStudentAsync(Email);
        var tooLong = new string('a', 73);
        var oversized = new string('a', 129);

        await AssertInvalidAsync(await Anonymous.PostAsJsonAsync(
            "/api/auth/register", new { email = "new@ci.suez.edu.eg", password = tooLong, academicYear = 2 }), "password");
        await AssertInvalidAsync(await Anonymous.PostAsJsonAsync(
            "/api/auth/login", new { email = Email, password = oversized }), "password");
        await AssertInvalidAsync(await Anonymous.PostAsJsonAsync(
            "/api/auth/login", new { email = new string('a', 257) + "@b.com", password = Password }), "email");
        await AssertInvalidAsync(await student.PutAsJsonAsync(
            "/api/auth/password", new { currentPassword = Password, newPassword = tooLong }), "newPassword");
        await AssertInvalidAsync(await student.PutAsJsonAsync(
            "/api/auth/password", new { currentPassword = oversized, newPassword = "new-password" }), "currentPassword");

        using var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/auth/account")
        {
            Content = JsonContent.Create(new { password = oversized })
        };
        await AssertInvalidAsync(await student.SendAsync(delete), "password");
    }

    [Theory]
    [InlineData("/api/auth/forgot-password")]
    [InlineData("/api/auth/resend-verification")]
    public async Task EmailEndpoints_RejectMalformedAddresses(string path) =>
        await AssertInvalidAsync(await Anonymous.PostAsJsonAsync(path, new { email = "not-an-email" }), "email");

    [Fact]
    public async Task VerifyEmail_RejectsOversizedToken() =>
        await AssertInvalidAsync(
            await Anonymous.PostAsJsonAsync("/api/auth/verify-email", new { token = new string('a', 257) }), "token");

    private Task<HttpResponseMessage> ResetAsync(string token, string newPassword) =>
        Anonymous.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword });

    private static async Task AssertInvalidAsync(HttpResponseMessage response, string field)
    {
        var problem = await ReadJsonAsync(response, HttpStatusCode.BadRequest);
        problem.GetProperty("code").GetString().Should().Be("VALIDATION_FAILED");
        ErrorFields(problem).Should().Equal(field);
    }
}
