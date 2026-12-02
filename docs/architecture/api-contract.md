# HTTP API contract

Base `/api/v1`. JSON camelCase, GUID ids, UTC ISO timestamps, status strings. Errors expected Problem Details with `code` where available, status 400 invalid shape/CSRF, 401 auth, 403 permission, 404 hidden/missing resource, 409 state/revision conflict, 429 rate limit, 500 unexpected. Credential failures generic. Starter create returns 200 DTO (not 201 because no detail resource route yet). All POST fetch `/auth/csrf` then send header X-CSRF-TOKEN and same-origin cookie; login/logout refresh token before next mutation.

| Method / path (starter) | Body / query | Auth / response |
|---|---|---|
| GET /auth/csrf | — | public; `{token}` |
| POST /auth/register | email,password | public; 204 or 400 |
| POST /auth/login | email,password | public; 204 or 401 |
| POST /auth/logout | {} | authenticated; 204 |
| GET /auth/me | — | authenticated; id,permissions[] |
| GET /catalog?page=1 | page 1–1000 | public; max 30 Published rows |
| GET /studio/courses | — | content.create, own; max 50 |
| POST /studio/courses | title,level (A1–C2), summary? (≤2000), objective? (≤1000), topics? (0–3 slugs from the predefined list: grammar, vocabulary, speaking, listening, reading, writing, pronunciation, travel; unknown slug → 400) | content.create; CourseDto |
| POST /studio/courses/{id}/lessons | revision,title,instruction | owner + content.create; CourseDto |
| POST /studio/courses/{id}/submit | revision | owner + content.create; CourseDto |
| GET /admin/courses | — | admin.access + content.review; max 50 InReview/Approved |
| POST /admin/courses/{id}/approve | revision | admin.access + content.approve; not author |
| POST /admin/courses/{id}/return | revision,note | admin.access + content.review; not author |
| POST /admin/courses/{id}/publish | revision | admin.access + content.publish; Approved only |

CourseDto: id, courseId, title, level, status, revision, reviewNote, lessons [{id,title,instruction,position}], summary, objective, topics [{slug,name}]. CatalogItem: id,title,level,publishedAt. No author id in payload used to authorize. UI refresh on conflict. Starter bounded lists lack pagination for studio/admin; implement cursor/page before large dataset. No update/delete endpoints yet.

## Planned (not exposed)
`POST /enrollments`, `POST /sessions`, `POST /sessions/{id}/answers`, `POST /sessions/{id}/complete`, `GET /progress`, `GET /vocabulary/due`, `POST /vocabulary/{id}/review`, `GET /studio/analytics`, `POST /studio/courses/{id}/versions`, admin `/roles`, `/role-assignments`, `/reports`, `/audit`. Define DTOs with schema before implementing. Answer/review/complete require idempotency key, payload hash, ownership and snapshot. Do not expose answers prior to response. API contract tests verify error shape and auth.
