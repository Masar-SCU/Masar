import type { PagedResult, SkillDto } from "../types/api";

export async function fetchAllSkillSearchResults(
  search: string,
  fetchPage: (page: number) => Promise<PagedResult<SkillDto>>,
  isCurrent: () => boolean = () => true,
): Promise<SkillDto[]> {
  const normalizedSearch = search.trim();
  if (!normalizedSearch) return [];

  const results = new Map<number, SkillDto>();
  let page = 1;

  while (isCurrent()) {
    const result = await fetchPage(page);
    if (!isCurrent()) return [];

    for (const skill of result.items) {
      results.set(skill.id, skill);
    }

    if (!result.hasNextPage) break;
    page += 1;
  }

  return Array.from(results.values());
}
