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

`docker compose up` loads this folder automatically: it is mounted read-only at `/seed` and the API seeds it after
migrations (`Database__SeedOnStartup=true`, `Database__SeedDirectory=/seed`). The setting is honoured only in
Development and Staging; deployments run the command below as a separate step.

Outside Docker, apply migrations first, then run the seed command from anywhere inside the repository:

```bash
dotnet run --project src/backend/src/Masar.Api -- seed
# or point at another snapshot folder
dotnet run --project src/backend/src/Masar.Api -- seed --dir path/to/seed
```

It uses the same connection settings as the API (`DATABASE_URL` or
`ConnectionStrings:MasarDb`) and nothing else: no JWT or CORS settings are needed. Re-running is safe: rows are matched on `slug` or
`code` and updated in place, all in one transaction. Skills and questions
removed from a file are deactivated, not deleted, because student data refers
to them. Aliases that the extraction pipeline adds at runtime are left alone.

## Rules the loader enforces

The whole snapshot is checked before anything is written. It is rejected if:

- a slug is not lowercase kebab-case, or a slug, skill name, alias or course
  code repeats (names and aliases are compared on `lower(trim(...))`);
- two course codes differ only in punctuation (`CSD445` and `CSD-445`);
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

Skills are mapped to two taxonomies, recorded per skill and stored on `skills`:

- `onet`: an [O\*NET 29.0](https://www.onetcenter.org/database.html) Technology
  Skills example name (`PostgreSQL`, `Oracle Java`), or a Content Model element
  ID for skills O\*NET models that way (`2.B.3.e` Programming,
  `2.B.2.i` Complex Problem Solving). Licence: CC BY 4.0.
- `esco`: the URI of the closest [ESCO v1.2.0](https://esco.ec.europa.eu/) skill
  concept. Only exact or near-exact concepts are recorded; a broader concept
  (Docker to "manage ICT virtualisation environments") is left unmapped.

Each concept maps to at most one skill, which the loader enforces. Source
labels that differ from the canonical name and read as nouns are kept as
aliases tagged `onet` or `esco`; all other aliases are `manual`.

About three quarters of the skills are mapped. The rest are either newer tools
neither taxonomy lists yet (NestJS, FastAPI, GitHub Actions, MLOps) or CS
concepts ESCO does not model (Data Structures, Computer Networks); they are
curated by hand. See [§9 of the data model](../docs/04-data-model.md#9-seed-data-sources-and-licences)
for attribution duties.
