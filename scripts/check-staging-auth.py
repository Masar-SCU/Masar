"""Verify Masar refresh cookies on staging in an isolated Chrome profile."""

import sys
from getpass import GetPassWarning, getpass
from http.cookies import CookieError, SimpleCookie
from warnings import simplefilter

from playwright.sync_api import BrowserContext, Error, Page, Response, sync_playwright

WEB = "https://masar.megahed.tech"
AUTH = "https://api.masar.megahed.tech/api/auth"


def post(
    page: Page, endpoint: str, expected: int, body: dict | None = None
) -> Response:
    print(f"Checking {endpoint}...")
    url = f"{AUTH}/{endpoint}"
    # JavaScript cannot read Set-Cookie. Capture the POST, skipping CORS preflight.
    with page.expect_response(
        lambda r: r.url == url and r.request.method == "POST", timeout=60000
    ) as pending:
        page.evaluate(
            """async ({url, body}) => {
                const headers = {'X-Masar-Client': 'web'};
                if (body) headers['Content-Type'] = 'application/json';
                await fetch(url, {
                    method: 'POST', credentials: 'include', redirect: 'error', headers,
                    signal: AbortSignal.timeout(60000),
                    body: body ? JSON.stringify(body) : undefined
                });
            }""",
            {"url": url, "body": body},
        )
    response = pending.value
    if response.status != expected:
        raise SystemExit(f"{endpoint}: expected HTTP {expected}, got {response.status}")
    print(f"{endpoint}: HTTP {response.status}")
    return response


def check_token_response(response: Response) -> None:
    try:
        data = response.json()
    except ValueError:
        raise SystemExit("Invalid JSON in authentication response.") from None
    if not isinstance(data, dict):
        raise SystemExit("Expected a JSON object in authentication response.")
    if "refreshToken" in data:
        raise SystemExit("Unexpected refreshToken in the JSON response.")
    token = data.get("accessToken")
    if not isinstance(token, str) or not token.strip():
        raise SystemExit("Missing or invalid accessToken.")
    expiry = data.get("expiresIn")
    if type(expiry) is not int or expiry <= 0:
        raise SystemExit("Expected a positive integer for expiresIn.")
    role = data.get("role")
    if not isinstance(role, str) or role.lower() not in {"student", "advisor", "admin"}:
        raise SystemExit("Missing or invalid role.")

    # A browser may report Lax even when the server omitted SameSite.
    headers = [
        value
        for value in response.header_values("set-cookie")
        if value.startswith("refreshToken=")
    ]
    if len(headers) != 1:
        raise SystemExit("Expected one refreshToken Set-Cookie header.")
    try:
        cookie = SimpleCookie(headers[0]).get("refreshToken")
    except CookieError:
        raise SystemExit("Invalid refresh cookie header.") from None
    if not cookie or cookie["samesite"].lower() != "lax":
        raise SystemExit("The refresh cookie must explicitly set SameSite=Lax.")


def refresh_cookie(context: BrowserContext) -> str | None:
    cookies = [c for c in context.cookies() if c["name"] == "refreshToken"]
    if not cookies:
        return None
    if len(cookies) != 1:
        raise SystemExit("Expected a single refresh cookie.")
    cookie = cookies[0]
    if not (
        cookie["httpOnly"]
        and cookie["secure"]
        and cookie["sameSite"] == "Lax"
        and cookie["path"] == "/api/auth"
        and cookie["value"]
    ):
        raise SystemExit("Unexpected refresh cookie attributes.")
    return cookie["value"]


def check_session(page: Page, email: str, password: str):
    response = page.goto(WEB, timeout=60000)
    if not response or not response.ok or page.evaluate("location.origin") != WEB:
        raise SystemExit("Could not load the expected Masar web origin.")

    login = post(page, "login", 200, {"email": email, "password": password})
    try:
        check_token_response(login)
        initial = refresh_cookie(page.context)
        if not initial:
            raise SystemExit("Login did not set a refresh cookie.")
        check_token_response(post(page, "refresh", 200))
        rotated = refresh_cookie(page.context)
        if not rotated or rotated == initial:
            raise SystemExit("Refresh did not rotate the cookie.")
    finally:
        # Cleanup must not mask a failed login or refresh check.
        already_failed = sys.exception() is not None
        try:
            post(page, "logout", 204)
        except (SystemExit, Error) as exc:
            if not already_failed:
                raise
            detail = str(exc) if isinstance(exc, SystemExit) else "browser error"
            print(f"Warning: logout also failed ({detail}).", file=sys.stderr)

    if refresh_cookie(page.context) is not None:
        raise SystemExit("Logout did not remove the refresh cookie.")

    for token in (rotated, initial):
        page.context.add_cookies(
            [
                {
                    "name": "refreshToken",
                    "value": token,
                    "domain": "api.masar.megahed.tech",
                    "path": "/api/auth",
                    "httpOnly": True,
                    "secure": True,
                    "sameSite": "Lax",
                }
            ]
        )
        post(page, "refresh", 401)
    print("PASS: refresh cookie settings, rotation and logout verified.")


def main():
    simplefilter("error", GetPassWarning)
    email = input("Test account email: ").strip()
    password = getpass("Test account password: ")
    if not email or not password:
        raise SystemExit("A verified test account is required.")

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(channel="chrome")
        try:
            context = browser.new_context(service_workers="block")
            check_session(context.new_page(), email, password)
        finally:
            browser.close()


if __name__ == "__main__":
    try:
        main()
    except GetPassWarning:
        raise SystemExit(
            "Use a terminal that supports hidden password input."
        ) from None
    except Error:
        raise SystemExit(
            "Browser check failed. Check Chrome, site availability, HTTPS and CORS."
        ) from None
