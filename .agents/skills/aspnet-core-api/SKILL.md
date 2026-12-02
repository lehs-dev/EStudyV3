---
name: aspnet-core-api
description: Implement ASP.NET Core 10 endpoints, controllers or Minimal APIs, HTTP contracts, dependency injection, OpenAPI and Problem Details. Use for routes, request/response models, error mapping and API composition.
---


# ASP.NET Core API

Match existing Minimal API or MVC convention. Use feature-oriented routes/endpoints and explicit request/response contracts. API is a delivery adapter, not a domain service.

- Bind and validate request shape; derive actor from trusted authentication; map to application command/query. Invoke use case with cancellation and map its result. Do not directly mutate aggregates, access DbContext or call repositories in endpoints.
- Preserve status codes and contract compatibility: creation 201 with location if appropriate, success 200/204, malformed input 400, unauthenticated 401, forbidden 403 or deliberately masked 404, missing 404, known conflicts 409 (or 412 for failed conditional requests), unexpected failures 500. Follow documented project conventions for business validation.
- Use centralized Problem Details mapping with stable error codes and safe messages. Do not leak stack traces, SQL, secrets, internal domain object graphs or PII. Use structured logs and trace/correlation IDs.
- Map request and response DTOs explicitly; no mass assignment. Separate serialization concerns from domain types. Preserve existing JSON naming, versioning, content types and OpenAPI contract.
- Register application/infrastructure services at composition root. Validate lifetimes; scoped services must not be captured by singletons. Bind/validate options, avoid global service locators.
- Use framework-provided binding/validation appropriate to the project; ASP.NET Core 10 Minimal API validation is available when configured. Verify APIs against the installed SDK instead of assuming automatic validation in every host.
- Enforce auth and rate limits where appropriate, correct CORS policy, antiforgery for cookie-authenticated unsafe browser operations, request size limits. See auth skill.

Test through actual HTTP pipeline (routing, auth, validation, serialization and exception mapping), not only handler invocation.

## EStudy API
Minimal API `/api/v1`, same-origin cookie, CSRF header `X-CSRF-TOKEN` from `/auth/csrf`. Local Vite proxy, no wildcard CORS. Central error mapping, API no business EF query. Use `RequireAuthorization` plus application permission/owner checks; HTTP-only filters cannot replace use case policy. OpenAPI local; production startup intentionally disabled until security gates.
