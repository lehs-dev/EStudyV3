# UC-24 — Chuyển phiên bản công khai

P-07/C02 áp dụng cho Catalog, preview công khai và ghi danh mới. `content.Publications` ghi cửa sổ phân phối của mỗi physical CourseVersion và SQL Server chỉ cho một cửa sổ đang mở trên mỗi logical CourseId. Phiên bản đã công bố giữ nguyên nội dung và ID. Enrollment, Session, Result và Progress vẫn ghim phiên bản đã ghi danh.

## Hành vi và dữ liệu

- Admin publish sau approval C03, với `revision`, `reviewRequestId` (nếu có trong payload) và `expectedActiveVersionId`. Lần đầu có predecessor null. Khi thay bản công khai, UI lấy predecessor đang hoạt động từ Admin review detail. Predecessor sai trả `content.publication_changed`; phiên bản cũ hơn hoặc bằng trả `content.publication_order`.
- Publish giữ SQL application lock độc quyền theo CourseId từ lúc kiểm predecessor cho tới commit. Kết thúc cửa sổ trước, mở cửa sổ mới và ghi audit trong cùng transaction. Ghi danh mới giữ shared lock cùng CourseId trong lúc kiểm publication và lưu Enrollment. Retry của owner vẫn trả Enrollment đã ghim sau khi publication chuyển.
- Catalog và public preview chỉ đọc cửa sổ đang mở. Ghi danh mới vào bản cũ trả 404. Người đã học mở lại lesson v1 trong Tiến độ và dùng cùng Start API. Supersession không phải emergency block.
- Migration `20261204075346_AddCoursePublications` backfill từ status Published, giữ ngày cũ kể cả khi chưa có ngày. Một audit Publish khớp duy nhất actor, version, revision và thời điểm cho provenance `Tracked`; nếu thiếu bằng chứng thì `LegacyStatus` và publisher null. Migration từ chối nhóm Published mơ hồ. Downgrade từ chối khi đã có cửa sổ kết thúc vì schema cũ sẽ hiển thị lại version đã thay. Không ghi audit hồi tố.

## Tạo bản nháp từ Studio

- Người sở hữu có `content.create` gửi revision của nguồn Published. Một transaction khóa logical CourseId, kiểm ownership của cả nhóm và cấp số lớn hơn tất cả phiên bản cùng khóa học. Draft giữ CourseId và `BasedOnVersionId` của nguồn trực tiếp. Draft phải đi qua một review round mới trước khi publish.
- Cấp physical ID mới cho bản sao, section, lesson, block và exercise. Logical section/lesson IDs, topics, thứ tự, yêu cầu xác nhận và Hint được giữ khi sao chép. Khi soạn section hoặc lesson mới, logical ID bắt đầu bằng physical ID mới. UI hiện có thao tác chỉnh nội dung lesson. Quy trình tách logical lesson vì đổi mục tiêu lớn và reason để review còn cần triển khai.
- Migration `20261204080737_AddCourseVersionLineage` backfill logical IDs cho v1 có tác giả xác minh được và nhất quán trong nhóm. Bản nhập có lineage mơ hồ giữ null, cần remediation trước khi clone. Parent FK kiểm cùng CourseId. Downgrade từ chối nếu đã ghi parent cho bản sao.

## Kiểm thử

`python tests/uc24_publication_switch.py --sql-container <container> --database EStudyM0UC24P07 --screenshot-dir <thư-mục>` chạy fresh SQL Server, DB upgrade riêng, HTTP và Chromium 390 px. Suite tạo v2 từ Studio, tạo hai bản cạnh tranh qua API, duyệt và publish. Enrollment, start, resume, complete và đọc history dùng API thật. Emergency takedown và Contributor/linked account authority còn gate riêng.

Đợt kiểm 04/12/2026 chạy 381 xUnit, Release, TypeScript/Vite và `dotnet ef migrations has-pending-model-changes`. SQL Server xác nhận migration rollback khi dữ liệu cũ có hai bản Published cùng CourseId. Khi phiên bản mới đã thay phiên bản cũ, lệnh downgrade về `20261203201826_AddGovernanceAuditLogs` bị từ chối và giữ nguyên checksum publication cùng migration history. Chromium xác nhận v2 có trong Catalog, v1 vẫn trong Khóa học của tôi và mở được phiên Practice đã ghim từ Tiến độ. Workflow `UC23 SQL Server` chạy cùng suite trong job `publication-switch`.

Sau khi thêm clone, 389 xUnit, build Release, TypeScript/Vite và EF drift đạt local. Chromium 390 px tạo v2 từ Studio và cho thấy draft có nút Gửi duyệt. HTTP kiểm 403 khi thiếu grant, 404 khi khác owner, 400 khi thiếu CSRF và 409 khi revision cũ hoặc nguồn là draft. Hai clone đồng thời nhận số 3 và 4. SQL kiểm physical IDs mới, logical IDs giữ nguyên, backfill v1, bản nhập vẫn null và downgrade giữ nguyên source links.
