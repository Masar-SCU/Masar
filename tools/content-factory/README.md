# Content Factory

Run from the repository root with Python 3.12.

```bash
python -m pip install -r tools/content-factory/requirements.txt
python tools/content-factory/cli.py validate
python tools/content-factory/cli.py build
```

The [SQL pilot](../../content/sql-fundamentals/unit.outline.yaml) uses this layout.

```text
content/<unit-slug>/unit.outline.yaml
content/<unit-slug>/atoms/<atom-slug>.json
```

Both authoring file types support JSON, YAML and YML. Unit outlines define the
content version and the ordered list of atom objectives. Unit prerequisites
reference unit slugs. Atom prerequisites reference globally unique atom slugs
and can cross unit boundaries. Both graphs reject missing prerequisites and
cycles. Approved atoms must have approved prerequisites.

Use [the schemas](schemas/) for required fields and exercise answer shapes.
Atom summaries and key concepts are authoring fields. The SPA uses
`contentMd` for the lesson body. The `exercises` array is for formative
practice. Keep checkpoint and placement exercises out of these source files
because the formative answer keys are public. Student-facing HTTP(S) links
must match a verified documentation URL in [the allowlist](official-urls.json).
The validation and build commands work offline after dependency installation.

`build` prints each canonical `bundleUrl` on its own line after writing
the JSON under `src/frontend/public/content/`. Vite copies it to
`dist/content/`. The filename contains the first eight hex digits of the
file's SHA-256 digest, as used by the frontend contract checks.
Only approved atoms appear in bundles. A unit with zero approved atoms produces
no bundle. The deploy workflow compiles a fresh checkout before building the
web image. Use `--content-dir` to validate another catalogue and
`--output-dir` to build into a scratch directory.

Run the build command above before starting a SQL lesson in local mock mode.
The mock path and unit details can be browsed before building. They omit the SQL
pilot's `bundleUrl` until a valid entry is available in the index.
Look up `sql-fundamentals` in `/content/v1/manifest.json` on the web origin,
then fetch the returned URL. Each version has its own index. Clients revalidate
the index and can cache hashed bundles for a year. The mock path, unit detail
and lesson session use the index for the pilot.

Each atom takes 3–8 minutes. Both the summary and lesson body allow up to 150
whitespace-separated words each. Reorder exercises have 4–6 tokens with unique
IDs. Spot-the-defect exercises have 4–8 nonblank lines and use 1-based line
numbers. Fill-in-the-blank keys have one zero-based token index per `___`.

Run the same checks as Content CI locally.

```bash
python -m pip install -r tools/content-factory/requirements-dev.txt
ruff check tools/content-factory
python -m pytest tools/content-factory
```
