# Chạy EStudy V6.2 Academic Demo

Dùng máy local với .NET SDK 10, Node 22 hoặc mới hơn, npm và SQL Server 2022 Developer. Ví dụ dưới đây dùng Bash và Docker Compose. Chỉ chạy một SQL Server, một API, một Vite và một trang Chromium trong lúc kiểm tra. [Giới hạn RAM 16 GB](RESOURCE-LIMITS-16GB.md)

## Khởi động từ repo

Kiểm RAM và `docker ps` trước. Nếu đã có SQL Server local phục vụ demo, dùng cổng của nó và bỏ qua lệnh `sql`. Nếu dùng container riêng của đồ án, script tạo project Compose `estudy-v62-academic`, dùng 2 CPU, container 3 GiB, SQL memory limit 2048 MB và bind cổng SQL vào loopback. Giữ nguyên volume giữa các lần chạy.

```bash
free -m
docker ps
read -rsp 'Mật khẩu SA của SQL demo: ' MSSQL_SA_PASSWORD
echo
export MSSQL_SA_PASSWORD
bash scripts/academic-demo.sh sql

dotnet restore src/EStudy.Api/EStudy.Api.csproj --disable-parallel
dotnet build src/EStudy.Api/EStudy.Api.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -nr:false
bash scripts/academic-demo.sh seed
bash scripts/academic-demo.sh api
```

Khi tạo container lần đầu, chọn mật khẩu SA mạnh và dùng lại mật khẩu đó để kết nối volume cũ. Có thể đặt `MSSQL_PORT` cho SQL local ở cổng khác. SQL Server, API và SPA chỉ cần chạy local. Mailpit chỉ cần cho luồng email V3 ngoài kịch bản demo.

Terminal thứ hai, sau khi hoàn thành build API:

```bash
cd client
npm ci --no-audit --no-fund
npm run build
npm run preview
```

Mở [EStudy](http://localhost:5173/) và [cổng quản trị](http://localhost:5173/admin). Dùng `npm run dev` thay cho preview khi sửa frontend. `/health/live` báo API đang chạy. Trang danh mục hoặc `/api/v1/catalog` kiểm kết nối SQL qua proxy.

Nếu chạy từ Windows hoặc dùng setup khác, API nhận `ConnectionStrings__StudyDb` theo mẫu `Server=tcp:127.0.0.1,1433;Database=EStudyM0DemoV62;User Id=sa;Password=<mật khẩu SQL local>;Encrypt=True;TrustServerCertificate=True`. Chạy với `ASPNETCORE_ENVIRONMENT=Development` và launch profile `http`. Có thể đặt `DataProtection__KeysPath` đến một thư mục riêng tuyệt đối. Trên Linux thư mục phải có quyền `0700`, giữ cùng thư mục qua restart để dùng lại cookie.

## Seed lại và reset

Dừng API trước khi chạy seed hoặc reset. `seed` áp dụng migration còn thiếu và bổ sung các bản ghi fixture khi chưa có. Dùng `reset` để xóa và tạo lại đúng DB `EStudyM0DemoV62` trên SQL loopback, sau đó seed từ đầu. Hai lệnh tương ứng `--seed-demo` và `--reset-demo` của API.

```bash
bash scripts/academic-demo.sh seed    # giữ dữ liệu hiện có
bash scripts/academic-demo.sh reset   # chủ động đưa DB demo về fixture gốc
bash scripts/academic-demo.sh api
```

Reset xóa các tài khoản vừa đăng ký và kết quả trình diễn. Nếu phiên cũ báo hết hiệu lực sau reset, tải lại rồi đăng nhập. Khi dừng stack, dùng Ctrl+C cho API/Vite và `docker compose -p estudy-v62-academic -f compose.yaml -f compose.demo.yaml stop sqlserver` nếu container thuộc phiên demo.

## Tài khoản giả

Tất cả tài khoản dưới đây dùng mật khẩu `EStudy!Demo26`. Mật khẩu SQL là giá trị local riêng ở bước trên.

| Email | Luồng |
|---|---|
| `student@estudy.test` | Minh Anh, có lịch sử học, XP, lượt ghi danh, bài được giao và từ đến hạn |
| `ha@estudy.test` | Ngọc Hà, có kết quả tự học và hồ sơ ứng tuyển |
| `demo@estudy.test` | Tài khoản trải nghiệm từ landing, có mục từ đã đạt trong giáo trình Tiếng Anh trong lớp học |
| `teacher@estudy.test` | Ms. Linh, có khóa đã công bố, khóa chờ duyệt và học viên |
| `admin@estudy.test` | Quản trị tại `/admin` |

## Kịch bản chấm

1. Guest gõ thử câu trên landing, mở khóa đã công bố. Đăng ký bằng email giả như `hocvien@estudy.test` với mật khẩu đủ rule. Đi qua 6 bước onboarding rồi kiểm Home, điểm danh và kế hoạch ngày.
2. Learner mở **Gõ câu → Lộ trình A1 → Bài 1 → Gõ lại**, làm ba câu và xem kết quả. Dùng gợi ý ở một câu rồi ôn lại từ màn hình kết quả. Tải lại để xem phiên và lịch sử. Lần hoàn thành đầu nhận XP, lần ôn câu sai giữ nguyên XP.
3. Mở **Ngữ pháp → Động từ to be** và làm một lượt trắc nghiệm hoặc điền từ. Tra `hello` qua Cú EStudy, lưu từ, mở **Từ vựng của tôi → Ôn từ đến hạn**. Chọn **Quên** để kiểm thời hạn mới sau 10 phút.
4. Chọn giáo trình **Tiếng Anh hằng ngày** ở **Lộ trình**, mở một bài thuộc khóa. Chọn **Tiếng Anh trong lớp học**, mở nhóm **Trong lớp học**, học hết hai thẻ rồi quay lại xem trạng thái **Đã học**. Kiểm tra **Phát âm → /iː/**, một bài **Đọc & Dịch** và **Video → English greetings**, bật phụ đề và phát một đoạn.
5. Teacher mở **Học viên** và **Giao bài**. Tạo khóa, thêm bài học, thêm bài tập gõ câu rồi **Gửi duyệt**.
6. Admin mở **Kiểm duyệt khóa**, xem nội dung, duyệt rồi xuất bản. Xem người dùng và hồ sơ ứng tuyển. Đăng xuất, mở danh mục Guest và thấy khóa mới. Đăng nhập lại bằng Learner để kiểm tra lịch sử, kho từ và kết quả đã lưu.

## Phạm vi demo

- V3 tiếp tục xử lý Identity, cookie/CSRF, ghi danh, phiên thuộc khóa, tiến độ và kiểm duyệt phiên bản. Phiên tự học có snapshot riêng trong SQL và ghi vào cùng ledger XP với V3. Kho V6.2 dùng ID của từ authored và chính sách SRS P-05/v1. Học liệu cố định và đáp án tham chiếu build từ catalog V6.2.
- Xác nhận email của đăng ký `@estudy.test` được mô phỏng. Admin demo dùng tài khoản seed và quyền server trong cấu hình Development đã xác minh. Các endpoint governance/MFA gốc vẫn phục vụ thiết lập V3 riêng. Quy trình kích hoạt Teacher mới, gửi email, thanh toán, hoàn tiền, lịch dạy, hỏi đáp, cộng đồng và live classes nằm ngoài kịch bản này. CMS demo hỗ trợ thông báo website. Chấm điểm giao bài dùng kết quả bài tự học và hạn giao.
- IPA và shadowing dùng ghi âm tại trình duyệt để học viên tự nghe lại. Các mục tự xác nhận và đánh giá nhớ từ có điểm rỗng. Giọng TTS và quyền micro do thiết bị quyết định. Ba MP4 và sáu phụ đề VTT dùng clip tổng hợp do nhóm EStudy tạo. [Nguồn học liệu](../estudy-demo-v6.2/docs/AGENT-INTEGRATION-V6.2.md)
- Theme, hướng dẫn, nháp onboarding và nháp câu chưa gửi là trạng thái giao diện. Danh sách URL video cá nhân được đánh dấu cục bộ. Core data lưu qua API, và lỗi API được hiển thị trên màn hình.
- Kết quả chạy và phạm vi đã kiểm chứng được ghi trong checkpoint. [Tiến độ tích hợp](IMPLEMENTATION-STATUS.md)

## Kiểm tra nhanh

Sau khi API và preview sẵn sàng, chạy smoke HTTP tuần tự. Script tạo fixture kiểm tra trong DB demo. Dùng một lần ghi, sau đó chạy lại với `--verify` sau restart API để kiểm dữ liệu còn nguyên.

```bash
python3 tests/academic_demo_smoke.py --snapshot /tmp/estudy-v62-state.json
# Sau khi dừng và khởi động lại API
python3 tests/academic_demo_smoke.py --snapshot /tmp/estudy-v62-state.json --verify
```

Các workflow browser V3 cũ đã chuyển sang chạy tay vì chúng dùng route và UI trước tích hợp. Workflow Academic Demo build API và client rồi chạy unit reference tuần tự. Kết quả SQL và browser local được ghi riêng trong checkpoint.
