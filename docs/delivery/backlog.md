# Implementation backlog

Each milestone implement vertical slices, update traceability, include tests and acceptance. Agent reads AGENTS.md, relevant skills, rules, UC and ADR. No invented APIs or unapproved business rule changes.

| Milestone | Deliverables / dependency | Exit criteria |
|---|---|---|
| M0 Foundation | four layers, EF migration, local Identity, React shell, docs, CI, content slice | Restore/build/test, SQL Server, demo and authorization checks recorded in the [M0 report](verification.md) |
| M1 Identity and governance | verify email/reset, role editor, delegation/last admin/audit, creator grant, profile | AUTH tests including revoke/race, admin MFA before public |
| M2 Authoring | course/sections/block schemas, edit/reorder/preview, immutable version snapshot, review history, media rights | owner/lock/approve/publish, versioning tests |
| M3 Learning engine | enroll, session, typing/MCQ/fill, score/feedback, progress, resume | idempotent submission/completion; version fixed; E2E learner |
| M4 Retention | vocabulary entry/sense, personal bank, due scheduling/log, daily plan | SRS due + ownership + retry tests |
| M5 Engagement/analytics | XP ledger, streak, goal, Creator aggregate analytics | atomic/unique XP, timezone tests, privacy |
| M6 Optional | grammar/dictionary/media, AI, IPA, video, leaderboard, reports/reviews | individual AC; quota/consent and licenses |
| M7 QA/release | deployment ADR, security, real SQL integration, E2E, load/accessibility, recovery | NFR gates, demo, report |

Use the [M0 report](verification.md) and the [local setup](../../README.md) to rerun the foundation checks. For later changes, list rule IDs, actor, permissions, invariants, transaction, API/UI, tests, migration and risks in each change plan.
