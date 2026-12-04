"""E2E-16 Daily Plan: real SQL Server, API, and Chromium, in a dedicated process/database."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from contextlib import nullcontext
from copy import copy
from datetime import datetime, timedelta, timezone
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import tempfile
from threading import Barrier
from urllib.parse import urlsplit
from uuid import uuid4

from e2e17_curriculum import actors, prepare_database, seed_fixture, select, TRAVEL
from e2e20_grammar import attempt
from m0_workflow import Session, profile_input, complete_profile, require_isolated_db, run_api
from uc01_registration import sql
from uc07_submit import account
from uc12_dictionary_live import attach_cookies, request_at
from uc24_publication_switch import start_lesson

ROUTE = "/daily-plan"


def identity(client):
    return client.request("/auth/me")["id"]


def command(client, view, revision=None):
    return {"expectedAccountId": identity(client), "expectedDate": view["date"],
            "requestId": str(uuid4()), "expectedRevision": revision}


def target(plan, kind):
    return next(t for t in plan["tasks"] if t["target"]["kind"] == kind)


def task_route(plan, task):
    return f"{ROUTE}/{plan['id']}/tasks/{task['id']}"


def seed_due(client, fixture, execute, count=2):
    group = fixture["vocabulary"]["groupId"]
    entries = client.request(f"/vocabulary/collections/{TRAVEL}/groups/{group}")["items"]
    rows = [client.post(f"/vocabulary/{entry['id']}/add", {"expectedAccountId": identity(client)}) for entry in entries[:count]]
    assert len(rows) == count
    for i, row in enumerate(rows):
        execute(f"UPDATE retention.LearnerVocabulary SET DueAt='2000-01-0{i + 1}T00:00:00+00:00' WHERE Id='{row['id']}';")
    return rows


def race(client, body):
    barrier = Barrier(2)
    def one(_):
        other = Session(client.url)
        for cookie in client.cookies:
            other.cookies.set_cookie(copy(cookie))
        barrier.wait(timeout=20)
        return other.post(ROUTE + "/materialize", body)
    with ThreadPoolExecutor(max_workers=2) as workers:
        return list(workers.map(one, range(2)))


def verify_http(execute, learner, other, moderator, fixture):
    guest = Session(learner.url)
    guest.request(ROUTE, H.UNAUTHORIZED)
    learner.request(ROUTE, H.FORBIDDEN, code="profile.onboarding_required")
    profile = learner.post("/profile/me", profile_input(learner, dailyMinutes=5, timeZoneId="UTC"))["profile"]
    account_id = identity(learner)
    initial = learner.request(ROUTE)
    assert initial["accountId"] == account_id and initial["plan"] is None
    execute(f"IF EXISTS (SELECT 1 FROM engagement.DailyPlans WHERE LearnerId='{account_id}') THROW 51000, 'GET created plan', 1;")
    course = fixture["grammar_course"]
    enrolled = learner.post("/enrollments", {"courseVersionId": course["id"]})
    state = start_lesson(learner, enrolled, course["lessons"][0])
    select(learner, fixture["v1"], account_id)
    rows = seed_due(learner, fixture, execute)
    before = learner.request("/learner-home")
    body = command(learner, initial)
    learner.request(ROUTE + "/materialize", H.BAD_REQUEST, body)
    learner.post(ROUTE + "/materialize", body | {"expectedAccountId": identity(other)}, H.CONFLICT, "plan.account_changed")
    results = race(learner, body)
    assert results[0] == results[1] == learner.post(ROUTE + "/materialize", body)
    plan = results[0]["plan"]
    assert plan["durationVersion"] == "duration/1" and plan["plannerVersion"] == "planner/1"
    assert plan["state"] == "Partial" and plan["estimatedSeconds"] <= 300
    assert len(plan["tasks"]) == 2, plan
    resume, review = plan["tasks"]
    assert resume["target"]["kind"] == "Resume" and resume["target"]["targetId"] == state["id"]
    assert review["target"]["kind"] == "DueReview" and review["target"]["targetId"] == rows[0]["id"]
    assert review["target"]["cycleRevision"] == rows[0]["revision"]
    assert len({t["target"]["scope"] for t in plan["tasks"]}) == len(plan["tasks"])
    assert any(s["reason"] == "budget" for s in plan["skipped"])
    assert learner.request("/learner-home") == before
    learner.post(ROUTE + "/materialize", body | {"expectedDate": "2000-01-01"}, H.CONFLICT, "plan.request_conflict")
    launch = learner.request(task_route(plan, resume))
    assert launch["openSessionId"] == state["id"]
    other.request(task_route(plan, resume), H.NOT_FOUND, code="plan.task_not_found")
    assert other.request(ROUTE)["plan"] is None
    execute(f"""
        IF (SELECT COUNT(*) FROM engagement.DailyPlans WHERE LearnerId='{account_id}') <> 1
            OR (SELECT COUNT(*) FROM engagement.DailyPlanReceipts WHERE LearnerId='{account_id}') <> 1
            THROW 51000, 'Materialization or GET produced duplicate rows', 1;
    """)
    review_body = {"rating": "Again", "requestKey": str(uuid4()), "expectedRevision": rows[0]["revision"]}
    recorded = learner.post(f"/vocabulary/{rows[0]['id']}/review", review_body)
    assert recorded == learner.post(f"/vocabulary/{rows[0]['id']}/review", review_body)
    assert not recorded["dueXpEligible"] and recorded["nextStage"] == 0
    assert datetime.fromisoformat(recorded["nextDueAt"]) - datetime.fromisoformat(recorded["reviewedAt"]) == timedelta(minutes=10)
    completed = learner.request(ROUTE)["plan"]
    assert target(completed, "DueReview")["status"] == "Completed"
    assert target(completed, "DueReview")["completionFactId"] == recorded["id"]
    assert learner.request("/learner-home")["totalXp"] == before["totalXp"]
    execute(f"IF NOT EXISTS (SELECT 1 FROM retention.ReviewLogs WHERE Id='{recorded['id']}' AND PreviousRevision='{rows[0]['revision']}') THROW 51000, 'Missing cycle provenance', 1;")
    result = attempt(learner, state, course, True)
    after = learner.request(ROUTE)["plan"]
    assert target(after, "Resume")["status"] == "Completed"
    assert target(after, "Resume")["completionFactId"] == result["sessionId"]
    learner.request(task_route(after, resume), H.NOT_FOUND, code="plan.task_not_found")
    learner.post("/profile/me", profile_input(learner, revision=profile["revision"], dailyMinutes=30, timeZoneId="Asia/Ho_Chi_Minh"))
    regenerated = learner.post(ROUTE + "/regenerate", command(learner, initial, plan["revision"]))["plan"]
    assert regenerated["revision"] != plan["revision"]
    for key in ("id", "date", "timeZoneId", "goalMinutes", "startUtc", "endUtc"):
        assert regenerated[key] == plan[key], key
    assert [t["id"] for t in regenerated["tasks"] if t["status"] == "Completed"] == [resume["id"], review["id"]]
    learner.post(ROUTE + "/regenerate", command(learner, initial, plan["revision"]), H.CONFLICT, "plan.revision_changed")
    assert learner.request(ROUTE + "?date=" + initial["date"])["plan"] == regenerated

    # Other Learner has no selected path: actual existing-enrollment fallback.
    other.post("/enrollments", {"courseVersionId": course["id"]})
    other.post("/enrollments", {"courseVersionId": fixture["sentence_course"]["id"]})
    other_initial = other.request(ROUTE)
    fallback = other.post(ROUTE + "/materialize", command(other, other_initial))["plan"]
    assert fallback["tasks"][0]["target"]["courseVersionId"] == fixture["sentence_course"]["id"]
    pending = next(t for t in fallback["tasks"] if t["target"]["courseVersionId"] == course["id"])
    assert pending["target"]["kind"] == "EnrollmentLesson"
    moderator.post(f"/admin/courses/{course['id']}/takedown", {
        "expectedAccountId": identity(moderator), "revision": course["revision"],
        "reason": "Daily Plan acceptance takedown", "requestKey": uuid4().hex,
    })
    other.request(task_route(fallback, pending), H.NOT_FOUND, code="plan.task_not_found")
    revised = other.post(ROUTE + "/regenerate", command(other, other_initial, fallback["revision"]))["plan"]
    assert next(t for t in revised["tasks"] if t["id"] == pending["id"])["status"] == "Unavailable"
    assert target(learner.request(ROUTE)["plan"], "Resume")["status"] == "Completed"
    print("PASS E2E-16 SQL/HTTP: race/replay, owner isolation, budget, priorities, stable IDs, committed lesson/Again, provenance, pinned settings, takedown", flush=True)


def verify_browser(browser, base, client, fixture, execute, width, screenshots):
    from playwright.sync_api import expect
    context = browser.new_context(viewport={"width": width, "height": 900})
    try:
        row, = seed_due(client, fixture, execute, 1)
        attach_cookies(context, client, base)
        page = context.new_page()
        page.goto(base + "/learn/home")
        panel = page.get_by_role("region", name="Kế hoạch hôm nay")
        with page.expect_response(lambda response: request_at(response, "POST", ROUTE + "/materialize")) as made:
            panel.get_by_role("button", name="Tạo kế hoạch", exact=True).click()
        assert made.value.ok
        plan = made.value.json()["plan"]
        task = target(plan, "DueReview")
        link = panel.get_by_role("link", name="Mở hoạt động " + task["target"]["title"], exact=True)
        with page.expect_response(lambda response: request_at(response, "GET", task_route(plan, task))) as launch:
            link.click()
        assert launch.value.ok
        page.reload()
        activity = panel.get_by_role("article", name="Hoạt động kế hoạch")
        activity.get_by_role("button", name="Hiện nghĩa", exact=True).click()
        with page.expect_response(lambda response: request_at(response, "POST", f"/vocabulary/{row['id']}/review")) as reviewed:
            activity.get_by_role("button", name="Again", exact=True).click()
        assert reviewed.value.ok and not reviewed.value.json()["dueXpEligible"]
        expect(panel.get_by_text("Hoàn thành", exact=True)).to_be_visible()
        page.reload()
        expect(panel.get_by_text("Hoàn thành", exact=True)).to_be_visible()
        assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 1")
        if screenshots:
            page.screenshot(path=screenshots / f"daily-plan-{width}.png", full_page=True)
    finally:
        context.close()
    print(f"PASS E2E-16 Chromium actual API {width}px: materialize, deep link/reload, Again and persisted task completion", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--api-url", default="http://localhost:5080")
    parser.add_argument("--browser-base")
    parser.add_argument("--http-only", action="store_true")
    parser.add_argument("--screenshot-dir", type=Path)
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0DemoDailyPlan[A-Za-z0-9_]{0,106}", args.database):
        raise SystemExit("Use a fresh migrated EStudyM0DemoDailyPlan database with assertions enabled.")
    for url in (args.api_url, args.browser_base):
        if url and (urlsplit(url).scheme != "http" or urlsplit(url).hostname not in {"localhost", "127.0.0.1", "::1"}):
            parser.error("Use loopback HTTP origins.")
    if args.api_url != "http://localhost:5080" and not args.http_only and not args.browser_base:
        parser.error("Supply local browser base for nondefault API.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    def execute(statement):
        sql(args.sql_container, args.database, statement)
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        prepare_database(execute, env)
        with run_api(args.api_url, env):
            moderator, login = account(args.api_url)
            author, reviewer, publisher, _ = actors(args.api_url, env, login["email"])
            learner, _ = account(args.api_url)
            other, _ = account(args.api_url)
            complete_profile(other)
            fixture = seed_fixture(execute, author, reviewer, publisher, other)
            verify_http(execute, learner, other, moderator, fixture)
            if not args.http_only:
                from playwright.sync_api import sync_playwright
                from uc10_vocabulary import run_vite
                base = (args.browser_base or "http://localhost:5173").rstrip("/")
                with (nullcontext() if args.browser_base else run_vite()), sync_playwright() as playwright:
                    browser = playwright.chromium.launch()
                    try:
                        for width in (390, 1280):
                            client, _ = account(args.api_url)
                            complete_profile(client)
                            verify_browser(browser, base, client, fixture, execute, width, args.screenshot_dir)
                    finally:
                        browser.close()


if __name__ == "__main__":
    main()
