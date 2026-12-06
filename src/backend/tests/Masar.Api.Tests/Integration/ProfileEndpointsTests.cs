using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class ProfileEndpointsTests : StudentApiTestBase
{
    [Theory]
    [InlineData("/api/profile")]
    [InlineData("/api/profile/completeness")]
    [InlineData("/api/profile/skills")]
    [InlineData("/api/profile/courses")]
    [InlineData("/api/profile/consent")]
    [InlineData("/api/profile/notifications")]
    public async Task ProfileEndpoints_WithoutToken_Return401(string path)
    {
        var response = await Anonymous.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProfile_AfterRegistration_HasTheSignUpYearAndSpecDefaults()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");

        var profile = await ReadJsonAsync(await student.GetAsync("/api/profile"), HttpStatusCode.OK);

        profile.GetProperty("academicYear").GetInt32().Should().Be(3, "the student registered as a third-year");
        profile.GetProperty("hoursPerWeek").GetInt32().Should().Be(5);
        profile.GetProperty("dailyGoalMinutes").GetInt32().Should().Be(43);
        profile.GetProperty("timezone").GetString().Should().Be("Africa/Cairo");
        profile.GetProperty("onboardingStep").GetInt32().Should().Be(1);
        profile.GetProperty("interests").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task PutProfile_SavesFieldsAndInterests_AndDerivesDailyGoal()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");

        var response = await student.PutAsJsonAsync("/api/profile", new
        {
            academicYear = 3,
            hoursPerWeek = 10,
            timezone = "Africa/Cairo",
            careerGoalText = "  Backend developer  ",
            interests = new[] { "Backend", "data", "cloud" },
        });

        var profile = await ReadJsonAsync(response, HttpStatusCode.OK);
        profile.GetProperty("academicYear").GetInt32().Should().Be(3);
        profile.GetProperty("dailyGoalMinutes").GetInt32().Should().Be(86);
        profile.GetProperty("careerGoalText").GetString().Should().Be("Backend developer");
        profile.GetProperty("interests").EnumerateArray().Select(i => i.GetString())
            .Should().Equal("backend", "cloud", "data");

        // Persisted, and a second PUT replaces the interest selection.
        await student.PutAsJsonAsync("/api/profile", new
        {
            academicYear = 3,
            hoursPerWeek = 10,
            timezone = "Africa/Cairo",
            interests = new[] { "ai" },
        });
        var reread = await ReadJsonAsync(await student.GetAsync("/api/profile"), HttpStatusCode.OK);
        reread.GetProperty("interests").EnumerateArray().Select(i => i.GetString()).Should().Equal("ai");
        reread.GetProperty("careerGoalText").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task PutProfile_WithInvalidValues_Returns400WithFieldDetails()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");

        var response = await student.PutAsJsonAsync("/api/profile", new
        {
            academicYear = 6,
            hoursPerWeek = 21,
            timezone = "Mars/Olympus_Mons",
            interests = new[] { "web", "knitting", "web" },
        });

        var problem = await ReadJsonAsync(response, HttpStatusCode.BadRequest);
        problem.GetProperty("code").GetString().Should().Be("VALIDATION_FAILED");
        ErrorFields(problem).Should().Contain(
            ["academicYear", "hoursPerWeek", "timezone", "interests[1]", "interests"]);
    }

    [Fact]
    public async Task Completeness_FollowsTheWeightedFormula()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");

        var fresh = await ReadJsonAsync(await student.GetAsync("/api/profile/completeness"), HttpStatusCode.OK);
        fresh.GetProperty("percentage").GetInt32().Should().Be(30, "the sign-up year and the default weekly goal are set");
        fresh.GetProperty("missing").EnumerateArray().Select(m => m.GetString()).Should().Equal(
            "skills", "interests", "courses", "verifiedSkills");

        await student.PutAsJsonAsync("/api/profile", new
        {
            academicYear = 2,
            hoursPerWeek = 5,
            timezone = "Africa/Cairo",
            interests = new[] { "web", "mobile", "backend", "data", "ai" },
        });
        var skillIds = await QueryDbAsync(db => db.Skills.OrderBy(s => s.Id).Select(s => s.Id).Take(3).ToList());
        await student.PutAsJsonAsync("/api/profile/skills", skillIds.Select(id => new { skillId = id, selfLevel = 2 }));
        var courseIds = await QueryDbAsync(db => db.Courses.OrderBy(c => c.Id).Select(c => c.Id).Take(4).ToList());
        await student.PutAsJsonAsync("/api/profile/courses", courseIds.Select(id => new { courseId = id }));

        // 0.20·3/15 + 0.15 + 0.15 + 0.15 + 0.20·4/8 + 0 = 0.04 + 0.45 + 0.10 = 59 %
        var filled = await ReadJsonAsync(await student.GetAsync("/api/profile/completeness"), HttpStatusCode.OK);
        filled.GetProperty("percentage").GetInt32().Should().Be(59);
        filled.GetProperty("missing").EnumerateArray().Select(m => m.GetString()).Should().Equal(
            "skills", "courses", "verifiedSkills");
    }

    [Fact]
    public async Task SkillClaims_PutReplaces_PatchUpserts_DeleteRemoves()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var ids = await QueryDbAsync(db => db.Skills.OrderBy(s => s.Id).Select(s => s.Id).Take(3).ToList());

        var put = await ReadJsonAsync(await student.PutAsJsonAsync("/api/profile/skills", new[]
        {
            new { skillId = ids[0], selfLevel = 2, evidenceUrl = (string?)null },
            new { skillId = ids[1], selfLevel = 4, evidenceUrl = (string?)"https://github.com/omar/api" },
        }), HttpStatusCode.OK);
        put.GetProperty("updated").GetInt32().Should().Be(2);
        put.GetProperty("skills").EnumerateArray().Should().OnlyContain(s => s.GetProperty("source").GetString() == "self");

        var patch = await ReadJsonAsync(await student.PatchAsJsonAsync("/api/profile/skills", new[]
        {
            new { skillId = ids[1], selfLevel = 5 },
            new { skillId = ids[2], selfLevel = 1 },
        }), HttpStatusCode.OK);
        patch.GetProperty("updated").GetInt32().Should().Be(2);
        var levels = patch.GetProperty("skills").EnumerateArray()
            .ToDictionary(s => s.GetProperty("skillId").GetInt32(), s => s.GetProperty("selfLevel").GetInt32());
        levels.Should().Equal(new Dictionary<int, int> { [ids[0]] = 2, [ids[1]] = 5, [ids[2]] = 1 });

        var replace = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/skills", new[] { new { skillId = ids[2], selfLevel = 1 } }),
            HttpStatusCode.OK);
        replace.GetProperty("updated").GetInt32().Should().Be(2, "two claims were removed and none changed");
        replace.GetProperty("skills").GetArrayLength().Should().Be(1);

        (await student.DeleteAsync($"/api/profile/skills/{ids[2]}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await student.DeleteAsync($"/api/profile/skills/{ids[2]}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadJsonAsync(await student.GetAsync("/api/profile/skills"), HttpStatusCode.OK))
            .GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task SkillClaims_WithUnknownSkillOrBadLevel_Returns400()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var known = await QueryDbAsync(db => db.Skills.Select(s => s.Id).First());

        var unknown = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/skills", new[] { new { skillId = 999_999, selfLevel = 2 } }),
            HttpStatusCode.BadRequest);
        ErrorFields(unknown).Should().Equal("claims[0].skillId");

        var invalid = await ReadJsonAsync(
            await student.PatchAsJsonAsync("/api/profile/skills", new[]
            {
                new { skillId = known, selfLevel = 6, evidenceUrl = "javascript:alert(1)" },
            }),
            HttpStatusCode.BadRequest);
        ErrorFields(invalid).Should().BeEquivalentTo("claims[0].selfLevel", "claims[0].evidenceUrl");
    }

    [Fact]
    public async Task SkillClaims_AreInvisibleToOtherStudents()
    {
        using var omar = await SignInStudentAsync("omar@ci.suez.edu.eg");
        using var mona = await SignInStudentAsync("mona@ci.suez.edu.eg");
        var id = await QueryDbAsync(db => db.Skills.Select(s => s.Id).First());
        await omar.PutAsJsonAsync("/api/profile/skills", new[] { new { skillId = id, selfLevel = 3 } });

        (await ReadJsonAsync(await mona.GetAsync("/api/profile/skills"), HttpStatusCode.OK))
            .GetArrayLength().Should().Be(0);
        (await mona.DeleteAsync($"/api/profile/skills/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadJsonAsync(await omar.GetAsync("/api/profile/skills"), HttpStatusCode.OK))
            .GetArrayLength().Should().Be(1);
    }

    [Fact]
    public async Task Courses_PutReplaces_PatchAdds()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");
        var ids = await QueryDbAsync(db => db.Courses.OrderBy(c => c.Id).Select(c => c.Id).Take(3).ToList());

        var put = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/courses", new[] { new { courseId = ids[0] }, new { courseId = ids[1] } }),
            HttpStatusCode.OK);
        put.GetArrayLength().Should().Be(2);
        put[0].GetProperty("code").GetString().Should().NotBeNullOrEmpty();

        var patch = await ReadJsonAsync(
            await student.PatchAsJsonAsync("/api/profile/courses", new[] { new { courseId = ids[1] }, new { courseId = ids[2] } }),
            HttpStatusCode.OK);
        patch.GetArrayLength().Should().Be(3);

        var replace = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/courses", new[] { new { courseId = ids[2] } }),
            HttpStatusCode.OK);
        replace.EnumerateArray().Select(c => c.GetProperty("courseId").GetInt32()).Should().Equal(ids[2]);

        var unknown = await ReadJsonAsync(
            await student.PatchAsJsonAsync("/api/profile/courses", new[] { new { courseId = 999_999 } }),
            HttpStatusCode.BadRequest);
        ErrorFields(unknown).Should().Equal("courses[0].courseId");
    }

    [Fact]
    public async Task ConsentAndNotifications_DefaultOff_AndRequireBothFlags()
    {
        using var student = await SignInStudentAsync("omar@ci.suez.edu.eg");

        var consent = await ReadJsonAsync(await student.GetAsync("/api/profile/consent"), HttpStatusCode.OK);
        consent.GetProperty("advisorVisibility").GetBoolean().Should().BeFalse();
        consent.GetProperty("researchUse").GetBoolean().Should().BeFalse();
        var notifications = await ReadJsonAsync(await student.GetAsync("/api/profile/notifications"), HttpStatusCode.OK);
        notifications.GetProperty("emailStreakReminders").GetBoolean().Should().BeFalse();
        notifications.GetProperty("emailWeeklyDigest").GetBoolean().Should().BeFalse();

        var updated = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/consent", new { advisorVisibility = true, researchUse = false }),
            HttpStatusCode.OK);
        updated.GetProperty("advisorVisibility").GetBoolean().Should().BeTrue();
        var digest = await ReadJsonAsync(
            await student.PutAsJsonAsync(
                "/api/profile/notifications", new { emailStreakReminders = false, emailWeeklyDigest = true }),
            HttpStatusCode.OK);
        digest.GetProperty("emailWeeklyDigest").GetBoolean().Should().BeTrue();

        var partial = await ReadJsonAsync(
            await student.PutAsJsonAsync("/api/profile/consent", new { advisorVisibility = true }),
            HttpStatusCode.BadRequest);
        ErrorFields(partial).Should().Equal("researchUse");
    }
}
