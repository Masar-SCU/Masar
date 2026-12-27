using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class AuthFlowTests : IDisposable
{
    private const string Email = "student@ci.suez.edu.eg";
    private const string Password = "initial-password";

    private readonly MasarApiFactory _factory = new();
    private readonly HttpClient _client;

    public AuthFlowTests()
    {
        _client = _factory.CreateWebClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Register_Verify_Login_SetsHttpOnlyRefreshCookieAndOmitsTokenFromBody()
    {
        await RegisterAndVerifyAsync();

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("accessToken").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("expiresIn").GetInt32().Should().Be(900);
        body.TryGetProperty("refreshToken", out _).Should().BeFalse();

        var setCookie = SetCookieHeader(login);
        setCookie.Should().StartWith("refreshtoken=").And.Contain("httponly").And.Contain("path=/api/auth");
    }

    [Fact]
    public async Task Refresh_RotatesCookie_AndOldCookieStopsWorking()
    {
        await RegisterAndVerifyAsync();
        var firstCookie = RefreshCookie(await LoginAsync(Password));

        var refresh = await PostWithCookieAsync("/api/auth/refresh", firstCookie);

        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = RefreshCookie(refresh);
        rotated.Should().NotBe(firstCookie);

        var replay = await PostWithCookieAsync("/api/auth/refresh", firstCookie);
        replay.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        SetCookieHeader(replay).Should().Contain("expires=thu, 01 jan 1970");
    }

    [Fact]
    public async Task Refresh_ReplayingARotatedCookie_EndsThatSessionButNotOtherDevices()
    {
        await RegisterAndVerifyAsync();
        var otherDevice = RefreshCookie(await LoginAsync(Password));
        var first = RefreshCookie(await LoginAsync(Password));
        var second = RefreshCookie(await PostWithCookieAsync("/api/auth/refresh", first));
        var third = RefreshCookie(await PostWithCookieAsync("/api/auth/refresh", second));
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));

        var replay = await PostWithCookieAsync("/api/auth/refresh", first);

        replay.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await PostWithCookieAsync("/api/auth/refresh", third)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await PostWithCookieAsync("/api/auth/refresh", otherDevice)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_ParallelTabReplayingWithinTheGraceWindow_KeepsTheRotatedCookieWorking()
    {
        await RegisterAndVerifyAsync();
        var first = RefreshCookie(await LoginAsync(Password));
        var rotated = RefreshCookie(await PostWithCookieAsync("/api/auth/refresh", first));

        (await PostWithCookieAsync("/api/auth/refresh", first)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        (await PostWithCookieAsync("/api/auth/refresh", rotated)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401()
    {
        var response = await _client.PostAsync("/api/auth/refresh", null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_WithoutClientHeader_IsRejectedByCsrfCheck()
    {
        using var bare = _factory.CreateClient();

        var response = await bare.PostAsync("/api/auth/refresh", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Logout_RevokesSessionAndClearsCookie()
    {
        await RegisterAndVerifyAsync();
        var cookie = RefreshCookie(await LoginAsync(Password));

        var logout = await PostWithCookieAsync("/api/auth/logout", cookie);

        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        SetCookieHeader(logout).Should().Contain("expires=thu, 01 jan 1970");
        (await PostWithCookieAsync("/api/auth/refresh", cookie)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ResendVerification_ReplacesTokenAndReturns202EvenForUnknownEmail()
    {
        await RegisterAsync();
        var firstToken = _factory.Emails.Verifications.Single().Token;

        var resend = await _client.PostAsJsonAsync("/api/auth/resend-verification", new { email = Email });
        var unknown = await _client.PostAsJsonAsync("/api/auth/resend-verification", new { email = "nobody@x.com" });

        resend.StatusCode.Should().Be(HttpStatusCode.Accepted);
        unknown.StatusCode.Should().Be(HttpStatusCode.Accepted);
        _factory.Emails.Verifications.Should().HaveCount(2);

        var stale = await _client.PostAsJsonAsync("/api/auth/verify-email", new { token = firstToken });
        stale.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var fresh = await _client.PostAsJsonAsync(
            "/api/auth/verify-email", new { token = _factory.Emails.Verifications[1].Token });
        fresh.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ForgotAndResetPassword_ChangesPasswordAndRevokesSessions()
    {
        await RegisterAndVerifyAsync();
        var oldSession = RefreshCookie(await LoginAsync(Password));

        var forgot = await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = Email });
        forgot.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var resetToken = _factory.Emails.PasswordResets.Single().Token;

        var reset = await _client.PostAsJsonAsync(
            "/api/auth/reset-password", new { token = resetToken, newPassword = "after-reset-password" });
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var reuse = await _client.PostAsJsonAsync(
            "/api/auth/reset-password", new { token = resetToken, newPassword = "another-password" });
        reuse.StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await PostWithCookieAsync("/api/auth/refresh", oldSession)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TryLoginAsync(Password)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await TryLoginAsync("after-reset-password")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ChangePassword_RequiresAuth_AndIssuesFreshSessionWhileRevokingOthers()
    {
        await RegisterAndVerifyAsync();
        var otherDevice = RefreshCookie(await LoginAsync(Password));
        var login = await LoginAsync(Password);
        var accessToken = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

        var anonymous = await _client.PutAsJsonAsync(
            "/api/auth/password", new { currentPassword = Password, newPassword = "changed-password" });
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var wrong = new HttpRequestMessage(HttpMethod.Put, "/api/auth/password")
        {
            Content = JsonContent.Create(new { currentPassword = "not-it", newPassword = "changed-password" })
        };
        wrong.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        (await _client.SendAsync(wrong)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var change = new HttpRequestMessage(HttpMethod.Put, "/api/auth/password")
        {
            Content = JsonContent.Create(new { currentPassword = Password, newPassword = "changed-password" })
        };
        change.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var changed = await _client.SendAsync(change);

        changed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var freshSession = RefreshCookie(changed);
        (await PostWithCookieAsync("/api/auth/refresh", otherDevice)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await PostWithCookieAsync("/api/auth/refresh", freshSession)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task RegisterAsync()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register", new { email = Email, password = Password, academicYear = 3 });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    private async Task RegisterAndVerifyAsync()
    {
        await RegisterAsync();
        var token = _factory.Emails.Verifications.Last().Token;
        var verify = await _client.PostAsJsonAsync("/api/auth/verify-email", new { token });
        verify.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private Task<HttpResponseMessage> TryLoginAsync(string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new { email = Email, password });

    private async Task<HttpResponseMessage> LoginAsync(string password)
    {
        var response = await TryLoginAsync(password);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return response;
    }

    private async Task<HttpResponseMessage> PostWithCookieAsync(string path, string cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Add("Cookie", $"refreshToken={cookie}");
        return await _client.SendAsync(request);
    }

    private static string SetCookieHeader(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? string.Join("; ", values).ToLowerInvariant()
            : string.Empty;

    private static string RefreshCookie(HttpResponseMessage response)
    {
        var header = response.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("refreshToken="));
        return header["refreshToken=".Length..header.IndexOf(';')];
    }
}
