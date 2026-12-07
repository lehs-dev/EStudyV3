# V6.2 integration plan

## 0. Import and baseline

Reference source: original owner-provided estudy-demo-v6.2.zip (115 files; 2,549,743 bytes uncompressed; SHA-256 686e625ed207b26df75b12eb7230f5d546c4ece430db66cd3bf3944b76b7a7d4). **Import pending in this preparation PR**; do not assume the placeholder folder is the full project. The owner may commit the original ZIP as docs/estudy-demo-v6.2.zip or extract its top-level estudy-demo-v6.2 folder into docs/. Preserve the reference AGENTS.md and REFERENCE-STATUS.md; verify archive and assets before building. See the reference status file.

Baseline V3: main merge 3ae2f6e90ab3baf494187f91826ed2bad2d2b6bb (PR #56, Guest landing, 19/19 exact-head workflow runs, 63/63 checks). Those results are historical, not verification of this new integration.

## 1. Adopt frontend

Run the actual reference with Node/Vite, build early, capture screenshots at desktop/mobile. Read README, SCOPE-MAPPING, docs/AGENT-INTEGRATION-V6.2.md, FUNCTIONAL-SPEC, API-CONTRACT, ERD, QA and source; note demo mock state. Adopt the reference into client/ and keep the original intact. Preserve styles, assets, layouts, routing, mascot, learning runner and role workspaces. Keep one official app. Reuse V3 auth/API helpers or add a simple adapter. Ensure build and core navigation before integration.

## 2. Connect core data end-to-end

Use V3's existing /api/v1 auth, profile, learner-home, catalog, enrollments, sessions, progress, curricula, daily-plan, dictionary, vocabulary and teacher/admin endpoints when useful. Inspect Program.cs and endpoint classes rather than relying on old docs. Direct screen-specific projections/DTOs and breaking changes are authorized. Map backend data to V6.2 view models; no fake-success or silent localStorage fallback.

- Guest landing, login/register, demo accounts, profile wizard, Learner dashboard, curriculum and progress.
- Learning: choose between adapting CourseVersion/Enrollment/Lesson sessions and a simple separate self-study module. Existing V3 has Study/Practice/Test; V6.2 interaction modes are distinct. Use one scoring/XP policy and reuse SRS P-05/v1 where practical; document any changes. Persist attempts/results, progress, XP and saved words.
- Teacher: existing distinct accounts, profiles, Studio, roster, assignment, review and analytics; simplify only as needed.
- Admin: existing roles, applications, content review/publish, moderation, statistics; make dashboard populated and actions work.

## 3. Fill gaps and data

Implement all six learning modules (typing, vocabulary, grammar, pronunciation, reading/translation, video) with deterministic scoring and real persistence for important results. Use local allowed media, native TTS/record/playback with graceful fallback. No AI speech grading. Owl uses dictionary and saved vocabulary. Add simple personal word sets or other visible CRUD as needed. Payment/refund/email/external features can be labeled local simulations; no real transactions. Avoid dead routes; clearly mark any deferred functionality.

SQL Server: retain working tables, add/simplify or recreate where faster; explicit reset guard for only the local demo DB. Seed Guest-accessible content, Learner/Teacher/Admin synthetic accounts, courses, six modules, words, due reviews, history, XP, assignments, pending/published courses and moderation examples. Seed deterministic but realistic totals. Provide documented credentials and repeatable commands.

## 4. Demo hardening and handoff

Run actual builds and fresh DB migration/seed; run the official UI against real API/SQL. Exercise all roles, refresh/restart persistence, error states, local assets and offline operation after dependencies installed. Fix visible issues first; record what is simulated/deferred. Existing tests may be updated for intentional approved changes; no fake green. Use the checklist and produce runbook, walkthrough, verification report and final branch/commit. Owner decides merge/archive.
