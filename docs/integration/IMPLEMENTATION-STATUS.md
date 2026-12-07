# Tiến độ tích hợp V6.2

## Baseline và tiếp nhận giao diện — 07/12/2026

- Nhánh `integration/v62-demo-implementation` từ `c087796`. Working tree sạch trước khi bắt đầu.
- Đã đọc chính sách demo, giới hạn RAM, hợp đồng tích hợp và đặc tả V6.2 liên quan. SDK 10.0.114, Node 26.13.1, Compose có sẵn. RAM khoảng 11 GB available. Docker không có container đang chạy lúc kiểm tra, image SQL Server 2022 đã cache.
- PASS build Vite 5.4.21 của reference ra thư mục tạm. Chưa xác minh browser ở checkpoint này. Source reference giữ nguyên.
- Đã đưa source JSX/CSS và media vào `client/`, dùng React 18/Vite 5 theo lockfile reference. Giữ proxy same-origin và helper cookie/CSRF V3.
- Đã chọn module tự học SQL riêng với catalog authored từ V6.2. Phần khóa học có giáo viên dùng lại Studio, review, publication và enrollment V3.
- Tiếp theo triển khai phiên tự học, auth và hồ sơ demo rồi nối các màn hình.

## Lõi tự học, hồ sơ và dữ liệu — 07/12/2026

- 251 tổ hợp bài/chế độ và 49 từ từ học liệu V6.2 được xuất thành catalog C# bằng `node scripts/export-v62-catalog.mjs`. SQL lưu phiên và snapshot, kết quả, kho từ, SRS P-05/v1 và học liệu khóa của V3.
- Migration `AddAcademicDemoV62` thêm các bảng academic và ghi XP tự học vào ledger V3. Đã áp dụng migration trên SQL Server Docker riêng giới hạn 3 GiB. PASS `--reset-demo` tạo mới, migrate và seed người dùng, khóa học, giáo trình, bài giao, từ đến hạn và một kết quả có XP.
- App chính đã nối đăng nhập/đăng ký, onboarding, sáu module, Cú, lớp học, giáo trình, Teacher và Admin. PASS build riêng API và client. Kiểm chứng tích hợp từng vai trò và restart đang chờ.
- Password demo Identity dùng hash. Đăng ký xác nhận email mô phỏng chỉ cho `@estudy.test`; cổng demo chỉ map trong Development với tên DB và host loopback xác minh. API V3 dùng tiếp cookie/CSRF hiện có.

- Reference đã chụp bằng một Chromium/page, lần lượt 1280 và 390. Đã dừng server reference. App chính bỏ các bản sao UI V6.2 còn phụ thuộc store mock khỏi đường build.
