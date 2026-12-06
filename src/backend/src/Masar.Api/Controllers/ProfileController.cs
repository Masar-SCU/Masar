using Masar.Api.Auth;
using Masar.Api.Contracts;
using Masar.Application.Profile;
using Masar.Application.Profile.Commands.DeleteSkillClaim;
using Masar.Application.Profile.Commands.SaveCourseRecords;
using Masar.Application.Profile.Commands.SaveSkillClaims;
using Masar.Application.Profile.Commands.UpdatePreferences;
using Masar.Application.Profile.Commands.UpdateProfile;
using Masar.Application.Profile.Queries.GetCourseRecords;
using Masar.Application.Profile.Queries.GetPreferences;
using Masar.Application.Profile.Queries.GetProfile;
using Masar.Application.Profile.Queries.GetProfileCompleteness;
using Masar.Application.Profile.Queries.GetSkillClaims;
using Masar.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.Api.Controllers;

/// <summary>
/// The caller's own profile (docs/07-api-contract.md §5). There is no
/// student id anywhere in these routes: the profile is always the one that
/// belongs to the access token's user.
/// </summary>
[ApiController]
[Route("api/profile")]
[Authorize(Roles = nameof(UserRole.Student))]
public class ProfileController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<StudentProfileDto>(StatusCodes.Status200OK)]
    public async Task<StudentProfileDto> Get(CancellationToken ct) =>
        await mediator.Send(new GetProfileQuery(User.GetUserId()), ct);

    [HttpPut]
    [ProducesResponseType<StudentProfileDto>(StatusCodes.Status200OK)]
    public async Task<StudentProfileDto> Update(UpdateProfileRequest request, CancellationToken ct) =>
        await mediator.Send(
            new UpdateProfileCommand(
                User.GetUserId(),
                request.AcademicYear,
                request.HoursPerWeek,
                request.Timezone,
                request.CareerGoalText,
                request.Interests),
            ct);

    [HttpGet("completeness")]
    [ProducesResponseType<ProfileCompletenessDto>(StatusCodes.Status200OK)]
    public async Task<ProfileCompletenessDto> GetCompleteness(CancellationToken ct) =>
        await mediator.Send(new GetProfileCompletenessQuery(User.GetUserId()), ct);

    [HttpGet("skills")]
    [ProducesResponseType<IReadOnlyList<SkillClaimDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<SkillClaimDto>> GetSkills(CancellationToken ct) =>
        await mediator.Send(new GetSkillClaimsQuery(User.GetUserId()), ct);

    /// <summary>Replaces every skill claim: skills not listed are removed.</summary>
    [HttpPut("skills")]
    [ProducesResponseType<SaveSkillClaimsResult>(StatusCodes.Status200OK)]
    public async Task<SaveSkillClaimsResult> ReplaceSkills(List<SkillClaimInput> claims, CancellationToken ct) =>
        await mediator.Send(new SaveSkillClaimsCommand(User.GetUserId(), claims, ReplaceAll: true), ct);

    /// <summary>Adds or re-rates the listed skills; others are left alone.</summary>
    [HttpPatch("skills")]
    [ProducesResponseType<SaveSkillClaimsResult>(StatusCodes.Status200OK)]
    public async Task<SaveSkillClaimsResult> UpsertSkills(List<SkillClaimInput> claims, CancellationToken ct) =>
        await mediator.Send(new SaveSkillClaimsCommand(User.GetUserId(), claims, ReplaceAll: false), ct);

    [HttpDelete("skills/{skillId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSkill(int skillId, CancellationToken ct)
    {
        await mediator.Send(new DeleteSkillClaimCommand(User.GetUserId(), skillId), ct);
        return NoContent();
    }

    [HttpGet("courses")]
    [ProducesResponseType<IReadOnlyList<CourseRecordDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CourseRecordDto>> GetCourses(CancellationToken ct) =>
        await mediator.Send(new GetCourseRecordsQuery(User.GetUserId()), ct);

    /// <summary>Replaces the completed-course list: courses not listed are removed.</summary>
    [HttpPut("courses")]
    [ProducesResponseType<IReadOnlyList<CourseRecordDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CourseRecordDto>> ReplaceCourses(List<CourseRecordInput> courses, CancellationToken ct) =>
        await mediator.Send(new SaveCourseRecordsCommand(User.GetUserId(), courses, ReplaceAll: true), ct);

    /// <summary>Adds the listed courses; others are left alone.</summary>
    [HttpPatch("courses")]
    [ProducesResponseType<IReadOnlyList<CourseRecordDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CourseRecordDto>> AddCourses(List<CourseRecordInput> courses, CancellationToken ct) =>
        await mediator.Send(new SaveCourseRecordsCommand(User.GetUserId(), courses, ReplaceAll: false), ct);

    [HttpGet("consent")]
    [ProducesResponseType<ConsentPreferencesDto>(StatusCodes.Status200OK)]
    public async Task<ConsentPreferencesDto> GetConsent(CancellationToken ct) =>
        await mediator.Send(new GetConsentQuery(User.GetUserId()), ct);

    [HttpPut("consent")]
    [ProducesResponseType<ConsentPreferencesDto>(StatusCodes.Status200OK)]
    public async Task<ConsentPreferencesDto> UpdateConsent(UpdateConsentRequest request, CancellationToken ct) =>
        await mediator.Send(
            new UpdateConsentCommand(User.GetUserId(), request.AdvisorVisibility, request.ResearchUse), ct);

    [HttpGet("notifications")]
    [ProducesResponseType<NotificationPreferencesDto>(StatusCodes.Status200OK)]
    public async Task<NotificationPreferencesDto> GetNotifications(CancellationToken ct) =>
        await mediator.Send(new GetNotificationPreferencesQuery(User.GetUserId()), ct);

    [HttpPut("notifications")]
    [ProducesResponseType<NotificationPreferencesDto>(StatusCodes.Status200OK)]
    public async Task<NotificationPreferencesDto> UpdateNotifications(
        UpdateNotificationPreferencesRequest request,
        CancellationToken ct) =>
        await mediator.Send(
            new UpdateNotificationPreferencesCommand(
                User.GetUserId(), request.EmailStreakReminders, request.EmailWeeklyDigest),
            ct);
}
