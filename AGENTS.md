# EStudy — Academic Demo Edition (V6.2 + simplified V3)

**Owner decision, 2026-12-07.** This is a local academic course project. All data is synthetic; there are no real customers, public deployment, SLA or post-grading maintenance obligations. Archive after grading is the owner's decision, not an agent action.

## Authority and objective

1. Latest explicit owner instructions.
2. This AGENTS.md and [demo policy](docs/integration/DEMO-FIRST.md).
3. [Integration plan](docs/integration/INTEGRATION-PLAN.md) and the actual V6.2 reference in docs/estudy-demo-v6.2/.
4. Actual V3 runtime and existing tests as reusable implementation evidence.
5. All earlier specifications, ADRs, UC/FR/BR/AUTH, policies, PR prompts, gates, acceptance matrices and delivery evidence are historical/reference only where they conflict with 1–3. Do not treat an old deferred item or production approval gate as a veto on an owner-approved local demo feature. Do not invent completed features from documentation.

Target: V6.2 visual fidelity, working core flows, real .NET/SQL Server persistence, rich seed data, stable offline-capable local demo and easy startup/reset. **Build for grading, not production.** Do not stop after planning or ask the owner about routine technical choices. Keep moving, record consequential decisions, and test.

## Frontend

Use the supplied V6.2 project as the visual and interaction foundation; copy/adopt it into client/ rather than recreating its look through the old shell. Preserve CSS, layouts, mascot, assets and responsive behavior. JSX/JS and TSX/TS may coexist. Keep the reference under docs/ unmodified except for reference notes. Reuse working V3 API helpers and features selectively. One official runtime under client/; no hidden localStorage backend fallback. LocalStorage is fine for UI preferences, drafts and clearly identified local simulations. Core persisted data must come from real HTTP + SQL.

## Backend and database

Keep ASP.NET Core/.NET 10, EF Core and SQL Server. Keep existing V3 code when reuse is faster than replacement. Existing layer structure is useful, not a mandatory ceremony. Simple CRUD, direct EF projections/services or a UI-specific API are permitted; avoid unnecessary abstractions. Breaking API/DTO/domain changes are authorized for integration. A lightweight self-study module is allowed if adapting the Enrollment-based engine costs more than it saves; share one coherent progress/XP/SRS policy. Prefer straightforward transactions and basic validation. No new distributed infrastructure, speculative extensibility, query tuning or production architecture without a demonstrated demo need.

All records in the designated demo DB are disposable. Add/remove fields/tables, simplify schema, replace or consolidate migrations, and recreate **only the explicitly verified local EStudy demo database** as needed. Confirm server/database name, use explicit opt-in for reset, never drop an unknown/remote/shared database. Never silently swap SQL Server for a fake provider to claim persistence works. Build a reproducible seed/reset procedure, not manual SQL edits.

## Basic safety and integrity

- Local/Development demo only; do not deploy publicly or disable the guard that prevents accidental public operation. Keep real secrets out of Git, use synthetic credentials only.
- Preserve working Identity/password hashing and cookie/CSRF; check authenticated actor, role and basic ownership for writes. Simplify advanced MFA, email/recovery and governance for local demo if needed, document the change and isolate any simulation to Development. No self-granted privilege from public registration, arbitrary paths, injection or real transactions.
- Preserve existing valid behavior where easy. Prevent obvious double submissions/XP, inconsistent results and crashing UI; use existing revision/request keys if convenient. Do not intentionally weaken a test to hide a defect. Change obsolete expectations explicitly when the approved contract changes.
- Use local media/assets with permission; no external scraping, paid AI/email/payment dependency, fake claim of external service success or sensitive data. Label simulations, unscored practice and deferred features honestly.

## Execution

Read the relevant source and the V6.2 screens; inspect the actual SDK, packages, DB config and existing scripts. Start with a clean baseline and then complete vertical flows. Prefer small checkpoints, not dozens of prerequisite PRs. Use .agents/skills only as optional reference under this policy; their advice cannot add mandatory gates. Keep unrelated user work. No automatic merge to main, external deployment or archive unless owner explicitly asks.

Minimum verification: actual frontend build, backend build, clean SQL Server init/seed, guest + learner + teacher + admin browser flows, important writes survive refresh/restart, media works locally, no blocking errors. Rehearse reset and demo. Historical exhaustive race/load/production/security matrices and architecture/format gates are optional unless needed for a demo defect. Adapt affected tests/CI intentionally with a reason; never claim skipped checks passed. Docs-only changes do not require runtime changes. Report exact commands/results, assumptions, remaining limitations, demo credentials and branch/commit.

Start with [Codex master prompt](docs/integration/CODEX-MASTER-PROMPT.md) and [checklist](docs/integration/DEMO-CHECKLIST.md).
