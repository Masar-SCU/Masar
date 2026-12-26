import assert from "node:assert";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { cn } from "../src/lib/utils.ts";
import { calculateWeeklyProgress } from "../src/lib/profile.ts";
import { fetchAllSkillSearchResults } from "../src/lib/skillSearch.ts";
import type { PagedResult, SkillDto } from "../src/types/api.ts";

console.log("--- Verifying cn() tailwind-merge configuration ---");

const customFontSizes = [
  "h1",
  "h2",
  "h3",
  "h4",
  "b1",
  "b2",
  "b3",
  "body",
  "small",
  "label",
  "button",
  "caption",
];

assert.strictEqual(cn("text-white", "text-button"), "text-white text-button");
assert.strictEqual(cn("text-button", "text-white"), "text-button text-white");
assert.strictEqual(
  cn("text-h3", "text-neutral-text"),
  "text-h3 text-neutral-text",
);

for (const token of customFontSizes) {
  const sizeClass = `text-${token}`;
  assert.strictEqual(
    cn("text-brand-700", sizeClass),
    `text-brand-700 ${sizeClass}`,
    `${sizeClass} must not drop text-brand-700`,
  );
  assert.strictEqual(
    cn(sizeClass, "text-neutral-text"),
    `${sizeClass} text-neutral-text`,
    `text-neutral-text must not drop ${sizeClass}`,
  );
}

assert.strictEqual(cn("text-small", "text-button"), "text-button");
assert.strictEqual(cn("text-white", "text-brand-700"), "text-brand-700");

console.log("✓ All custom fontSize and text color merge checks passed.");

assert.strictEqual(calculateWeeklyProgress(-10, 5), 0);
assert.strictEqual(calculateWeeklyProgress(150, 0), 0);
assert.strictEqual(calculateWeeklyProgress(150, -5), 0);
assert.strictEqual(calculateWeeklyProgress(Number.NaN, 5), 0);
assert.strictEqual(calculateWeeklyProgress(150, Number.POSITIVE_INFINITY), 0);
assert.strictEqual(calculateWeeklyProgress(Number.POSITIVE_INFINITY, 5), 0);
assert.strictEqual(calculateWeeklyProgress(999999, 1), 100);
assert.strictEqual(calculateWeeklyProgress(150, 5), 50);

const profileSource = readFileSync(
  resolve(process.cwd(), "src/components/profile/ProfilePage.tsx"),
  "utf8",
);
const profileSectionSource = readFileSync(
  resolve(process.cwd(), "src/components/profile/ProfileSection.tsx"),
  "utf8",
);
const appLayoutSource = readFileSync(
  resolve(process.cwd(), "src/components/layout/AppLayout.tsx"),
  "utf8",
);

assert.ok(profileSource.includes("text-neutral-text"));
assert.ok(profileSource.includes("dark:text-brand-300"));
assert.ok(profileSource.includes("dark:text-warning-300"));
assert.ok(profileSource.includes("dark:bg-brand-950"));
assert.ok(profileSource.includes("dark:bg-neutral-800"));
assert.ok(
  profileSource.includes("document.documentElement.setAttribute('dir'"),
);
assert.ok(
  profileSource.includes("document.documentElement.setAttribute('lang'"),
);
assert.ok(profileSource.includes("/api/skills?search="));
assert.ok(profileSource.includes("trimmedUrl !== savedUrl"));
assert.ok(
  profileSource.includes("api.post<AssessmentAttempt>('/api/assessments')"),
);
assert.ok(!profileSource.includes("12 / 22 answered"));
assert.ok(profileSource.includes("function ReviewsCard"));
assert.ok(!profileSource.includes("onClick={onReview}"));
assert.ok(!profileSource.includes("bg-white"));
assert.ok(profileSectionSource.includes("text-neutral-text"));
assert.ok(profileSectionSource.includes("border-neutral-border"));
assert.ok(!profileSectionSource.includes("hover:border-neutral-200"));
assert.ok(appLayoutSource.includes("bg-neutral-surface"));
assert.ok(appLayoutSource.includes("border-neutral-border"));
assert.ok(!appLayoutSource.includes("bg-white"));

const firstPageSkills: SkillDto[] = Array.from({ length: 100 }, (_, index) => ({
  id: index + 1,
  slug: `skill-${index + 1}`,
  canonicalName: `Matching Skill ${index + 1}`,
  category: "practice",
  description: null,
  typicalLearningHours: null,
  aliases: [],
}));
const laterPageSkill: SkillDto = {
  id: 127,
  slug: "late-catalogue-match",
  canonicalName: "Late Catalogue Match",
  category: "tooling",
  description: null,
  typicalLearningHours: null,
  aliases: ["LateResult"],
};
const pagedByPage = new Map<number, PagedResult<SkillDto>>([
  [
    1,
    {
      items: firstPageSkills,
      page: 1,
      pageSize: 100,
      totalCount: 101,
      hasNextPage: true,
    },
  ],
  [
    2,
    {
      items: [laterPageSkill],
      page: 2,
      pageSize: 100,
      totalCount: 101,
      hasNextPage: false,
    },
  ],
]);

const paginatedResults = await fetchAllSkillSearchResults(
  "matching",
  async (page) => pagedByPage.get(page)!,
);
assert.strictEqual(paginatedResults.length, 101);
assert.strictEqual(paginatedResults[100].id, 127);
assert.strictEqual(paginatedResults[100].canonicalName, "Late Catalogue Match");

let stale = true;
const staleResults = await fetchAllSkillSearchResults(
  "old query",
  async (page) =>
    page === 1
      ? {
          items: firstPageSkills,
          page: 1,
          pageSize: 100,
          totalCount: 101,
          hasNextPage: true,
        }
      : {
          items: [laterPageSkill],
          page: 2,
          pageSize: 100,
          totalCount: 101,
          hasNextPage: false,
        },
  () => stale,
);
assert.strictEqual(staleResults.length, 101);
stale = false;
const invalidatedResults = await fetchAllSkillSearchResults(
  "new query",
  async () => {
    stale = false;
    return {
      items: [laterPageSkill],
      page: 1,
      pageSize: 100,
      totalCount: 1,
      hasNextPage: false,
    };
  },
  () => stale,
);
assert.deepStrictEqual(invalidatedResults, []);

console.log(
  "✓ Profile dark-mode, RTL, catalogue search, evidence blur, and progress guards verified.",
);
