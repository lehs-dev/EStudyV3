# ADR-0002 — Đăng ký học với Teacher trên learning engine chung

**Trạng thái đề xuất.** Chủ dự án đã xác nhận Teacher là actor gia sư và Learner có thể khám phá Teacher, đăng ký khóa học với Teacher. Kiến trúc và lựa chọn nghiệp vụ dưới đây cần được review trước khi bật runtime, đặc biệt với dữ liệu của Learner.

## Context và gap

Đối chiếu `main` tại `6830f277900c284c5d2427775622402dc45ba171`.

| Khả năng | Bằng chứng hiện có | Gap cần xử lý |
|---|---|---|
| UC-05, UC-06 và UC-13 | UC-05 yêu cầu Learner hoàn tất onboarding, ghi danh unique theo Learner và published version, đồng thời trả lại Enrollment hiện có khi retry. UC-06 dùng Enrollment của actor để bắt đầu và truy xuất phiên. [Enrollment](../../../src/EStudy.Application/Learning/EnrollmentUseCases.cs) · [Session](../../../src/EStudy.Application/Learning/SessionUseCases.cs) | Enrollment chưa lưu Teacher, offering hay lịch sử quan hệ học tập. [#40](https://github.com/lehs-dev/EStudyV3/pull/40) chuẩn bị progress projection của chính Learner. |
| UC-18–24, UC-26–27 | Baseline có Creator Studio, sửa draft, review và publish starter. Nội dung thuộc CourseVersion với ownership và revision. [Use cases](../../business/use-cases.md#uc-18--tạo-course) · [Runtime](../../../src/EStudy.Application/Content/CourseUseCases.cs) | Hoàn thiện Teacher ownership/assignment, một active publication và versioning. Course owner, Admin assignment và provenance phục vụ content lifecycle. |
| Teacher Partnership | [#21](https://github.com/lehs-dev/EStudyV3/pull/21) có domain hồ sơ và unit tests. | Cần activation account riêng, current permissions, audit và workspace isolation. Cần hồ sơ Teacher công khai có quy trình duyệt độc lập với hồ sơ đăng ký đối tác. |
| UC-25 | [#35](https://github.com/lehs-dev/EStudyV3/pull/35) chuẩn bị contract tổng hợp theo cohort và chưa mở runtime. | Teacher progress theo cá nhân cần quyền, quan hệ và projection riêng. |
| UC-28–30 | Baseline có lookup DB cho permission và trạng thái account. RBAC, moderation và analytics/policy có dependency riêng. [Authorization](../../business/authorization.md) · [UC status](../../delivery/uc-status.md) | Cần kiểm tra revoke, suspend, scope và audit của Teacher. Mọi thao tác Admin xử lý tranh chấp cần permission và workflow có chủ sở hữu. |

## Thiết kế đề xuất

- **Public Teacher Profile** là projection từ dữ liệu Teacher nhập để công khai và được phép hiển thị. Chỉ trả hồ sơ của Teacher active, đủ quyền, còn đáp ứng policy công khai. Tách nguồn dữ liệu khỏi Teacher Partnership, Identity và Learner Profile.
- **Teacher Offering** biểu diễn một Teacher cung cấp hướng dẫn cho một logical Course trong phạm vi ownership hoặc assignment hợp lệ. Một offering tham chiếu Course. Lúc đăng ký, server resolve active publication và xác nhận version Learner đã thấy. Nếu version đã đổi, yêu cầu Learner tải lại trước khi đăng ký. Học liệu và lịch sử tiếp tục pin CourseVersion.
- **Learning Relationship** là record có lifecycle độc lập, liên kết offering với Enrollment và Teacher account đã xác minh. Relation lưu provenance, thời điểm kích hoạt/kết thúc, state/revision và phiên bản thông tin chia sẻ đã được Learner xác nhận. Vai trò gia sư cho Enrollment hiện hữu chỉ được kích hoạt qua thao tác đăng ký có chủ ý.
- **Enrollment** tiếp tục unique theo Learner và CourseVersion. Tạo hoặc dùng lại Enrollment và tạo relation trong một transaction. Retry cùng key và fingerprint trả outcome đã commit. Input thay đổi với cùng key hoặc relation active khác cho cùng Enrollment trả conflict theo contract. Khi dùng Enrollment đã có, tiến độ riêng đã phát sinh trước activation giữ scope Learner theo khuyến nghị dưới đây.
- **Learning engine và progress** tiếp tục dùng Enrollment, CourseVersion, Session và committed progress facts. Adapter đọc cho Teacher project tối thiểu theo relation. Completion của Enrollment và kết thúc quan hệ là hai transition riêng, với chính sách hết hạn quan hệ cần xác nhận. Admin assignment mất hiệu lực hoặc nội dung bị emergency takedown phải áp dụng policy tương ứng khi kiểm tra đăng ký và quyền đọc.

Thiết kế target nằm trong các module hiện hành. Catalog đọc Public Teacher Profile và offering theo active publication. Application điều phối onboard, publication, account và quan hệ qua các port sẵn có hoặc bổ sung có chủ đích. Domain giữ lifecycle và invariants. Infrastructure thực hiện query đã scope, SQL transaction, unique constraints, concurrency và kiểm tra revocation. API và UI dùng cùng kết quả server, dẫn xuất actor từ principal. [Domain model](../../domain/model.md)

## Phương án so sánh

| Phương án | Đánh đổi |
|---|---|
| Thêm Teacher trực tiếp vào Enrollment | Một aggregate cho ghi danh và hướng dẫn có thể đơn giản hóa join. Việc chuyển hoặc kết thúc Teacher, tự học trước/sau quan hệ và provenance đòi đổi nghĩa Enrollment hoặc ghi đè lịch sử. |
| Dùng Enrollment và Learning Relationship riêng | Thêm record/query và invariant xuyên aggregate. Cho phép pin nội dung, giữ lịch sử ghi danh và thu hồi quyền Teacher theo lifecycle riêng. Đây là hướng đề xuất. |
| Tạo loại Course riêng dành cho Teacher | Gắn cách cung cấp khóa học vào content lifecycle. Một offering trên logical Course giữ arity Teacher theo policy và dùng chung CourseVersion, review, renderer, evaluator và learning history. |

## Vòng đời và quyền truy cập đề xuất

- Guest và Learner khám phá chỉ những profile và offering đủ điều kiện công khai. Learner thấy Teacher, phiên bản đang mở và phạm vi dữ liệu trước khi xác nhận. Server re-read Teacher status, published snapshot và assignment/ownership trong transaction đăng ký. Precondition hoặc provenance conflict có outcome xác định để UI tải lại.
- Với MVP direct-enroll, relation bắt đầu Active sau khi commit. Learner có thể kết thúc relation. Thu hồi hoặc suspend Teacher chặn Teacher đọc ở request kế tiếp và chặn đăng ký mới. Relation đã kết thúc giữ provenance và không tự mở lại khi Teacher trở lại active. Trạng thái và hiệu lực cho tài khoản phục hồi cần policy rõ trước triển khai.
- Query Teacher phải đồng thời có account kind Teacher active, effective permission hiện hành, đúng Teacher và quan hệ active cho chính Enrollment, pinned version và phạm vi offering còn hợp lệ. Scope áp dụng trước count, phân trang và projection. ID từ client chỉ dùng để định vị đối tượng. Cache private dùng `no-store`, UI xóa dữ liệu khi mất scope. Content ownership, content review, Creator grant và UC-25 cohort analytics để nguyên nghĩa.
- Khuyến nghị projection cho Teacher gồm mã hoặc alias học tập được duyệt và trạng thái bài học đã commit trong version được hướng dẫn. Giới hạn vào session bắt đầu từ lúc relation active, kể cả khi Learner từng ghi danh cùng version. Chặn truy xuất email, raw answer, attempt chi tiết, lịch sử self-learning, kho từ, SRS và goal riêng.
- Admin xử lý tranh chấp qua quyền và resource scope được duyệt. Audit ghi actor, action, resource, outcome, reason code phù hợp và thời điểm. Không lưu nội dung raw answer hoặc PII thừa trong audit. Precondition, state transition và audit phải commit nhất quán.

## Quyết định nghiệp vụ cần owner duyệt trước runtime

| Quyết định | Khuyến nghị cho lát cắt đầu |
|---|---|
| Ghi danh trực tiếp hay Teacher accept | Ghi danh trực tiếp khi offering đang mở và Learner xác nhận phạm vi chia sẻ. Chờ accept nếu chương trình đòi hỏi Teacher chọn Learner. |
| Course type hay offering, một hay nhiều Teacher | Dùng offering của Course. Mỗi offering có một Teacher và mỗi Enrollment có tối đa một relation active. Quyết định việc nhiều Teacher có thể cùng mở offering cho một Course khi mở rộng discovery. |
| Số lượng Teacher và capacity | Learner có thể học với các Teacher khác nhau qua các Enrollment khác nhau. Chốt có cần capacity vận hành trước pilot. Nếu có, reserve capacity trong transaction. |
| Kết thúc, suspend, reissue, transfer | Cho Learner chủ động kết thúc. Chặn Teacher đọc ngay khi mất quyền hoặc account bị suspend. Đề xuất transfer là relation mới với xác nhận rõ ràng, thay vì chuyển ngầm dữ liệu. Chốt cách xử lý hoàn tất khóa, khôi phục Teacher và hỗ trợ Admin. |
| Học sau khi quan hệ kết thúc | Giữ Enrollment và lịch sử, cho Learner tiếp tục tự học nếu policy publication/content vẫn cho phép. Chốt riêng gián đoạn với khóa chỉ cung cấp qua Teacher. |
| Dữ liệu hồ sơ công khai | Allowlist tên hiển thị Teacher tự chọn, bio ngắn, lĩnh vực hướng dẫn và danh sách offering khả dụng. Chốt duyệt và ẩn hồ sơ, thông tin liên hệ, media và quyền ngoài MVP. |
| Dữ liệu Learner cho Teacher | Chốt phạm vi trạng thái bài học, alias, cutoff, thời hạn quyền đọc, audit và thông báo cho Learner. Chỉ bật projection sau phê duyệt privacy và authorization. |
| Admin dispute | Chốt quyền intake, xem chi tiết, terminate/reinstate quan hệ và reason/audit. Xác định phần có thể dùng lại từ UC-29 cùng owner của moderation. |

## Backlog và cửa kiểm chứng

| Lát cắt | Dependency | Acceptance |
|---|---|---|
| TG-01 — Teacher discovery và profile | Teacher active từ [#21](https://github.com/lehs-dev/EStudyV3/pull/21), RBAC [#20](https://github.com/lehs-dev/EStudyV3/pull/20), allowlist và visibility policy | Guest/Learner chỉ xem profile/offerings đủ điều kiện công khai. Omit hồ sơ suspend, private và dữ liệu Partnership. Ẩn hồ sơ có hiệu lực trong đường dẫn trực tiếp và danh sách. |
| TG-02 — Guided enrollment, danh sách và lifecycle | UC-03/05, publication [#42](https://github.com/lehs-dev/EStudyV3/pull/42), versioning [#25](https://github.com/lehs-dev/EStudyV3/pull/25), approval cho enrollment/withdrawal | Trình bày rõ tự học và có Teacher. Existing Enrollment được giữ. Test retry, concurrent join, stale publication, suspend, withdraw và audit rollback trên SQL Server và HTTP/CSRF. |
| TG-03 — Learner roster và Teacher progress | TG-02, committed learning facts của [#36](https://github.com/lehs-dev/EStudyV3/pull/36), UC-13 [#40](https://github.com/lehs-dev/EStudyV3/pull/40), policy privacy/authorization | Teacher đúng quan hệ chỉ đọc Learner và phiên bản được phép. Test foreign Teacher, inactive relationship, quyền thu hồi, account switch, projection không PII và historical self-learning isolation. |
| TG-04 — Admin dispute và vận hành | TG-02/03, RBAC/MFA, scope/audit và policy dispute | Admin đúng quyền hành động có lý do và lịch sử. Test unauthorized cross-scope, concurrent update và rollback. Quản lý lớp, giao bài, nhận xét, booking, live call và payment nằm ngoài lát cắt này. |

E2E-13 chỉ đủ khi chạy trên SQL Server và Chromium với quan hệ tạo qua flow thật, từ Teacher active → Guest/Learner tìm và xem profile → Learner đăng ký → học qua engine chung → Teacher xem đúng scope → Teacher ngoài scope bị từ chối → kết thúc/thu hồi theo policy. Sử dụng EF CLI cho migration tương lai sau khi thiết kế được duyệt. Kiểm tra fresh và populated upgrade độc lập, giữ Enrollment/Session IDs và lịch sử. Quan hệ chỉ được tạo từ đăng ký có provenance đã xác minh. Khi tạm ngừng tính năng, chặn ghi danh guided và đọc progress Teacher, giữ dữ liệu và đường tự học theo policy công bố. [Acceptance plan](../../testing/acceptance-test-plan.md)
