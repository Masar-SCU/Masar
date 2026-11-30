# ADR-0005 — Free-tier hosting with mandatory backups

**Status:** Accepted · **Date:** 2026-09-20 · **Deciders:** Abdelrahman, Mohamed Salah

---

## Context

Budget is **$0 for everything** ([C1](../02-requirements.md#6-constraints)). The system needs a static
site, two services, and a Postgres database with pgvector, in two environments (staging and production).

Free tiers have real, documented limitations that must be designed around rather than discovered:

- **Web services sleep when idle**, with cold starts of up to roughly 60 seconds on the first request.
- Some free managed Postgres instances **expire 30 days after creation**, with a short grace period, and
  then are deleted along with all data.
- Free databases commonly provide **no backups** and no managed connection pooling.
- Instances may be restarted by the provider at any time.
- Storage caps around 1 GB are typical — irrelevant here, since the full dataset is well under 100 MB
  ([§04 11](../04-data-model.md#11-data-volume-at-mvp)).

## Decision

**Use free tiers, but treat them as unreliable infrastructure and design accordingly.**

### Provider selection criteria, in order

1. **No credit card required**, so an accidental charge is structurally impossible.
2. **No database expiry clause.** A database that deletes itself after 30 days is disqualifying for a 35-week project.
3. **pgvector available** ([A7](../10-risks-and-assumptions.md#3-assumptions-register)).
4. Private networking, or at least an internal-only service option, for the AI service ([R-08](../10-risks-and-assumptions.md#r-08)).
5. Docker image deployment, so the local and deployed environments match.
6. GitHub integration for automatic deploys from `main`.

Candidate options to evaluate in W1–W2, including the **GitHub Student Developer Pack**, which grants
students hosting and infrastructure credits and is the best available route to a tier without expiry
clauses. Record the final choice in `docs/03-architecture.md` once verified.

### Non-negotiable mitigations

These are requirements, not suggestions. A free tier with no backups and a possible expiry clause is
exactly how a project loses eight months of data in April.

| Mitigation | Detail | Owner |
|---|---|---|
| **Weekly `pg_dump`** | Automated, committed to a private backup location, retained for at least 8 weeks. Verified by a restore rehearsal in Slice 10. | Mohamed Salah |
| **Seed scripts are the source of truth** | All catalogue content is reproducible from versioned files in `seed/`. Losing the database costs an hour, not the project. | Mohamed Yasser |
| **Demo mode** | Runs entirely locally with no external calls ([§03 10](../03-architecture.md#10-demo-mode)). The defence never depends on a provider. | Mohamed Salah |
| **Scheduled warm-up** | Before any review or demo, hit the deployed endpoints to eliminate cold starts. | Mohamed Salah |
| **Cold-start UI** | A visible loading state on first request, never a blank screen or a raw timeout. | Ziad |
| **Expiry calendar reminders** | If any provider has a time limit, set a reminder at 50 % and 80 % of the window. | Mohamed Salah |

### Environment topology

| Environment | Purpose | Deploy trigger |
|---|---|---|
| **Local** | Development | `docker compose up` |
| **Staging** | Continuous verification, always current | Auto from `main` |
| **Production** | Reviews and the defence | Manual promotion from a git tag |

Separate databases per environment. Staging is reset freely; production is never pointed at a reset
script — the endpoint is blocked outright in production
([§07 11](../07-api-contract.md#11-advisor-and-admin-endpoints)).

## Consequences

**Positive**

- Zero cost, with no possibility of an accidental bill.
- The team learns real deployment, which is worth having in the report.
- Designing for an unreliable platform produces genuinely better failure handling than designing for a
  reliable one — the loading states and demo mode exist *because* of these constraints.

**Negative**

- Cold starts make the first request slow. Mitigated by warm-ups and honest UI, and stated in
  [NFR-03](../02-requirements.md#nfr-03--availability).
- No managed backups, so backup discipline is entirely on us.
- Providers may change terms mid-project. Tracked as [R-04](../10-risks-and-assumptions.md#r-04).

**Neutral**

- Migration to a paid tier later is a configuration change, since everything is containerised.

## Verification

- [x] **W1** — provider selected against all six criteria; pgvector confirmed (Neon PostgreSQL 16 + Back4app / Render)
- [x] **W1** — confirm no database expiry clause (Neon free tier has no 30-day inactivity deletion; storage within limits)
- [x] **W2** — staging deployed and auto-deploying from `main` (Render Blueprint `render.yaml` + Vercel / Back4app Containers with automated deploys from `main`)
- [x] **W2** — first `pg_dump` taken and stored (automated weekly workflow in `.github/workflows/db-backup.yml`)
- [ ] **W6** — warm-up procedure documented and rehearsed before the mid-term review
- [ ] **W28** — **restore rehearsal**: destroy a staging database and rebuild it from a dump plus seed scripts

---

## Addendum 2026-11-15 (Static Content CDN, Keep-Alive Pings, and Open Decisions)

1. **Static Content CDN Delivery:** Learning unit bundles (`/content/bundles/{unit_slug}.json`) and client SPA assets are served directly from free static CDN hosting (e.g., GitHub Pages, Cloudflare Pages, or Vercel; evaluated in OD-5). This offloads heavy static GET traffic from the .NET backend and guarantees that student lesson transitions are instantaneous (< 100 ms) regardless of backend container cold starts.
2. **Keep-Alive Pings:** Scheduled uptime checks / health pings (`/health`) run every 10–14 minutes during review and testing windows to prevent free-tier container sleep.
3. **Open Decisions Registered:**
   - **OD-5:** Evaluation of static hosting provider for atomic content bundles.
   - **OD-9:** Evaluation of zero-budget transactional email sender service (e.g., Resend, Brevo, or SendGrid free tier) for account email verification and weekly progress digests.

---

## Addendum 2026-11-30 (Azure Container Apps + Neon Production Topology)

1. **Container Hosting Consolidation:** Migrated staging/production container hosting to **Azure Container Apps** (Consumption plan, `germanywestcentral`, `0–1` scale-to-zero replicas) using Azure for Students + the monthly Always Free grant, paired with **GitHub Container Registry (`ghcr.io`)** for zero-cost container storage and **Neon** (`aws-eu-central-1`, `pgvector` enabled) for PostgreSQL 16.
2. **Legacy Manifest Removal:** Retired `render.yaml`, `src/frontend/vercel.json`, and the scheduled `.github/workflows/keep-alive.yml` Render ping workflow so idle containers scale to zero and remain within `$0` monthly limits. Warm-up pings are run on demand ahead of demos and reviews.
