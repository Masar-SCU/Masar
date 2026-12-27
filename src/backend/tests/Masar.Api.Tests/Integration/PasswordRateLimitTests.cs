using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class PasswordRateLimitTests : StudentApiTestBase
{
    [Fact]
    public async Task PasswordConfirmation_IsLimitedPerUserAcrossChangeAndDelete()
    {
        using var first = await SignInStudentAsync("first@ci.suez.edu.eg");
        using var second = await SignInStudentAsync("second@ci.suez.edu.eg");

        for (var i = 0; i < 3; i++)
        {
            (await ChangePasswordAsync(first, "wrong-password")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        for (var i = 0; i < 2; i++)
        {
            (await DeleteAccountAsync(first, "wrong-password")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // Even the right password is refused once the shared budget is spent.
        await AssertRateLimitedAsync(await ChangePasswordAsync(first, Password));
        await AssertRateLimitedAsync(await DeleteAccountAsync(first, Password));

        // Same IP, different student: unaffected.
        (await ChangePasswordAsync(second, Password)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task PasswordConfirmation_InvalidNewPasswordsDoNotUseUpAttempts()
    {
        using var student = await SignInStudentAsync("student@ci.suez.edu.eg");

        for (var i = 0; i < 10; i++)
        {
            (await student.PutAsJsonAsync("/api/auth/password", new { currentPassword = Password, newPassword = "short" }))
                .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        (await ChangePasswordAsync(student, Password)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task PasswordConfirmation_WhenNotSignedIn_IsAlways401()
    {
        for (var i = 0; i < 10; i++)
        {
            (await ChangePasswordAsync(Anonymous, Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await DeleteAccountAsync(Anonymous, Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }

    [Fact]
    public async Task ResetPassword_AfterTenAttemptsFromOneIp_Returns429()
    {
        for (var i = 0; i < 10; i++)
        {
            (await ResetPasswordAsync()).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        await AssertRateLimitedAsync(await ResetPasswordAsync());
    }

    private Task<HttpResponseMessage> ResetPasswordAsync() =>
        Anonymous.PostAsJsonAsync("/api/auth/reset-password", new { token = "bogus", newPassword = "new-password" });

    private static Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string currentPassword) =>
        client.PutAsJsonAsync("/api/auth/password", new { currentPassword, newPassword = "changed-password" });

    private static async Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string password)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/auth/account")
        {
            Content = JsonContent.Create(new { password })
        };
        return await client.SendAsync(request);
    }

    private static async Task AssertRateLimitedAsync(HttpResponseMessage response)
    {
        var problem = await ReadJsonAsync(response, HttpStatusCode.TooManyRequests);
        problem.GetProperty("code").GetString().Should().Be("RATE_LIMITED");
        int.Parse(response.Headers.GetValues("Retry-After").Single()).Should().BeInRange(1, 900);
    }
}
