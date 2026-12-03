# Implementation backlog

Each milestone implement vertical slices, update traceability, include tests and acceptance. Agent reads AGENTS.md, relevant skills, rules, UC and ADR. No invented APIs or unapproved business rule changes.

Xem [kế hoạch tích hợp](integration-plan.md), [trạng thái UC-01–30](uc-status.md) và [prompt theo owner](chatgpt-pr-prompts.md) để chọn công việc và gate theo head hiện tại.

| Milestone | Deliverables / dependency | Exit criteria |
|---|---|---|
| M0 Foundation | four layers, EF migration, local Identity, React shell, docs, CI, content slice | Restore/build/test, SQL Server, demo and authorization checks recorded in the [M0 report](verification.md) |
| M1 Identity and governance | verify email/reset, role editor, delegation/last Super Admin/audit, Teacher Partnership, profile | AUTH tests including revoke/race, Admin MFA before public, separate account activation |
| M2 Authoring | course/sections/block schemas, edit/reorder/preview, immutable version snapshot, review history, media rights | owner/lock/approve/publish, versioning tests |
| M3 Learning engine | enroll, session, typing/MCQ/fill, score/feedback, progress, resume | idempotent submission/completion; version fixed; E2E learner |
| M4 Retention | vocabulary entry/sense, personal bank, due scheduling/log, daily plan | SRS due + ownership + retry tests |
| M5 Engagement/analytics | XP ledger, streak, goal, Teacher aggregate analytics | atomic/unique XP, timezone tests, small-cohort suppression |
| M6 Optional | grammar/dictionary/media, IPA, video, leaderboard, reports/reviews; AI architecture only (deferred integration) | individual AC; ranking privacy and licenses; AI-specific gates deferred |
| M7 QA/release | deployment ADR, security, real SQL integration, E2E, load/accessibility, recovery | NFR gates, demo, report |
| Teacher-guided | approved public Teacher profile → course offering/enrollment → scoped roster/progress → revoke/withdraw | [ADR 0002](../architecture/decisions/0002-teacher-guided-learning.md), effective authorization, verified E2E-13 on persisted relationships |

Use the [M0 report](verification.md) and the [local setup](../../README.md) to rerun the foundation checks. For later changes, list rule IDs, actor, permissions, invariants, transaction, API/UI, tests, migration and risks in each change plan.

Áp dụng [chính sách đã duyệt](../architecture/database/policies-rollout.md) cho Teacher Partnership, Legacy Creator, SRS, XP, leaderboard và AI. Ưu tiên một lát cắt Teacher-guided dùng chung learning engine. Việc giao bài, nhận xét cá nhân, lớp học và lịch dạy thuộc backlog sau ADR 0002. Payment, booking, live call, chat realtime và manual grading cần quyết định phạm vi riêng.

M1 / UC-01: registration + 24h email confirmation, resend, Learner account and AccountState, SMTP/Mailpit; see [UC-01 notes](uc01-registration.md). Password recovery, workspace isolation, Teacher provisioning and admin hardening remain separate M1 tasks.

M1 / UC-02: [đăng nhập, reset và session protection](uc02-authentication.md), Auth Modal chung UC-01/02, token reset 30m, session 8h/30d, stamp revocation và notification. No migration. Teacher login/recovery, Admin MFA, audit and broader workspace isolation remain separate tasks. Every implementation PR includes substantive src/, tests/, docs/ changes per AGENTS.md.

M1 / UC-03 [Learning Profile](uc03-learning-profile.md): mandatory onboarding before enroll/study, preferences and Settings. Muse 1 reuses guard and profile source; Placement Test extension pending skill coverage, item bank, scoring/calibration, retake and privacy. No assessment table now.
