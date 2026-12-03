# Functional Requirements / Traceability

M = Must, S = Should, C = Could. Partial = starter subset; Planned = no implementation. See the [UC-01–30 status](../delivery/uc-status.md) and [verification evidence](../delivery/verification.md).

| FR | Capability | Priority | UC | Rules | Status |
|---|---|---|---|---|---|
| FR-01 | Register/login/logout, session protection | M | 01,02 | 001–004 | UC-01 and UC-02 complete for email accounts (PR #5, #10): confirmation/resend, login/Remember Me, password recovery and session stamp revocation. Admin MFA and Teacher account flows are separate release work. |
| FR-02 | Learning Profile/onboarding | M | 03,14 | 005–007 | UC-03 and UC-14 complete for the profile, onboarding and goal/timezone settings (PR #16). Daily progress/snapshots and placement assessment remain extensions. |
| FR-03 | Catalog public/filter/preview | M | 04 | 012 | Public list, title/Level/Topic filters, stable pagination, preview; [UC-04 implementation and verification](../delivery/uc04-catalog.md) |
| FR-04 | Enrollment version | M | 05 | 019–020 | UC-05 complete (PR #9): idempotent enrollment pinned to a Published version and my enrollments list. |
| FR-05 | Learning session start/resume | M | 06,09 | 019–020,024–025 | Partial: UC-06 activity snapshot implemented in PR #45 (ordered blocks, pinned rubric/settings/threshold, safe current activity, legacy text, owner/onboarding, idempotency and restart). Course/lesson threshold overrides await approved configuration; UC-09 pause/auto-pause and restore of cursor/submissions remain separate. |
| FR-06 | Exercise engine: typing, MCQ, fill | M | 07 | 011,021,059 | Planned |
| FR-07 | Completion, score, progress | M | 08,13 | 022–029 | Planned |
| FR-08 | Personal vocabulary + SRS | M | 10,11 | 030–036 | Partial: UC-11 pure scheduling policy and unit test. Learner bank, persistence and due/review flow pending. |
| FR-09 | Dictionary and audio | S | 12 | 017,030 | Planned |
| FR-10 | Goal, XP, streak | S | 14,15 | 037–044 | Planned |
| FR-11 | AI assist | C | 16 | 053–059 | Deferred: architecture only, no integration M0–M7 |
| FR-12 | Review/report | C | 17,29 | 048–051 | Planned |
| FR-13 | Course draft | M | 18 | 010,013 | UC-18 complete in current Creator Studio (PR #8): draft with optional Summary/Objective and up to three predefined Topics. |
| FR-14 | Section/lesson/block builder | M | 19,20 | 008–011 | Partial. UC-19 merged (PR #13), with a SQL reorder regression. UC-20 merged (PR #18) with instruction blocks and MCQ/fill-blank/typing; [PR #26 follow-up](../delivery/uc19-20-regression.md) fixes reorder, malformed-answer validation and SQL fixtures; behavior commit `5852e827` verified by 159 xUnit tests and six SQL/Mailpit jobs. Pending integration; this does not claim completion of other authoring or learning-engine UCs. |
| FR-15 | Media management | S | 21 | 017 | Planned |
| FR-16 | Preview mode | M | 22 | 011,037 | Partial: Studio shows a visual preview. Shared learner renderer and evaluator pending. |
| FR-17 | Review lifecycle | M | 23,26,27 | 012,018,045–047 | Partial: starter submit/queue/approve/return/publish. Durable review rounds, scoped queue/detail and decision history/audit pending. |
| FR-18 | Versioning/archival | M/S | 24 | 014–016 | Partial: published immutable, branch/archive planned |
| FR-19 | Creator analytics | S | 25 | 052 | Planned |
| FR-20 | Dynamic role permission management | M | 28 | AUTH-001–012 | Partial: DB role grants + local seed only; Teacher role separate; Admin assignment approved, permission codes pending |
| FR-21 | Admin audit and moderation | M | 28–30 | AUTH-008,051 | Planned |
| FR-22 | Daily plan recommendation | S | 03,13,14 | 006,027 | Planned |
| FR-23 | Grammar content + quiz | S | 07,20 | 011,059 | Planned |
| FR-24 | IPA, video, translation, leaderboard | C | 07,15,16 | 017,043,054 | Planned |

Starter acceptance: register separate Creator and Admin accounts, grant permissions, create a draft with a text lesson, submit, return or approve, then publish. Public catalog shows only Published courses. The M0 report records checks for missing permissions, foreign ownership, self-review, stale revisions and missing CSRF tokens.

Owner review 03/12/2026: FR-05/06/07 one open session per lesson, auto-pause 120s, latest valid attempt, threshold 80% overridable by scoped Teacher; FR-10/24 leaderboard daily/weekly/monthly/all-time, mandatory eligible participation with anonymous display option. FR-11 and AI-specific FR-24 functionality deferred beyond current M0–M7; no runtime AI dependency. Feature implementation status otherwise unchanged.

Review 3: Teacher partnership application from Learner Settings, own/create course and Admin assignment (target; form and approval criteria pending). Creator is a legacy M0 role/authoring responsibility in target. Leaderboard Asia/Ho_Chi_Minh, ShowName default; SRS stages 0–6 approved. Implementation status unchanged.

Teacher Partnership review: authorized Admin approves/rejects; applicant may edit/reapply after rejection. Form: full name, bio, teaching experience, motivation, qualification/certification. Approve provisions a distinct Teacher login/role only and sends in-app notification to original Learner; email future. Teacher workspace/API isolated, no automatic role switch. Approved: retain original Learner account unchanged; separate Teacher login uses a unique system-generated username, password self-set at activation. Proposed activation implementation, expiry/reissue and recovery remain pending. No source/runtime migration implied.
