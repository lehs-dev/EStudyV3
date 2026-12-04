"""P-07 publication switching, pinned learning history and legacy provenance on SQL Server."""

import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import os
from pathlib import Path
import re
import socket
import subprocess
import tempfile
from threading import Barrier
from urllib.parse import urlencode
from uuid import UUID, uuid4

from m0_workflow import ADMIN, ROOT, STUDIO, Session, complete_profile, require_isolated_db, run_api, seed_roles
from uc01_registration import sql
from uc07_submit import account
from uc12_dictionary_live import attach_cookies, request_at
from uc27_publication_audit import current_round


def verify_legacy_upgrade(options, env):
    upgrade_db = "EStudyM0UC24Upgrade_" + uuid4().hex
    connection = env.get("ConnectionStrings__StudyDb")
    if not connection:
        raise SystemExit("Set an explicit isolated SQL Server connection for the upgrade fixture.")
    upgrade_env = env | {"ConnectionStrings__StudyDb": f"{connection.rstrip(';')};Initial Catalog={upgrade_db}"}
    require_isolated_db(upgrade_env, upgrade_db)
    sql(options.sql_container, "master", f"IF DB_ID(N'{upgrade_db}') IS NOT NULL THROW 51020, 'Upgrade database exists.', 1;")

    def migrate(target=None, *, expect_ambiguity=False):
        process = subprocess.run(
            ["dotnet", "ef", "database", "update"] + ([target] if target else []) + [
                "--project", "src/EStudy.Infrastructure", "--startup-project", "src/EStudy.Api",
                "--context", "StudyDbContext", "--configuration", "Release", "--no-build",
            ], cwd=ROOT, env=upgrade_env, check=not expect_ambiguity, timeout=90,
            stdout=subprocess.PIPE if expect_ambiguity else None,
            stderr=subprocess.STDOUT if expect_ambiguity else None, text=True,
        )
        if expect_ambiguity:
            assert process.returncode != 0
            assert "Resolve ambiguous historical course publications before migrating." in process.stdout

    migrate("20261203201826_AddGovernanceAuditLogs")
    checks = options.sql_container, upgrade_db
    author, known_course, known_version, known_revision, unknown_course, unknown_version, unknown_revision = (uuid4() for _ in range(7))
    sql(*checks, f"""
        IF OBJECT_ID(N'content.Publications') IS NOT NULL
            THROW 51021, 'Expected the historical publication schema.', 1;
        INSERT dbo.AspNetUsers (Id, UserName, NormalizedUserName, EmailConfirmed, PhoneNumberConfirmed,
            TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
        VALUES ('{author}', 'legacy-author@example.test', 'LEGACY-AUTHOR@EXAMPLE.TEST', 1, 0, 0, 1, 0);
        INSERT content.CourseVersions (Id, CourseId, AuthorId, Number, Title, Level, Status, PublishedAt, Revision)
        VALUES ('{known_version}', '{known_course}', '{author}', 1, N'Known publication time', 'A1', 'Published',
                '2025-09-01T05:00:00+00:00', '{known_revision}'),
               ('{unknown_version}', '{unknown_course}', '{author}', 1, N'Unknown publication time', 'A1', 'Published',
                NULL, '{unknown_revision}');
        INSERT content.LegacyReviewEvidence (CourseVersionId, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision)
        SELECT Id, AuthorId, Status, ReviewerId, ReviewNote, PublishedAt, Revision FROM content.CourseVersions
        WHERE Id IN ('{known_version}', '{unknown_version}');
    """)
    duplicate = uuid4()
    sql(*checks, f"""
        INSERT content.CourseVersions (Id, CourseId, AuthorId, Number, Title, Level, Status, PublishedAt, Revision)
        VALUES ('{duplicate}', '{known_course}', '{author}', 2, N'Ambiguous old duplicate', 'A1', 'Published', NULL, NEWID());
    """)
    migrate(expect_ambiguity=True)
    sql(*checks, f"""
        IF OBJECT_ID(N'content.Publications') IS NOT NULL
            OR (SELECT COUNT(*) FROM content.CourseVersions WHERE CourseId = '{known_course}' AND Status = 'Published') <> 2
            THROW 51024, 'A blocked migration partially changed the existing schema or history.', 1;
        DELETE content.CourseVersions WHERE Id = '{duplicate}';
        IF @@ROWCOUNT <> 1 THROW 51025, 'Expected to remove one intentionally ambiguous fixture row.', 1;
    """)
    migrate()
    sql(*checks, f"""
        IF (SELECT COUNT(*) FROM content.Publications) <> 2 OR EXISTS (SELECT 1 FROM governance.AuditLogs)
            THROW 51022, 'Legacy backfill created extra publications or invented audit history.', 1;
        IF NOT EXISTS (SELECT 1 FROM content.Publications p JOIN content.CourseVersions v ON v.Id = p.CourseVersionId
            WHERE p.CourseId = '{known_course}' AND v.Id = '{known_version}' AND v.Revision = '{known_revision}'
              AND p.Provenance = 'LegacyStatus' AND p.PublisherId IS NULL AND p.EndedAt IS NULL
              AND v.Status = 'Published' AND p.PublishedAt = v.PublishedAt AND v.PublishedAt = '2025-09-01T05:00:00+00:00')
            OR NOT EXISTS (SELECT 1 FROM content.Publications p JOIN content.CourseVersions v ON v.Id = p.CourseVersionId
            WHERE p.CourseId = '{unknown_course}' AND v.Id = '{unknown_version}' AND v.Revision = '{unknown_revision}'
              AND p.Provenance = 'LegacyStatus' AND p.PublisherId IS NULL AND p.EndedAt IS NULL
              AND v.Status = 'Published' AND p.PublishedAt IS NULL AND v.PublishedAt IS NULL)
            THROW 51023, 'Legacy source timestamp or identity was altered.', 1;
    """)
    print("PASS P-07 populated upgrade: ambiguity rolls back, real dates and unknown provenance preserved", flush=True)


def prepare_version(db, author, reviewer, name, number, course_id=None):
    title = f"{name} v{number}"
    draft = author.post(STUDIO, {"title": title, "level": "A1"})
    version_id = UUID(draft["id"])
    edit = f"{STUDIO}/{version_id}"
    draft = author.post(edit + "/lessons", {
        "revision": draft["revision"], "title": f"Pinned lesson {number}", "instruction": f"Instruction for version {number}.",
    })
    lesson, = draft["lessons"]
    draft = author.post(f"{edit}/lessons/{lesson['id']}/exercises", {
        "revision": draft["revision"], "type": "typing", "prompt": {"prompt": f"Type example {number}."},
        "answer": {"expected": f"Typed answer version {number}."}, "maxPoints": number, "required": True,
    })
    if course_id is not None:
        # A clone API is outside this fixture. Link only the Studio-created
        # Draft to an existing logical course, keeping distinct physical IDs.
        assert number in {2, 3, 4}
        db(f"""
            UPDATE content.CourseVersions SET CourseId = '{course_id}', Number = {number}
            WHERE Id = '{version_id}' AND Status = 'Draft' AND Number = 1 AND Revision = '{UUID(draft['revision'])}';
            IF @@ROWCOUNT <> 1 THROW 51024, 'Expected one unsubmitted version fixture.', 1;
        """)
    submitted = author.post(edit + "/submit", {"revision": draft["revision"]})
    request_id, round_number = current_round(reviewer, submitted)
    assert round_number == 1
    approved = reviewer.post(f"{ADMIN}/{version_id}/approve", {
        "revision": submitted["revision"], "reviewRequestId": str(request_id),
    })
    assert approved["status"] == "Approved" and approved["id"] == draft["id"]
    if course_id is not None:
        assert UUID(approved["courseId"]) == course_id
    return approved, request_id


def publish_body(candidate, expected_active=None):
    course, round_id = candidate
    body = {"revision": course["revision"], "reviewRequestId": str(round_id)}
    if expected_active is not None:
        body["expectedActiveVersionId"] = expected_active
    return f"{ADMIN}/{course['id']}/publish", body


def verify_publications(db, course_id, active, publisher, history):
    history_ids = [UUID(version_id) for version_id in history]
    quoted_ids = ",".join(f"'{version_id}'" for version_id in history_ids)
    assert UUID(active) in history_ids
    db(f"""
        IF (SELECT COUNT(*) FROM content.Publications WHERE CourseId = '{course_id}') <> {len(history_ids)}
           OR (SELECT COUNT(*) FROM content.Publications WHERE CourseId = '{course_id}' AND EndedAt IS NULL) <> 1
           OR NOT EXISTS (SELECT 1 FROM content.Publications WHERE CourseId = '{course_id}'
               AND CourseVersionId = '{UUID(active)}' AND EndedAt IS NULL)
           OR EXISTS (SELECT 1 FROM content.Publications p JOIN content.CourseVersions v ON v.Id = p.CourseVersionId
               WHERE p.CourseId = '{course_id}' AND (p.CourseVersionId NOT IN ({quoted_ids}) OR v.CourseId <> p.CourseId
                   OR p.Provenance <> 'Tracked' OR p.PublisherId IS NULL OR p.PublisherId <> '{publisher}'
                   OR p.PublishedAt IS NULL OR v.PublishedAt IS NULL OR p.PublishedAt <> v.PublishedAt OR v.Status <> 'Published'
                   OR (p.EndedAt IS NOT NULL AND p.EndedAt < p.PublishedAt)))
            THROW 51025, 'Expected one currently published version and intact tracked history.', 1;
    """)
    for prior, successor in zip(history_ids, history_ids[1:]):
        db(f"""
            IF NOT EXISTS (SELECT 1 FROM content.Publications p JOIN content.Publications nextVersion
                ON nextVersion.CourseId = p.CourseId
                WHERE p.CourseVersionId = '{prior}' AND nextVersion.CourseVersionId = '{successor}'
                  AND p.EndedAt = nextVersion.PublishedAt)
                THROW 51026, 'Expected one effective timestamp for ending and replacing publication.', 1;
        """)


def verify_publication_audit(db, candidate, count):
    course, _ = candidate
    db(f"""
        IF (SELECT COUNT(*) FROM governance.AuditLogs WHERE Action = 'content.publish' AND TargetType = 'CourseVersion'
            AND TargetId = '{UUID(course['id'])}' AND Outcome = 'Succeeded') <> {count}
            THROW 51027, 'Publication audit count differs from committed transitions.', 1;
    """)


def verify_public_view(guest, name, visible, *hidden):
    result = guest.request("/catalog?" + urlencode({"q": name}))
    assert result["total"] == 1 and [item["id"] for item in result["items"]] == [visible["id"]]
    preview = guest.request(f"/catalog/{visible['id']}")
    assert preview["courseId"] == visible["courseId"]
    assert [lesson["id"] for lesson in preview["lessons"]] == [lesson["id"] for lesson in visible["lessons"]]
    for inactive in hidden:
        guest.request(f"/catalog/{inactive['id']}", H.NOT_FOUND, code="content.not_found")


def start_lesson(learner, enrollment, lesson, mode="Study"):
    return learner.post("/sessions", {
        "enrollmentId": enrollment["id"], "lessonId": lesson["id"], "mode": mode,
        "requestKey": str(uuid4()), "forceNew": False,
    })


def complete_lesson(learner, state, response, points):
    target = f"/sessions/{state['id']}"
    exercise, = [activity for activity in state["activities"] if activity["type"] == "Exercise"]
    attempt = learner.post(target + "/answers", {
        "exerciseId": exercise["exerciseId"], "revision": state["revision"],
        "requestKey": str(uuid4()), "answer": {"text": response},
    })
    assert attempt["correct"] is True and attempt["earnedPoints"] == points
    result = learner.post(target + "/complete", {"revision": attempt["revision"], "requestKey": str(uuid4())})
    assert result["courseVersionId"] == state["courseVersionId"] and result["passed"] is True
    assert result["earnedPoints"] == result["maxPoints"] == points
    return result


def race_publish(reviewer, candidates, current):
    ready = Barrier(len(candidates), timeout=15)

    def send(candidate):
        client = Session(reviewer.url)
        for cookie in reviewer.cookies:
            client.cookies.set_cookie(copy(cookie))
        csrf = client.csrf()
        route, body = publish_body(candidate, current)
        ready.wait()
        return client.request(route, (H.OK, H.CONFLICT), body, csrf)

    with ThreadPoolExecutor(max_workers=len(candidates)) as workers:
        outcomes = list(workers.map(send, candidates))
    accepted = [index for index, item in enumerate(outcomes) if item.get("status") == "Published"]
    rejected = [index for index, item in enumerate(outcomes) if item.get("status") == H.CONFLICT]
    assert len(accepted) == len(rejected) == 1, outcomes
    winner, loser = accepted[0], rejected[0]
    assert outcomes[loser]["code"] == "content.publication_changed", outcomes
    return outcomes[winner], candidates[winner], candidates[loser]


def verify_browser(learner, v1, v2, enrollment, session, screenshot_dir):
    from playwright.sync_api import expect, sync_playwright
    from uc10_vocabulary import run_vite

    base = "http://localhost:5173"
    lesson, = v1["lessons"]
    with run_vite(), sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        try:
            context = browser.new_context(viewport={"width": 390, "height": 844})
            attach_cookies(context, learner, base)
            page = context.new_page()
            page.goto(base)
            catalog = page.locator("section").filter(
                has=page.get_by_role("heading", name="Catalog", exact=True))
            enrolled_courses = page.locator("section").filter(
                has=page.get_by_role("heading", name="Khóa học của tôi", exact=True))
            expect(catalog.get_by_role("heading", name=v2["title"], exact=True)).to_be_visible()
            expect(catalog.get_by_role("heading", name=v1["title"], exact=True)).to_have_count(0)
            expect(enrolled_courses.get_by_role("heading", name=v1["title"], exact=True)).to_be_visible()

            page.goto(base + "/learn/progress")
            progress = page.get_by_role("region", name="Tiến độ học tập")
            enrollment_card = progress.get_by_role("article").filter(
                has=page.get_by_role("heading", name=f"{v1['title']} · Phiên bản 1", exact=True))
            enrollment_card.get_by_role("button", name="Xem chi tiết", exact=True).click()
            modes = progress.get_by_role("group", name=f"Chế độ học: {lesson['title']}", exact=True)
            # Reopen the Practice session just created by the HTTP fixture.
            # Reusing its mode tests the normal resume entry point.
            with page.expect_response(lambda response: request_at(response, "POST", "/sessions")) as requested:
                modes.get_by_role("button", name="Luyện tập", exact=True).click()
            response = requested.value
            assert response.ok, f"Pinned lesson start returned HTTP {response.status}"
            body = response.request.post_data_json
            assert body == {"enrollmentId": enrollment["id"], "lessonId": lesson["id"], "mode": "Practice",
                            "requestKey": str(UUID(body["requestKey"])), "forceNew": False}
            opened = response.json()
            assert opened["id"] == session["id"] and opened["courseVersionId"] == v1["id"]
            assert opened["lessonId"] == lesson["id"] and opened["enrollmentId"] == enrollment["id"]
            expect(page).to_have_url(base + f"/learn/session/{session['id']}")
            expect(page.get_by_role("heading", name=lesson["title"], exact=True)).to_be_visible()
            expect(page.get_by_text("Instruction for version 1.", exact=True)).to_be_visible()
            expect(page.get_by_text("Type example 1.", exact=True)).to_be_visible()
            if screenshot_dir:
                page.screenshot(path=screenshot_dir / "uc24-pinned-lesson-390.png")
            context.close()
        finally:
            browser.close()
    print("PASS P-07 Chromium 390px: current Catalog, earlier enrollment in Progress and pinned lesson from actual API", flush=True)


def verify_switch(url, env, db, browser=False, screenshot_dir=None):
    author, author_login = account(url)
    reviewer, reviewer_login = account(url)
    old_learner, _ = account(url)
    new_learner, _ = account(url)
    guest = Session(url)
    seed_roles(env, author_login["email"], reviewer_login["email"])
    publisher = UUID(reviewer.request("/auth/me")["id"])
    complete_profile(old_learner)
    complete_profile(new_learner)

    name = "UC24 switch " + uuid4().hex
    first = prepare_version(db, author, reviewer, name, 1)
    v1 = reviewer.post(*publish_body(first))
    assert v1["status"] == "Published"
    course_id = UUID(v1["courseId"])
    v1_lesson, = v1["lessons"]
    verify_publications(db, course_id, v1["id"], publisher, [v1["id"]])
    verify_publication_audit(db, first, 1)
    verify_public_view(guest, name, v1)
    enrollment = old_learner.post("/enrollments", {"courseVersionId": v1["id"]})
    starting = start_lesson(old_learner, enrollment, v1_lesson)
    original_result = complete_lesson(old_learner, starting, "Typed answer version 1.", 1)
    original_result_url = f"/sessions/{starting['id']}/result"
    original_activity_url = f"/progress/{enrollment['id']}/activity"
    original_progress = old_learner.request(original_activity_url)
    assert [item["sessionId"] for item in original_progress["items"]] == [starting["id"]]

    second = prepare_version(db, author, reviewer, name, 2, course_id)
    contender_a = prepare_version(db, author, reviewer, name, 3, course_id)
    contender_b = prepare_version(db, author, reviewer, name, 4, course_id)
    v2, _ = second
    v2_lesson, = v2["lessons"]
    assert v2_lesson["id"] != v1_lesson["id"]
    assert set(row["id"] for row in v1_lesson["blocks"]).isdisjoint(row["id"] for row in v2_lesson["blocks"])
    verify_public_view(guest, name, v1, v2, contender_a[0], contender_b[0])

    # A supplied ID and current approved revision alone do not authorize
    # replacing a publication. The expected active version must match.
    path, body = publish_body(second)
    reviewer.post(path, body, H.CONFLICT, "content.publication_changed")
    reviewer.post(path, body | {"expectedActiveVersionId": str(uuid4())}, H.CONFLICT, "content.publication_changed")
    path, body = publish_body(second, v1["id"])
    paused_start = start_lesson(old_learner, enrollment, v1_lesson)
    paused_path = f"/sessions/{paused_start['id']}"
    paused = old_learner.post(paused_path + "/pause", {"revision": paused_start["revision"]})
    db(f"""
        ALTER TABLE governance.AuditLogs WITH NOCHECK ADD CONSTRAINT CK_UC24_TestPublishFailure
            CHECK (TargetId <> '{UUID(v2['id'])}' OR Action <> 'content.publish');
    """)
    try:
        reviewer.post(path, body, H.INTERNAL_SERVER_ERROR)
        verify_publications(db, course_id, v1["id"], publisher, [v1["id"]])
        verify_publication_audit(db, second, 0)
        verify_public_view(guest, name, v1, v2)
        db(f"""
            IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id = '{UUID(v2['id'])}'
                AND Status = 'Approved' AND Revision = '{UUID(v2['revision'])}' AND PublishedAt IS NULL)
                THROW 51028, 'A failed audit left part of the attempted switch.', 1;
        """)
    finally:
        db("ALTER TABLE governance.AuditLogs DROP CONSTRAINT CK_UC24_TestPublishFailure;")

    v2 = reviewer.post(path, body)
    assert v2["status"] == "Published" and v2["lessons"] == second[0]["lessons"]
    verify_publications(db, course_id, v2["id"], publisher, [v1["id"], v2["id"]])
    verify_publication_audit(db, second, 1)
    old_path, old_body = publish_body((v1, first[1]), v2["id"])
    reviewer.post(old_path, old_body, H.CONFLICT, "content.publication_order")
    verify_publication_audit(db, first, 1)
    verify_public_view(guest, name, v2, v1, contender_a[0], contender_b[0])
    assert old_learner.post("/enrollments", {"courseVersionId": v1["id"]}) == enrollment
    new_learner.post("/enrollments", {"courseVersionId": v1["id"]}, H.NOT_FOUND, "content.not_found")
    new_enrollment = new_learner.post("/enrollments", {"courseVersionId": v2["id"]})
    assert new_enrollment["courseVersionId"] == v2["id"] and new_enrollment["courseId"] == str(course_id)
    new_session = start_lesson(new_learner, new_enrollment, v2_lesson)
    complete_lesson(new_learner, new_session, "Typed answer version 2.", 2)
    new_learner.request(original_result_url, H.NOT_FOUND, code="content.not_found")
    assert old_learner.request(original_result_url) == original_result
    assert old_learner.request(original_activity_url) == original_progress
    assert old_learner.request(paused_path) == paused
    resumed = old_learner.post(paused_path + "/resume", {"revision": paused["revision"]})
    assert resumed["status"] == "Active" and resumed["activities"] == paused_start["activities"]
    complete_lesson(old_learner, resumed, "Typed answer version 1.", 1)
    fresh_old_session = start_lesson(old_learner, enrollment, v1_lesson, "Practice")
    assert fresh_old_session["id"] not in {starting["id"], paused_start["id"]}
    assert fresh_old_session["courseVersionId"] == v1["id"] and fresh_old_session["lessonId"] == v1_lesson["id"]
    assert [item["courseVersionId"] for item in old_learner.request(original_activity_url)["items"]] == [v1["id"], v1["id"]]
    assert next(course for course in author.request(STUDIO) if course["id"] == v1["id"]) == v1
    assert old_learner.request(original_result_url) == original_result
    print("PASS P-07 switch: atomic audit rollback, public replacement, old enrollment retry, resume, new start and retained result", flush=True)
    if browser:
        verify_browser(old_learner, v1, v2, enrollment, fresh_old_session, screenshot_dir)

    winner_result, winner, loser = race_publish(reviewer, [contender_a, contender_b], v2["id"])
    verify_publications(db, course_id, winner_result["id"], publisher, [v1["id"], v2["id"], winner_result["id"]])
    verify_public_view(guest, name, winner_result, v1, v2, loser[0])
    verify_publication_audit(db, winner, 1)
    verify_publication_audit(db, loser, 0)
    loser_path, loser_body = publish_body(loser, v2["id"])
    reviewer.post(loser_path, loser_body, H.CONFLICT, "content.publication_changed")
    db(f"""
        IF NOT EXISTS (SELECT 1 FROM content.CourseVersions WHERE Id = '{UUID(loser[0]['id'])}'
            AND Status = 'Approved' AND Revision = '{UUID(loser[0]['revision'])}' AND PublishedAt IS NULL)
            THROW 51029, 'The losing publication changed the approved version.', 1;
    """)
    db(f"""
        BEGIN TRANSACTION;
        BEGIN TRY
            INSERT content.Publications (Id, CourseId, CourseVersionId, PublisherId, PublishedAt, Provenance)
            VALUES (NEWID(), '{course_id}', '{UUID(loser[0]['id'])}', '{publisher}', SYSDATETIMEOFFSET(), 'Tracked');
            ROLLBACK TRANSACTION;
            THROW 51031, 'The database accepted a second active publication.', 1;
        END TRY
        BEGIN CATCH
            IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
            IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
        END CATCH;
    """)
    assert old_learner.request(original_result_url) == original_result
    print("PASS P-07 SQL/HTTP concurrency: exactly one successor, one publication audit and one active row", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    parser.add_argument("--browser", action="store_true", help="Run actual Chromium against the local API and Vite.")
    parser.add_argument("--screenshot-dir", type=Path, help="Run Chromium and save screenshots of disposable fixture data.")
    args = parser.parse_args()
    if not __debug__ or not re.fullmatch(r"EStudyM0[A-Za-z0-9_]{1,120}", args.database):
        raise SystemExit("Use a fresh isolated EStudyM0 database with assertions enabled.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)

    def db(statement):
        sql(args.sql_container, args.database, statement)

    db("""
        IF EXISTS (SELECT 1 FROM content.CourseVersions) OR EXISTS (SELECT 1 FROM content.Publications)
            OR EXISTS (SELECT 1 FROM governance.AuditLogs)
            THROW 51030, 'Use a fresh migrated database for P-07 live acceptance.', 1;
    """)
    verify_legacy_upgrade(args, env)
    browser = args.browser or args.screenshot_dir is not None
    if args.screenshot_dir:
        args.screenshot_dir.mkdir(parents=True, exist_ok=True)
    if browser:
        url = "http://localhost:5080"
    else:
        with socket.socket() as address:
            address.bind(("127.0.0.1", 0))
            url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api(url, env):
            verify_switch(url, env, db, browser, args.screenshot_dir)


if __name__ == "__main__":
    main()
