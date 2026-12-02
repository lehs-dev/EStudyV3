---
name: events-and-workflows
description: Design domain events, integration events, outbox and inbox, background workers, retries and durable workflows. Use for asynchronous delivery, scheduling, side effects, idempotency and eventual consistency.
---


# Events and workflows

Distinguish domain events (internal facts) from integration events (versioned external contracts). Domain records events; Application decides reactions; Infrastructure persists and transports. Do not serialize domain entities as public event contracts.

## Delivery and transaction boundaries

- For same-transaction internal reactions, explicitly define handler timing, ordering, failure rollback and aggregate consistency. Avoid recursive dispatch loops or hidden saves.
- When an external message must reflect a committed DB change, store an outbox record atomically with that change. Publish after commit, mark dispatched after acknowledgement. A crash can produce duplicate delivery; do not promise exactly-once semantics.
- Use stable event ID, type/version, occurred time, correlation/causation and required tenant scope. Include only needed data; avoid secrets/PII. Make event schema changes backward-compatible.
- Consumers use an inbox/unique idempotency key or naturally idempotent behavior. Atomically record consumption with local business writes where possible. External effects require provider idempotency or explicit reconciliation; DB dedup alone is insufficient.
- Multiple workers require atomic claim/lease or provider locking, lease expiry/recovery, bounded batches and appropriate ordering. Retry transient faults with bounded exponential backoff and jitter; permanent faults dead-letter/quarantine with alerts and replay policy.
- `BackgroundService` is a singleton host service: create a scope per batch/unit; use cancellation and graceful shutdown. Do not capture scoped DbContext or fire-and-forget request tasks. Keep schedule timezone and DST explicit.
- Workflows crossing transactions need explicit durable state, timeout, compensation and recovery design. Do not introduce broker/workflow engine for a purely synchronous task.

Test commit/rollback, duplicate delivery, crash between send and mark, competing claims, retries, cancellation and poison messages. Document operational metrics (backlog, age, retry/failure counts) and replay limitations.

## EStudy events
See docs/business/workflows.md. Course publish currently directly read from catalog DB; no event dispatcher. Add durable events only when needed. For LessonCompleted ensure progress/XP/vocab consistency via transaction or durable outbox; idempotent source IDs. Do not promise exactly-once delivery. No hidden background work after response.
