using FluentValidation;
using Masar.Application.Common.Interfaces;
using Masar.Application.Common.Models;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using MediatR;

namespace Masar.Application.Skills.Queries.SearchSkills;

/// <summary>
/// Catalogue search (docs/07-api-contract.md §6). <c>search</c> matches the
/// canonical name or any alias, ignoring case, so "Postgres" finds
/// PostgreSQL (§5.1).
/// </summary>
public record SearchSkillsQuery(
    string? Search,
    string? Category,
    int Page = 1,
    int PageSize = PagedResult<SkillSummaryDto>.DefaultPageSize) : IRequest<PagedResult<SkillSummaryDto>>;

/// <summary>A catalogue skill. <c>category</c> is a snake_case name such as "language" or "database".</summary>
public sealed record SkillSummaryDto(
    int Id,
    string Slug,
    string CanonicalName,
    string Category,
    string? Description,
    int? TypicalLearningHours,
    IReadOnlyList<string> Aliases);

public class SearchSkillsQueryValidator : AbstractValidator<SearchSkillsQuery>
{
    public SearchSkillsQueryValidator()
    {
        RuleFor(x => x.Search).MaximumLength(Skill.NameMaxLength);
        RuleFor(x => x.Category)
            .Must(category => WireEnum.TryParse<SkillCategory>(category, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.Category))
            .WithMessage($"Must be one of: {string.Join(", ", WireEnum.Names<SkillCategory>())}.");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, PagedResult<SkillSummaryDto>.MaxPageSize);
    }
}

public class SearchSkillsQueryHandler(ICatalogueReader catalogue)
    : IRequestHandler<SearchSkillsQuery, PagedResult<SkillSummaryDto>>
{
    public Task<PagedResult<SkillSummaryDto>> Handle(SearchSkillsQuery request, CancellationToken ct)
    {
        SkillCategory? category = WireEnum.TryParse<SkillCategory>(request.Category, out var parsed) ? parsed : null;
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        return catalogue.SearchSkillsAsync(search, category, request.Page, request.PageSize, ct);
    }
}
