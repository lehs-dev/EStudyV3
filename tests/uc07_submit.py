"""UC-07 isolated SQL Server + real HTTP + Chromium acceptance. No mocked grading."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from copy import copy
from http import HTTPStatus as H
import json
import os
from pathlib import Path
import subprocess
import tempfile
import time
import unicodedata
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from uuid import uuid4

from m0_workflow import Session, run_api, require_isolated_db, confirm_registration, complete_profile, seed_roles
from uc01_registration import credentials, register, sql

def account(url):
    client, login = Session(url), credentials()
    register(client, login)
    client.post("/auth/confirm-email", confirm_registration(client, login), H.NO_CONTENT)
    client.post("/auth/login", login, H.NO_CONTENT)
    return client, login

def parallel(client, route, bodies):
    def send(body):
        isolated = Session(client.url)
        for cookie in client.cookies:
            isolated.cookies.set_cookie(copy(cookie))
        request = Request(client.url + "/api/v1" + route, data=json.dumps(body).encode(),
                          headers={"Content-Type":"application/json", "X-CSRF-TOKEN":isolated.csrf()})
        try:
            response = isolated.opener.open(request, timeout=20)
        except HTTPError as error:
            response = error
        with response:
            return response.status, json.loads(response.read())
    with ThreadPoolExecutor(max_workers=2) as pool:
        return list(pool.map(send, bodies))

def browser(learner, title):
    from playwright.sync_api import sync_playwright, expect
    root = Path(__file__).resolve().parents[1]
    with tempfile.TemporaryFile() as log:
        vite = subprocess.Popen(["npm", "run", "dev"], cwd=root / "client", stdout=log, stderr=subprocess.STDOUT)
        try:
            for _ in range(100):
                try:
                    with urlopen("http://localhost:5173", timeout=1):
                        break
                except OSError:
                    time.sleep(.2)
            else:
                raise AssertionError("Vite not ready")
            with sync_playwright() as p:
                chromium = p.chromium.launch(headless=True)
                context = chromium.new_context()
                context.add_cookies([{"name":c.name,"value":c.value,"url":"http://localhost:5173",
                                      "httpOnly":c.has_nonstandard_attr("HttpOnly")} for c in learner.cookies])
                page = context.new_page()
                page.goto("http://localhost:5173")
                page.get_by_role("article").filter(has=page.get_by_role("heading", name=title, exact=True)).get_by_role("button", name="Xem trước", exact=True).click()
                lesson = page.get_by_role("listitem").filter(has_text="UC07 lesson")
                lesson.get_by_role("button", name="Học", exact=True).click()
                mcq = page.get_by_role("region", name="Hoạt động 2")
                expect(mcq.get_by_text("Choose the number")).to_be_visible()
                expect(page.get_by_text("UC07 feedback secret", exact=True)).to_have_count(0)
                mcq.get_by_role("checkbox", name="Four").check()
                mcq.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(mcq.get_by_role("status")).to_contain_text("Chính xác")
                expect(mcq.get_by_role("status")).to_contain_text("UC07 feedback secret")
                fill = page.get_by_role("region", name="Hoạt động 3")
                fill.get_by_role("textbox", name="Chỗ trống 1").fill("café")
                fill.get_by_role("textbox", name="Chỗ trống 2").fill("xin chào")
                fill.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(fill.get_by_role("status")).to_contain_text("Chính xác")
                typing = page.get_by_role("region", name="Hoạt động 4")
                typing.get_by_role("textbox", name="Câu trả lời").fill("Sai")
                typing.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(typing.get_by_role("status")).to_contain_text("Chưa chính xác")

                page.get_by_role("button", name="Đóng", exact=True).click()
                lesson.get_by_role("button", name="Kiểm tra", exact=True).click()
                mode_conflict = page.get_by_role("alert").filter(has_text="Đã có phiên đang mở")
                mode_conflict.get_by_role("button", name="Học lại từ đầu", exact=True).click()
                mcq.get_by_role("checkbox", name="Three").check()
                mcq.get_by_role("button", name="Kiểm tra đáp án").click()
                expect(mcq.get_by_role("status")).to_contain_text("Đã ghi nhận")
                expect(mcq.get_by_role("checkbox", name="Four")).to_be_disabled()
                expect(mcq.get_by_role("button", name="Kiểm tra đáp án")).to_be_disabled()
                expect(page.get_by_text("UC07 feedback secret", exact=True)).to_have_count(0)
                expect(fill.get_by_role("textbox", name="Chỗ trống 1")).to_be_enabled()

                page.get_by_role("button", name="Đóng", exact=True).click()
                lesson.get_by_role("button", name="Kiểm tra", exact=True).click()
                expect(mcq.get_by_text("Lần trả lời 1: Đã ghi nhận")).to_be_visible()
                expect(mcq.get_by_role("checkbox", name="Four")).to_be_disabled()
                expect(fill.get_by_role("textbox", name="Chỗ trống 1")).to_be_enabled()
                chromium.close()
        finally:
            vite.terminate()
            vite.wait(timeout=15)
    print("PASS browser Chromium: Study MCQ/fill/typing feedback and Test final answer locks on submit/reopen", flush=True)

def verify(url, env, opts):
    creator, creator_login = account(url)
    admin, admin_login = account(url)
    learner, _ = account(url)
    foreign, _ = account(url)
    seed_roles(env, creator_login["email"], admin_login["email"])
    complete_profile(learner)
    title = "UC07 isolated " + uuid4().hex
    course = creator.post("/studio/courses", {"title":title,"level":"A1"})
    edit = "/studio/courses/" + course["id"]
    review = "/admin/courses/" + course["id"]
    course = creator.post(edit + "/lessons", {"revision":course["revision"],"title":"UC07 lesson","instruction":"Read first."})
    lesson = course["lessons"][0]["id"]
    exercises = [
      ("mcq", {"prompt":"Choose the number","options":[{"id":"a","text":"Three"},{"id":"b","text":"Four"}]}, {"correctOptionIds":["b"]}),
      ("fill-blank", {"prompt":"___ then ___"}, {"acceptedAnswers":[["café"],["xin chào"]]}),
      ("typing", {"prompt":"Type the greeting"}, {"expected":"Tạm biệt."})
    ]
    for typ, prompt, rubric in exercises:
        course = creator.post(edit + "/lessons/" + lesson + "/exercises", {"revision":course["revision"],"type":typ,"prompt":prompt,"answer":rubric,"feedback":"UC07 feedback secret","maxPoints":5,"required":True})
    course = creator.post(edit + "/lessons", {"revision":course["revision"],"title":"Another snapshot","instruction":"Different lesson."})
    other_lesson = next(l["id"] for l in course["lessons"] if l["title"] == "Another snapshot")
    course = creator.post(edit + "/lessons/" + other_lesson + "/exercises", {"revision":course["revision"],"type":"typing","prompt":{"prompt":"Another exercise"},"answer":{"expected":"OTHER"}})
    course = creator.post(edit + "/submit", {"revision":course["revision"]})
    course = admin.post(review + "/approve", {"revision":course["revision"]})
    course = admin.post(review + "/publish", {"revision":course["revision"]})
    enrollment = learner.post("/enrollments", {"courseVersionId":course["id"]})
    def start(mode="Study", force=False):
        return learner.post("/sessions", {"enrollmentId":enrollment["id"],"lessonId":lesson,"mode":mode,"requestKey":str(uuid4()),"forceNew":force})
    state = start()
    sid = state["id"]
    route = "/sessions/" + sid
    endpoint = route + "/answers"
    mcq, fill, typing = [a["exerciseId"] for a in state["activities"] if a["type"] == "Exercise"]
    # A real exercise belonging to a different pinned lesson, not merely a random UUID.
    other = learner.post("/sessions", {"enrollmentId":enrollment["id"],"lessonId":other_lesson,"mode":"Study","requestKey":str(uuid4()),"forceNew":False})
    other_exercise = next(a["exerciseId"] for a in other["activities"] if a["type"] == "Exercise")
    # Test additive migration over a populated pre-UC07 snapshot. The DB is
    # isolated; verify the entire answer table is empty before reverting only
    # the new migration, then reapply it. No production DB or attempt deletion.
    sql(opts.sql_container, opts.database, "IF EXISTS (SELECT 1 FROM learning.AnswerSubmissions) THROW 51009, 'Test requires no pre-existing attempts', 1;")
    root = Path(__file__).resolve().parents[1]
    def migrate(target=None):
        cmd = ["dotnet","ef","database","update"] + ([target] if target else []) + [
            "--project","src/EStudy.Infrastructure","--startup-project","src/EStudy.Api","--context","StudyDbContext","--configuration","Release","--no-build"]
        subprocess.run(cmd, cwd=root, env=env, check=True, timeout=90)
    migrate("20261203072735_AddSessionActivitySnapshots")
    sql(opts.sql_container, opts.database, f"IF OBJECT_ID('learning.AnswerSubmissions') IS NOT NULL OR (SELECT COUNT(*) FROM learning.SessionActivities WHERE SessionId='{sid}') <> 4 THROW 51010, 'Pre-UC07 snapshot not preserved', 1;")
    migrate()
    assert learner.request(route) == state
    print("PASS populated UC07 upgrade: snapshot, revision and start history preserved", flush=True)
    serialized = json.dumps(state, ensure_ascii=False)
    for secret in ("correctOptionIds","acceptedAnswers","UC07 feedback secret","Tạm biệt."):
        assert secret not in serialized
    def body(exercise, answer, revision=None, key=None):
        return {"exerciseId":exercise,"revision":revision or state["revision"],"requestKey":key or str(uuid4()),"answer":answer}
    def count(n):
        sql(opts.sql_container, opts.database, f"IF (SELECT COUNT(*) FROM learning.AnswerSubmissions WHERE SessionId='{sid}') <> {n} THROW 51000, 'Unexpected attempts', 1;")
    def no_change(n, before):
        count(n)
        assert learner.request(route)["revision"] == before
    def submit(exercise, answer, correct, number):
        nonlocal state
        request = body(exercise, answer)
        result = learner.post(endpoint, request)
        assert result["correct"] is correct and result["earnedPoints"] == (5 if correct else 0)
        assert result["attemptNumber"] == number and result["feedback"] == "UC07 feedback secret"
        state = learner.request(route)
        assert next(a for a in state["latestAttempts"] if a["exerciseId"] == exercise) == result
        return request, result
    guest = Session(url)
    guest.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.UNAUTHORIZED)
    foreign.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.FORBIDDEN, "profile.onboarding_required")
    complete_profile(foreign)
    foreign.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.NOT_FOUND, "content.not_found")
    learner.post(endpoint, body(str(uuid4()), {"selectedOptionIds":["b"]}), H.NOT_FOUND, "learning.exercise_not_in_snapshot")
    learner.post(endpoint, body(other_exercise, {"text":"OTHER"}), H.NOT_FOUND, "learning.exercise_not_in_snapshot")
    for ex, invalid in [(mcq, {"selectedOptionIds":["unknown"]}), (mcq, {"selectedOptionIds":["b","b"]}), (fill, {"answers":["café"]}), (typing, {"text":"  "}), (typing, None)]:
        learner.post(endpoint, body(ex, invalid), H.BAD_REQUEST, "learning.invalid_answer")
    no_change(0, state["revision"])
    old, first = submit(mcq, {"selectedOptionIds":["a"]}, False, 1)
    second_request, second = submit(mcq, {"selectedOptionIds":["b"]}, True, 2)
    submit(mcq, {"selectedOptionIds":["a"]}, False, 3)
    assert learner.post(endpoint, old) == first and learner.post(endpoint, second_request) == second
    learner.post(endpoint, old | {"answer":{"selectedOptionIds":["b"]}}, H.CONFLICT, "learning.conflicting_request")
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}, revision=old["revision"]), H.CONFLICT, "learning.session_concurrent_update")
    submit(fill, {"answers":["cafe","xin chào"]}, False, 1)
    submit(fill, {"answers":[unicodedata.normalize("NFD","café"),"  xin\t chào  "]}, True, 2)
    submit(typing, {"text":"tạm biệt."}, False, 1)
    submit(typing, {"text":unicodedata.normalize("NFD","Tạm biệt.")}, True, 2)
    count(7)
    same = body(mcq, {"selectedOptionIds":["b"]})
    results = parallel(learner, endpoint, [same,same])
    assert [s for s,_ in results] == [200,200] and results[0][1] == results[1][1]
    count(8)
    state = learner.request(route)
    same = body(mcq, {"selectedOptionIds":["b"]})
    results = parallel(learner, endpoint, [same,same | {"answer":{"selectedOptionIds":["a"]}}])
    assert sorted(s for s,_ in results) == [200,409]
    assert next(x for s,x in results if s == 409)["code"] == "learning.conflicting_request"
    count(9)
    state = learner.request(route)
    results = parallel(learner, endpoint, [body(mcq, {"selectedOptionIds":["a"]}),body(mcq, {"selectedOptionIds":["b"]})])
    assert sorted(s for s,_ in results) == [200,409]
    assert next(x for s,x in results if s == 409)["code"] == "learning.session_concurrent_update"
    count(10)
    state = learner.request(route)
    learner.request(endpoint, H.BAD_REQUEST, body(mcq, {"selectedOptionIds":["b"]}))
    before = state["revision"]
    # SQL Server rejects the EF UPDATE with an enabled trigger (or throws from
    # the trigger itself). The same transaction must not leave an attempt row.
    sql(opts.sql_container, opts.database, "CREATE TRIGGER learning.UC07RejectSessionUpdate ON learning.Sessions AFTER UPDATE AS BEGIN THROW 51007, 'UC07 injected write failure', 1; END;")
    try:
        learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.INTERNAL_SERVER_ERROR)
    finally:
        sql(opts.sql_container, opts.database, "DROP TRIGGER learning.UC07RejectSessionUpdate;")
    no_change(10, before)
    state = learner.post(route + "/pause", {"revision":before})
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.CONFLICT, "learning.session_paused")
    count(10)
    state = learner.post(route + "/resume", {"revision":state["revision"]})
    # Simulate elapsed server time without a two-minute test delay.
    sql(opts.sql_container, opts.database, f"UPDATE learning.Sessions SET LastActivityAt=DATEADD(second,-121,SYSDATETIMEOFFSET()) WHERE Id='{sid}';")
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.CONFLICT, "learning.session_paused")
    state = learner.request(route)
    assert state["status"] == "Paused"
    count(10)
    test_state = start("Test", True)
    state = learner.request(route)
    assert state["status"] == "Abandoned"
    learner.post(endpoint, body(mcq, {"selectedOptionIds":["b"]}), H.CONFLICT, "learning.session_not_open")
    count(10)
    test_route = "/sessions/" + test_state["id"]
    test_endpoint = test_route + "/answers"
    test_request = body(mcq, {"selectedOptionIds":["a"]}, revision=test_state["revision"])
    result = learner.post(test_endpoint, test_request)
    assert result["correct"] is None and result["earnedPoints"] is None and result["feedback"] is None
    assert result["attemptNumber"] == 1
    saved_test = learner.request(test_route)
    learner.post(test_endpoint, body(mcq, {"selectedOptionIds":["b"]}, revision=result["revision"]),
                 H.CONFLICT, "learning.test_attempt_finalized")
    assert learner.post(test_endpoint, test_request) == result
    learner.post(test_endpoint, test_request | {"answer": {"selectedOptionIds":["b"]}},
                 H.CONFLICT, "learning.conflicting_request")
    assert learner.request(test_route) == saved_test
    another = learner.post(test_endpoint,
                           body(fill, {"answers":["café","xin chào"]}, revision=result["revision"]))
    assert another["attemptNumber"] == 1 and another["correct"] is None
    sql(opts.sql_container, opts.database,
        f"IF (SELECT COUNT(*) FROM learning.AnswerSubmissions WHERE SessionId='{test_state['id']}') <> 2 THROW 51000, 'Unexpected Test attempts', 1;")

    practice = start("Practice", True)
    practice_endpoint = "/sessions/" + practice["id"] + "/answers"
    result = learner.post(practice_endpoint, body(mcq, {"selectedOptionIds":["a"]}, revision=practice["revision"]))
    assert result["correct"] is False and result["attemptNumber"] == 1
    result = learner.post(practice_endpoint, body(mcq, {"selectedOptionIds":["b"]}, revision=result["revision"]))
    assert result["correct"] is True and result["earnedPoints"] == 5 and result["feedback"] == "UC07 feedback secret"
    assert result["attemptNumber"] == 2
    start("Study", True)
    print("PASS HTTP/SQL: normalization, both latest transitions, malformed, owner, snapshot, state, idle, same/different key races, rollback, Test final attempt and replay", flush=True)
    browser(learner, title)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-container", required=True)
    parser.add_argument("--database", required=True)
    opts = parser.parse_args()
    env = os.environ | {"ASPNETCORE_ENVIRONMENT":"Development","DOTNET_ENVIRONMENT":"Development","Logging__LogLevel__Default":"Warning"}
    require_isolated_db(env, opts.database)
    with tempfile.TemporaryDirectory() as keys:
        env["DataProtection__KeysPath"] = keys
        with run_api("http://localhost:5080", env):
            verify("http://localhost:5080", env, opts)

if __name__ == "__main__":
    main()
