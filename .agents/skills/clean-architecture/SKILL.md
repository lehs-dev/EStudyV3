---
name: clean-architecture
description: Enforce inward dependencies and feature boundaries. Use for new projects, architectural changes, ports and adapters, modular monolith design, cross-context integration, and architecture reviews.
---


# Clean Architecture

## Placement

- Domain owns business language and behavior. No application handlers, HTTP, persistence mappings, DI container, broker or external SDK references.
- Application owns use cases and outbound ports (aggregate repository, read service, clock boundary if needed, unit of work, external gateway). Domain-owned repository abstractions are acceptable when established by the repo; never duplicate interfaces across layers.
- Infrastructure implements ports and owns DbContext, mappings, migrations, network adapters and delivery mechanisms. API references Infrastructure only for composition, not direct business-path queries or mutations.
- For new modules, use feature folders inside projects; group related types. Do not create a project or abstraction for each small class. Avoid universal `Shared` dumping grounds.

## Change procedure

1. Identify bounded context, ubiquitous language, use case and consistency boundary. Locate existing ADRs and interfaces.
2. Map compile-time dependencies separately from runtime calls. Application can invoke a port implemented by Infrastructure at runtime without referencing Infrastructure.
3. Keep other context internals private; coordinate through explicit contracts, not shared tables or direct entity navigation. Use local transactions when appropriate; distribution is not required.
4. Add only needed abstractions. Simple read-only queries may project directly in Infrastructure via a read port; not every lookup needs an aggregate.
5. Assert references and forbidden dependencies with architecture tests or existing build rules. Add specific tests for composition-root exceptions instead of allowing all API code to access Infrastructure.

When changing architecture, record alternatives, tradeoffs and migration impact in an ADR using `.agents/templates/adr.md` if the repository lacks a template.

## EStudy actual boundaries
`src/EStudy.Domain`, `.Application`, `.Infrastructure`, `.Api` and `client/`. Module folders within layer, not 4 projects per feature. No PostgreSQL; SQL Server only. Direct application use case classes + ports, logical CQRS. See docs/architecture/system-design.md and ADR-0001. API may call Infrastructure only for composition/local bootstrap, never query tables for business behavior.
