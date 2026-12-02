---
name: ef-core-persistence
description: Implement EF Core 10 persistence, aggregate repositories, mapping, migrations, queries, transactions and concurrency. Use for DbContext, schema changes, value object mapping, indexes, and database performance.
---


# EF Core persistence

Read provider and EF version before choosing APIs; EF Core 10 capabilities vary by provider. All EF references and `IEntityTypeConfiguration<T>` mappings belong in Infrastructure. No persistence attributes or EF proxy/lazy-loading requirements in Domain.

## Mapping and reads

- Configure identity, private fields, navigation access, required/optional values, lengths, decimal precision, relationships and delete behavior explicitly as needed. Use owned/complex types or converters based on identity, equality, query and provider requirements; test round-trips. Mutable converted values may need a comparer. Ignore transient domain events.
- Read-only queries project with `Select`, use no-tracking for entity reads, bound result size and order with a unique tie-breaker. Avoid N+1, cartesian explosion and client evaluation of large sets. Inspect SQL/query plans when performance matters. Do not expose provider LINQ across Application ports.
- Repository loads the complete consistency-relevant aggregate for mutations. Do not save each child independently. Use a scoped DbContext; it is not thread-safe. Never parallelize operations on a shared context.
- Avoid `ExecuteUpdate`/`ExecuteDelete`, bulk SQL or direct child updates on rich aggregates unless invariants, authorization, concurrency and event semantics are explicitly preserved. Parameterize SQL and allow-list dynamic identifiers.

## Transactions and concurrency

- Application owns commit policy; repositories track/add/remove and never hide `SaveChanges`. Use optimistic concurrency tokens suited to the provider. Ensure child-only aggregate mutations also update/check the root token when the root is the consistency boundary; test a competing writer.
- Map `DbUpdateConcurrencyException` to a known conflict or intentionally reload and reapply behavior; no blind retry of user intent. A unique constraint is authoritative under races; inspect specific constraint/provider error before translating.
- A single relational `SaveChanges` is normally transactional. For explicit transactions with retrying execution strategies, follow provider docs and retry the whole DB unit safely. Never retry irreversible side effects with a DB transaction.
- Tenant filters are defense in depth, not sole authorization. Any `IgnoreQueryFilters` or raw SQL requires explicit authorization and isolation review. EF Core 10 named filters allow selective disabling; verify tenant filter remains effective.

## Migrations

Discover `--project`, `--startup-project`, context and local `dotnet-ef` version. Example (replace placeholders):

```sh
dotnet ef migrations add <Name> --project <Infrastructure.csproj> --startup-project <Api.csproj> --context <DbContext>
dotnet ef migrations script --idempotent --project <Infrastructure.csproj> --startup-project <Api.csproj> --context <DbContext>
```

Check provider support for idempotent scripts. Review generated SQL/snapshot, nullability, indexes, data backfill, locks and compatibility. Use expand/backfill/contract for live breaking changes. Never rewrite applied shared migrations or automatically apply to production; obtain explicit deployment authorization. Test on isolated real provider and review `Down`/recovery strategy without assuming rollback is safe.

Reference: https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew

## EStudy provider policy
SQL Server (`Microsoft.EntityFrameworkCore.SqlServer` 10.x), `StudyDbContext` in Infrastructure. Use root README EF commands and design-time factory env `ConnectionStrings__StudyDb`; first migration generated locally and committed, not startup auto-migration. Check unique indexes, app-managed GUID Revision and private child collections; real SQL Server integration tests required. No SQLite/EF InMemory as substitute. Identity tables share the DB; target role changes + audit must be transactional.
