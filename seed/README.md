# Seed snapshots

Frozen `v1` catalogue data. These files are the source of truth for the
catalogue tables ([ADR-0005](../docs/adr/0005-zero-budget-hosting.md)): the
database can always be rebuilt from them.

| File | Loads | Notes |
|---|---|---|
| `skills.v1.json` | `skills`, `skill_aliases`, `skill_prerequisites`, `skill_relations` | Canonical skills keyed by `slug`, with aliases, prerequisite edges and relations |
| `courses.v1.json` | `courses` | FCI Computer Science study plan keyed by `code`: official Arabic title (`titleAr`) with an English translation (`title`) |
| `assessment-questions.v1.json` | `assessment_questions` | The 22 Likert items, shown in file order |

## Loading

Apply migrations first, then run the seed command from anywhere inside the repository:

```bash
dotnet run --project src/backend/src/Masar.Api -- seed
# or point at another snapshot folder
dotnet run --project src/backend/src/Masar.Api -- seed --dir path/to/seed
```

It uses the same connection settings as the API (`DATABASE_URL` or
`ConnectionStrings:MasarDb`). Re-running is safe: rows are matched on `slug` or
`code` and updated in place, all in one transaction. Skills and questions
removed from a file are deactivated, not deleted, because student data refers
to them. Aliases that the extraction pipeline adds at runtime are left alone.

## Rules the loader enforces

The whole snapshot is checked before anything is written. It is rejected if:

- a slug is not lowercase kebab-case, or a slug, skill name, alias or course
  code repeats (names and aliases are compared on `lower(trim(...))`);
- an alias equals any skill's canonical name, or its `source` is not `manual`,
  `onet` or `esco`;
- a prerequisite or relation points at an unknown skill or at itself;
- the prerequisite graph has a cycle (checked by topological sort; the cycle is
  printed);
- the questionnaire is not exactly 8 `interest`, 4 `work_style`,
  7 `problem_type` and 3 `career_intent` items.

`SeedSnapshotTests` runs the same checks in CI, so a bad edit fails the build.

## Format

Enum values are written exactly as the database stores them:

- `category`: `language`, `framework`, `database`, `tooling`, `cloud`, `practice`, `theory`, `soft`
- prerequisite `strength`: `hard` (locks the skill) or `soft` (ordering only); `minLevel` defaults to 2
- relation `kind`: `implies`, `part_of`, `alternative_to`

## Sources and licences

Skills and aliases are curated against the O\*NET 29.0 Technology Skills
(CC BY 4.0) and ESCO v1.2 skill labels (European Commission). Aliases tagged
`onet` or `esco` record a label as it appears in that taxonomy; everything else
is `manual`. See [§9 of the data model](../docs/04-data-model.md#9-seed-data-sources-and-licences)
for attribution duties.
