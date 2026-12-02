"""Chromium UC03 mock API acceptance at mobile/tablet/desktop widths."""
import argparse
from urllib.parse import urlsplit
from playwright.sync_api import sync_playwright, expect


def verify(browser, base, width):
    page = browser.new_page(viewport={"width": width, "height": 800}, timezone_id="Asia/Ho_Chi_Minh")
    actor = "A"
    profiles = {"A": None, "B": None}
    writes, held = [], []
    hold_save = False

    def mock(route):
        nonlocal actor
        path = urlsplit(route.request.url).path.removeprefix("/api/v1")
        if path == "/auth/csrf":
            route.fulfill(json={"token": "fixture"})
        elif path == "/auth/me":
            route.fulfill(json={"id": actor, "permissions": []}) if actor else route.fulfill(status=401)
        elif path == "/profile/options":
            route.fulfill(json={"levels": ["A1", "A2", "B1", "B2", "C1", "C2"], "accents": ["US", "UK"],
                                "timeZones": ["Asia/Ho_Chi_Minh", "Europe/London", "UTC"], "placementTestAvailable": False})
        elif path == "/profile/me" and route.request.method == "GET":
            route.fulfill(json={"accountId": actor, "profile": profiles[actor]})
        elif path == "/profile/me":
            body = route.request.post_data_json
            assert body["expectedAccountId"] == actor
            writes.append(body)
            updated = {k: v for k, v in body.items() if k != "expectedAccountId"}
            updated.update(revision="revision-" + str(len(writes)), updatedAt="2026-12-03T00:00:00Z")
            profiles[actor] = updated
            if hold_save:
                held.append((route, {"accountId": actor, "profile": updated}))
            else:
                route.fulfill(json={"accountId": actor, "profile": updated})
        elif path == "/auth/logout":
            actor = None
            route.fulfill(status=204)
        elif path == "/auth/login":
            actor = "B"
            route.fulfill(status=204)
        elif path == "/catalog":
            route.fulfill(json={"items": [], "total": 0, "page": 1, "pageSize": 30, "totalPages": 0})
        elif path == "/enrollments":
            assert profiles[actor] is not None
            route.fulfill(json=[])
        else:
            route.fulfill(status=404)

    page.route("**/api/v1/**", mock)
    page.goto(base)
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    expect(page.get_by_role("heading", name="Catalog")).not_to_be_visible()
    expect(page.get_by_role("button", name="Tiếp tục")).to_be_disabled()
    page.get_by_role("button", name="Tôi chưa biết trình độ của mình").click()
    expect(page.get_by_text("Bài kiểm tra đầu vào tổng quát đang được chuẩn bị", exact=False)).to_be_visible()
    page.get_by_role("radio", name="B2 — Trung cấp cao").check()
    page.get_by_role("button", name="Tiếp tục").click()
    page.get_by_role("radio", name="Mục tiêu khác").check()
    page.get_by_label("Nhập mục tiêu").fill("My private goal")
    page.get_by_role("button", name="Quay lại").click()
    expect(page.get_by_role("radio", name="B2 — Trung cấp cao")).to_be_checked()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_label("Nhập mục tiêu")).to_have_value("My private goal")
    page.get_by_role("button", name="Tiếp tục").click()
    page.get_by_role("radio", name="British English").check()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_label("Số phút mỗi ngày")).to_have_value("15")
    expect(page.get_by_label("Múi giờ")).to_have_value("Asia/Ho_Chi_Minh")
    page.get_by_label("Số phút mỗi ngày").fill("4")
    expect(page.get_by_role("button", name="Tiếp tục")).to_be_disabled()
    page.get_by_label("Số phút mỗi ngày").fill("60")
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_role("radio", name="Hiển thị tên")).to_be_checked()
    page.get_by_role("radio", name="Ẩn danh").check()
    page.get_by_role("button", name="Tiếp tục").click()
    expect(page.get_by_text("My private goal", exact=True)).to_be_visible()
    page.get_by_role("button", name="Bắt đầu học").click()
    expect(page.get_by_role("heading", name="Catalog")).to_be_visible()
    assert writes[0]["revision"] is None and writes[0]["leaderboardDisplayMode"] == "Anonymous"
    page.get_by_role("button", name="Cài đặt", exact=True).click()
    expect(page.get_by_role("heading", name="Cài đặt học tập")).to_be_visible()
    expect(page.get_by_label("Số phút mỗi ngày")).to_have_value("60")
    page.get_by_label("Số phút mỗi ngày").fill("30")
    hold_save = True
    with page.expect_request("**/api/v1/profile/me"):
        page.get_by_role("button", name="Lưu cài đặt").click()
    expect(page.get_by_role("button", name="Đang lưu…")).to_be_disabled()
    page.get_by_role("button", name="Đăng xuất").click()
    page.get_by_role("button", name="Đăng nhập", exact=True).click()
    dialog = page.get_by_role("dialog")
    dialog.get_by_label("Email", exact=True).fill("b@example.test")
    dialog.get_by_label("Mật khẩu", exact=True).fill("Aa1!test")
    dialog.locator("form").get_by_role("button", name="Đăng nhập", exact=True).click()
    expect(page.get_by_role("heading", name="Thiết lập hồ sơ học tập")).to_be_visible()
    assert held
    for route, value in held:
        route.fulfill(json=value)
    expect(page.get_by_role("radio", name="B2 — Trung cấp cao")).not_to_be_checked()
    expect(page.get_by_role("heading", name="Catalog")).not_to_be_visible()
    assert profiles["B"] is None and writes[-1]["expectedAccountId"] == "A"
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
    page.close()
    print(f"PASS: onboarding, placement placeholder, settings, stale account isolation at {width}px")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base-url", default="http://127.0.0.1:4173")
    args = parser.parse_args()
    with sync_playwright() as p:
        browser = p.chromium.launch()
        for width in (320, 768, 1280):
            verify(browser, args.base_url.rstrip("/"), width)
        browser.close()


if __name__ == "__main__":
    main()
