# UC-21 — Media: nền tảng kiểm tra, chưa cho phép ingest

Base main: `6830f277900c284c5d2427775622402dc45ba171`. Branch riêng: `chatgpt/uc21-media-20261203-0718`. PR phải giữ Draft.
Trace: UC-21, FR-15, BR-017, P-14, AUTH-009, database dictionary section C.

## Contract và phạm vi

P-14 yêu cầu approve providers/licenses trước ingest. Tại base chưa có quyết định
phê duyệt provider, giới hạn file, danh mục license hoặc scanner. Không dùng local
filesystem/public bucket, không tự đặt MIME whitelist hay kích thước mặc định,
không tạo endpoint upload/download, không đăng ký adapter giả, không tự tạo
migration/snapshot. Không đổi hành vi runtime hiện tại. Các class mới là nền tảng
chưa nối vào HTTP, SQL hoặc browser.

- Metadata asset bất biến: owner, object key, SHA-256, MIME, byte length,
  license code, evidence, attribution, thời điểm xác nhận quyền. Attribution
  bắt buộc là giả định fail-closed cho phần nền tảng, cần owner xác nhận max length.
  Evidence không đồng nghĩa license được phê duyệt.
- PendingScan -> Ready chỉ khi trusted scanner xác nhận đúng hash; quarantine
  từ PendingScan/Ready, late clean không đảo quarantine. Không suy diễn scanner
  timeout là clean. Chưa có Retired vì policy giữ/xóa chưa được duyệt.
- Validation đếm bytes thực và hash trong staging riêng, yêu cầu inspector
  kiểm tra toàn bộ format và MIME khai báo khớp allowlist phía server. Không
  dùng Content-Length hay extension để quyết định. Không có inspector production.
  Hàm kiểm tra này không thay thế giới hạn lúc nhận HTTP hoặc staging quota.
- Check permission content.create, owner asset/course, block thuộc version,
  revision hiện tại, version Draft/ChangesRequested (cùng trạng thái editable
  với CourseVersion) và Ready. Guard chưa ghi attachment và chưa khóa transaction.
  Owner read guard chưa phải authorization download của Learner/Admin.
- Published giữ tham chiếu asset immutable (object key/hash và rights snapshot),
  không overwrite/retire xóa bytes tham chiếu; nếu quarantine sau publish,
  không sửa snapshot nhưng deny phục vụ bytes và hiển thị fallback.
  Cần thống nhất policy với UC-24/UC-22 trước nối renderer.

## Quyết định bắt buộc trước bước runtime

1. Provider/region/private bucket, staging TTL/quota, encryption, conditional
   object create, integrity check, read credential và reconciliation.
2. MIME/container/codec được phép, giới hạn bytes từng loại và request,
   decode/resource limits, accessibility (alt text/captions/transcript).
3. Approved license codes, bằng chứng (source/author/terms/authorization),
   attribution và phạm vi sử dụng, quy trình withdrawal/takedown.
4. Scanner/format inspector, trust model, retry, quarantine access và audit,
   timeout/failure; không có fail-open.
5. Download scope: owner, reviewer và learner có entitlement trên đúng version;
   guest preview chỉ theo contract riêng, không cấp URL public; tránh TOCTOU
   khi cấp link, no-sniff, private/no-store tùy scope. Chính sách detach/retire
   và access vào version archived cần duyệt.

## Đề xuất transaction/retry (chưa triển khai)

SQL Server là nguồn metadata/attachment. Reservation theo owner + request key,
payload fingerprint gồm bytes/hash/rights; duplicate khác fingerprint -> conflict.
Commit reservation trước IO; upload riêng tư bằng immutable key và conditional
create; xác minh bytes/hash thật. Commit metadata PendingScan và công việc scan
durable; không Ready nếu storage lỗi hoặc DB commit thất bại. Retry cùng key
đọc lại reservation/object, không overwrite; ambiguous DB commit đọc trạng thái
trước cleanup. Reconciliation quét orphan theo TTL/lease và chỉ xóa khi chắc chắn
không còn reservation/reference/history; không xóa object đang published.
Scanner callbacks idempotent, theo hash/revision; quarantine fail closed.
Attach transaction kiểm current owner/permission, block/version, asset Ready,
revision; khóa/conditional update chống race với quarantine/submit. Unique
block+slot và FK asset/block; giữ snapshot published khi clone version.
Không sửa migration đã merge; phối hợp các phiên làm việc trước khi generate EF.

## Verification

Đã đọc CI hiện tại: backend restore/build/test/EF pending model; frontend npm
ci/build; chưa có SQL Server service/browser job trong workflow base. Không có
.NET SDK hoặc Git network trong môi trường phiên này; thao tác qua GitHub.
Unit tests mới: evidence, scan hash/replay/quarantine, type mismatch bằng inspector
test double, actual-size boundary, policy unavailable, owner/block/version guards.
Fixture bytes tổng hợp trong code; không lấy nội dung từ nguồn thứ ba.
Các test này chưa chứng minh decoder thật, upload retry, SQL hoặc HTTP.

Cần CI thực trên head PR và thêm các test SQL Server/API: interrupted upload,
retry same/different fingerprint, storage success/DB failure, DB ambiguous commit,
scan unavailable/quarantine, wrong owner, locked version, out-of-scope download,
concurrent attach/publish/quarantine, snapshot giữ nguyên. Browser upload,
lỗi/quarantine/retry, attribution và fallback bằng fixture tự tạo; chưa chạy.
Không đánh dấu UC-21 complete kể cả khi unit/build xanh.
