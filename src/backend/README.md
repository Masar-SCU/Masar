# Masar — Backend baseline

Clean architecture: `Masar.Domain` ← `Masar.Application` ← (`Masar.Infrastructure`, `Masar.Api`).
Postgres via `pgvector/pgvector`. Auth is fully implemented per `07-api-contract.md` §3.

Targets **.NET 10** (LTS, supported through November 2028). .NET 9 is STS and reaches end of
support November 10, 2026 — with this project running through May 2027, .NET 10 was the only
version that stays supported for the whole timeline. `dotnet --version` should report `10.x`.

## 1. Start Postgres

```bash
docker compose up -d
```

This exposes Postgres on `localhost:5433` (see `docker-compose.yml`). The connection string lives
in `appsettings.Development.json` only — deliberately absent from the base `appsettings.json`, so a
staging/production deployment with no connection string configured fails fast at startup instead of
silently working against nothing.

## 2. Set the JWT secret (never committed)

```bash
cd src/Masar.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "replace-with-a-long-random-string-at-least-32-chars"
```

`Jwt:Issuer`, `Jwt:Audience` and the token lifetimes already have defaults in `appsettings.json`.

## 3. Create the database schema

With the `dotnet-ef` tool installed (`dotnet tool install --global dotnet-ef` if you don't have it),
from the repo root:

```bash
dotnet ef database update \
  --project src/Masar.Infrastructure \
  --startup-project src/Masar.Api
```

The `InitialCreate` migration (creating `users` and `refresh_tokens`) is already committed — you're
just applying it, not generating a new one.

## 4. Run

```bash
dotnet build
dotnet run --project src/Masar.Api
```

Swagger opens at `/swagger`. Try the flow in order:

1. `POST /api/auth/register` — in Development, `ConsoleEmailSender` logs the verification link
   (outside Development it never logs tokens or addresses). Look for a line like:
   `[DEV EMAIL] Verification link for you@example.com: http://localhost:5173/verify-email?token=...`
   Only the SHA-256 hash of the token is stored, and it expires after 24 hours.
2. `POST /api/auth/verify-email` with that token. `POST /api/auth/resend-verification` issues a
   new one (always `202`, whether or not the address exists).
3. `POST /api/auth/login` — returns `{ accessToken, expiresIn, role }` and sets the refresh token
   as an `HttpOnly` cookie scoped to `/api/auth`. It is never in a response body.
4. `POST /api/auth/refresh` (header `X-Masar-Client: web`, cookie sent automatically) — rotates
   the cookie; the old value stops working immediately.
5. `POST /api/auth/logout` (header `X-Masar-Client: web`) — revokes the session and clears the cookie.
6. `POST /api/auth/forgot-password` → `POST /api/auth/reset-password { token, newPassword }` —
   one-hour, single-use reset; revokes every session. `PUT /api/auth/password` changes the
   password for a signed-in user and revokes all other sessions. New passwords are capped at
   72 UTF-8 bytes (72 ASCII or 36 Arabic characters) because BCrypt ignores anything longer.
7. `DELETE /api/auth/account` (with `Authorization: Bearer <accessToken>`) — schedules deletion,
   returns 202. Login and refresh reject the account immediately; `AccountPurgeService` hard-deletes
   it 30 days later (NFR-08). Password change and account deletion share a limit of 5 wrong
   passwords per 15 minutes per user; `reset-password` allows 10 requests per 15 minutes per IP.

`GET /api/meta` returns the version handshake. Any `/api/roadmap*` call returns `410 Gone` with
`Link: </api/path>; rel="successor-version"`.

### Auth & email configuration

| Setting | Default | Notes |
| :--- | :--- | :--- |
| `Email__Provider` | `Console` | `Brevo` sends real email (OD-9). Startup fails if Brevo is chosen without the three settings below. |
| `Email__ApiKey` | — | **Secret.** Brevo API key; store via user-secrets or the host's secret store. |
| `Email__FromAddress` | — | Sender address verified in Brevo. |
| `Email__AppBaseUrl` | `http://localhost:5173` (dev) | Frontend origin for the `/verify-email` and `/reset-password` links. |
| `Auth__RefreshCookie__SameSite` | `Lax` | Set `None` when the SPA and API are on different sites, e.g. separate `*.azurecontainerapps.io` apps (R-26). Requires `Secure=true`. |
| `Auth__RefreshCookie__Secure` | `true` | |
| `AccountPurge__Enabled` / `AccountPurge__Interval` | `true` / `06:00:00` | The purge runs about 30 s after startup and then on this interval. |
| `MASAR_DEMO_MODE` | `false` | Reported as `demoMode` by `/api/meta`. |

## What this PR proves

- `User` and `RefreshToken` entities, mapped via EF Core configurations, with a committed
  `InitialCreate` migration.
- All six auth endpoints from `07-api-contract.md` §3: register, login, refresh, logout,
  verify-email, delete account.
- Refresh token rotation: single-use, hashed at rest (SHA-256), reuse of an already-rotated token
  is rejected rather than silently accepted.
- Passwords hashed with BCrypt, never stored or logged in plaintext.
- The contract's error envelope (§2) is now enforced consistently everywhere a response can fail —
  not just thrown `ApiException`s, but `[ApiController]`'s own automatic model-binding failures too
  (`ConfigureApiBehaviorOptions` in `Program.cs`), with validation field names camelCased to match
  the rest of the contract.
- NFR-08 (privacy): no verification tokens in logs, HSTS enabled outside Development, accounts
  scheduled for deletion are rejected at login and refresh immediately.
- Unit tests for the domain entities (`User`, `RefreshToken`) and the auth command handlers
  (`Register`, `Login`, `Refresh`), the latter against faked repository/service interfaces — no
  database or HTTP involved.

## What's deliberately not here yet

- **Frontend pages for email links.** Emails link to `/verify-email?token=` and
  `/reset-password?token=` on the SPA; those routes still need to be built.
- **True per-account rate limiting.** Login's rate limit is IP-partitioned, not
  per-account — the latter needs the email out of the request body, which means enabling body
  buffering ahead of the rate limiter.
- Everything past auth: profile, catalogue, gap analysis, roadmap, mentor.

## Layer cheat sheet

| Change you want to make                    | File(s) to touch                                                                                                                                                     |
| ------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| New entity / business rule                 | `Masar.Domain/Entities/`                                                                                                                                             |
| New table / EF mapping                     | `Masar.Infrastructure/Persistence/Configurations/` + a migration                                                                                                     |
| New endpoint                               | `Masar.Api/Controllers/` — thin: parse request → send command → map result                                                                                           |
| New use case                               | `Masar.Application/Feature/Commands\|Queries/` — command/query + validator + handler                                                                                 |
| New external dependency (email, JWT, etc.) | Define the interface in `Masar.Application/Common/Interfaces/`, implement it in `Masar.Infrastructure`, register it in `Masar.Infrastructure/DependencyInjection.cs` |
