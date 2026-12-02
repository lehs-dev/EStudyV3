# UC-01 — Registration and email confirmation (M1 draft)

Owner approved 03/12/2026: optional display name (not legal full name), required email/password/confirmation; minimum 8 characters with uppercase, lowercase, number, special character; maximum 128 retained from M0. Confirm email via link valid 24 hours before login. SMTP configurable, Mailpit local. Registration exclusively creates Learner; Teacher via separate partnership, Admin via management. Reference screencast/registration screenshot informs concise single-column form, original EStudy styling, no Google/Apple implementation.

## Scope and invariants
- BR-001–004, AUTH-004/006/012; registration grants only baseline Learner role, no client-supplied role/kind/permissions. Keep Identity unique normalized email and username.
- Optional display name trimmed, max 40, no control characters; store on AccountStates (available before UC-03), do not require onboarding fields.
- Identity creates user and password hash, role membership, account state in one explicit SQL Server transaction. Seed stable zero-claim Learner role in migration. No LearningProfile before onboarding. EmailConfirmed false, AccountKind Learner, ActivationState Active. Duplicate email/username returns same 204; known SQL unique conflicts translated, unexpected failures not swallowed.
- Confirm uses ASP.NET Core Identity DataProtection token, 24h, no auto-login; fragment link carries id/token to SPA, POST confirmation after explicit user action and CSRF. Confirmed email required in password sign-in and actor resolution (legacy M0 email accounts must confirm too). No raw tokens/password in logs. New resend token valid 24h; previous valid tokens may remain valid until first successful confirmation. IP rate limit is baseline; distributed/per-recipient throttling and pre-account-takeover review required before public deployment.
- SMTP send after commit; generic 204 even if SMTP delivery fails, resend as recovery. No external network call within DB transaction. Use trusted configured origin, no request Host. Local SMTP TLS off only loopback; production requires TLS, secrets, stable DataProtection keys, validated deployment config. No mail provider production connection here.
- Existing M0 local Creator/Admin grants retained for isolated smoke only; do not automatically reclassify privileged accounts as Teacher/Admin, do not auto-promote. Full AccountKind backfill and workspace policy/Teacher login belong to coordinated M1 identity migration/UC-02; missing states for preexisting M0 accounts handled as legacy. Public deployment guard stays enabled.

## Merge blocker and migration
Environment used for this draft has GitHub write access but no .NET SDK, SQL Server, Docker or direct GitHub network in local container. DO NOT merge before generated EF migration/designer/snapshot, schema backfill policy and tests. Do not hand-edit generated output. In a real .NET 10 checkout:
```sh
dotnet tool restore
dotnet restore EStudy.slnx
dotnet build EStudy.slnx -c Release --no-restore
dotnet ef migrations add LearnerRegistration --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
dotnet build EStudy.slnx -c Release --no-restore
dotnet ef migrations script --idempotent --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
dotnet ef database update --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build # isolated local DB only
```
Run actual database update against fresh isolated SQL Server and upgrade M0 fixture; verify seed conflicts if legacy DB already has Learner role; do not silently elevate/change existing grants. AccountStates table + role seed are model changes; CI pending-model-changes gate should remain intact until migration is generated. Audit foundation not implemented in UC-01 draft; add safe registration audit when M1 audit ready. Verify data protection key persistence and expiration in real environment.

## Verification plan
- Unit: invalid/missing/mismatched password, email and display name, duplicate generic/no delivery, invalid confirmation.
- Real SQL: two concurrent registrations normalized same email; role failure rolls back user; check Learner membership/state and no privileged claim; no orphan user/state; fresh/upgrade migration.
- HTTP with Mailpit: valid registration, unconfirmed login denied, link captured, invalid token/CSRF denied, confirmation accepted, login works, resend unknown/duplicate generic, cross-account/tampered/expired token rejected, rate limits, SMTP outage committed account can resend; regression content workflow.
- Browser: /register responsive, label and keyboard focus, password visibility, matching confirmation, /confirm-email fragment removed, /login redirects after successful sign-in. No social auth.
- Commands: dotnet build/test/format, EF pending-model-changes, npm ci/typecheck/build, Python HTTP smoke. Record actual results; none of these tests executed against .NET/SQL/Mailpit here.
