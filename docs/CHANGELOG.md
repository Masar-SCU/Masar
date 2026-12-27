# Masar Documentation Revision Changelog

**Revision Date:** 2026-12-20 · **Baseline Specification Version:** 2.1.0 · **Lead Architect:** Abdelrahman Megahed

This document provides a comprehensive audit trail of all defect corrections (Part A: F-01 to F-41), architectural improvements (Part B: B.1 to B.14), the major pedagogical overhaul to an Atomic Roadmap (Part C), the alignment fixes addressing PR #41 peer reviews, the API Contract v2.1.0 reconciliation, and the zero-cost Azure + Neon deployment migration.

> **Scope:** See [`AGENTS.md`](../AGENTS.md#pull-request-scope--reviewability) for when to update `docs/CHANGELOG.md`.

---

## Readiness Probe Field Values (2026-12-27)

Corrects false `"ok"` signals from `GET /api/ready` (`#149`):

1. **`"unchecked"` value (`docs/07` §3):** `aiService` and `contentHost` return `"unchecked"` when no readiness check is registered for them. `status` and the HTTP code are unchanged.
2. **Secret rotation check (`docs/16`):** The post-deploy step now expects `status` `ready` and `database` `ok` instead of every dependency as `ok`.

---

## Mastery Derivation Spec Fixes (2026-12-26)

Resolves precision, edge-case, and cross-document inconsistencies affecting `MasteryCalculator` and the schema (for `#68`):

1. **`m_b` formula (`docs/05`, `docs/04`, `ADR-0004`):** Restricted both numerator and denominator to `published` atoms, required `verified = true` for `'assumed'` atoms, documented `mastered_by_band int[5]` indexing (`1..5` Postgres / `0..4` C#), and clarified `[60%, 75%)` leaves unverified atoms `verified = false`.
2. **Threshold precision & rounding (`docs/02`, `docs/04`, `docs/05`, `docs/07`, `ADR-0004`, `ADR-0007`):** Defined `tau = 0.80m` as exact `decimal` with no pre-rounding of `m_b` (integer check `mastered * 5 >= total * 4` when `total > 0`), set `m_b = 0` for empty bands, specified round half up (`MidpointRounding.AwayFromZero`) on persistence/serialization only, marked `numeric(3,2)` accuracy ratios as `[0.00, 1.00]`, and aligned `importance` in `ADR-0004` to `numeric(3,2)` decimal.
3. **`L(s) = 5` clamp & worked example (`ADR-0004`, `docs/05`):** Added the `5.00` clamp for `L(s) = 5` in `ADR-0004`, marked the SQL Band 4 count of 10 illustrative (min `>= 3`), and clarified Omar's baseline assumes `c(s) = L(s)`.
4. **`'learned'` / `'shaky'` & `v_effective_level` (`docs/02`, `docs/05`, `docs/11`, `docs/13`, `ADR-0009`, `src/backend/AGENTS.md`, `docs/04`):** Added "and all items resolved" to match `ADR-0010`, removed "or verified placement" from `'learned'` and "or missed spaced review" from `'shaky'` in `src/backend/AGENTS.md`, tightened `docs/13` checkpoint wording to unit unverified assumed atoms, and fixed `sp.profile_id`/`sp.skill_id` aliases to `p.id`/`s.id` in `v_effective_level`.
5. **PR `#136` review clarifications (`docs/02`, `docs/04`, `docs/05`, `ADR-0004`, `ADR-0007`):** Reworded "every completed atom" to every `learned` atom in band `L(s) + 1`, clarified `hard` skill prerequisites (`effective_level`) win over provisional path bypass, documented `[60%, 75%)` retake/study options and `US-02 AC5` unverified claims, noted dynamic denominator effects when new atoms publish, and deduplicated the `m_b` formula in `ADR-0004` to link to `docs/05` §5.9.

---

## UX Review Spec Conflicts Resolved (2026-12-22)

Resolves the 3 doc contradictions flagged during `#108` sign-off:

1. **Weekly goal presets (`docs/13-learning-experience.md`):** Aligned onboarding Step 5 presets to `2, 3, 5, 10` hrs/week (matching `ADR-0009`, `docs/02`, `docs/05`, and `docs/07`).
2. **`learned` / `shaky` threshold (`docs/11-glossary.md`):** Updated from `60%` to `80%` (matching `ADR-0010`, `docs/02`, and `docs/05`).
3. **Exam-week pause limit (`docs/07-api-contract.md`):** Aligned `POST /api/game/exam-pause` from `≤ 3 weeks` to `≤ 14` consecutive calendar days (matching `docs/02`, `docs/05`, and `docs/13`).
4. **Mascot dark-mode halo (`docs/13-learning-experience.md` §7):** Aligned to the solid `#E2E8F0` plate (`dark:bg-neutral-200`, `14.48:1`) shipped in PR `#115` (`6a000973`).

---

## Learning Experience & WCAG 2.1.4 Spec Alignment (2026-12-20)

Aligns `docs/02-requirements.md`, `docs/13-learning-experience.md`, and `src/frontend/AGENTS.md` with the redesigned Figma baseline (`bZR0ottiWZt555CPIq8by3`) and `#76` UI implementation:

1. **WCAG 2.1.4 (`NFR-05`, `docs/13` §4/§7):** Removed contradictory references to direct `1`–`4` / `1`–`9` number-key shortcuts and `[ 1 ]`–`[ 4 ]` wireframe badges across exercise tiles.
2. **Light/Dark & Teal Contrast (`docs/13` §2/§7/§10, `src/frontend/AGENTS.md`):** Documented `brand-600` (`#0D9488`, `3.74:1` UI/icons only) vs `brand-700` (`#0F766E`, `5.47:1` white-text buttons) vs `brand-800` (`#115E59`, 3D lip), Dark mode (`darkMode: 'class'`, `masar-theme`), dark-mode mascot halo plate, and `Cairo` cloud fallback behind `Thmanyah Sans`.
3. **Path & Shell Simplification (`docs/13` §2/§3/§10):** Simplified `UnitBanner` to a single `Guidebook` button, moved `Sign Out` inside `/profile`, documented `aria-disabled="true"` on locked `PathNode`s, and added `TactileTile`, `MilestoneNode`, `ThemeToggle`, and `Mascot`.

---

## Open Decisions Resolved: OD-3 & OD-4 (2026-12-20)

Updates `docs/15-open-decisions.md` and `docs/13-learning-experience.md` §10 after the W14 (`2026-12-13`) deadline and the `2026-12-20` Figma redesign restart:

1. **OD-3 (Original Masar Mascot & Design System):** Marked **Decided (`#60`)** and refreshed for the unified Figma file [`Masar — Design System & App`](https://www.figma.com/design/bZR0ottiWZt555CPIq8by3) (folder `706016666`), adding Light and Dark variable modes and 5 palette-snapped mascot SVGs (`normal.svg`, `celebration.svg`, `empty-state.svg`, `encouragement.svg`, `cold-start-loading.svg`). Prior PR `#78` was closed; Frontend work continues under [`#76`](https://github.com/Masar-SCU/Masar/issues/76).
2. **OD-4 (Notification Delivery Channels):** Marked **Adopted Default (Email Only)** past the W14 deadline per the auto-adoption rule in `docs/15-open-decisions.md`, backed by Brevo ([OD-9](15-open-decisions.md#od-9)).

---

## Slice 1 Profile, Catalogue & Assessment API Reconciliation (2026-12-15)

Reconciles `docs/07-api-contract.md` (§5–§7 and §13) with the live Slice 1 backend endpoints delivered in [#67](https://github.com/Masar-SCU/Masar/issues/67) ([PR #82](https://github.com/Masar-SCU/Masar/pull/82)) and [#81](https://github.com/Masar-SCU/Masar/issues/81) ([PR #87](https://github.com/Masar-SCU/Masar/pull/87)), tracked under [#84](https://github.com/Masar-SCU/Masar/issues/84):

1. **§5 Profile, Skills, Courses & Preferences:** Concretized the exact implemented JSON shapes (`StudentProfile`, `ProfileCompleteness`, `SkillClaim`, `SkillClaimInput`, `SaveSkillClaimsResult`, `CourseRecord`, `CourseRecordInput`, `ConsentPreferences`, `NotificationPreferences`), the 8 canonical `interests` codes (`web`, `mobile`, `backend`, `data`, `ai`, `security`, `cloud`, `design`), validation limits (`200` skills, `100` courses, `500`-char `careerGoalText`), `source` preservation on skill re-rating, and pending follow-up status for `/api/profile/courses/derive-skills` and `/api/profile/onboarding*`.
2. **§6 Catalogue:** Specified `PagedResult<SkillSummary>` (`pageSize` `1..100`, `hasNextPage`) and the 8 `SkillCategory` wire values on `GET /api/skills`, `CourseSummary[]` on `GET /api/courses` (ordered by `academicYear`, `term`, then `code` ignoring punctuation), and strong `ETag` / `304 Not Modified` caching alongside `Cache-Control: public, max-age=3600` on both endpoints.
3. **§7 Assessment:** Documented `POST /api/assessments` `201` (new) vs `200` (resume active `in_progress`) and `503 DEPENDENCY_UNAVAILABLE` behavior alongside `SaveAssessmentAnswersResult`, `1..50` answer batch limits, and `404`/`409` guards.
4. **Client Alignment (`2.1.0`):** Kept contract version `2.1.0` ahead of the W9 freeze and noted the Slice 0 placeholder drift in `src/frontend/src/types/api.ts` for Slice 1 frontend integration ([#63](https://github.com/Masar-SCU/Masar/issues/63)) ahead of CI OpenAPI-to-TypeScript generation.

---

## Local catalogue auto-seed (2026-12-08)

- `docker compose up` now loads the `seed/` catalogue snapshot after migrations ([#83](https://github.com/Masar-SCU/Masar/issues/83)). The folder is mounted read-only at `/seed`, and the opt-in `Database:SeedOnStartup` setting runs the idempotent seeder in Development and Staging only. Production still seeds from the deploy workflow ([architecture §9](03-architecture.md#9-environments-and-configuration), [`seed/README.md`](../seed/README.md#loading)).

---

## Content Factory and demo operations (2026-12-06)

- The Content Factory validates authoring limits and exercise answers, builds approved SQL lessons, and publishes a revalidated version index alongside immutable bundles. The [API contract](07-api-contract.md) specifies token IDs and 1-based defect lines.
- The API deploy step checks Brevo configuration. Backup verification, temporary Neon restores, and the pre-demo warm-up are covered in the [operations runbook](16-operations-runbook.md).

---

## Slice 1 Schema & Catalogue Seed (2026-12-03)

Implements the Slice 1 database layer ([#66](https://github.com/Masar-SCU/Masar/issues/66)) and syncs `docs/04-data-model.md` with it:

1. **§4.1 `SKILL`:** Added `esco_uri` and `onet_reference`, recording each skill's ESCO v1.2.0 concept and O\*NET 29.0 reference; documented `lower(trim(...))` uniqueness on aliases and canonical names (`F-13`) and lowercase `snake_case` storage for enumerated columns.
2. **§6 `STUDENT_PROFILE`:** Added the `email_streak_reminders` and `email_weekly_digest` opt-in flags already exposed by `PUT /api/profile/notifications`.
3. **§7.1 `COURSE`:** Added `title_ar` for the official Arabic course title alongside the English `title`.
4. **§10 Constraints:** Corrected `hours_per_week` to `BETWEEN 1 AND 20`, matching §6 and Contract v2.1.0.
5. **Seed snapshots:** Added `seed/` with the frozen `v1` skill taxonomy (127 skills), FCI course catalogue (52 courses) and 22-item assessment, loaded by an idempotent `dotnet run -- seed` command that the deploy workflow runs after migrations.

---

## Custom Domains & Documentation Sync (2026-12-02)

1. **Custom Domains on `cae-masar-prod` ([PR #73](https://github.com/Masar-SCU/Masar/pull/73)):** Updated `.github/workflows/deploy-azure.yml` for `AZURE_CONTAINER_ENV: cae-masar-prod`, serving the SPA at `https://masar.megahed.tech` and the API at `https://api.masar.megahed.tech` so both sit on the same `megahed.tech` site for `HttpOnly` refresh cookies (`R-26`).
2. **Architecture, Data Model & Open Decisions Sync:**
   - Updated `README.md`, `docs/03-architecture.md` (§1, §8, §9), and `docs/08-plan-and-timeline.md` (`S0`) to reflect the Azure Container Apps (`cae-masar-prod`) + GHCR + Neon (`pgvector v0.8.7`) topology and re-baselined S0/S1 status.
   - Aligned `docs/04-data-model.md` §6 (`STUDENT_PROFILE.hours_per_week`) to `(1..20) DEFAULT 5` with read-only derived `daily_goal_minutes`, matching Contract v2.1.0.
   - Recorded adopted defaults/resolutions in `docs/15-open-decisions.md` for `OD-2`, `OD-5`, `OD-6`, `OD-9` (Brevo), and `OD-10` (`410 Gone`), and reconciled `OD-3` / `docs/13-learning-experience.md` §10 mascot palette (`Teal + Amber + Slate-900` ink) and initial 4 SVG states (`#60`).

---

## Azure Container Apps Deployment, Cleanup & Security Hardening (2026-11-30)

Migrated hosting from Render/Vercel prototypes to **Azure Container Apps (`germanywestcentral`) + GitHub Container Registry (`ghcr.io`) + Neon Serverless PostgreSQL (`aws-eu-central-1`)**, cleaned up obsolete hosting manifests, fixed weekly database backups, and hardened API/SPA security ([PR #57](https://github.com/Masar-SCU/Masar/pull/57), [PR #58](https://github.com/Masar-SCU/Masar/pull/58)):

1. **Automated Azure Container Apps CI/CD (`.github/workflows/deploy-azure.yml`):** Added OIDC-authenticated deployment (`azure/login@v2`) targeting `rg-masar-de` / `cae-masar` in `germanywestcentral` (co-located with Neon `aws-eu-central-1`). Runs EF Core migrations against Neon's direct `DATABASE_URL_UNPOOLED` connection string, builds/pushes `masar-ai`, `masar-api`, and `masar-web` images to `ghcr.io`, configures `masar-ai` with `internal` ingress and `0–1` scale-to-zero replicas across all three services, and injects `VITE_API_URL` at frontend Docker build time (`src/frontend/Dockerfile`).
2. **Legacy Hosting Cleanup:** Removed obsolete `render.yaml`, `src/frontend/vercel.json`, and `.github/workflows/keep-alive.yml` (which pinged the retired Render URL and would consume Azure Container Apps free-tier compute credits if scheduled continuously).
3. **Database Backup Fix (`.github/workflows/db-backup.yml`):** Switched `postgresql-client-16` to `postgresql-client` for Ubuntu 24.04 runner compatibility so weekly Neon `pg_dump` backups succeed.
4. **Security Hardening & Dependency Patch:**
   - Suppressed plaintext verification token and email logging in `ConsoleEmailSender` outside `Development`.
   - Added `ForwardedHeadersOptions` (`X-Forwarded-For` / `X-Forwarded-Proto`) in `Program.cs` so IP-based login rate limiting (`5` attempts / `15` min) partitions per client IP behind Azure's ingress proxy rather than sharing one proxy IP.
   - Removed the unrestricted `*.vercel.app` credentialed CORS wildcard and restricted the `localhost` fallback to `Development`.
   - Enabled `app.UseHsts()` outside `Development`, added `X-Content-Type-Options: nosniff` on API responses, and added security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, `server_tokens off`) to `src/frontend/nginx.conf`.
   - Bounded and character-validated `X-Correlation-Id` in `CorrelationIdMiddleware` to prevent header/log injection.
   - Resolved Dependabot moderate advisory on `postcss-selector-parser` (`src/frontend/package-lock.json`).
5. **Security Follow-Up Tracking (`docs/10-risks-and-assumptions.md`):** Registered open security and deployment risks `R-25` through `R-28` (live mail delivery/token hashing/TTL, cross-site `HttpOnly` cookie handling across `*.azurecontainerapps.io`, 30-day scheduled account purge, and public GHCR / `src/ai` service key hygiene).

---

## 0. Slice 0 Staging Deployment & Infrastructure Baseline (2026-11-23)

Completed Slice 0 Walking Skeleton deployment ([#13](https://github.com/Masar-SCU/Masar/issues/13), [#50](https://github.com/Masar-SCU/Masar/pull/50)), verifying end-to-end integration across .NET 10 Web API, React 19 SPA, and Neon PostgreSQL:

1. **Neon Serverless PostgreSQL Integration:** Provisioned staging database `masardb` on Neon (branch `production`), verified pgvector extension, executed initial EF Core migration (`20260929111840_InitialCreate`), and normalized connection strings in `src/backend/src/Masar.Infrastructure/DependencyInjection.cs` to support libpq URIs and strip unsupported parameters (`channel_binding=require`).
2. **Render Blueprint IaC (`render.yaml`):** Configured automated Infrastructure-as-Code deployments from `main` for `masar-api-staging` (Docker container Web Service with `/api/ready` health check and startup EF migration) and `masar-web-staging` (Static Site with SPA route rewrites).
3. **Keep-Alive Automation (`.github/workflows/keep-alive.yml`):** Added scheduled 14-minute uptime ping during active hours (06:00–20:59 UTC / 08:00–22:59 Cairo local time) per [ADR-0005](adr/0005-zero-budget-hosting.md).
4. **RFC 9457 & Health Response Formatting:** Merged standardized `application/problem+json` exception handling ([#44](https://github.com/Masar-SCU/Masar/issues/44), [#46](https://github.com/Masar-SCU/Masar/pull/46)) and JSON health check responses ([#45](https://github.com/Masar-SCU/Masar/issues/45), [#47](https://github.com/Masar-SCU/Masar/pull/47)).
5. **Walking Skeleton Verification:** Proved end-to-end user registration and database persistence live against Neon database.
6. **Zero-Budget Hosting Flexibility:** Added `src/frontend/vercel.json` for Vercel SPA routing and dynamic `PORT` / `.vercel.app` CORS matching in `src/backend/src/Masar.Api/Program.cs` to support strictly card-free deployments on Vercel and Back4app Containers.

---

## 1. API Contract v2.1.0 Upgrade & Companion Doc Sync (2026-11-19)

Upgraded the API Contract (`docs/07-api-contract.md`) to **Version 2.1.0** ahead of the pre-W9 freeze target (<2027-01-18>), reconciling cross-document specifications and updating frontend client types, API client, mock fixtures, and contract tests:

1. **RFC 9457 ProblemDetails (§2):** Standardized all error responses on `application/problem+json` (`type`, `title`, `status`, `code`, `detail`, `details[]`, `correlationId`), matching [ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md) and ASP.NET Core 10 error conventions.
2. **Canonical Static Bundle URLs (§9, [ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md), [14 §2](14-content-pipeline.md#2-five-stage-pipeline-architecture), [03 §7](03-architecture.md#72-path-and-lesson-flow--static-content-with-authoritative-re-grading)):** Harmonized static content bundle paths to `/content/v{contentVersion}/units/{unitSlug}.{hash}.json`, read dynamically via `bundleUrl` returned by `/api/path` and `/api/lessons`.
3. **Weekly Goal Authority (§5, §8.4, [ADR-0009](adr/0009-gamification-and-engagement-ethics.md)):** Established `hoursPerWeek` (`1..20`, presets `2, 3, 5, 10`, default `5`) as the authoritative user goal, with `dailyGoalMinutes = round(hoursPerWeek * 60 / 7)` as a read-only derived value. Replaced `PUT /api/game/daily-goal` with `PUT /api/game/weekly-goal`.
4. **Keyless Checkpoints & Placement Probes (§7, §8.2, [ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md)):** High-stakes diagnostic placement (`/api/placement`) and Unit Checkpoints/Test-Outs (`POST /api/lessons` with kind `checkpoint`/`test_out`) return keyless exercise definitions evaluated strictly server-side.
5. **The 8 Canonical Exercise Types (§9, [04 §7](04-data-model.md#7-content-stages-units-atoms-exercises-paths), [13 §4](13-learning-experience.md#exercise-types-supported)):** Standardized exercise type identifiers to snake_case (`multiple_choice`, `fill_blank_tokens`, `true_false_code`, `reorder_tokens`, `match_pairs`, `predict_output`, `spot_defect`, `multi_select`) with typed `ExerciseAnswer` discriminated union for attempt traces.
6. **State Model Separation (§8.1, §8.2, [13 §3](13-learning-experience.md#3-path-screen-specification)):** Distinctly decoupled the 6 derived UI display states (`displayState`: `learned`, `assumed`, `current`, `available`, `shaky`, `locked`) on path queries from the 3 persisted database mastery states (`persistedState`: `learned`, `shaky`, `assumed`).
7. **Missing MVP Endpoints (§3, §4, §5, §8.3, §10, §11):** Added Stage Capstone Projects (`/api/profile/projects`), `STUDENT_PATH_PREFS` (`/api/path/preferences`), opt-in notifications (`/api/profile/notifications`), early exam-pause cancellation (`DELETE /api/game/exam-pause`), password recovery/resend verification endpoints, `.NET` `/api/health` & `/api/ready` + `demoMode`, cursor-paginated AI Mentor, explicit Advisor $k < 5$ suppression objects, and `202 Accepted` async content publishing.
8. **CSRF & Caching Hardening (§1):** Added `X-Masar-Client: web` header and `Origin` allow-list enforcement on cookie-authenticated routes (`/api/auth/refresh`, `/api/auth/logout`), `ETag`/`304` on student reads, and `immutable` caching on static bundles.

---

## 1. Peer Review Alignment & Timeline Re-baseline (2026-11-17)

Following technical peer review from Ziad Ahmed (`ziad-Ahmed401`) on PR #41, twelve specification alignments and a master timeline re-baseline were executed:

1. **Roadmap Stages Alignment ([ADR-0007](adr/0007-atomic-roadmap.md)):** Unified stage enumeration to the 4 canonical stages (`Foundations`, `Core`, `Advanced`, `Job-ready`) indexed 1..4 across `04-data-model.md`, `05-features-mvp.md`, and `07-api-contract.md`.
2. **Atom Corpus Milestone Targets ([ADR-0008](adr/0008-content-authoring-pipeline.md)):** Aligned targets to Tier 1 = ~1,000 atoms (Foundations + Backend .NET track), Tier 2 = ~2,200 cumulative atoms (Frontend + Data Engineering), and Tier 3 = ~4,050 cumulative atoms.
3. **Exam Streak Pause Duration ([13 §6](13-learning-experience.md#6-gamification-and-engagement-rules)):** Capped exam streak pause to 14 consecutive days to match FR-47 and US-13.
4. **XP Economy Calibration ([05 §5.18](05-features-mvp.md#518-gamification)):** Synchronized XP reward values across all specifications: Lesson 15 XP (+5 first-pass bonus for $\ge 80\%$), Review 10 XP, Unit Checkpoint 50 XP, Stage Project 100 XP.
5. **Mastery State Constraint Alignment ([ADR-0007](adr/0007-atomic-roadmap.md), [ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md)):** Replaced informal `assumed_known`/`completed` terminology with canonical states `learned`, `shaky`, and `assumed` strictly matching PostgreSQL constraint `CHECK (status IN ('learned', 'shaky', 'assumed'))`.
6. **API Route Parameterization ([03 §7.2](03-architecture.md#72-path-and-lesson-flow--static-content-with-authoritative-re-grading), [05 §5.9](05-features-mvp.md#59-lessons-mastery-and-progress), [ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md)):** Standardized completion route references to canonical `POST /api/lessons/{sessionId}/complete`.
7. **Assessment Integrity & Key Exposure ([ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md)):** Explicitly limited static client bundling with answer keys to low-stakes formative practice; high-stakes Unit Checkpoints and Placement Test-Outs omit answer keys from client payloads and evaluate strictly server-side.
8. **Blind-Solve Verification Protocol ([14 §2](14-content-pipeline.md#2-five-stage-pipeline-architecture)):** Mandated that 100% of individual exercises where the blind solver disagreed with the declared key require human review and resolution before sign-off.
9. **LLM Provider Quota Scope ([ADR-0002](adr/0002-llm-provider.md), [06 §1](06-ai-engines.md#1-position-of-ai-in-masar)):** Clarified that the AI Mentor (Engine C) is the sole *runtime/user-facing* LLM consumer, while offline content drafting (Engine D) operates strictly as a development-time tool using developer API quotas.
10. **Checkpoint Passing Accuracy ([13 §3](13-learning-experience.md#3-path-screen-specification), [13 §6](13-learning-experience.md#6-gamification-and-engagement-rules)):** Harmonized passing accuracy to $\ge 75\%$ (6 of 8 exercises correct), matching `05-features-mvp.md` §5.2.
11. **Unit Checkpoint vs. Stage Capstone Distinction ([13 §3](13-learning-experience.md#3-path-screen-specification)):** Distinctly separated Unit Checkpoints (end of 3–5 atom units, 8 questions, +50 XP) from Stage Capstone Projects (end of stage, portfolio build, +100 XP).
12. **Payload Property Casing ([ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md)):** Standardized payload fields to `camelCase` (`atomId`, `sessionId`, `durationSeconds`, `attempts`).
13. **Master Timeline Re-baseline ([08-plan-and-timeline.md](08-plan-and-timeline.md)):** Re-baselined execution from scratch starting **Tuesday 17 November 2026** through **Wednesday 30 June 2027 (32 weeks / 225 days)**, establishing S0–S10 vertical slices with feature freeze on Mon 7 June 2027.

---

## 1. Executive Summary of Changes

On 15 November 2026, the Masar engineering documentation underwent a comprehensive architectural and pedagogical overhaul:

1. **Resolved 41 Documented Defects (F-01 through F-41):** Eliminated internal contradictions, fixed arithmetic errors, unified terminology, added missing constraints, and restored consistency across project schedules, data models, requirements, and evaluation protocols.
2. **Transitioned from Coarse Phases to an Atomic Roadmap (Part C):** Replaced passive, unpaced 40-hour phase scheduling with an active, prerequisite-aware directed acyclic graph (DAG) of ~4,050 micro-lessons (atoms, 3–8 minutes each), complete with unit guidebooks, stage checkpoints, and milestone projects.
3. **Derived Mathematical Mastery:** Replaced subjective percentage inputs with an objective continuous mastery metric $c(s)$ derived directly from completed learning atoms, preserving the 0–5 integer proficiency scale while making progress smooth and encouraging.
4. **Separated Deterministic Core from AI Services:** Clarified that the daily learning loop (path sequencing, lesson grading, mastery derivation, and readiness calculation) is **100% deterministic with zero AI calls**, reserving AI for candidate career recommendation (FastAPI), job skill extraction (offline), content drafting (offline CLI), and retrieval-augmented mentoring.
5. **Authored New Architecture & Experience Specifications:** Added `13-learning-experience.md`, `14-content-pipeline.md`, `15-open-decisions.md`, and four new Architecture Decision Records (`ADR-0007` through `ADR-0010`).

---

## 2. Audit of Defect Fixes (Part A: F-01 to F-41)

### A1. Direct Contradictions and Arithmetic Bugs

- **F-01 (Done):** Replaced legacy calibration quiz references across `01-project-overview.md` and `05-features-mvp.md` with the unified 20-item onboarding placement assessment and stage checkpoints.
- **F-02 (Done):** Shortened and re-scoped NFR-04 in `02-requirements.md` and `13-learning-experience.md`: first lesson started $\le 10$ min unaided (placement skipped), $\le 15$ min with placement.
- **F-03 (Done):** Corrected feature-freeze margin in `02-requirements.md` (C2) and `08-plan-and-timeline.md`: 17 April 2027 to 20 May 2027 is verified as exactly **33 days $\approx 4.7$ weeks** (not 5 weeks).
- **F-04 (Done):** Fixed error code semantics in `07-api-contract.md` §2: removed "including cross-student access" from HTTP 403; confirmed cross-student resource access returns HTTP 404 to prevent resource existence leakage.
- **F-05 (Done):** Recomputed and corrected career recommendation worked example in `05-features-mvp.md` §5.4: baseline formula yields Frontend 67, Backend 59, Data 57, AI/ML 52, DevOps 34, Cyber 30. Model-first scoring yields Frontend 74, AI/ML 72, Backend 71, Data 69, DevOps 52, Cyber 44, correctly demonstrating how the model reorders AI/ML above Backend.
- **F-06 (Done):** Fixed circular dependency between Onboarding Wizard and Curriculum Mapping in `05-features-mvp.md` and `08-plan-and-timeline.md`: manual skill entry is the baseline; course pre-fill is an optional enhancement.
- **F-07 (Done):** Verified and corrected Abdelrahman's RACI count in `08-plan-and-timeline.md` §7: updated from 11 rows to exactly **8 rows**.
- **F-08 (Done):** Reconciled diagnostic pool counts: placement assessment items are drawn directly from authored atom probe pools (at least 1 diagnostic exercise per skill band).
- **F-09 (Done):** Bumped API contract version to `2.0.0` in `07-api-contract.md`, added `GET /api/meta` endpoint, and introduced formal API contract changelog.

### A2. Algorithm and Data Model Defects

- **F-10 (Done):** Resolved calibration vs. progress contradiction in `04-data-model.md` and `05-features-mvp.md`: student proficiency is derived directly from completed atoms, updating dynamically upon lesson completion.
- **F-11 (Done):** Replaced conflicting hour estimation formulas in `04-data-model.md` §7.3 with concrete atom-based estimates (3–8 minutes per atom, total hours = atoms $\times$ 5 min / 60).
- **F-12 (Done):** Added PostgreSQL 15+ `UNIQUE NULLS NOT DISTINCT` constraint to `user_career_target` in `04-data-model.md` to prevent duplicate active career selections.
- **F-13 (Done):** Specified case-insensitive unique indexes using `LOWER(TRIM(name))` across skills, careers, and course entities in `04-data-model.md`.
- **F-14 (Done):** Documented default required-level rule in `04-data-model.md` and `05-features-mvp.md`: missing skill levels default to Level 3 (Independent) for primary skills and Level 2 for secondary skills, reproducing all 11 Omar examples.
- **F-15 (Done):** Added explicit `status` enum (`draft`, `reviewed`, `approved`, `published`, `archived`) to content entities in `04-data-model.md`.
- **F-16 (Done):** Clarified decimal precision for weights ($0.00$–$1.00$) and continuous readiness scores ($0.0\%$–$100.0\%$) in `04-data-model.md` and `05-features-mvp.md`.
- **F-17 (Done):** Updated assessment timing in `05-features-mvp.md` and `06-ai-engines.md`: 20 Likert items require $\le 4$ minutes.
- **F-18 (Done):** Replaced coarse phase completion progress bars with continuous readiness and unit completion rings in `05-features-mvp.md`.
- **F-19 (Done):** Unified resource taxonomy in `04-data-model.md`: external documentation links serve as supplementary references alongside core interactive atoms.
- **F-20 (Done):** Added database indices on foreign keys (`user_id`, `career_id`, `atom_id`) and search vectors in `04-data-model.md`.
- **F-21 (Done):** Clarified prerequisite cycle detection: validated at content compilation time via topological sort (Kahn's algorithm) in CI and at runtime in .NET.

### A3. Architecture and AI Engine Defects

- **F-22 (Done):** Introduced 30-item evaluation dev-set in `06-ai-engines.md` and `09-evaluation.md` for hyperparameter tuning separate from test sets.
- **F-23 (Done):** Formally specified mandatory recommendation constraints in `06-ai-engines.md` §3.2 (domain filtering, excluded careers, minimum content threshold $\ge 80\%$ published atoms).
- **F-24 (Done):** Specified Sentence-BERT embedding dimension (384-d, `all-MiniLM-L6-v2`) and cosine distance metrics in `06-ai-engines.md`.
- **F-25 (Done):** Grounded AI Mentor RAG (Engine C) in authored atom content, retrieving relevant atom explanations and injecting strict prompt delimiters.
- **F-26 (Done):** Added Addendum to `ADR-0001` detailing pgvector usage for candidate persistence and offline atom retrieval.
- **F-27 (Done):** Specified cold-start mitigations and loading states across `03-architecture.md` and `13-learning-experience.md`.
- **F-28 (Done):** Added Addendum to `ADR-0002` detailing LLM data-use terms review, student privacy disclosure, and developer quota isolation.
- **F-29 (Done):** Added `Engine D` (Offline Content Drafting) to `06-ai-engines.md` with independent quota and validation gates.

### A4. Plan, Evaluation, and Scope Defects

- **F-30 (Done):** Re-baselined plan in `08-plan-and-timeline.md` as of Sunday 15 November 2026 (Week 9), noting Mid-Term Review (W6, 1 Nov) is completed.
- **F-31 (Done):** Added `status` column with `to be confirmed by Abdelrahman` across all slices in `08-plan-and-timeline.md`.
- **F-32 (Done):** Formally inserted Exam Block (W15–W17, 40% capacity) into `08-plan-and-timeline.md`.
- **F-33 (Done):** Added Risk `R-15` (Content Authoring Bottleneck, score 25) as top critical risk in `10-risks-and-assumptions.md`.
- **F-34 (Done):** Re-balanced team RACI matrix in `08-plan-and-timeline.md` §7, delegating content tooling to Mohamed Salah and UI review to Mazen/Ziad.
- **F-35 (Done):** Updated `09-evaluation.md` with bootstrap 95% confidence intervals, content audit protocols (RQ3), and mentor grounding metrics (RQ4).
- **F-36 (Done):** Added comparative analysis of gamified learning platforms (Duolingo, Khan Academy, Codecademy, boot.dev) to `01-project-overview.md` §6.
- **F-37 (Done):** Qualified novelty claims in `01-project-overview.md` §5: softened to "we are not aware of... literature check scheduled (12 §7)".
- **F-38 (Done):** Renumbered sections 1–12 and added explicit HTML anchors (`<a id="rq1">` through `<a id="rq8">`) in `09-evaluation.md`.
- **F-39 (Done):** Reconciled labor market snapshot wording in `01-project-overview.md`: clarified snapshot is dated and refreshing is a documented offline procedure.
- **F-40 (Done):** Enhanced `scripts/check-links.py` to index HTML anchor tags and integrated Mermaid syntax validation in CI documentation checks.
- **F-41 (Done):** Recomputed data volume table in `04-data-model.md` §11: atomic roadmap expands database size to 100–400 MB; established 30-day raw attempt retention policy.

---

## 3. Improvements Implemented (Part B: B.1 to B.14)

- **B.1 (Core):** Atomic knowledge graph with unit checkpoints and placement diagnostics ([05 §5.6](05-features-mvp.md#56-atomic-roadmap--core), [13](13-learning-experience.md)).
- **B.2 (Core):** Derived continuous mastery $c(s) = L(s) + \min(1, m_{L+1}/0.80)$ ensuring every completed atom rewards the learner ([05 §5.7](05-features-mvp.md#57-career-readiness-score)).
- **B.3 (Should):** Spaced repetition review queue using a 5-box Leitner model in the Practice tab ([05 §5.19](05-features-mvp.md#519-review-and-retention)).
- **B.4 (Should):** Course-to-atom curriculum mapping, enabling granular gap analysis against academic coursework ([05 §5.11](05-features-mvp.md#511-university-curriculum-mapping)).
- **B.5 (Should):** Anonymized advisor cohort analytics identifying high-failure bottleneck atoms ($k \ge 5$) ([05 §5.13](05-features-mvp.md#atom-level-cohort-analytics)).
- **B.6 (Should):** Retrieval-augmented AI mentor grounded in authored learning atoms with deep links ([06 §4](06-ai-engines.md#4-engine-c--context-aware-ai-mentor-rag)).
- **B.7 (Should):** Content immutability and versioning rules: permanent atom slugs with `replaced_by` version pointers ([04 §7.2](04-data-model.md#72-atoms-and-learning-units)).
- **B.8 (Should):** Static JSON unit content bundles served from global CDN for sub-100ms lesson transitions ([03 §7.2](03-architecture.md#72-path-and-lesson-flow--static-content-with-authoritative-re-grading), [ADR-0010](adr/0010-lesson-grading-authority-and-content-delivery.md)).
- **B.9 (Could):** Interactive "What-If" career explorer allowing students to simulate career pivots without altering active profiles ([05 §5.14](05-features-mvp.md#514-what-if-target-comparison)).
- **B.10 (Could):** Egyptian tech internship readiness checklist evaluating portfolio requirements ([05 §5.12](05-features-mvp.md#512-internship-readiness-checklist)).
- **B.11 (Core):** Positive-only gamification engine: XP, streaks, customizable daily goals, and zero punitive lockout mechanics ([05 §5.18](05-features-mvp.md#518-gamification), [ADR-0009](adr/0009-gamification-and-engagement-ethics.md)).
- **B.12 (Core):** Focus-mode Lesson Player supporting multiple exercise modalities with instant local evaluation and authoritative re-grading ([05 §5.17](05-features-mvp.md#517-lesson-player), [13 §4](13-learning-experience.md#4-lesson-player-specification)).
- **B.13 (Core):** Offline content drafting CLI (`content-cli`) with automated blind-solve testing ([14 §2](14-content-pipeline.md#2-five-stage-pipeline-architecture), [ADR-0008](adr/0008-content-authoring-pipeline.md)).
- **B.14 (Core):** Milestone portfolio projects modeled as stage terminal nodes on the path ([05 §5.8](05-features-mvp.md#58-project-recommendations)).

---

## 4. Documentation Inventory & Revision Status

| File | Status | Summary of Changes |
|---|---|---|
| `docs/01-project-overview.md` | Revised | Added revision note, updated problem P4, rewrote O5/O6, added O10, softened contribution #2, expanded related work with gamified systems, balanced team roles. |
| `docs/02-requirements.md` | Revised | Rewrote US-00/02/05/06; added US-12..18; superseded FR-16..19 & FR-23..25; added FR-37..54; updated NFRs; updated C2 to 33 days. |
| `docs/03-architecture.md` | Revised | Updated stack table; added static CDN bundle delivery; documented `PathBuilder` and `MasteryCalculator`; updated sequence diagrams and cold-start mitigations. |
| `docs/04-data-model.md` | Revised | Added D5, D6; updated ER diagram; added `UNIQUE NULLS NOT DISTINCT`; lower index; atom entity schema; recomputed volume table (100–400 MB). |
| `docs/05-features-mvp.md` | Revised | Updated feature index (5.0–5.20); corrected worked examples; added Atomic Roadmap, continuous readiness formula, Lesson Player, Gamification, and Spaced Review. |
| `docs/06-ai-engines.md` | Revised | Added Engine D; refined Engine B semantic scoring and constraints; added atom retrieval to Engine C; separated dev authoring quotas. |
| `docs/07-api-contract.md` | Revised | Bumped to `v2.0.0`; fixed 403/404 error semantics; added path, lesson, review, game, meta, and content admin endpoints; added changelog. |
| `docs/08-plan-and-timeline.md` | Revised | Re-baselined at W9; updated slice plan with S3′, S4′, Exam Block, S5′; added confirmation status column; updated contingency order. |
| `docs/09-evaluation.md` | Revised | Renumbered 1–12; added short anchors `<a id="rq1">`..`<a id="rq8">`; added bootstrap 95% CI, RQ3 content audit, RQ4 mentor audit, RQ7/RQ8 exploratory studies. |
| `docs/10-risks-and-assumptions.md` | Revised | Added R-15 (content bottleneck, score 25) through R-24; updated summary table; logged ADR-0007..0010. |
| `docs/11-glossary.md` | Revised | Added atomic concepts (Atom, Unit, Stage, XP, Streak, Daily Goal); marked retired terms (Phase, Roadmap item, Calibration quiz); banned deceptive terms. |
| `docs/12-references.md` | Revised | Added citations for knowledge tracing, spaced repetition, gamification, and related systems ([23]–[38]); updated footer navigation link. |
| `docs/13-learning-experience.md` | **Created** | Comprehensive learning experience specification: design principles, mobile IA, path screen, lesson player, onboarding, gamification, WCAG accessibility, telemetry. |
| `docs/14-content-pipeline.md` | **Created** | Offline content authoring pipeline specification: 5-stage lifecycle, blind-solve CI test, zero-hallucination link policy, content tiers, team re-balance. |
| `docs/15-open-decisions.md` | **Created** | Open decisions register detailing OD-1 through OD-10 with options, default fallbacks, owners, and resolution deadlines. |
| `docs/adr/0001-database-and-vector-store.md` | Revised | Added Addendum 2026-11-15 (F-26: pgvector persistence and offline atom retrieval scope). |
| `docs/adr/0002-llm-provider.md` | Revised | Added Addendum 2026-11-15 (F-28: data-use terms review, student consent, offline dev quota). |
| `docs/adr/0004-proficiency-scale.md` | Revised | Added header link and Addendum 2026-11-15 (canonical integer scale vs. continuous derived mastery). |
| `docs/adr/0005-zero-budget-hosting.md` | Revised | Added Addendum 2026-11-15 (static CDN bundle distribution, keep-alive pings, open decisions OD-5 & OD-9). |
| `docs/adr/0006-model-based-recommendation.md` | Revised | Added header link and Addendum 2026-11-15 (semantic profile scoring, mandatory constraints, extension by ADR-0007). |
| `docs/adr/0007-atomic-roadmap.md` | **Created** | ADR-0007: Atomic Roadmap replaces phase-based scheduling. |
| `docs/adr/0008-content-authoring-pipeline.md` | **Created** | ADR-0008: Content authoring pipeline: LLM-assisted drafts, CI validation, human review. |
| `docs/adr/0009-gamification-and-engagement-ethics.md` | **Created** | ADR-0009: Gamification and engagement ethics. |
| `docs/adr/0010-lesson-grading-authority-and-content-delivery.md` | **Created** | ADR-0010: Lesson grading authority and static content delivery. |
| `docs/adr/README.md` | Revised | Indexed ADR-0007 through ADR-0010. |
| `scripts/check-links.py` | Revised | Enhanced markdown link validation with HTML anchor (`<a id="...">`) support. |
| `docs/CHANGELOG.md` | **Created** | Full audit record of revision process. |

---

*End of Revision Changelog.*
