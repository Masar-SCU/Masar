"""Verify Masar refresh cookies on staging in an isolated Chrome profile."""

from getpass import GetPassWarning, getpass
from warnings import simplefilter

from playwright.sync_api import BrowserContext, Error, Page, sync_playwright

WEB = "https://masar.megahed.tech"
AUTH = "https://api.masar.megahed.tech/api/auth"


def post(page: Page, endpoint: str, expected: int, body: dict | None = None):
    print(f"Checking {endpoint}...")
    status = page.evaluate(
        """async ({url, body}) => {
            const headers = {'X-Masar-Client': 'web'};
            if (body) headers['Content-Type'] = 'application/json';
            const response = await fetch(url, {
                method: 'POST', credentials: 'include', redirect: 'error', headers,
                signal: AbortSignal.timeout(60000),
                body: body ? JSON.stringify(body) : undefined
            });
            return response.status;
        }""",
        {"url": f"{AUTH}/{endpoint}", "body": body},
    )
    if status != expected:
        raise SystemExit(f"{endpoint}: expected HTTP {expected}, got {status}")
    print(f"{endpoint}: HTTP {status}")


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

    post(page, "login", 200, {"email": email, "password": password})
    try:
        initial = refresh_cookie(page.context)
        if not initial:
            raise SystemExit("Login did not set a refresh cookie.")
        post(page, "refresh", 200)
        rotated = refresh_cookie(page.context)
        if not rotated or rotated == initial:
            raise SystemExit("Refresh did not rotate the cookie.")
    finally:
        post(page, "logout", 204)

    if refresh_cookie(page.context) is not None:
        raise SystemExit("Logout did not remove the refresh cookie.")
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
