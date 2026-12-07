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

## Smoke giao diện và hoàn thiện luồng staff — 07/12/2026

- Commit tích hợp đầu `9e27cd7`. So ảnh landing reference/app ở 1280 và 390; đã xem bố cục Learner 1280. Một Chromium/page cho từng lượt, không chạy reference và app đồng thời.
- PASS Chromium qua proxy thật: Guest thử gõ và xem danh mục, đăng ký/onboarding 6 bước, Learner Home và 390 không tràn ngang, Typing gợi ý/chấm/tải lại/hoàn thành/XP/ôn câu sai, Grammar chấm và hoàn thành, Cú tra/lưu từ, SRS Quên và điểm rỗng, IPA hiển thị ghi âm cục bộ, Reading bài thật, MP4 greetings phát cùng 2 track VTT, chọn giáo trình.
- PASS Chromium: Teacher dashboard, roster, bài giao seed, tạo khóa/bài/bài tập/gửi duyệt; Admin đăng nhập, người dùng, hồ sơ ứng tuyển và duyệt/xuất bản; Guest thấy phiên bản mới. Lượt hoàn chỉnh không có exception browser hoặc HTTP 5xx.
- Hoàn thiện sửa/xóa nháp/lesson/exercise, giới hạn thời gian assignment, quản trị thông báo/ẩn khóa, form ứng tuyển từ Learner. Kiểm tiếp qua smoke HTTP tập trung và kiểm lại restart.

- PASS smoke HTTP trên SQL local qua Vite proxy. Đã thử CSRF/role/ownership, chế độ Kiểm tra giấu phản hồi sau câu, kết quả không cộng XP lặp, SRS đến hạn, chấm và lưu IPA/Reading/Video, ghi danh và chấm bài thuộc khóa V3, Teacher tạo/sửa/xóa course/lesson/exercise và giao bài có kết quả đúng hạn, Admin xét đơn/CMS/approve/publish.
- Smoke HTTP lần đầu phát hiện lỗi xóa draft còn tham chiếu contributor. Đã xóa các dependent của draft trong cùng lần lưu và chạy lại ca CRUD thành công.
- PASS Chromium cuối với 390 cho cả bốn vai trò, tất cả ba MP4 và sáu VTT phát/đọc cue, thu và tạo audio playback qua micro giả lập Chromium. Sau cùng không có exception hoặc HTTP 5xx.
- PASS `ReviewScheduleTests` 21/21 và unit reference JS 80/80. EF báo model khớp migration. API build còn cảnh báo CS9107 có từ baseline.

## Bàn giao — 07/12/2026

- PASS script `academic-demo.sh sql`, `seed`, `api`, `reset`. Sau seed lặp và restart API, `academic_demo_smoke.py --verify` đọc đúng hồ sơ, XP, phiên, kho từ, bài giao, trạng thái ứng tuyển và catalog.
- PASS reset cuối trên đúng DB loopback. Fixture sạch có 6 tài khoản, 2 khóa công bố, 1 khóa chờ duyệt, 2 lượt ghi danh lớp seed, 1 bài giao, 3 từ đến hạn của Minh Anh và 20 XP từ bài mẫu của Ngọc Hà. Đọc lại qua role thật Guest, Learner, Teacher và Admin thành công.
- Đo SQL sau smoke khoảng 1,30 GiB/3 GiB. RAM available trước các lượt chạy ghi nhận khoảng 8,1–11,1 GB. Chỉ chạy một workload nặng và một SQL/API/Vite/Chromium page theo lượt. Full suite/matrix local được bỏ qua theo ngân sách. Đã dừng các process do tác vụ mở, giữ volume SQL demo.
- Đã chuyển các workflow browser cũ dùng route V3 sang manual và thêm workflow build nhẹ Academic Demo. Các test lịch sử còn trong repo. CI cloud chưa chạy trong lần bàn giao.
- Giới hạn đã ghi trong runbook. Xác nhận email demo là mô phỏng, IPA dùng micro giả lập khi smoke. Kích hoạt Teacher mới, thanh toán, live classes và các tiện ích phụ vẫn nằm ngoài kịch bản chấm. Nút ẩn khóa/cấp quyền đã nối API, chưa diễn tập riêng. Build API còn cảnh báo nền CS9107 và seed có cảnh báo truy vấn include nhiều collection.
- Lệnh mở app, thông tin fixture và bài trình diễn trong [runbook](ACADEMIC-DEMO-RUNBOOK.md).
