"""UC-12 Chromium mock-API contract test; no real provider, data or persistence."""
import argparse
from urllib.parse import parse_qs, urlsplit
from playwright.sync_api import sync_playwright, expect


def verify(browser, base, width):
    page = browser.new_page(viewport={"width": width, "height": 800})
    actor = "fixture-learner"
    writes = []
    senses = [
        {"entryId": "00000000-0000-0000-0000-000000000001", "displayTerm": "Mivora",
         "meaning": "Synthetic sense one", "partOfSpeech": "noun", "ipa": "/mɪˈvɔːrə/",
         "example": None, "source": "UC12 synthetic fixture", "licenseCode": "TEST-ONLY",
         "attribution": "EStudy UC12 test authors", "audio": None},
        {"entryId": "00000000-0000-0000-0000-000000000002", "displayTerm": "Mivora",
         "meaning": "Synthetic sense two", "partOfSpeech": "verb", "ipa": None,
         "example": None, "source": "UC12 synthetic fixture", "licenseCode": "TEST-ONLY",
         "attribution": "EStudy UC12 test authors", "audio": None},
    ]
    profile = {"level": "A1", "goal": "Travel", "accent": "US", "dailyMinutes": 15,
               "timeZoneId": "UTC", "leaderboardDisplayMode": "Anonymous",
               "leaderboardDisplayName": None, "revision": "fixture-rev",
               "updatedAt": "2026-12-03T00:00:00Z"}

    def mock(route):
        nonlocal actor
        request = route.request
        url = urlsplit(request.url)
        path = url.path.removeprefix("/api/v1")
        if path.startswith(("/dictionary", "/vocabulary")) and request.method != "GET":
            writes.append(path)
            route.fulfill(status=500)
        elif path == "/auth/me":
            route.fulfill(json={"id": actor, "permissions": []}) if actor else route.fulfill(status=401)
        elif path == "/profile/me":
            route.fulfill(json={"accountId": actor, "profile": profile})
        elif path == "/auth/csrf":
            route.fulfill(json={"token": "fixture"})
        elif path == "/auth/logout":
            actor = None
            route.fulfill(status=204)
        elif path == "/catalog":
            route.fulfill(json={"items": [], "total": 0, "page": 1, "pageSize": 30, "totalPages": 0})
        elif path == "/enrollments":
            route.fulfill(json=[])
        elif path == "/dictionary":
            assert actor is not None
            params = parse_qs(url.query)
            assert params["limit"] == ["20"]
            q = params["q"][0].strip().lower()
            if q == "unavailable":
                route.fulfill(status=503, json={"title": "Dictionary source is unavailable.", "code": "dictionary.unavailable"})
            elif q == "!":
                route.fulfill(status=400, json={"title": "Enter a supported word.", "code": "dictionary.invalid_query"})
            else:
                route.fulfill(json={"items": senses if q == "mi" else [], "hasMore": q == "mi"})
        elif path.startswith("/dictionary/"):
            sense = next(s for s in senses if s["entryId"] == path.split("/")[-1])
            route.fulfill(json=sense)
        else:
            route.fulfill(status=404)

    page.route("**/api/v1/**", mock)
    page.goto(base)
    dictionary = page.get_by_role("region", name="Từ điển")
    expect(dictionary).to_be_visible()

    def search(query):
        dictionary.get_by_label("Tra từ").fill(query)
        dictionary.get_by_role("button", name="Tra cứu", exact=True).click()

    search(" MI ")
    expect(dictionary.get_by_role("button", name="Mivora — Synthetic sense one")).to_be_visible()
    expect(dictionary.get_by_role("button", name="Mivora — Synthetic sense two")).to_be_visible()
    expect(dictionary.get_by_text("Chỉ hiển thị tối đa 20 nghĩa.", exact=False)).to_be_visible()
    dictionary.get_by_role("button", name="Mivora — Synthetic sense one").click()
    expect(dictionary.get_by_text("IPA: /mɪˈvɔːrə/")).to_be_visible()
    expect(dictionary.get_by_text("Chưa có audio.", exact=False)).to_be_visible()
    expect(dictionary.get_by_text("EStudy UC12 test authors", exact=False)).to_be_visible()
    expect(dictionary.get_by_role("button", name="Lưu vào kho từ")).to_be_disabled()
    dictionary.get_by_role("button", name="Mivora — Synthetic sense two").click()
    expect(dictionary.get_by_text("Chưa có IPA.", exact=False)).to_be_visible()
    search("missing")
    expect(dictionary.get_by_text("Không tìm thấy từ phù hợp.")).to_be_visible()
    expect(dictionary.get_by_role("button", name="Lưu vào kho từ")).not_to_be_visible()
    search("!")
    expect(dictionary.get_by_role("alert")).to_have_text("Enter a supported word.")
    search("unavailable")
    expect(dictionary.get_by_role("alert")).to_have_text("Dictionary source is unavailable.")
    expect(dictionary.get_by_text("Không tìm thấy từ phù hợp.")).not_to_be_visible()
    page.get_by_role("button", name="Đăng xuất").click()
    expect(dictionary).not_to_be_visible()
    assert writes == [], "Draft UI must not post to an unapproved save contract"
    page.close()
    print(f"PASS: UC12 mock search/detail/no-result/fallback/invalid/unavailable/save blocked/logout at {width}px")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-url", default="http://127.0.0.1:4173")
    args = parser.parse_args()
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (320, 768, 1280):
            verify(browser, args.base_url, width)
        browser.close()
