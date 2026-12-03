# Implementation backlog

Each milestone implement vertical slices, update traceability, include tests and acceptance. Agent reads AGENTS.md, relevant skills, rules, UC and ADR. No invented APIs or unapproved business rule changes.

See the [UC-01–30 status on main](uc-status.md) and [GitHub PR prompts with CI acceptance](chatgpt-pr-prompts.md) for the current delivery order.

| Milestone | Deliverables / dependency | Exit criteria |
|---|---|---|
| M0 Foundation | four layers, EF migration, local Identity, React shell, docs, CI, content slice | Restore/build/test, SQL Server, demo and authorization checks recorded in the [M0 report](verification.md) |
| M1 Identity and governance | verify email/reset, role editor, delegation/last admin/audit, creator grant, profile | AUTH tests including revoke/race, admin MFA before public |
| M2 Authoring | course/sections/block schemas, edit/reorder/preview, immutable version snapshot, review history, media rights | owner/lock/approve/publish, versioning tests |
| M3 Learning engine | enroll, session, typing/MCQ/fill, score/feedback, progress, resume | idempotent submission/completion; version fixed; E2E learner |
| M4 Retention | vocabulary entry/sense, personal bank, due scheduling/log, daily plan | SRS due + ownership + retry tests |
| M5 Engagement/analytics | XP ledger, streak, goal, Creator aggregate analytics | atomic/unique XP, timezone tests, privacy |
| M6 Optional | grammar/dictionary/media, IPA, video, leaderboard, reports/reviews; AI architecture only (deferred integration) | individual AC; ranking privacy and licenses; AI-specific gates deferred |
| M7 QA/release | deployment ADR, security, real SQL integration, E2E, load/accessibility, recovery | NFR gates, demo, report |

Use the [M0 report](verification.md) and the [local setup](../../README.md) to rerun the foundation checks. For later changes, list rule IDs, actor, permissions, invariants, transaction, API/UI, tests, migration and risks in each change plan.

Owner review 03/12/2026: Teacher separate role; Admin course assignment and ownership approved; approve permission contract and partnership application review criteria before implementation. Leaderboard mandatory eligible participation with anonymity, daily/weekly/monthly/all-time. No AI migration/provider/runtime in M0–M7; future integration needs separate approval.

Review 3: M1 Teacher partnership form/decision/role grant (workflow proposed; no self-grant); M2 Teacher course ownership and Admin assignment. Plan reviewed legacy Creator grant migration, no automatic escalation. M4 approved SRS intervals; M5/M6 leaderboard UTC+7 and ShowName default.

Teacher Partnership review: authorized Admin approves/rejects; applicant may edit/reapply after rejection. Form: full name, bio, teaching experience, motivation, qualification/certification. Approve provisions a distinct Teacher login/role only and sends in-app notification to original Learner; email future. Teacher workspace/API isolated, no automatic role switch. Approved: retain original Learner account unchanged; separate Teacher login uses a unique system-generated username, password self-set at activation. Proposed activation implementation, expiry/reissue and recovery remain pending. No source/runtime migration implied.

M1 / UC-01: registration + 24h email confirmation, resend, Learner account and AccountState, SMTP/Mailpit; see [UC-01 notes](uc01-registration.md). Password recovery, workspace isolation, Teacher provisioning and admin hardening remain separate M1 tasks.

M1 / UC-02: [đăng nhập, reset và session protection](uc02-authentication.md), Auth Modal chung UC-01/02, token reset 30m, session 8h/30d, stamp revocation và notification. No migration. Teacher login/recovery, Admin MFA, audit and broader workspace isolation remain separate tasks. Every implementation PR includes substantive src/, tests/, docs/ changes per AGENTS.md.

M1 / UC-03 [Learning Profile](uc03-learning-profile.md): mandatory onboarding before enroll/study, preferences and Settings. Muse 1 reuses guard and profile source; Placement Test extension pending skill coverage, item bank, scoring/calibration, retake and privacy. No assessment table now.
