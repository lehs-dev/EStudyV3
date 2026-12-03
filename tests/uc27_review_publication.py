"""UC-27 HTTP + SQL Server regression, isolated EStudyM0 database only.

Requires the Release build, migrated fresh database, SQL container and Mailpit.
No fixture depends on section reorder, version cloning or future audit tables.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
from http import HTTPStatus
import json
import os
import secrets
import socket
import subprocess
from threading import Barrier
from uuid import UUID, uuid4

from m0_workflow import (
    ADMIN, API_DLL, CATALOG, STUDIO, Session, assert_empty_catalog,
    complete_profile, confirm_registration, require_isolated_db, run_api, seed_roles,
)


def sql(container, database, statement):
    subprocess.run([
        "docker", "exec", container, "sh", "-c",
        'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; '
        'exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b "$@"',
        "sh", "-d", database, "-Q", statement,
    ], check=True, timeout=30)


def register(session):
    credentials = {"email": f"uc27-{uuid4().hex}@example.test",
                   "password": "Aa1!" + secrets.token_urlsafe(18)}
    session.post("/auth/register", credentials | {"confirmPassword": credentials["password"]},
                 HTTPStatus.NO_CONTENT)
    session.post("/auth/confirm-email", confirm_registration(session, credentials),
                 HTTPStatus.NO_CONTENT)
    session.post("/auth/login", credentials, HTTPStatus.NO_CONTENT)
    return credentials, UUID(session.request("/auth/me")["id"])


def assert_no_answers(payload):
    if isinstance(payload, dict):
        for key, value in payload.items():
            assert key.lower() not in {"answer", "answerjson", "correctoptionids",
                                       "acceptedanswers", "expected", "feedback", "reviewerid", "authorid"}
            assert_no_answers(value)
    elif isinstance(payload, list):
        for value in payload:
            assert_no_answers(value)


def verify(url, env, container, database):
    guest, author, first, second = (Session(url) for _ in range(4))
    author_login, author_id = register(author)
    first_login, first_id = register(first)
    second_login, _ = register(second)
    seed_roles(env, author_login["email"], first_login["email"])
    seed_roles(env, author_login["email"], second_login["email"])
    seed_roles(env, second_login["email"], author_login["email"])
    assert_empty_catalog(guest)
    c = author.post(STUDIO, {"title": "UC-27 review", "level": "A1"})
    cid = UUID(c["id"])
    edit, review = f"{STUDIO}/{cid}", f"{ADMIN}/{cid}"
    c = author.post(edit + "/lessons", {"revision": c["revision"], "title": "Greetings",
                                       "instruction": "Say hello."})
    lid = c["lessons"][0]["id"]
    c = author.post(edit + f"/lessons/{lid}/exercises", {
        "revision": c["revision"], "type": "typing", "prompt": {"prompt": "Say hello"},
        "answer": {"expected": "UC27_PRIVATE_ANSWER"}, "maxPoints": 1, "required": True,
    })
    c = author.post(edit + "/submit", {"revision": c["revision"]})
    rev = {"revision": c["revision"]}
    guest.post(review + "/approve", rev, HTTPStatus.UNAUTHORIZED)
    author.post(review + "/approve", rev, HTTPStatus.CONFLICT, "content.self_review")
    author.post(review + "/return", rev | {"note": "Self"}, HTTPStatus.CONFLICT, "content.self_review")
    for body in (rev, rev | {"note": None}, rev | {"note": "   "}):
        first.post(review + "/return", body, HTTPStatus.CONFLICT, "content.invalid_text")
    first.post(review + "/publish", rev, HTTPStatus.CONFLICT, "content.invalid_transition")
    assert first.request(ADMIN) == [c]
    assert_empty_catalog(guest)
    guest.request(f"{CATALOG}/{cid}", HTTPStatus.NOT_FOUND)
    print("PASS: multi-role self-review, missing reason, publish-before-approve, no public exposure", flush=True)

    def revoke(action, grant, body, before):
        sql(container, database, f"""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DELETE claim FROM dbo.AspNetRoleClaims claim
            JOIN dbo.AspNetRoles role ON role.Id = claim.RoleId
            JOIN dbo.AspNetUserRoles membership ON membership.RoleId = role.Id
            WHERE role.NormalizedName = 'CONTENTADMIN'
              AND claim.ClaimType = 'permission' AND claim.ClaimValue = '{grant}'
              AND membership.UserId = '{first_id}';
            IF @@ROWCOUNT <> 1 THROW 50000, 'Expected one test grant', 1;
            COMMIT TRANSACTION;
        """)
        try:
            assert grant not in first.request("/auth/me")["permissions"]
            first.post(review + action, body, HTTPStatus.FORBIDDEN, "access.denied")
            # The author can still read their own version even when review grant
            # is removed from the shared ContentAdmin role.
            assert author.request(STUDIO) == [before]
        finally:
            seed_roles(env, author_login["email"], first_login["email"])
        assert grant in first.request("/auth/me")["permissions"]

    revoke("/return", "content.review", rev | {"note": "Review"}, c)
    revoke("/approve", "content.approve", rev, c)
    c = first.post(review + "/return", rev | {"note": "  Revise greeting  "})
    assert c["status"] == "ChangesRequested" and c["reviewNote"] == "Revise greeting"
    assert first.request(ADMIN) == []
    c = author.post(edit + "/submit", {"revision": c["revision"]})
    assert c["status"] == "InReview" and c["reviewNote"] is None
    first.post(review + "/approve", rev, HTTPStatus.CONFLICT, "content.stale_revision")
    rev = {"revision": c["revision"]}
    print("PASS: grant revocation on same cookies, return/resubmit and stale revision", flush=True)

    # Failure injection in the isolated database: SQL rejects the write after
    # UPDATE, so no state/revision is persisted and the same revision can retry.
    sql(container, database, f"""
        CREATE TRIGGER content.UC27_RejectDecision ON content.CourseVersions
        AFTER UPDATE AS
        BEGIN
            SET NOCOUNT ON;
            IF EXISTS (SELECT 1 FROM inserted WHERE Id = '{cid}')
                THROW 51027, 'UC27 test rollback', 1;
        END;
    """)
    try:
        first.post(review + "/approve", rev, HTTPStatus.INTERNAL_SERVER_ERROR)
        assert author.request(STUDIO) == [c]
        assert_empty_catalog(guest)
    finally:
        sql(container, database, "DROP TRIGGER content.UC27_RejectDecision;")
    print("PASS: database failure leaves the old state and revision; retry possible", flush=True)

    # Both independent admins send the same expected revision at once. Accept
    # either stale-at-load or EF concurrency conflict; exactly one wins.
    barrier = Barrier(2)
    def decide(session, action, body):
        from urllib.error import HTTPError
        from urllib.request import Request
        token = session.csrf()
        request = Request(url + "/api/v1" + review + action,
                          data=json.dumps(body).encode(),
                          headers={"Content-Type": "application/json", "X-CSRF-TOKEN": token,
                                   "Accept": "application/json"})
        barrier.wait(timeout=15)
        try:
            response = session.opener.open(request, timeout=30)
        except HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read())

    with ThreadPoolExecutor(max_workers=2) as pool:
        a = pool.submit(decide, first, "/approve", rev)
        b = pool.submit(decide, second, "/return", rev | {"note": "Race return"})
        outcomes = [a.result(), b.result()]
    assert sorted(status for status, _ in outcomes) == [200, 409], outcomes
    loser = next(body for status, body in outcomes if status == 409)
    assert loser["code"] in {"content.stale_revision", "content.concurrent_update"}
    winner = next(body for status, body in outcomes if status == 200)
    assert author.request(STUDIO) == [winner]
    first.post(review + "/approve", rev, HTTPStatus.CONFLICT, "content.stale_revision")
    c = winner
    if c["status"] == "ChangesRequested":
        c = author.post(edit + "/submit", {"revision": c["revision"]})
        c = first.post(review + "/approve", {"revision": c["revision"]})
    assert c["status"] == "Approved"
    assert_empty_catalog(guest)
    guest.request(f"{CATALOG}/{cid}", HTTPStatus.NOT_FOUND)
    rev = {"revision": c["revision"]}
    revoke("/publish", "content.publish", rev, c)
    # Status alone is not proof of approval. Simulate inconsistent stored
    # evidence and confirm each rejected publish leaves revision unchanged.
    for reviewer_sql in ("NULL", f"'{author_id}'", "'00000000-0000-0000-0000-000000000000'"):
        sql(container, database, f"UPDATE content.CourseVersions SET ReviewerId = {reviewer_sql} WHERE Id = '{cid}';")
        first.post(review + "/publish", rev, HTTPStatus.CONFLICT, "content.invalid_transition")
        assert author.request(STUDIO) == [c]
        assert_empty_catalog(guest)
    sql(container, database, f"UPDATE content.CourseVersions SET ReviewerId = '{first_id}' WHERE Id = '{cid}';")
    # Preserve the documented M0 self-publish behavior pending owner decision:
    # author has publish grant, approval was granted by a different admin.
    c = author.post(review + "/publish", rev)
    assert c["status"] == "Published"
    first.post(review + "/publish", rev, HTTPStatus.CONFLICT, "content.stale_revision")
    first.post(review + "/publish", {"revision": c["revision"]},
               HTTPStatus.CONFLICT, "content.invalid_transition")
    page = guest.request(CATALOG)
    preview = guest.request(f"{CATALOG}/{cid}")
    assert page["total"] == 1 and page["items"][0]["id"] == str(cid)
    assert_no_answers(page)
    assert_no_answers(preview)
    assert "UC27_PRIVATE_ANSWER" not in json.dumps([page, preview])

    # Simulate inconsistent legacy publication evidence in this test-only
    # database. Neither catalog nor preview nor direct enrollment may expose it.
    complete_profile(author)
    for reviewer_sql in ("NULL", f"'{author_id}'", "'00000000-0000-0000-0000-000000000000'"):
        sql(container, database, f"UPDATE content.CourseVersions SET ReviewerId = {reviewer_sql} WHERE Id = '{cid}';")
        assert_empty_catalog(guest)
        guest.request(f"{CATALOG}/{cid}", HTTPStatus.NOT_FOUND)
        author.post("/enrollments", {"courseVersionId": str(cid)}, HTTPStatus.NOT_FOUND, "content.not_found")
    sql(container, database, f"UPDATE content.CourseVersions SET ReviewerId = '{first_id}' WHERE Id = '{cid}';")
    assert guest.request(CATALOG) == page
    assert guest.request(f"{CATALOG}/{cid}") == preview
    print("PASS: one decision wins, retry denied, independent approval, publication grant, public DTO and invalid legacy catalog", flush=True)


def main():
    if not __debug__:
        raise SystemExit("Run with Python assertions enabled.")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    args = parser.parse_args()
    if not os.environ.get("ConnectionStrings__StudyDb") or not API_DLL.is_file():
        parser.error("Use a fresh migrated EStudyM0 database and Release build.")
    env = os.environ | {"DOTNET_ENVIRONMENT": "Development", "ASPNETCORE_ENVIRONMENT": "Development",
                        "Logging__LogLevel__Default": "Warning"}
    require_isolated_db(env, args.database)
    with socket.socket() as address:
        address.bind(("127.0.0.1", 0))
        url = f"http://127.0.0.1:{address.getsockname()[1]}"
    with run_api(url, env):
        verify(url, env, args.sql_container, args.database)


if __name__ == "__main__":
    main()
