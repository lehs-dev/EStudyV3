# UC-17 — Learner review/report (Draft, chưa tích hợp)
 
Base main: `6830f277900c284c5d2427775622402dc45ba171`. Branch riêng: `chatgpt/uc17-review-report-20261203-6830f277`. Trace: [UC-17/29](../business/use-cases.md), [BR-048–052](../business/rules.md), FR-12, [P-11](../architecture/database/policies-rollout.md), [dictionary](../architecture/database/dictionary.md).
 
## Coordination gate
 
[Issue #29](https://github.com/lehs-dev/EStudyV3/issues/29) là điểm chốt contract với UC-29/UC-28/UC-24 và owner. Đã đọc branch UC-29 tại `6766390be4c4d96b411381db198a8eb5e2961637`. UC-29 đã [xác nhận hướng kỹ thuật](https://github.com/lehs-dev/EStudyV3/issues/29#issuecomment-7370958293): typed course target, fail closed user target, revision/key/hash, scope trước paging và không reporter PII ở queue; cả hai còn chờ owner phê duyệt policy. Không tạo schema, migration, permission hoặc report endpoint. UC-17 dự kiến sở hữu intake và shared migration, UC-29 sở hữu moderation. Dictionary chỉ có Open/Assigned/Resolved/Dismissed; Investigating đề xuất trong UC-29 chưa là contract persisted.
 
## Independent review slice
 
Domain CourseReview giữ Id, UserId, logical CourseId, CreatedAt; rating 1–5, body tùy chọn trim <=2000, revision mới khi nội dung thay đổi. Không đổi revision/time với nội dung hiện tại giống nhau; validate trước mutation. Application CourseReviewUseCases dùng Actor hiện hành, LearnerOnboarding eligibility, expectedAccountId là precondition, resolve version visible -> logical ID, kiểm enrollment trên mọi version cùng course trước khi đọc review. DTO own-review không chứa UserId hay bất cứ moderator fields. Revision guard chặn delayed replay khác payload; same normalized content hiện tại no-op. Hai writer cần SQL unique key và concurrency token; unit fake không chứng minh SQL race.
 
P-11 chưa duyệt: dự thảo fail closed Active/Completed, Withdrawn-only không đủ điều kiện, không tự bật public review visibility. Không register DI, không expose API và không mount form trước khi owner chốt; SQL read adapter CourseReviewEligibilityStore dùng Published version và join enrollment trên logical course, nhưng chưa đăng ký DI; chưa test trên SQL Server. Form chỉ là component nhập rating/body/revision cho bước tích hợp, không gọi endpoint giả. Không có thay đổi DB/snapshot.
 
## Report intake preparation (không phải wire/persistence contract)

ReportIntakePayload chỉ chuẩn hóa reason 1–2000 và kiểm ID/key không rỗng cho logical course đã được server xác thực, SHA-256 UTF-8 canonical payload dạng `course\\n<guid-D>\\n<trimmed reason>`; GUID request key riêng với payload hash, reporter không nằm trong input này. Unicode lỗi bị từ chối, không log reason. Chưa có aggregate, status persisted, lookup report key, user target, API hoặc scope adapter. Validation này không cấp quyền tạo report; bắt buộc kiểm current actor/visibility trước khi gọi và trong transaction sau khi tích hợp. Tests chỉ chứng minh input/hash, không chứng minh replay ở DB.

## Còn thiếu trước Ready
 
- Owner phê duyệt withdrawn, visibility, review body exposure, abuse thresholds/replay, scope; UC-29 xác nhận target/reason/status/assignee/outcome và queue projection, UC-24 logical identity/FK.
- EF mapping generated migration, unique (UserId,CourseId), revision concurrency; atomic check visibility/enrollment và write trên SQL Server, xử lý unique-race/stale 409 hoặc exact current-payload replay. Không tự thay pin enrollment.
- API auth + CSRF + rate limiter theo actor/operation, true DB validation, report request key/hash + scope + data minimization, private DTO, scoped moderator queue. UI mount khi đủ quyền, reset theo actor/course/revision, error/loading/429/409.
- CI SQL/API test guest, non-Learner, no/foreign/withdrawn enrollment, version mới, invalid rating/reason, two writers, replay, hidden/wrong target, CSRF, rate-limit, no private fields, Admin scope, fresh+populated migration. Browser live flow. Không dùng in-memory để chứng minh SQL.
 
## Verification
 
Unit tests: CourseReviewTests và CourseReviewUseCaseTests (domain validation, replay, logical identity, authorization, hidden target, no eligible enrollment, stale). Chưa chạy local do thiếu dotnet và git không resolve GitHub. Head đầu `ee499fc20c9c388ff7e047f84487bfa1da06678c`: [push CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47057914744) và [PR CI](https://github.com/lehs-dev/EStudyV3/actions/runs/47057987910) đều có backend và frontend jobs success (restore/build/xUnit/EF drift/npm ci/build). Không coi kết quả của head trước là bằng chứng head mới. CI `verify` có backend restore/build/xUnit/EF drift và frontend npm ci/build; không có SQL integration job. Chưa có HTTP/SQL tests cho UC-17, chưa đủ Definition of Done. Không chuyển Ready chỉ vì baseline CI xanh.
