# 16 — Masar Operations Runbook

## Transactional email

1. Coordinate the sender and a test registration with the backend owner (@Eldax23).
2. Verify the intended From address in Brevo. Authenticate its sending domain if
   Brevo requires it. Generate a transactional API key in the project account.
3. In GitHub **Settings → Secrets and variables → Actions**, store the key as
   the repository secret `BREVO_API_KEY`. Set the verified sender address as
   the repository variable `BREVO_FROM_ADDRESS`.
4. Run **Deploy to Azure Container Apps** after those settings are present.
   The deployment wires the key as an Azure Container Apps secret reference
   and uses the live frontend origin for verification and reset links.
5. Register with a controlled test inbox. Verify that the message arrives, the
   link opens Masar on the frontend domain, and the account can log in after
   verification. Check Brevo's transactional log if delivery fails.

## Rotate deployment secrets

Every run of **Deploy to Azure Container Apps** re-applies the `masar-api`
secrets (`DATABASE_URL`, `JWT_SECRET`, `AI_SERVICE_KEY`, `BREVO_API_KEY`), the
`masar-ai` secret (`AI_SERVICE_KEY`) and `AiService__BaseUrl`, then starts a new
revision of each app. No manual `az` commands are needed.

1. Update the secret in GitHub **Settings → Secrets and variables → Actions**.
   When rotating `DATABASE_URL`, update `DATABASE_URL_UNPOOLED` to the same
   database at the same time: migrations and seeding use the direct URL.
2. Run **Deploy to Azure Container Apps** on `main`.
3. Check that the smoke test passes and that `/api/ready` reports `status`
   as `ready` and `database` as `ok`. `aiService` and `contentHost` report
   `unchecked` because no readiness check covers them, so this step does not
   verify the new `AI_SERVICE_KEY`.

A new `JWT_SECRET` invalidates every issued access token. Refresh tokens are
stored in the database, not signed, so clients get a new access token on their
next refresh. A new `AI_SERVICE_KEY` reaches `masar-ai` a moment before
`masar-api`, so AI calls can be rejected until the new API revision is live.

## Verify the weekly Neon backup

The repository is public, so any signed-in GitHub user can download workflow
artifacts. The workflow therefore encrypts each dump with a passphrase before
uploading it, and it fails rather than upload an unencrypted dump.

1. Confirm that `DATABASE_URL_UNPOOLED` is configured with the direct Neon
   connection URI for the deployed database.
2. Confirm that the repository secret `BACKUP_PASSPHRASE` is set. Generate it
   once with `openssl rand -base64 32` (a single line) and keep a copy in the
   team's password manager: GitHub cannot reveal a secret, and without the
   passphrase no backup can be restored. For a routine rotation, keep the
   previous passphrase in the password manager until the backups made with it
   expire after 60 days. If the passphrase leaks, rotate it and delete the
   affected artifacts from the Actions runs; copies already downloaded can
   still be decrypted with the old passphrase.
3. Open **Actions → Database Backup**, choose **Run workflow** on `main`, and
   verify that the run succeeds and publishes a `database-backup-*` artifact.
4. Download and unzip the artifact in a private workspace. It contains
   `masardb_backup_*.sql.gz.gpg`. Check that it decrypts with
   `gpg --decrypt -- <file> | gzip -t`. Treat the decrypted dump as production
   data and keep it within approved storage.

## Rehearse a restore in Neon

Use Bash with the [Neon CLI](https://neon.com/docs/cli/install)
authenticated and a PostgreSQL client at least as recent as the dump's
`pg_dump` version. The commands use a temporary schema-only branch and a new
database on it. Close out the rehearsal by deleting that branch even if a
restore or verification step fails.

1. Set the project ID and production parent branch ID, then create the
   temporary branch. Save the returned branch identity with the run evidence.

   ```bash
   NEON_PROJECT_ID='<project-id>'
   PRODUCTION_BRANCH='<production-branch-id>'
   RESTORE_BRANCH="masar-restore-$(date -u +%Y%m%d-%H%M%S)-$$"
   neon branches create --project-id "$NEON_PROJECT_ID" \
     --parent "$PRODUCTION_BRANCH" --name "$RESTORE_BRANCH" \
     --schema-only --no-secrets
   ```

2. Confirm the new branch and use its returned ID below. Choose an existing
   branch role that can own the rehearsal database and install required
   extensions. Create an empty database on that branch, then capture its
   direct URI without printing it.

   ```bash
   RESTORE_BRANCH_ID='<new-restore-branch-id>'
   RESTORE_ROLE='<rehearsal-database-owner>'
   neon branches get "$RESTORE_BRANCH_ID" --project-id "$NEON_PROJECT_ID"
   neon databases create --project-id "$NEON_PROJECT_ID" \
     --branch "$RESTORE_BRANCH_ID" --name masar_restore_check --owner-name "$RESTORE_ROLE"
   RESTORE_URL="$(neon connection-string "$RESTORE_BRANCH_ID" \
     --project-id "$NEON_PROJECT_ID" --database-name masar_restore_check --role-name "$RESTORE_ROLE")"
   ```

3. Decrypt and restore the SQL dump using `gpg` and `psql`. Replace the
   example filename with the file downloaded from the successful run. `gpg`
   prompts for `BACKUP_PASSPHRASE`. The first pass checks the whole backup
   before `psql` starts: `gpg` and `gzip` report a corrupt or truncated file
   only after streaming its contents, by which time `psql` could already have
   committed a partial restore.

   ```bash
   (
     set -euo pipefail
     : "${RESTORE_URL:?Set the URI for the empty rehearsal database first}"
     dump='masardb_backup_YYYYMMDD_HHMMSS.sql.gz.gpg'
     test -s "$dump"
     gpg --decrypt -- "$dump" | gzip -t
     gpg --decrypt -- "$dump" | gzip -dc | psql -X --dbname="$RESTORE_URL" \
       --set=ON_ERROR_STOP=1 --single-transaction --file=-
     psql -X --dbname="$RESTORE_URL" --set=ON_ERROR_STOP=1 \
       -c 'SELECT COUNT(*) FROM public.users;' \
       -c 'SELECT COUNT(*) FROM public.refresh_tokens;' \
       -c 'SELECT COUNT(*) FROM public."__EFMigrationsHistory";'
   )
   ```

4. Record the Actions run link, artifact byte count, UTC date, the names of
   the verified tables, and the restore outcome. Check that the migration
   history contains the expected migrations. Omit student rows, credentials,
   and the dump from that evidence.
5. Verify the branch ID matches the temporary branch created above, delete it,
   and confirm it disappears from the branch list. Remove the local dump
   according to the team's backup policy.

   ```bash
   neon branches delete "$RESTORE_BRANCH_ID" --project-id "$NEON_PROJECT_ID"
   neon branches list --project-id "$NEON_PROJECT_ID"
   unset RESTORE_URL
   ```

## Switch demo mode on and off

The API reports `demoMode` in `GET /api/meta`. Compose defaults to `false` when
`MASAR_DEMO_MODE` is unset or empty. The flag alone does not load demo data.

### Local Compose

Start with the local stack running. Run the following commands in Bash from
the repository root. Compose recreates only the API when the flag changes.
A restart alone keeps the old value. The checks run inside the API container
so they work with any host port.

Before the demo, enable the flag and confirm that `demoMode` is `true`.

```bash
MASAR_DEMO_MODE=true docker compose up -d --no-deps --no-build --wait api &&
  docker compose exec -T api curl -fsS http://localhost:8080/api/meta
```

The inline override lasts for one command. The container keeps the setting
until it is recreated. After the demo, remove any `MASAR_DEMO_MODE=true`
entry from the local `.env` or change it to `false`. Clear any shell override,
switch the API back and confirm that `demoMode` is `false`.

```bash
unset MASAR_DEMO_MODE
docker compose up -d --no-deps --no-build --wait api &&
  docker compose exec -T api curl -fsS http://localhost:8080/api/meta
```

### Staging

`rg-masar-de` currently hosts a single `masar-api` instance (no separate
staging and production apps). If a separate production instance is added
later, apply this toggle only on staging. Record whether `MASAR_DEMO_MODE`
is absent or set to `false`. Set it to `true` and wait for the new
revision to serve traffic. Confirm that `GET /api/meta` returns `demoMode`
set to `true`.

`deploy-azure.yml` updates `masar-api` with `--set-env-vars` without
specifying `MASAR_DEMO_MODE`, so a manual `MASAR_DEMO_MODE=true` persists
across deployments. After the demo, set it back to `false` or, if it was
originally absent, remove it with `--remove-env-vars MASAR_DEMO_MODE`.
Wait for the restored revision and verify that `demoMode` is `false` again.

## Warm up before a demo

Run **Actions → Pre-demo Warm-up → Run workflow** just before the session.
Check that both steps pass. The job calls the public API health and readiness
endpoints and loads the frontend home page. Azure continues to scale to zero
after idle periods.
