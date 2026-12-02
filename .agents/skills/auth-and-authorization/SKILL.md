---
name: auth-and-authorization
description: Implement authentication, authorization, resource ownership, tenant isolation and sensitive-data protection. Use for identity, JWT/cookies, policies, permissions, protected actions and security reviews.
---


# Authentication and authorization

- Prefer established identity provider/framework features; never build custom password hashing, token signing or crypto. Validate token issuer, audience, signature, expiration and applicable claims. Keep keys/secrets in approved secret stores; no credentials in repo or logs.
- Authentication answers who; authorization answers whether this actor can perform this action on this resource. Require policy at endpoint and enforce resource/tenant permissions in Application, including non-HTTP entry points. Domain owns business eligibility rules, not transport principals.
- Tenant/user identity comes from trusted context, not a request body or query parameter. Validate membership and explicitly scope every read/write by trusted tenant when tenancy applies. Background work must carry verified tenant/actor context and apply its service authorization policy.
- Deny by default. Use least privilege. Protect sensitive data from over-posting and response/log exposure. Cross-tenant or ownership misses may deliberately return 404; maintain consistent policy to avoid existence leaks.
- For cookie auth, use secure cookie settings and appropriate antiforgery protection. For bearer APIs, configure allowed origins deliberately; CORS is not authorization. Rate-limit credential and recovery endpoints; avoid account enumeration.
- Never disable TLS verification, token validation, authorization middleware or security tests to unblock development. Do not auto-run account-changing or production operations.

Test anonymous, authenticated unauthorized, authorized, wrong resource, wrong tenant, forged input, expired/invalid credentials and side effects on denial. Verify logs and error bodies do not expose secrets. For security-sensitive ambiguity, stop the affected change and document the missing policy rather than guessing.

## EStudy identity model
Guest / Learner / Creator / Admin; review is a permission not role requirement. ASP.NET Core Identity cookie and CSRF via same-origin Vite proxy. Read current `permission` role claims per request; use whitelist and server actor. Application checks permissions and owner; domain blocks self-review. Registration must not grant privileged roles. Implement role delegation scope, last-super-admin guard, audit, revocation and confirmed email/recovery/MFA before production. Local bootstrap is not dynamic role editor. Read docs/business/authorization.md and AUTH rules.
