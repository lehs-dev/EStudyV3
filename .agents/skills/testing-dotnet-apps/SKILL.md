---
name: testing-dotnet-apps
description: Write domain, application, EF Core integration, ASP.NET Core API, regression and architecture tests. Use when adding or modifying behavior, fixing bugs, or verifying architectural boundaries.
---


# Testing .NET applications

Use the repository's runner and assertion library. Do not introduce a second framework without need. Tests explain behavior, not implementation details.

| Scope | Prove |
|---|---|
| Domain unit | Invariants, legal and illegal transitions, no partial mutation, event facts, value equality |
| Application unit | Orchestration, authorization, errors, cancellation, commit policy; use narrow fakes |
| Persistence integration | Real provider mappings, constraints, concurrency, transaction rollback and outbox atomicity |
| API integration | Actual HTTP pipeline, auth, contract, errors and tenant isolation |
| Architecture | Project references and prohibited dependency/type relationships |

- Arrange/Act/Assert with meaningful test names; deterministic clock/IDs and isolated data. Do not use sleeps to synchronize; use bounded polling/signals where necessary.
- Test business rules directly on aggregates without mocking domain objects. Cover boundary values, invalid cases, repeated actions and unchanged state on failure.
- Do not mock EF DbSet or use EF InMemory to prove relational semantics. SQLite may be useful for narrow tests but cannot prove behavior of another provider. Use isolated real provider (existing containers/test DB), apply migrations and clean safely. Never connect tests to production.
- For ASP.NET Core, use the established test host (e.g., WebApplicationFactory) and controlled auth scheme; include actual auth configuration tests where appropriate.
- Add regression test reproducing bug before fix when practical. Do not weaken assertions, skip tests or increase timeouts without a specific reason. Architecture tests should fail when a forbidden reference is introduced.

Run focused tests, then relevant suite/build. Inspect runner configuration before passing filters: VSTest and Microsoft.Testing.Platform differ. Record commands, counts/results and environmental blockers. See root AGENTS.md for command baseline.

## EStudy verification
xUnit domain/application/architecture tests; real SQL Server and HTTP integration tests are backlog (no claim already run). Follow docs/testing/acceptance-test-plan.md. Test unauthorized creator, self review, missing permission, revision conflict, duplicate submission and XP, timezone. Run React type/build and E2E when added. No Docker? state blocker, do not replace with mock SQL proof.
