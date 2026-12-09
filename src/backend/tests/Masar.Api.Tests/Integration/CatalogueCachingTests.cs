using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>GET /api/courses, and the caching both public catalogues share (contract §1, §6).</summary>
public class CatalogueCachingTests : StudentApiTestBase
{
    [Fact]
    public async Task Courses_ListsEverySeededCourse_ByYearTermThenCodeIgnoringPunctuation()
    {
        var courses = (await ReadJsonAsync(await Anonymous.GetAsync("/api/courses"), HttpStatusCode.OK))
            .EnumerateArray().ToList();

        var seeded = await QueryDbAsync(db => db.Courses.Select(c => c.Id).ToList());
        courses.Select(c => c.GetProperty("id").GetInt32()).Should().BeEquivalentTo(seeded);

        var first = courses[0];
        first.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(
            "id", "code", "title", "titleAr", "creditHours", "academicYear", "term", "isElective");

        var keys = courses.Select(c => (
            Year: NullableShort(c, "academicYear"),
            Term: NullableShort(c, "term"),
            Code: c.GetProperty("code").GetString()!)).ToList();
        keys.Should().BeInAscendingOrder(Comparer<(short? Year, short? Term, string Code)>.Create((a, b) =>
        {
            var byYear = CompareNullsLast(a.Year, b.Year);
            if (byYear != 0) return byYear;
            var byTerm = CompareNullsLast(a.Term, b.Term);
            if (byTerm != 0) return byTerm;
            var byCode = string.CompareOrdinal(SortKey(a.Code), SortKey(b.Code));
            return byCode != 0 ? byCode : string.CompareOrdinal(a.Code, b.Code);
        }));
    }

    [Fact]
    public async Task Courses_IdsAreAcceptedByProfileCourses()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var courses = await ReadJsonAsync(await Anonymous.GetAsync("/api/courses"), HttpStatusCode.OK);
        var ids = courses.EnumerateArray().Select(c => c.GetProperty("id").GetInt32()).Take(3).ToList();

        var saved = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/courses", ids.Select(id => new { courseId = id })),
            HttpStatusCode.OK);

        saved.EnumerateArray().Select(c => c.GetProperty("courseId").GetInt32()).Should().BeEquivalentTo(ids);
    }

    [Theory]
    [InlineData("/api/courses")]
    [InlineData("/api/skills?category=database")]
    public async Task Catalogue_SendsPublicCacheControl_AndStrongETag(string url)
    {
        var response = await Anonymous.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.Public.Should().BeTrue();
        response.Headers.CacheControl.MaxAge.Should().Be(TimeSpan.FromHours(1));
        response.Headers.ETag.Should().NotBeNull();
        response.Headers.ETag!.IsWeak.Should().BeFalse();

        var again = await Anonymous.GetAsync(url);
        again.Headers.ETag.Should().Be(response.Headers.ETag);
    }

    [Theory]
    [InlineData("/api/courses")]
    [InlineData("/api/skills?category=database")]
    public async Task Catalogue_WithMatchingIfNoneMatch_Returns304(string url)
    {
        var etag = (await Anonymous.GetAsync(url)).Headers.ETag!;

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.IfNoneMatch.Add(etag);
        var response = await Anonymous.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotModified);
        (await response.Content.ReadAsByteArrayAsync()).Should().BeEmpty();
        response.Headers.ETag.Should().Be(etag);
        response.Headers.CacheControl!.MaxAge.Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task Catalogue_WithStaleIfNoneMatch_Returns200()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/courses");
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue("\"stale\""));

        var response = await Anonymous.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.ETag!.Tag.Should().NotBe("\"stale\"");
    }

    [Fact]
    public async Task SkillSearch_DifferentQueries_HaveDifferentETags()
    {
        var databases = await Anonymous.GetAsync("/api/skills?category=database");
        var languages = await Anonymous.GetAsync("/api/skills?category=language");

        databases.Headers.ETag.Should().NotBe(languages.Headers.ETag);
    }

    [Fact]
    public async Task Courses_SortHyphenatedCodesAmongTheirNeighbours()
    {
        var codes = (await ReadJsonAsync(await Anonymous.GetAsync("/api/courses"), HttpStatusCode.OK))
            .EnumerateArray().Select(c => c.GetProperty("code").GetString()).ToList();

        codes.IndexOf("CSD-445").Should().BeGreaterThan(codes.IndexOf("CSD444"))
            .And.BeLessThan(codes.IndexOf("CSD447"));
    }

    private static string SortKey(string code) => string.Concat(code.Where(char.IsLetterOrDigit));

    private static short? NullableShort(JsonElement element, string name) =>
        element.GetProperty(name).ValueKind == JsonValueKind.Null ? null : element.GetProperty(name).GetInt16();

    private static int CompareNullsLast(short? a, short? b) =>
        (a, b) switch
        {
            (null, null) => 0,
            (null, _) => 1,
            (_, null) => -1,
            _ => a.Value.CompareTo(b.Value),
        };
}
