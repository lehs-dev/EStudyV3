---
name: application-use-cases
description: Implement application commands, queries, orchestration, validation, error handling, authorization, and transaction boundaries. Use for handlers and new business use cases or read models.
---


# Application use cases

Organize around business intent, e.g. `Orders/ConfirmOrder/`, not one giant service. CQRS here means separating command and query responsibilities, not mandatory MediatR, separate databases or event sourcing. Use existing dispatch or direct DI.

## Command flow

1. Accept explicit command and trusted actor context; validate shape and required values.
2. Enforce resource/tenant authorization; when necessary load a tenant-scoped aggregate before resource policy evaluation. Never distinguish inaccessible resources in ways that leak sensitive existence.
3. Load aggregate and required state using an aggregate repository; handle not found.
4. Invoke domain behavior, passing explicit time/ID as needed. Domain decides transitions. Map known domain rejection to application errors.
5. Persist via one unit-of-work owner. Add required outbox rows within the same transaction. Commit once; do not call external services within a retried DB transaction. Handle concurrency conflicts according to documented semantics.
6. Return a DTO/result; do not return the aggregate or leak persistence exceptions.

## Queries

Authorize and scope before execution. Read via query port projected to DTO, deterministic ordering and bounded pagination. Read paths may bypass aggregate rehydration; do not use them to change state. No `IQueryable` crossing the port boundary.

## Error and validation policy

Shape validation is not authorization and not a substitute for domain invariants. Expected failures have stable codes and safe messages using the repo's established result/exception style. Cancellation propagates; unexpected faults reach centralized handling. Translate uniqueness/concurrency exceptions only when their meaning is known. Avoid catch-all `Exception => BadRequest`.

Unit test orchestration and denied paths; integration test real transaction/constraint behavior. Use a transaction only where required; `SaveChangesAsync` can already be atomic for a single relational save. Verify all async ports accept cancellation.

## EStudy workflow
Map changes to UC/FR/BR/AUTH IDs. Use trusted Actor with current permissions, `UseCaseException` stable code/status, `IUnitOfWork` one commit. Current authoring handlers grouped in `CourseUseCases`; split as complexity warrants. Read docs/architecture/api-contract.md before changing DTO. Expected revision + SQL constraint for concurrency; no false success if commit fails. Keep preview distinct from persisted learning.
