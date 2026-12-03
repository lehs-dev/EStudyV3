# UC-29 — Admin moderation (Draft, chưa tích hợp)

Base: `6830f277900c284c5d2427775622402dc45ba171` (main, 03/12/2026).
Trace: [UC-17/29](../business/use-cases.md), [BR-050–051, AUTH-004/009/010/012](../business/rules.md), FR-12/21, [P-07](../architecture/database/policies-rollout.md), [T-27](../testing/acceptance-test-plan.md).

## Phối hợp UC-17 / UC-28 — cần xác nhận trước migration/API

Không có PR mở/branch UC-17 tại lúc kiểm tra base. Dùng tài liệu và Draft PR này làm điểm trao đổi; chưa có xác nhận từ phiên UC-17.
- UC-17 sở hữu report intake, target validation, reporter eligibility, request key/hash, một aggregate/table và migration chung. Dictionary đề xuất typed FK course/user, chính xác một target; cần chốt logical CourseId (starter chưa có Courses table), target visibility, status ban đầu và revision GUID, giới hạn reason 2000.
- Dictionary chỉ có Open/Assigned/Resolved/Dismissed. UC-29 cần investigate; đề xuất tách Investigating hoặc giữ Assigned + investigation event. Code thuần dùng Investigating nội bộ để thảo luận; không serialize/migrate trước chốt. Đề xuất Open -> Assigned -> Investigating -> Resolved/Dismissed; cho terminal từ Assigned, reassign từ Assigned, không reassign khi đang Investigating cho tới khi thống nhất. Cần xác nhận ai được quyết định/reassign, case self-assignment, scope và assignee eligibility.
- Không tự thêm quyền vào whitelist/seed. UC-28/UC-29 chốt reports.resolve và nguồn resource scope, account state, grant/revocation; default deny nếu chưa có scope. Không dựa role name hay UI.
- Đề xuất command gồm action, expected revision, reason bắt buộc mọi thao tác (trim, <=2000), outcome terminal bắt buộc, assignee chỉ khi assign. Chốt request key, canonical payload hash, replay original result khi cùng key/payload; khác payload -> 409. Trước replay phải kiểm quyền/scope hiện hành, không leak terminal result. Không coi validation stale là chứng minh idempotency.
- Không có policy P-07 đã duyệt cho emergency takedown. Không expose unpublish, không thay publication/catalog/enrollment/session/history, không thêm grant hoặc grant mặc định. Khi được duyệt cần content.unpublish riêng, đúng target + scope, classified takedown, audit cùng transaction, lịch sử giữ theo policy; không hard delete.

## Phần độc lập đã đưa vào branch

Domain ModerationDecision: validated immutable value object, transition calculation (không thay report aggregate/schema), stale revision và terminal reject. Application ReportModerationAccess: hai grant, deny anonymous/foreign, kiểm candidate qua IdentityAccess hiện hành + resource scope; ReportQueueWindow giới hạn offset. React ReportDecisionForm: form nhập reason/outcome/assignee từ props; chưa mount hoặc gọi API. Khi tích hợp, key component theo actor/report/revision/action để không giữ dữ liệu cũ; chặn double submit ở controller, giữ draft khi lỗi và refresh khi 409.

## Tiêu chí nghiệm thu còn lại (chưa triển khai)

- Queue/detail: server query scope trước count/filter/paging; sort ổn định CreatedAt + Id, projection allow-list, không trả reporter ID/email/name hoặc nội dung reason ở queue; detail chỉ trong scope, raw free text cần chính sách privacy/redaction (có thể chứa PII). UI loading/error/empty, pagination, terminal read-only, abort GET khi đổi actor, clear stale state.
- Mutation: authenticate + CSRF, dual grant, scope và candidate eligibility; recheck trong transaction khi có race quyền/scope. Tích hợp domain vào một aggregate, revision mới server-side và EF concurrency token; xác minh target tồn tại/đúng loại. Audit append-only actor/action/report/old-new status/revision/time/correlation; không copy free text, email/token vào safe details. Lưu reason/outcome nghiệp vụ qua schema thống nhất. Commit report + audit + idempotency result một transaction; rollback hết khi audit lỗi; no external IO. Nếu race two contexts, loser 409 hoặc exact replay, một durable outcome/audit.
- CI API + SQL Server thật: 401/403 từng grant, CSRF, invalid reason/outcome/target, outside scope 404 (list count cũng không leak), assignee suspended/revoked/outside scope, reporter PII, race hai Admin, terminal/replay/different payload, fault injection audit rollback. Fresh/upgrade populated fixture, EF generated migration + drift. Nếu unpublish sau duyệt, kiểm missing separate grant và catalog/enrollment/session/history.
- CI hiện chỉ backend build/xUnit/model drift + frontend build; baseline verification ghi nhận UC-19 reorder 500 và UC-03 SQL fixture lỗi sau UC-20. PR 00 phụ trách sửa baseline; không chỉnh ngoài scope. Không Ready trước UC-17 integration và toàn bộ checks xanh trên head cuối.

## Verification

Unit tests mới cho domain transition/reason/outcome/stale/terminal và application grant/scope/assignee/page. Chưa chạy local: sandbox không có dotnet và git DNS không resolve GitHub. GitHub Actions là nguồn kết quả thực tế; chưa có SQL/API test UC-29 vì chưa có shared aggregate/mapping/endpoints. Không claim UC hoàn thành.

## Lượt phối hợp và chuẩn bị query/retry/audit

[Issue #29 — UC-17 / UC-29](https://github.com/lehs-dev/EStudyV3/issues/29), [phản hồi UC-29](https://github.com/lehs-dev/EStudyV3/issues/29#issuecomment-7370958293): đồng ý hướng kỹ thuật chung, vẫn chờ owner quyết định persisted Investigating vs audit dưới Assigned, scope/assignment override/privacy. [UC-28 coordination](https://github.com/lehs-dev/EStudyV3/pull/20#issuecomment-7370923958). Không tự coi đề xuất P-11/P-07/scope đã được duyệt.

Phần độc lập bổ sung:
- ReportModerationQueries thực hiện authorization, bounded pagination, scoped query port và detail guard + scoped projection. DTO nội bộ không reporter identity/raw reason/outcome; adapter phải filter trước count/offset và sort CreatedAt + Id. Chưa có adapter thật hoặc endpoint; detail lý do chờ redaction/privacy. Query unit tests kiểm actor/window, deny, projection, scope miss; không thay bằng fake SQL proof.
- ReportModerationRequest tạo key + SHA256 fingerprint versioned từ actor/report/action/revision/normalized reason/outcome/assignee; so sánh same-key payload, mismatch 409. Chưa lưu key/receipt, chưa xử lý concurrent retry; không log fingerprint hoặc raw text.
- ReportModerationAuditFact chuẩn bị metadata action, transition, actor/target, old/new revision, time UTC, correlation và assignee khi assign. Không có narrative/reporter PII. Chưa commit hoặc append vào DB; transaction owner phải lưu report + audit + receipt cùng một lần commit. Tests chỉ chứng minh chuẩn bị evidence, không chứng minh rollback SQL.
- ReportQueueView / ReportDetailSummary: presentational pagination/loading/empty/error và metadata terminal read-only, chưa mount/HTTP. Workspace phải clear/cancel data khi actor/scope đổi; chưa hiển thị raw free text.

CI trên commit đầu `6766390be4c4d96b411381db198a8eb5e2961637`: [PR verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47057378320) và [push verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47057330735) thành công; Release build 0 warning/error, xUnit 183/183 (80 Domain, 101 Application, 1 Architecture, 1 Infrastructure), EF no pending model changes, frontend npm ci/build. Đây là evidence của commit đầu, không thay cho verification head mới hoặc UC-29 SQL/API. PR vẫn Draft.
