# EStudy V3 — .NET 10 / C# 14 / React — Clean Architecture & Rich Domain

Build maintainable software around business behavior. Domain correctness, security and consistency outrank convenience or novelty. These are repository conventions, not a mandate to rewrite existing code.

## Discover before editing

- Read the nearest `AGENTS.md`, relevant ADRs, sibling code and tests. Inspect `global.json`, `Directory.Build.props`, `Directory.Packages.props`, project references, `.csproj`, tool manifests and CI. Confirm target frameworks, package versions, provider and test runner. Do not invent project names, APIs or domain rules.
- Use the skills below when their triggers apply; open only the needed references. If the host does not discover skills automatically, read the matching `SKILL.md` directly.
- Preserve unrelated changes. Follow established domain vocabulary and patterns. If existing code contradicts an architectural rule, report it and fix only what the task requires; do not silently introduce a competing convention.
- For nontrivial changes, state acceptance criteria, affected boundaries, invariants, authorization and transaction risks before implementation. If a business ambiguity affects correctness, obtain clarification or explicitly document a safe assumption; never guess sensitive policy.

## Actual layout and product contracts

| Project | Responsibility | Allowed project dependencies |
|---|---|---|
| `src/EStudy.Domain` | Aggregates, entities, value objects, domain services/events | None of the outer layers |
| `src/EStudy.Application` | Use cases, DTOs, ports, orchestration | Domain |
| `src/EStudy.Infrastructure` | EF Core, persistence, integrations, workers/adapters | Application, Domain |
| `src/EStudy.Api` | HTTP contracts, endpoints, auth, DI composition root | Application; Infrastructure for composition only |
| `client/` | React + TypeScript + Vite, workspace UI | HTTP contracts only |
| `tests/` | Domain/application unit, integration, API and architecture tests | As needed for test scope |

Organize by bounded context/feature within layers. Prefer a modular monolith until deployment or scaling needs justify distribution. Dependency arrows point inward; no ASP.NET Core, EF Core, serialization or broker concerns in Domain. Use separate executable hosts only when justified.

## Project-specific baseline

- Read `docs/README.md`, `docs/business/rules.md`, `docs/requirements/functional.md` and the relevant UC/US before changing behavior. `docs/delivery/backlog.md` and `verification.md` distinguish target from implemented. Never treat proposed XP, SRS or thresholds as verified AIO rules.
- SQL Server is the only relational provider. EF Core mappings in Infrastructure; use local migration instructions in README. Do not replace SQL Server with PostgreSQL/SQLite/InMemory to make a test pass.
- Guest preview; authenticated target has two groups: Learner/Teacher (platform users) and Admin (platform management with dynamic permissions). Teacher is a distinct role, owns/creates courses, Admin assigns Teachers; Learner submits a Teacher partnership application from Settings. Creator is a legacy M0 role / authoring responsibility in target, pending reviewed migration; Reviewer is an Admin responsibility. Admin with permission approves/rejects Teacher partnership; provision a separate Teacher account, notify original Learner in-app (email future), isolate Teacher workspace/API. Form fields and reapply approved; original Learner retained, generated Teacher username and self-set activation password approved; GV01–GV08 approved activation TTL/reissue, independent recovery channel and exact 29-code catalogue; runtime activation and operational recovery acceptance remain gated. Never deliver plaintext credentials. AI is architecture-only for current M0–M7; no provider integration or AI migration. Use current DB grants from active Identity roles and explicitly governed grant records; never activate dormant role claims, resource ownership and self-review domain policy; never authorize based on UI or role name alone. Account registration grants no privileged permissions. Role editor, audit, last-super-admin protection and email confirmation/recovery must be implemented/tested before public deployment.
- Published versions are immutable; learner history pins snapshot; current starter only has Version 1 and text lessons. Do not pretend future learning engine/roles UI/analytics exist.
- React client is separate Vite SPA; same-origin `/api/v1` via dev proxy, cookie + CSRF header. No localStorage access token. UI shell is not complete IA. Read `docs/design/ux-ui.md`.

## Non-negotiables

- Rich domain: state changes through intention-revealing methods; enforce invariants inside the aggregate. No public mutable setters/collections or DTO-to-entity mass assignment. Constructors/factories establish valid state. Model identity and value equality explicitly.
- Application orchestrates: authorize the use case and resource, load the aggregate, invoke behavior, commit the unit of work. Do not move business decisions into controllers, handlers, repositories or SQL updates. Domain has no IO, ambient principal or hidden time/randomness.
- Write repositories are aggregate-oriented; interfaces live in Application by default (Domain only if genuinely required by domain policy). Query ports return projected DTOs. Do not expose `IQueryable` across boundaries. One explicit transaction owner per use case; no hidden commits in repositories.
- Prefer a single database transaction for aggregate changes and required outbox records. External effects occur after durable commit; use idempotency when delivery can repeat. Do not add infrastructure just to satisfy a pattern.
- Validate request shape at boundaries, business invariants in Domain, resource/tenant permissions in Application. Never trust caller-provided owner/tenant identity. Keep secrets and sensitive payloads out of logs.
- Target `net10.0`, C# 14, nullable enabled, non-preview APIs for new projects. Verify exact installed package APIs. Prefer simple idiomatic C# over clever abstractions. No new dependency, framework, breaking contract or destructive migration without justification and approval where needed.
- Do not suppress warnings, weaken tests, bypass authorization, change generated output by hand or execute production/destructive operations to make a task pass.

## Skills

Paths are relative to the repository root.

| Skill under `.agents/skills/` | Load when |
|---|---|
| `writing-dotnet-apps` | SDK, C# 14, project setup, code style, version/API discovery |
| `clean-architecture` | Project references, feature placement, ports, boundaries, ADRs |
| `rich-domain-modeling` | Aggregates, entities, value objects, invariants, domain events |
| `application-use-cases` | Commands/queries, transactions, orchestration, validation, errors |
| `ef-core-persistence` | Mapping, repositories, queries, migrations, concurrency |
| `aspnet-core-api` | Endpoints, HTTP contracts, DI, OpenAPI, Problem Details |
| `auth-and-authorization` | Authentication, policy, resource/tenant checks, sensitive data |
| `events-and-workflows` | Domain/integration events, outbox, jobs, retries, idempotency |
| `testing-dotnet-apps` | Unit, integration, API, architecture and regression tests |
| `react-frontend` | React workspace, API contracts, forms, accessibility, Vite |
| `estudy-business-domain` | Product rules, learning, creator review, dynamic permissions, traceability |
| `review-and-delivery` | Reviews, refactoring, CI, quality gates and completion reports |

## Commands and verification

Use the actual solution/project path (`.slnx`, `.sln` or `.csproj`); never guess. Follow repository CI commands if different. Commands for this repository:

```sh
dotnet --info
dotnet restore EStudy.slnx
dotnet build EStudy.slnx -c Release --no-restore
dotnet test EStudy.slnx -c Release --no-build
dotnet format EStudy.slnx --verify-no-changes --no-restore
# Frontend: cd client; npm install (until lock exists); npm run build
```

`dotnet test` syntax depends on the configured test runner (VSTest or Microsoft.Testing.Platform); inspect `global.json` and `dotnet test --help`. Run focused tests first, then the relevant full suite. Do not claim a command passed unless you observed it pass. Report unavailable SDK, credentials, services, network or unrun checks.

## Definition of done

- For every implementation task, deliver substantive changes in all three areas: `src/` (behavior), `tests/` (positive/negative and regression evidence), and `docs/` (contracts, traceability and observed verification). UI changes additionally belong in `client/`. Do not add placeholder files or unrelated edits merely to satisfy this rule. Each UC should link its implementation notes and test commands; PR title/body/review in Vietnamese, technical terms unchanged, conventional English commit messages.

Behavior and failure paths covered; invariants preserved; dependency direction intact; auth/tenant checks verified; persistence/concurrency and migration risks reviewed; tests/build run as available; no unrelated edits. Final response: summary, key decisions, changed files, actual verification results and remaining risks.

Teacher Partnership review: authorized Admin approves/rejects; applicant may edit/reapply after rejection. Form: full name, bio, teaching experience, motivation, qualification/certification. Approve provisions a distinct Teacher login/role only and sends in-app notification to original Learner; email future. Teacher workspace/API isolated, no automatic role switch. Approved: retain original Learner account unchanged; separate Teacher login uses a unique system-generated username, password self-set at activation. GV06/GV07 approved 72-hour one-use activation, 5-minute Learner reauthentication, controlled reissue and independent verified Teacher recovery email. Lost-all-channel support recovery remains an operational gate; implementation and acceptance must be verified.
