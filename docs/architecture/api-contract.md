# HTTP API contract

Base `/api/v1`. JSON camelCase, GUID ids, UTC ISO timestamps, status strings. Errors expected Problem Details with `code` where available, status 400 invalid shape/CSRF, 401 auth, 403 permission, 404 hidden/missing resource, 409 state/revision conflict, 429 rate limit, 500 unexpected. Credential failures generic. Starter create returns 200 DTO (not 201 because no detail resource route yet). All POST fetch `/auth/csrf` then send header X-CSRF-TOKEN and same-origin cookie; login/logout refresh token before next mutation.

| Method / path (starter) | Body / query | Auth / response |
|---|---|---|
| GET /auth/csrf | — | public; `{token}` |
| POST /auth/register | email,password,confirmPassword,displayName? | public; 204 generic accepted/duplicate, 400 invalid input, 429 limited; Learner only |
| POST /auth/confirm-email | userId,token | public; 204 confirmed, 400 invalid/expired, 429 limited |
| POST /auth/resend-confirmation | email | public; 204 generic, 400 invalid email, 429 limited |
| POST /auth/login | email,password,rememberMe? (default false) | public; 204 or 401 generic; 429 rate limited |
| POST /auth/forgot-password | email | public; 204 generic even unknown/ineligible/account-throttled; 400 invalid email, 429 IP-limited |
| POST /auth/reset-password | userId,token,newPassword,confirmPassword | public; 204 password changed/no auto-login; 400 invalid_reset/invalid_password/password_mismatch; 429 IP-limited |
| POST /auth/logout | {} | authenticated; 204 |
| GET /auth/me | — | authenticated; id,permissions[] |
| GET /profile/options | — | current eligible authenticated actor; no-store; 401 invalid session, 403 ineligible; levels, accents, timeZones, placementTestAvailable=false |
| GET /profile/me | — | eligible own account; 200 {accountId,profile:null or DTO}, no-store |
| POST /profile/me | expectedAccountId,level,goal,accent?,dailyMinutes,timeZoneId,leaderboardDisplayMode,leaderboardDisplayName?,revision? | own account, CSRF; 200 envelope, 400 invalid, 403 ineligible, 409 stale account/revision/create conflict |
| GET /catalog?level=&q=&page=1 | level A1–C2 (invalid → 400), q title search 1–160 chars, page 1–1000 | public; Published only, 30/page, `{items,total,page,pageSize,totalPages}` |
| GET /catalog/{id} | — | public; Published only, 404 otherwise; `{id,courseId,title,level,publishedAt,lessons:[{id,title,position}]}` (lesson titles only, no instruction/answers) |
| POST /enrollments | courseVersionId | authenticated; Published version only, 404 otherwise; retry (sequential or concurrent) returns the same enrollment; `EnrollmentDto` |
| GET /enrollments | — | authenticated; own enrollments, newest first, max 50; `EnrollmentDto[]` |
| GET /studio/courses | — | content.create, own; max 50 |
| POST /studio/courses | title,level (A1–C2), summary? (≤2000), objective? (≤1000), topics? (0–3 slugs from the predefined list: grammar, vocabulary, speaking, listening, reading, writing, pronunciation, travel; unknown slug → 400) | content.create; CourseDto |
| POST /studio/courses/{id}/lessons | revision,title,instruction,sectionId? (bỏ trống = section mặc định "Bài học") | owner + content.create; CourseDto |
| POST /studio/courses/{id}/sections | revision,title (≤160),objective? (≤1000) | owner + content.create; CourseDto |
| POST /studio/courses/{id}/sections/{sectionId}/rename | revision,title (≤160),objective? (≤1000) | owner + content.create; CourseDto |
| POST /studio/courses/{id}/sections/reorder | revision,ids (toàn bộ section id đã xếp) | owner + content.create; CourseDto; danh sách sai → 400 `content.invalid_order` |
| POST /studio/courses/{id}/sections/{sectionId}/lessons/reorder | revision,ids (toàn bộ lesson id trong section đã xếp) | owner + content.create; CourseDto; danh sách sai → 400 `content.invalid_order` |
| POST /studio/courses/{id}/lessons/{lessonId}/edit | revision,title,instruction | owner + content.create; CourseDto |
| POST /studio/courses/{id}/lessons/{lessonId}/move | revision,sectionId,position? (bỏ trống = cuối section đích) | owner + content.create; CourseDto; vị trí ngoài khoảng → 400 `content.invalid_position` |
| POST /studio/courses/{id}/submit | revision | owner + content.create; CourseDto |
| GET /admin/courses | — | admin.access + content.review; max 50 InReview/Approved |
| POST /admin/courses/{id}/approve | revision | admin.access + content.approve; not author |
| POST /admin/courses/{id}/return | revision,note | admin.access + content.review; not author |
| POST /admin/courses/{id}/publish | revision | admin.access + content.publish; Approved only |

CourseDto: id, courseId, title, level, status, revision, reviewNote, lessons [{id,sectionId,title,instruction,position}], summary, objective, topics [{slug,name}], sections [{id,title,objective,position,isDefault,lessons:[{id,sectionId,title,instruction,position}]}]. CatalogItem: id,title,level,publishedAt. CatalogPage: items,total,page,pageSize,totalPages. CoursePreview: id,courseId,title,level,publishedAt,lessons [{id,title,position}]. EnrollmentDto: id,courseVersionId,courseId,title,level,status, enrolledAt. No author id in payload used to authorize. UI refresh on conflict. Starter bounded lists lack pagination for studio/admin; implement cursor/page before large dataset. No update/delete endpoints yet. UC-04: Level filter only — Topic filtering is deferred to M2 (see PR #3 database design: Topics/VersionTopics, backfill empty). UC-05: enrollment pins the published version (BR-019); one enrollment per learner+version, unique in `learning.Enrollments`.

## Planned (not exposed)
`POST /sessions`, `POST /sessions/{id}/answers`, `POST /sessions/{id}/complete`, `GET /progress`, `GET /vocabulary/due`, `POST /vocabulary/{id}/review`, `GET /studio/analytics`, `POST /studio/courses/{id}/versions`, admin `/roles`, `/role-assignments`, `/reports`, `/audit`. Define DTOs with schema before implementing. Answer/review/complete require idempotency key, payload hash, ownership and snapshot. Do not expose answers prior to response. API contract tests verify error shape and auth.

UC-01: verification link valid 24h, confirm before login; optional display name max 40, password 8–128 with uppercase/lowercase/digit/special character, confirmation must match; no auto-login. See [UC-01 implementation notes](../delivery/uc01-registration.md). Implemented on UC-01 feature branch; release requires PR review and verification.

UC-02: cookie ticket fixed 8h (session) or 30d (persistent Remember Me); no sliding renewal; validate SecurityStamp and account eligibility every authenticated request. Reset link lifetime 30m (distinct Identity provider from 24h confirmation), token in URL fragment, POST body only, no token returned by endpoint. Single successful reset revokes all existing tickets at next request; logout clears current browser ticket. Generic forgot response for valid emails; no guarantee of identical SMTP/network timing. Account throttle in process, IP limits unchanged for UC-01. See [UC-02 implementation notes](../delivery/uc02-authentication.md). Teacher authentication deferred.

UC-03 DTO: level, goal, accent (US/UK/null), dailyMinutes, timeZoneId, leaderboardDisplayMode (ShowName/Anonymous), leaderboardDisplayName, revision, updatedAt. expectedAccountId only precondition; server principal owns resource. GET/POST enrollments require completed profile (403 profile.onboarding_required). Public catalog/preview unchanged, including authenticated Learner without profile. See [UC-03](../delivery/uc03-learning-profile.md).
