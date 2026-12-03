# UC-23 — Review request theo vòng (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`. Branch riêng, không merge. BR-008/045/047, UC-23; giao diện UC-26/27.

## Hợp đồng phối hợp
- Giữ permission M0 `content.create` từ grants hiện hành và owner ID từ Actor server; không tự cấp Teacher/assignment mới. 403 thiếu grant, 404 foreign, 409 stale/locked/empty/invalid_review_content.
- Giữ minimum M0: ≥1 section và ≥1 lesson, mỗi lesson có block hợp lệ; instruction-only hợp lệ. Không bắt buộc có exercise nếu không có policy. Nếu có exercise, prompt/rubric phải đúng schema và evaluator cùng version mcq/1, fill-blank/1, typing/1 (schema catalogue hiện tại; runtime grading là UC khác).
- CourseVersion sở hữu ReviewRequests. Mỗi submit sinh ID mới, Round = max vòng đã ghi + 1, Open, SubmittedBy/SubmittedAt/SubmittedRevision từ actor/clock/revision server. Unique (CourseVersionId, Round), filtered unique CourseVersionId WHERE DecidedAt IS NULL; root Revision concurrency và một SaveChanges SQL Server. ReviewSubmissionAudit là fact bất biến cùng transaction (không phải outbox). Quyết định đóng Open thành Returned/Approved, giữ nguyên submission evidence; publish không mở vòng. UC-26 dùng status Open và order SubmittedAt, Id; không gộp Approved vào queue chờ quyết định. UC-27 mở rộng decision/publish audit và contributor policy trên hợp đồng này, không tạo bảng review trùng. Assignment chưa được duyệt.
- M0 chỉ có status/reviewer/note/PublishedAt; PublishedAt không chứng minh SubmittedAt. Không giả actor/timestamp/round. Chưa có backfill lịch sử đáng tin cậy: legacy InReview có thể được quyết định theo status mà không tạo request giả, vòng 1 là vòng đầu *được ghi* sau nâng cấp, không phải tổng số vòng thực tế. Giữ giá trị legacy hiện có; cần snapshot evidence trước khi resubmit nếu muốn lưu note cũ. Chưa hoàn tất migration/provenance.

## Verification
Chưa chạy local: SDK/Docker/network clone không khả dụng. Draft không phải hoàn thành. Cần migration do EF CLI sinh, populated upgrade, HTTP/SQL race/rollback, grant revoke, khóa edit và M0 smoke trước Ready. Baseline 0b7313b được ghi nhận lỗi reorder section lần hai trong verification.md; không bỏ qua.
