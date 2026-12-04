# UC-24 — Chuyển phiên bản công khai

P-07/C02 áp dụng cho Catalog, preview công khai và ghi danh mới. `content.Publications` ghi cửa sổ phân phối của mỗi physical CourseVersion và SQL Server chỉ cho một cửa sổ đang mở trên mỗi logical CourseId. Phiên bản đã công bố giữ nguyên nội dung và ID. Enrollment, Session, Result và Progress vẫn ghim phiên bản đã ghi danh.

## Hành vi và dữ liệu

- Admin publish sau approval C03, với `revision`, `reviewRequestId` (nếu có trong payload) và `expectedActiveVersionId`. Lần đầu có predecessor null. Khi thay bản công khai, UI lấy predecessor đang hoạt động từ Admin review detail. Predecessor sai trả `content.publication_changed`; phiên bản cũ hơn hoặc bằng trả `content.publication_order`.
- Publish giữ SQL application lock độc quyền theo CourseId từ lúc kiểm predecessor cho tới commit. Kết thúc cửa sổ trước, mở cửa sổ mới và ghi audit trong cùng transaction. Ghi danh mới giữ shared lock cùng CourseId trong lúc kiểm publication và lưu Enrollment. Retry của owner vẫn trả Enrollment đã ghim sau khi publication chuyển.
- Catalog và public preview chỉ đọc cửa sổ đang mở. Ghi danh mới vào bản cũ trả 404. Người đã học mở lại lesson v1 trong Tiến độ và dùng cùng Start API. Supersession không phải emergency block.
- Migration `20261204075346_AddCoursePublications` backfill từ status Published, giữ ngày cũ kể cả khi chưa có ngày. Một audit Publish khớp duy nhất actor, version, revision và thời điểm cho provenance `Tracked`; nếu thiếu bằng chứng thì `LegacyStatus` và publisher null. Migration từ chối nhóm Published mơ hồ. Downgrade từ chối khi đã có cửa sổ kết thúc vì schema cũ sẽ hiển thị lại version đã thay. Không ghi audit hồi tố.

## Kiểm thử

`python tests/uc24_publication_switch.py --sql-container <container> --database EStudyM0UC24P07 --screenshot-dir <thư-mục>` chạy fresh SQL Server, DB upgrade riêng, HTTP và Chromium 390 px. Lát cắt này test hai successor bằng Studio draft tổng hợp trên SQL Server cô lập. Approve, publish, enroll, start, resume, complete và đọc history dùng API thật. Clone qua API và stable logical lesson/section IDs thuộc lát tiếp theo. Emergency takedown và Contributor/linked account authority còn gate riêng.

Đợt kiểm 04/12/2026 chạy 381 xUnit, Release, TypeScript/Vite và `dotnet ef migrations has-pending-model-changes`. SQL Server xác nhận migration rollback khi dữ liệu cũ có hai bản Published cùng CourseId. Khi phiên bản mới đã thay phiên bản cũ, lệnh downgrade về `20261203201826_AddGovernanceAuditLogs` bị từ chối và giữ nguyên checksum publication cùng migration history. Chromium xác nhận v2 có trong Catalog, v1 vẫn trong Khóa học của tôi và mở được phiên Practice đã ghim từ Tiến độ. Workflow `UC23 SQL Server` chạy cùng suite trong job `publication-switch`.
