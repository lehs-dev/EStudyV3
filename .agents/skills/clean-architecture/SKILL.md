---
name: clean-architecture
description: Practical clean architecture guidance for EStudy's local academic demo.
---

# clean-architecture

Root AGENTS.md and docs/integration/DEMO-FIRST.md take precedence. This is optional reference, not a production gate.

Existing layers are useful defaults, not hard acceptance gates. Reuse working Domain/Application/Infrastructure/API. Simple CRUD, direct EF projections/services and feature-specific APIs are fine. Avoid new projects, generic ports/abstractions or speculative refactoring. If dependencies intentionally change, update affected architecture assertions with explanation. Keep code readable and demo functional.
