# Scripts

The [docs workflow](../.github/workflows/docs.yml) runs the link and Mermaid checks.
Run the staging check manually after deploying the API.

## `check-links.py`

Validates every relative Markdown link and heading anchor. No dependencies beyond Python 3.

```bash
python3 scripts/check-links.py .
```

Catches the failure mode that matters most in a 23-file documentation set: a link that breaks silently
when a heading is renamed. GitHub gives no warning — the link just lands at the top of the page.

## `check-mermaid.mjs`

Parses every ```mermaid block and fails on any syntax error.

```bash
npm i --no-save mermaid@11 jsdom
node scripts/check-mermaid.mjs .
```

Uses `mermaid.parse()` rather than `mermaid-cli`, deliberately: `mermaid-cli` renders through headless
Chrome, which needs a ~150 MB browser download and takes minutes. Parsing catches exactly the errors
that matter — a diagram rendering as a red error box on GitHub — in about a second.

## Run both before pushing documentation changes

```bash
python3 scripts/check-links.py . && node scripts/check-mermaid.mjs .
```

Also worth running, if `markdownlint-cli2` is available:

```bash
npx markdownlint-cli2 "**/*.md"
```

## `check-staging-auth.py`

Use a verified test account on the deployed Masar site. The check needs Python 3.12,
Playwright and an installed Google Chrome. Run it from the repository root in a virtual environment.

```bash
python -m pip install "playwright>=1.50,<2"
python scripts/check-staging-auth.py
```

Enter the test email and password at the prompts. The script opens a fresh browser session
at `https://masar.megahed.tech` and sends requests to `https://api.masar.megahed.tech`.
For login and refresh, it checks `accessToken`, `expiresIn` and `role` and rejects a
`refreshToken` in the JSON response. It checks that the server sets `SameSite=Lax`
explicitly and that Chrome stores the cookie with the expected flags and path.
It also verifies rotation, cookie removal on logout and a `401` on the next refresh.
The script does not save the session.

Record the deployed revision and the result in the PR. Keep passwords, tokens and cookie values private.
