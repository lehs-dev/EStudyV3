---
name: estudy-business-domain
description: Model and implement EStudy learning, creator authoring, content governance, retention, gamification and dynamic RBAC with traceable business rules.
---
# EStudy domain
1. Read docs/README.md, glossary, BR/AUTH, UC/US, domain model and relevant ADR. Clarify or document assumptions; explicit user stack/admin decisions override earlier references. Keep target vs foundation distinct.
2. Identify actor, command, permissions, resource scope, state transitions, invariants, data ownership, concurrency, failure and event facts. Map acceptance criteria to tests.
3. Creator drafts → submit locked → Admin review/return/approve → publish. Reviewer not a separate actor. No self-review including multi-role or contributors. Published content immutable, enrollment pins version. Do not invent direct publish or mutable published rows.
4. Exercise engine uses typed schema/render/evaluate/feedback; deterministic where possible. Do not leak answer pre-submit. AI open grading pending/failure explicit; consent/quota/human validation. No LLM for fixed answers.
5. LearningSession stores attempts and snapshot, complete ≠ pass; retry keys dedup. Progress and XP commit consistently. LearnerVocabulary owns SRS schedule per user/entry; no XP for check-in or early review. Time explicit; UTC and study timezone rules.
6. Roles configurable from permission catalogue; protect delegation and last admin, audit. Never self-grant, never trust UI. Admin is workspace not bounded context.
7. Update traceability and docs after implementation, not just code. Prefer small vertical slice and test negatives. Use original assets/licensed content.
