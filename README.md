# Masar — مسار

> **An Intelligent Career Guidance and Skill-Gap Analysis System for Computer Science Students**

Masar tells a Computer Science student three things they cannot easily get anywhere else:
**which technology career actually fits them**, **exactly which skills they are missing for it**,
and **an ordered, time-boxed plan to close that gap** — recalculated every time they make progress.

| | |
|---|---|
| **Institution** | Suez Canal University — Faculty of Computers & Informatics |
| **Department** | Computer Science |
| **Supervisor** | Dr. Hend Shabaan |
| **Team** | 8 members ([roles](docs/01-project-overview.md#7-team--responsibilities)) |
| **Duration** | 17 Nov 2026 → 30 Jun 2027 (32 weeks) |
| **Mid-term review** | 8 Feb 2027 (Week 12) |
| **Final defence** | 30 Jun 2027 (Week 32) |
| **Budget** | **0 EGP / $0** — free tiers and open data only ([ADR-0005](docs/adr/0005-zero-budget-hosting.md)) |

---

## Documentation index

Read in this order if you are new to the project. Every document is self-contained
and owns exactly one concern, so two people can edit two documents without conflicting.

| # | Document | What it answers | Primary owner |
|---|---|---|---|
| 01 | [Project Overview](docs/01-project-overview.md) | Why this project exists, what is in and out of scope, who does what, what already exists in the market | Abdelrahman |
| 02 | [Requirements](docs/02-requirements.md) | Personas, user stories with acceptance criteria, functional (FR) and non-functional (NFR) requirements | Abdelrahman + Yousef K. |
| 03 | [Architecture](docs/03-architecture.md) | Services, boundaries, auth, request flows, deployment topology | Abdelrahman |
| 04 | [Data Model](docs/04-data-model.md) | ERD, the skill taxonomy, career→track→skill model, prerequisite DAG, seed data and its licences | Mohamed Y. + Osama |
| 05 | [MVP Features](docs/05-features-mvp.md) | Every MVP feature with its algorithm, worked example, acceptance criteria and fallback | Backend + Frontend |
| 06 | [AI Engines](docs/06-ai-engines.md) | The three AI engines, model choices, deterministic baselines, prompt design, safety, cost budget | Ahmed Y. + Ziad |
| 07 | [API Contract](docs/07-api-contract.md) | Endpoints, DTOs, error envelope — frozen early so frontend and backend can work in parallel | Abdelrahman |
| 08 | [Plan & Timeline](docs/08-plan-and-timeline.md) | Priority matrix, 12 vertical slices with real dates, milestones, Definition of Done, RACI | Abdelrahman |
| 09 | [Evaluation](docs/09-evaluation.md) | How we prove the system works — datasets, metrics, baselines, the user study | Ahmed Y. |
| 10 | [Risks & Assumptions](docs/10-risks-and-assumptions.md) | What can go wrong, the trigger for each, who owns the mitigation | Abdelrahman |
| 11 | [Glossary](docs/11-glossary.md) | Shared vocabulary — use these exact terms in code, docs and the report | All |
| 12 | [References](docs/12-references.md) | Citable sources for the report | Ahmed Y. |
| — | [Decision records (ADR)](docs/adr/) | Why we chose PostgreSQL, which models, where the job data comes from | Abdelrahman |
| — | [Team Meetings](meetings/) | Meeting records, standup cadence, and sprint kickoffs | Abdelrahman |

Diagram sources live in [`docs/diagrams/`](docs/diagrams/). Superseded documents live in
[`archive/`](archive/). Verification scripts live in [`scripts/`](scripts/).

---

## The core value loop

Masar guides a student through two distinct, interconnected phases:

```mermaid
flowchart TD
    subgraph ONBOARD["Phase 1 — First-Time Onboarding & Plan Creation"]
        direction LR
        A1["1. Personality & Work Preferences<br/><i>Likert assessment</i>"] --> A2["2. Skill Identification<br/><i>coursework + self-rating</i>"]
        A2 --> A3["3. Targeted Skill Calibration<br/><i>focused diagnostic quizzes</i>"]
        A3 --> A4["4. Career Fit & Target Selection<br/><i>model-first recommendation</i>"]
        A4 --> A5["5. Roadmap Generation<br/><i>prereq DAG + weekly budget</i>"]
    end

    subgraph LOOP["Phase 2 — Adaptive Learning Loop"]
        direction LR
        B1["Milestone Execution<br/><i>resources + capstone</i>"] --> B2["Skill Increment<br/><i>verified progress</i>"]
        B2 --> B3["Readiness Re-score<br/><i>trend snapshot</i>"]
        B3 --> B4["Adaptive Re-plan<br/><i>unblock next skills</i>"]
        B4 --> B5["Contextual AI Mentor<br/><i>grounded coaching</i>"]
        B5 --> B1
    end

    A5 ==> B1

    classDef core fill:#E8F0FE,stroke:#1A73E8,stroke-width:2px,color:#1B1F3B
    class A4,A5,B2,B3,B4 core
```

1. **Phase 1 (Onboarding):** A student discovers their career fit without friction. They start with an intuitive interest/work-preference assessment, record their academic courses and technical skills, take focused benchmark quizzes on their core claimed skills, and receive an explainable career ranking with an ordered roadmap.
2. **Phase 2 (Growth Loop):** As the student completes roadmap milestones, their skill levels increment, readiness scores update dynamically, subsequent dependencies are unblocked, and the AI mentor provides grounded guidance.

---

## Current status

| Phase | State |
|---|---|
| Specification | **Accepted** — Atomic Roadmap architecture, [API Contract v2.1.0](docs/07-api-contract.md), and ADRs `0001`–`0010` |
| Slice 0 (Walking Skeleton) | **Completed (W1–W2)** — Azure Container Apps (`masar.megahed.tech` / `api.masar.megahed.tech`) + GHCR + Neon Postgres (`pgvector v0.8.7`) |
| Slice 1 (Profile & Catalogue) | **In Progress (W3–W4, 1–14 Dec 2026)** — auth hardening, O\*NET/ESCO skill seeding, student profile, and 22-item assessment |

Verified baseline items (tracked in [10 — Risks & Assumptions](docs/10-risks-and-assumptions.md#3-assumptions-register)):

- **Confirmed (`pgvector v0.8.7`)** on Neon PostgreSQL 16 (`aws-eu-central-1`) ([A7](docs/10-risks-and-assumptions.md#3-assumptions-register))
- **Pending** — request the department course catalogue from Dr. Hend ([A1](docs/10-risks-and-assumptions.md#3-assumptions-register))
- **Published** — [API Contract v2.1.0](docs/07-api-contract.md) (ahead of the W9 v2 freeze on 18 Jan 2027)

---

## 🚀 Getting Started & Local Development

The application supports two independent Docker Compose projects: the main application stack and the AI service stack. Each stack can run independently without requiring the other stack or the shared integration network.

By default, both stacks use their own private networks. Integration between the .NET API and FastAPI is optional and can be enabled through dedicated Compose integration files.

### Prerequisites

- [Docker](https://docs.docker.com/get-docker/) & [Docker Compose v2+](https://docs.docker.com/compose/)
- *(Optional for host development)*: .NET 10 SDK, Node.js 24, Python 3.12

### 1. Environment Setup

Copy the template environment variables:

```bash
cp .env.example .env
```

The defaults in `.env.example` are pre-configured for local execution.

**Upgrading from the single-stack setup?** If the old `masar-ai` container
still exists, run `docker compose down --remove-orphans` once from the
repository root after pulling and before starting either stack. This stops
the main stack and removes the old container so the new AI stack can reuse
its name. Omit `-v` to keep the PostgreSQL volume. If your previous project
name was different, use `docker compose -p <old-project-name>` for both
cleanup and subsequent main stack commands to reuse the same volume.

### 2. Start Services Independently

Run the required commands from the repository root.

| Services | Command |
|---|---|
| Main stack (PostgreSQL, API and web app) | `docker compose up -d --build` |
| AI stack (FastAPI) | `docker compose -f docker-compose.ai.yml up -d --build` |

Each stack uses its own private network and can be started without the other stack or the shared integration network.

To stop the services independently:

```bash
# Stop the main stack
docker compose down

# Stop the AI stack
docker compose -f docker-compose.ai.yml down
```

### 3. Enable Backend-AI Integration

Integration is optional and requires the two dedicated Compose integration files:

- `docker-compose.integration.yml`: Adds the shared network to the .NET API and creates it.
- `docker-compose.ai.integration.yml`: Connects FastAPI to the shared network as an external network.

To enable integration, first start the main stack with its integration configuration:

```bash
docker compose -f docker-compose.yml -f docker-compose.integration.yml up -d --build
```

Then start the AI stack with its integration configuration:

```bash
docker compose -f docker-compose.ai.yml -f docker-compose.ai.integration.yml up -d --build
```

The main stack creates the shared network `masar-ai-network` automatically. The AI stack joins the existing network without managing its lifecycle.

Only the .NET API and FastAPI connect to the shared network. Their respective private networks remain separate for internal services and dependencies.

The .NET API communicates with FastAPI through `http://ai:8000` over the shared network, without requiring host port mapping.

To stop the integrated stacks, stop the AI stack first:

```bash
# Stop the AI stack
docker compose -f docker-compose.ai.yml -f docker-compose.ai.integration.yml down

# Stop the main stack and remove its resources
docker compose -f docker-compose.yml -f docker-compose.integration.yml down
```

The shared network is managed by the main integration configuration and is removed when the main stack is stopped, provided no containers remain connected to it.

Do not combine the two Compose projects into a single project.

### 4. Service Endpoints

| Service | Technology | URL / Port | Notes |
|---|---|---|---|
| **Web Frontend** | React 19 + Vite | `http://localhost:5173` | SPA interface |
| **Backend API** | ASP.NET Core 10 | `http://localhost:5080/swagger` | REST API & Swagger UI |
| **AI Service** | FastAPI (Python 3.12) | Internal (`http://ai:8000`) | Optional, available to the .NET API when integration is enabled |
| **Database** | PostgreSQL 16 + pgvector | `127.0.0.1:5433` | User: `masar_dev`, DB: `masar` |

### 5. Database Migrations

`docker compose up -d` applies EF Core migrations on startup (`Database__MigrateOnStartup=true`), then loads the catalogue snapshot from [`seed/`](seed/README.md) (`Database__SeedOnStartup=true`, mounted read-only at `/seed`).

Seeding is idempotent, so restarts change nothing, and it never runs in Production, where the deploy workflow seeds as its own step. To run migrations manually from the host:

```bash
dotnet ef database update --project src/backend/src/Masar.Infrastructure --startup-project src/backend/src/Masar.Api
```

---

## Working agreements

- **Branches:** `main` is protected. Work on `feat/<slice>-<short-name>`, `fix/…`, `docs/…`.
- **Pull requests:** at least one review before merge. No direct pushes to `main`.
- **Definition of Done:** see [08 — Plan](docs/08-plan-and-timeline.md#6-definition-of-done). A feature is not
  done until it is deployed to staging, covered by tests, and reachable from the UI.
- **Documentation is part of the change.** If a PR alters behaviour described in `docs/`, it updates `docs/`.
- **Verify documentation before pushing:**

  ```bash
  python3 scripts/check-links.py .          # relative links and heading anchors
  npm i --no-save mermaid@11 jsdom
  node scripts/check-mermaid.mjs .          # every mermaid block parses
  npx markdownlint-cli2 "**/*.md"           # formatting
  ```

  All three also run in CI on every pull request.
- **Terminology:** use the [Glossary](docs/11-glossary.md). Do not invent synonyms for `skill`, `gap`, `track`, or `readiness`.
- **Secrets never enter the repository.** Use environment variables and the deployment provider's secret store.

---

*Masar — Graduation Project, Department of Computer Science, Faculty of Computers & Informatics,
Suez Canal University. Supervised by Dr. Hend Shabaan.*
