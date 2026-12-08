using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class CatalogueAndAssessmentEndpointsTests : StudentApiTestBase
{
    [Theory]
    [InlineData("Postgres")]
    [InlineData("postgres")]
    [InlineData("PSQL")]
    public async Task SkillSearch_MatchesAliasesIgnoringCase(string search)
    {
        var response = await Anonymous.GetAsync($"/api/skills?search={search}");

        var page = await ReadJsonAsync(response, HttpStatusCode.OK);
        var first = page.GetProperty("items")[0];
        first.GetProperty("canonicalName").GetString().Should().Be("PostgreSQL");
        first.GetProperty("category").GetString().Should().Be("database");
        first.GetProperty("aliases").EnumerateArray().Select(a => a.GetString()).Should().Contain("Postgres");
        response.Headers.CacheControl!.Public.Should().BeTrue();
        response.Headers.CacheControl.MaxAge.Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task SkillSearch_FiltersByCategory_AndPages()
    {
        var page = await ReadJsonAsync(
            await Anonymous.GetAsync("/api/skills?category=database&page=1&pageSize=2"), HttpStatusCode.OK);

        page.GetProperty("items").EnumerateArray()
            .Should().HaveCount(2).And.OnlyContain(s => s.GetProperty("category").GetString() == "database");
        page.GetProperty("pageSize").GetInt32().Should().Be(2);
        page.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(2);
        page.GetProperty("hasNextPage").GetBoolean().Should().BeTrue();
    }

    [Theory]
    [InlineData("/api/skills?category=wizardry", "category")]
    [InlineData("/api/skills?pageSize=101", "pageSize")]
    [InlineData("/api/skills?page=0", "page")]
    public async Task SkillSearch_WithInvalidQuery_Returns400(string url, string field)
    {
        var problem = await ReadJsonAsync(await Anonymous.GetAsync(url), HttpStatusCode.BadRequest);

        ErrorFields(problem).Should().Equal(field);
    }

    [Fact]
    public async Task StartAssessment_Returns22Items_ThenResumesTheSameAttempt()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");

        var started = await ReadJsonAsync(await student.PostAsync("/api/assessments", null), HttpStatusCode.Created);
        var questions = started.GetProperty("questions").EnumerateArray().ToList();
        questions.Should().HaveCount(22);
        questions.Select(q => q.GetProperty("sequence").GetInt32()).Should().BeInAscendingOrder();
        started.GetProperty("status").GetString().Should().Be("in_progress");

        var attemptId = started.GetProperty("attemptId").GetGuid();
        var first = questions[0].GetProperty("id").GetInt32();
        await ReadJsonAsync(
            await student.PutAsJsonAsync($"/api/assessments/{attemptId}/answers", Answers((first, 4))),
            HttpStatusCode.OK);

        var resumed = await ReadJsonAsync(await student.PostAsync("/api/assessments", null), HttpStatusCode.OK);
        resumed.GetProperty("attemptId").GetGuid().Should().Be(attemptId);
        resumed.GetProperty("answers").EnumerateArray()
            .Select(a => (a.GetProperty("questionId").GetInt32(), a.GetProperty("value").GetInt32()))
            .Should().Equal((first, 4));
    }

    [Fact]
    public async Task SaveAnswers_IsIncremental_AndReplacesEarlierAnswers()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var (attemptId, questionIds) = await StartAsync(student);

        await student.PutAsJsonAsync(
            $"/api/assessments/{attemptId}/answers", Answers((questionIds[0], 1), (questionIds[1], 2)));
        var saved = await ReadJsonAsync(
            await student.PutAsJsonAsync(
                $"/api/assessments/{attemptId}/answers", Answers((questionIds[1], 5), (questionIds[2], 3))),
            HttpStatusCode.OK);

        saved.GetProperty("answeredCount").GetInt32().Should().Be(3);
        saved.GetProperty("questionCount").GetInt32().Should().Be(22);
        saved.GetProperty("answers").EnumerateArray()
            .ToDictionary(a => a.GetProperty("questionId").GetInt32(), a => a.GetProperty("value").GetInt32())
            .Should().Equal(new Dictionary<int, int>
            {
                [questionIds[0]] = 1,
                [questionIds[1]] = 5,
                [questionIds[2]] = 3,
            });
    }

    [Fact]
    public async Task SaveAnswers_ToAnotherStudentsAttempt_Returns404()
    {
        using var omar = await SignInStudentAsync("omar@ci.suez.edu.eg");
        using var mona = await SignInStudentAsync("mona@ci.suez.edu.eg");
        var (attemptId, questionIds) = await StartAsync(omar);

        var response = await mona.PutAsJsonAsync(
            $"/api/assessments/{attemptId}/answers", Answers((questionIds[0], 5)));

        var problem = await ReadJsonAsync(response, HttpStatusCode.NotFound);
        problem.GetProperty("code").GetString().Should().Be("NOT_FOUND");
        var answered = await QueryDbAsync(db => db.AssessmentAnswers.Count(a => a.AttemptId == attemptId));
        answered.Should().Be(0);
    }

    [Fact]
    public async Task SaveAnswers_ToUnknownAttempt_Returns404()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var (_, questionIds) = await StartAsync(student);

        var response = await student.PutAsJsonAsync(
            $"/api/assessments/{Guid.NewGuid()}/answers", Answers((questionIds[0], 5)));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SaveAnswers_WithOutOfRangeValueOrUnknownQuestion_Returns400()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var (attemptId, questionIds) = await StartAsync(student);

        var outOfRange = await ReadJsonAsync(
            await student.PutAsJsonAsync($"/api/assessments/{attemptId}/answers", Answers((questionIds[0], 6))),
            HttpStatusCode.BadRequest);
        ErrorFields(outOfRange).Should().Equal("answers[0].value");

        var unknown = await ReadJsonAsync(
            await student.PutAsJsonAsync($"/api/assessments/{attemptId}/answers", Answers((999_999, 3))),
            HttpStatusCode.BadRequest);
        ErrorFields(unknown).Should().Equal("answers[0].questionId");
    }

    [Fact]
    public async Task AssessmentEndpoints_WithoutToken_Return401()
    {
        (await Anonymous.PostAsync("/api/assessments", null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Anonymous.PutAsJsonAsync($"/api/assessments/{Guid.NewGuid()}/answers", Answers((1, 3))))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static async Task<(Guid AttemptId, List<int> QuestionIds)> StartAsync(HttpClient student)
    {
        var started = await ReadJsonAsync(await student.PostAsync("/api/assessments", null), HttpStatusCode.Created);
        return (
            started.GetProperty("attemptId").GetGuid(),
            started.GetProperty("questions").EnumerateArray().Select(q => q.GetProperty("id").GetInt32()).ToList());
    }

    private static object Answers(params (int QuestionId, int Value)[] answers) =>
        new { answers = answers.Select(a => new { questionId = a.QuestionId, value = a.Value }) };
}
