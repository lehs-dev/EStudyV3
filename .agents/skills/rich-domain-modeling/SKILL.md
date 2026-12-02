---
name: rich-domain-modeling
description: Model business behavior with rich aggregates, entities, value objects, invariants, state transitions and domain events. Use when implementing or changing business rules, domain models or aggregate boundaries.
---


# Rich domain modeling

## Model before code

Identify the command, actors, domain vocabulary, legal states/transitions, invariants, ownership and consistency boundary. Determine which rules must hold atomically and which can be eventually consistent. Do not invent business policy.

- An aggregate root controls changes to its internal entities and collections. Refer to other aggregates by identity. Keep aggregates small; load the state required for invariants. Do not return mutable child objects or castable backing lists through `IReadOnlyCollection<T>`.
- Create entities using validated constructors/factories. Hide state setters. Name behavior after business intent (`Confirm`, `Cancel`, `Reserve`), never generic `SetStatus` or `UpdateFromDto`. Validate before mutation so failures do not leave partial state.
- Entities have stable identity; value objects have structural equality and validated construction. Avoid `with`/public `init` paths that bypass checks. Remember default structs can bypass constructors; use a class or explicitly handle defaults.
- Put rules on the entity/root responsible for them. Use a pure domain service only for genuine domain logic that does not naturally belong to a single entity/value object. No IO, service locator, DbContext or ambient principal.
- Domain errors follow existing typed result/exception conventions. Distinguish invalid input, domain conflict and unexpected faults. Do not throw HTTP exceptions in Domain.
- Capture meaningful domain events after successful state transitions. Events describe past facts, contain immutable snapshots/IDs, and do not publish themselves. Domain logic is not equivalent to integration messaging.
- Cross-aggregate uniqueness usually needs an authoritative DB constraint or explicit consistency mechanism; a pre-check alone is not race-safe.

## Review invariants

For every mutation, test valid transition, rejected transition with unchanged state, boundary values, repeat action, event emission and identity/value semantics where applicable. Check that rehydration and mappings preserve model correctness without exposing a public invalid constructor.

Read [aggregate example](references/order-example.md) only when needing a concrete C# model; adapt vocabulary and rules to the real domain.

## EStudy modeling
Use docs/domain/model.md and glossary. CourseVersion lifecycle (Draft/InReview/ChangesRequested/Approved/Published); published snapshot immutable, no self review. Explicit Revision change on every mutation; preserve prior state on rejected transitions. LearningSession, Enrollment, LearnerVocabulary and XP ledger target aggregates; do not invent states outside specs. `ReviewSchedule` is the proposed pure policy, not FSRS. The generic order reference is illustrative only.
