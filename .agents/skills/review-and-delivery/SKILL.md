---
name: review-and-delivery
description: Review and deliver .NET changes with architecture, domain, security, migration, performance and test quality gates. Use for code reviews, refactors, CI changes and final verification.
---


# Review and delivery

## Review priorities

1. Correctness: acceptance criteria, hidden business assumptions, illegal state transitions, partial changes and failure handling.
2. Security: authorization on all paths, tenant isolation, sensitive fields, unsafe SQL/inputs, dependency risks.
3. Consistency: transaction ownership, optimistic concurrency, unique constraints, outbox and duplicate delivery.
4. Architecture: dependency direction, behavior in Domain, narrow ports, no speculative indirection.
5. Contracts and operations: breaking HTTP/schema/event changes, deployment/backfill, cancellation, retries, telemetry, query performance.
6. Evidence: meaningful regression tests, actual provider tests for relational behavior, architecture checks, build/format diagnostics.

Review findings first, ordered by severity and with file/line, reproduction or failure scenario, impact and suggested fix. Distinguish confirmed issues from assumptions. No style-only noise unless it obscures correctness.

## Deliver

Inspect `git diff`/status without discarding user edits. Run repository-approved restore/build/test/format commands; report exact failures or checks not run. Do not auto-update packages, apply migrations, push, deploy, or run destructive operations without authorization. For larger work use `.agents/templates/change-plan.md`. Keep ADRs focused on decisions, not redundant prose.

Completion response should state behavior changed, significant decisions, files, test/command evidence, migration/deployment needs and remaining risks. Do not claim a green build based on reading code.

## EStudy delivery
Update docs/requirements/functional.md status and docs/delivery/verification.md with observed commands. Check permissions, snapshot immutability, SQL concurrency, CSRF and accessibility. Do not mark planned features completed merely because docs exist. Do not deploy starter publicly; production security gates remain. Keep original user files and unrelated work.
