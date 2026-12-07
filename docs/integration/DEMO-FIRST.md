# Owner-approved demo-first policy — 2026-12-07

This supersedes the conflicting portions of the earlier V3 specification and agent guidance. Scope: local academic demonstration with synthetic data; archive after grading. No commercial launch. UI fidelity and functional reliability dominate. Not a security review or a claim that runtime is already integrated.

| Keep | Relax / omit |
|---|---|
| React/Vite UI from V6.2, .NET 10, EF Core, SQL Server | TypeScript-only, strict layering, DDD/CQRS ceremony |
| Existing working V3 functionality where practical | Full compatibility, historical migration preservation, API stability |
| Real persistence for important demo workflows | Perfect schema, query tuning, performance/load SLA |
| Basic Identity, role/ownership, request validation, cookie/CSRF | Production MFA/recovery/email, exhaustive permission matrices, operational gates |
| Consistent results/XP/SRS, simple save transactions | Distributed events/outbox, extensive race matrices, multi-device perfection |
| Build, reset/seed, live-browser rehearsal and truthful reporting | Public release, production storage/scanner, monitoring, legal rollout, coverage quotas |

Destructive migration/recreation is explicitly approved **only for the isolated local EStudy demo DB**. Verify target and require explicit reset intent. Existing production guards, basic credential protection and media rights stay in force. Do not perform real payment/email/AI operations. Use explicit simulation labels. Do not introduce fake persistence fallback.

Historical documents remain useful for understanding existing entities, routes, policy and test evidence. Read only what the current feature needs. Earlier decisions about deferred functionality (e.g. personal sets, calendar, questions, payments) are not binding for local demo; implement simple real CRUD where helpful, simulate external integrations, or document omissions. Do not silently claim complete parity. Existing functionality should be kept if useful, not removed merely for simplification.

The owner approved strategy V6.2 + simplified V3, not deletion of the entire backend. Prefer reuse; replace individual obstacles. Choose architecture pragmatically and record important deviations.
