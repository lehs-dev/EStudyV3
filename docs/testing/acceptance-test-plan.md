# Test plan

## Commands
`dotnet restore EStudy.slnx`, `dotnet build EStudy.slnx -c Release --no-restore`, `dotnet test EStudy.slnx -c Release --no-build`, and `cd client && npm ci && npm run build`. Apply the initial migration to an isolated SQL Server database per the [README](../../README.md) before running `python3 tests/m0_workflow.py`. CI checks build, xUnit, model drift and the frontend build. See the [M0 report](../delivery/verification.md) for actual execution results.

| ID | Given / When / Then | Trace | Scope / status |
|---|---|---|---|
| T-01 | empty draft submit → conflict, unchanged | BR-008 | Domain test source |
| T-02 | author approves own in-review → denied | BR-018 | Domain test source |
| T-03 | publish before approval denied; Published immutable | BR-012,014 | Domain test source |
| T-04 | return blank reason denied; valid return + resubmit | BR-046–047 | Domain test source |
| T-05 | add lesson changes root revision | concurrency | Domain test source |
| T-06 | SRS Again/Hard/Good/Easy with explicit now | BR-033 | Domain theory source |
| T-07 | learner create denied; no commit | AUTH-004 | App test source |
| T-08 | Creator modifies other owner → 404 | BR-013 | App test source |
| T-09 | stale expected revision → 409 no mutation | concurrency | App test source |
| T-10 | Admin without approve permission denied | AUTH-004 | App test source |
| T-11 | project refs only allowed | NFR-08 | architecture test source |
| T-12 | two writers load same revision; one commit, one conflict | BR-047 | Verified on SQL Server in M0 |
| T-13 | DB model/migration roundtrip preserves private collection | NFR-05 | Verified on SQL Server in M0 |
| T-14 | anonymous mutate, forged owner, wrong permission, CSRF absent → deny | AUTH-010–012 | HTTP smoke passed in M0 |
| T-15 | permission revoked in DB while cookie active → next request 403 | AUTH-009 | HTTP smoke with Docker passed in M0 |
| T-16 | last super admin cannot be removed under race | AUTH-007 | SQL integration planned |
| T-17 | role edit escalation and audit atomic | AUTH-006,008 | SQL integration planned |
| T-18 | publish shows catalog; draft/inreview/approved hidden | BR-012 | HTTP and Chromium smoke passed in M0 |
| T-19 | enroll unique; session pin version; answer key duplicate/conflict | BR-019–021,029 | planned |
| T-20 | incomplete session cannot complete; completed != passed | BR-022–024 | planned |
| T-21 | two completion retries → one XP, progress consistent | BR-029,038 | SQL planned |
| T-22 | learner A cannot review B vocab; due log dedup | BR-030–035 | planned |
| T-23 | streak midnight/timezone and gap | BR-040–042 | planned |
| T-24 | AI timeout leaves pending/no false wrong | BR-057 | planned |
| T-25 | published snapshot stays unchanged across new version | BR-014,026 | planned |
| T-26 | keyboard, mobile, error/empty/loading; no answer leak | NFR-02–04 | E2E planned |
| T-27 | report reason, unpublish audit, creator aggregate privacy | BR-050–052 | planned |

Manual baseline walkthrough README. On each mutation inspect persisted state and negative path. Test DB isolated; never reset live. Release checklist: build pass, unit+real SQL+HTTP integration, UI E2E, migration review, accessibility, audit/security, restore backup. Record actual results; no blanket skip/disable.
