---
name: events-and-workflows
description: Practical events and workflows guidance for EStudy's local academic demo.
---

# events-and-workflows

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Prefer synchronous request + SQL SaveChanges for this local demo. Do not introduce brokers, outbox/inbox, background worker infrastructure or elaborate delivery semantics unless a concrete demonstrated need exists. Reuse existing working mechanisms; ensure results and XP persist consistently, avoid obvious duplicates, no fire-and-forget success. Simulate external notifications explicitly.
