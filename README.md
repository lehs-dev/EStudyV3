# EStudy V3 — Interactive English Learning Platform

**Baseline 0.1 — 03/12/2026.** Starter dự án + đặc tả đầy đủ ở mức baseline, không phải sản phẩm hoàn chỉnh. Đọc [docs/README.md](docs/README.md) và [báo cáo bàn giao](docs/delivery/verification.md) trước khi giao Agent viết thêm code.

## Stack
- .NET 10 / C# 14 / ASP.NET Core Minimal API / EF Core 10 / Microsoft SQL Server 2022 Developer (local).
- React 19 / TypeScript / Vite, một SPA với ba workspace; same-origin qua Vite proxy khi dev.
- Clean Layered Architecture, Rich Domain Model, module theo feature; monolith, CQRS logic nhẹ, không broker/MediatR bắt buộc.
- ASP.NET Core Identity cookie, CSRF token, permission role claims đọc từ DB mỗi request. Chỉ chạy local Development; không dùng cho public deployment.

## Cài đặt local
Cần SDK .NET 10 (global.json cho phép feature band mới), Node 22.12+, npm, Docker Compose hoặc SQL Server local. SQL Server container yêu cầu môi trường x86-64 phù hợp; ARM dùng SQL Server ở máy/VM khác. Không dùng production DB. Trên Windows dùng PowerShell tương đương các biến môi trường bên dưới.

### 1. Chuẩn bị DB và backend
```sh
cp .env.example .env
# sửa MSSQL_SA_PASSWORD trong .env trước khi chạy; dùng mật khẩu mạnh riêng cho local
 docker compose up -d sqlserver mailpit
 dotnet --info
 dotnet tool restore
 dotnet restore EStudy.slnx
 dotnet build EStudy.slnx -c Release --no-restore
 dotnet test EStudy.slnx -c Release --no-build
```
Đợi SQL Server báo ready trong `docker compose logs sqlserver`. Đặt connection string bằng biến môi trường cho cả EF CLI và API (thay password/port thật của local). Tránh ghi secret vào shell history; ví dụ Bash:
```sh
read -rsp 'Local SQL password: ' SQL_PASSWORD; echo
export ConnectionStrings__StudyDb="Server=localhost,1433;Database=EStudy;User Id=sa;Password=${SQL_PASSWORD};Encrypt=True;TrustServerCertificate=True"
unset SQL_PASSWORD
```
Nếu dùng ký tự `;`/quote trong password, escape đúng theo SqlClient connection string. Có thể dùng Windows integrated security với SQL Server local. `TrustServerCertificate=True` chỉ dùng local; deploy phải có TLS/cert hợp lệ và user ít quyền.

Migration và model snapshot nằm trong `src/EStudy.Infrastructure/Persistence/Migrations`. Với database Development mới hoặc có lịch sử migration hợp lệ, dùng EF CLI `database update` để chỉ áp dụng các migration còn thiếu. Không chạy script idempotent toàn lịch sử trên database đã nâng cấp: migration `20261202232314_AddContentBlocksAndExercises` tham chiếu `content.Lessons.Instruction` rồi xóa cột; SQL Server có thể báo lỗi khi biên dịch lại batch cũ. Không sửa migration đã áp dụng hoặc migration history để né lỗi. Script triển khai production vẫn cần nghiệm thu riêng; đây chỉ là đường nâng cấp Development/test.
```sh
dotnet ef database update --project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build
dotnet run --project src/EStudy.Api --configuration Release --no-build --launch-profile http
```
EF đọc `ConnectionStrings__StudyDb` từ môi trường khi chạy CLI. Chạy `database update` riêng trước khi khởi động API. Các địa chỉ local là http://localhost:5080/health/live và http://localhost:5080/openapi/v1.json.

### 2. Frontend (terminal khác)
```sh
cd client
npm ci
npm run typecheck
npm run build
npm run dev
```
Mở http://localhost:5173. `npm ci` dùng các phiên bản từ `client/package-lock.json`. Chạy backend và frontend cùng lúc để Vite chuyển tiếp các yêu cầu đến API.

### 3. Demo workflow (hai account riêng)
1. Đăng ký hai email thử nghiệm tại `/register`, mật khẩu mạnh riêng; mở Mailpit tại http://localhost:8025, xác thực email từ liên kết (24h) trước khi đăng nhập. Tài khoản đăng ký chỉ có Learner Role.
2. Dừng API. Trong terminal backend có connection string, thiết lập email tài khoản đã đăng ký:
```sh
export LocalSeed__CreatorEmail='creator@example.test'
export LocalSeed__AdminEmail='admin@example.test'
dotnet run --project src/EStudy.Api --configuration Release --no-build --launch-profile http -- --seed-local
```
3. Chạy API lại. Đăng nhập Creator, tạo course, thêm lesson, gửi duyệt. Đăng nhập Admin, trả lại hoặc duyệt, sau đó xuất bản. Catalog public chỉ hiện Published. Reviewer là trách nhiệm Admin, không phải actor độc lập.
4. Role setup local dùng claims `permission` của Identity; không có mật khẩu seed, không cấp quyền tự động cho tài khoản đăng ký. Chưa có UI quản lý role/permission hoặc audit. Không chạy seed trên DB chung; lệnh chỉ thêm quyền, không thu hồi quyền cũ.

Để thử kho từ và SRS với nội dung tự biên soạn, dùng database Development riêng và lệnh `--seed-demo-vocabulary`. [Dữ liệu mẫu và hướng dẫn chạy](docs/delivery/demo-vocabulary.md)

Để tạo lộ trình demo từ các bài đã xuất bản, dùng `--seed-demo-curriculum` sau khi seed bộ từ và xác nhận các ID của lesson đã duyệt. [Dữ liệu mẫu và hướng dẫn chạy](docs/delivery/ucx01-curriculum.md#dữ-liệu-demo-development)

### 4. Kiểm thử HTTP M0

Kiểm thử cần Python 3.9 trở lên. Từ thư mục gốc, chạy `dotnet tool restore`, build Release và áp dụng toàn bộ migrations vào cơ sở dữ liệu SQL Server local mới có tên bắt đầu bằng `EStudyM0`, chẳng hạn `EStudyM0Workflow`. Trỏ `ConnectionStrings__StudyDb` đến cơ sở dữ liệu đó. Kiểm thử khởi động API Development trên loopback và tạo các tài khoản, role và course mẫu.

```sh
python3 tests/m0_workflow.py
```

Nếu dùng SQL Server từ Docker Compose, thêm hai tham số dưới đây để kiểm tra việc thu hồi quyền với cookie đang hoạt động. Dùng đúng tên cơ sở dữ liệu thử nghiệm trong connection string.

```sh
python3 tests/m0_workflow.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0Workflow
```

### 5. UC-01 email confirmation và acceptance test

Local SMTP mặc định `localhost:1025` (Mailpit), `Email__PublicOrigin=http://localhost:5173`, `Email__From=no-reply@estudy.test`. Có thể cấu hình `Email__Host`, `Email__Port`, `Email__EnableSsl`, `Email__Username`, `Email__Password`, `Email__From`, `Email__PublicOrigin`; secrets qua user-secrets hoặc environment, không commit. SMTP không TLS chỉ cho loopback Development. Xem [UC-01 notes](docs/delivery/uc01-registration.md).

```sh
python3 tests/uc01_registration.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0Workflow
```

Chỉ chạy test trên database local cô lập, đã migrate, tên bắt đầu `EStudyM0`; test cố ý tạo trigger lỗi tạm thời để kiểm chứng rollback. Không chạy production. Account M0 cũ cần xác thực qua `/resend-confirmation`; không tự cấp thêm quyền. Recovery, Admin MFA và public deployment vẫn chưa hoàn tất.

## Nội dung đã có / chưa có
Có catalog, đăng ký/login/logout, role claims, bản nháp Creator, lesson dạng text, gửi duyệt, trả lại có lý do, duyệt, publish và các kiểm tra self-review, revision. Có thêm policy SRS thuần, unit tests và migration SQL Server. Section/block editor, chỉnh sửa lesson đã tạo, version branching, enrollment, learning engine và các chức năng quản trị tài khoản thuộc những mốc sau.

## Repository
`src/EStudy.Domain` → business behavior; `Application` → use cases/ports; `Infrastructure` → SQL Server/Identity; `Api` → HTTP/composition; `client` → React; `tests` → unit, architecture và HTTP smoke; `docs` → product/business/architecture/test plan; `.agents` → skills.

Kết quả chạy thực tế và phạm vi đã xác minh được ghi trong [báo cáo M0](docs/delivery/verification.md).

### UC-01: cấu hình Cloud và nâng cấp M0

- Migration `20261202220052_LearnerRegistration` thay bản draft chưa merge `20261202212758_LearnerRegistration`. Giữ nguyên migration M0 `InitialCreate`. Chỉ nâng cấp từ M0 hoặc DB mới; nếu DB kiểm thử đã apply bản draft cũ, dùng DB kiểm thử mới. Không xóa/đổi migration history hay reset DB có dữ liệu thật; cần kế hoạch remediation riêng nếu đã sử dụng bản draft trên DB cần bảo toàn.
- Migration tìm role theo `NormalizedName=LEARNER`; giữ nguyên ID, membership, role claims nếu tồn tại, chỉ tạo role không claim khi chưa có. Nếu role cũ có claim, đăng ký mới fail closed (không cấp quyền, không tạo account); Admin phải review/remediate riêng, không tự xóa quyền. Down không xóa role.
- API validate cấu hình Email khi khởi động: origin tin cậy không path/query/fragment/userinfo, host/port/sender hợp lệ, TLS policy, cặp username/password. Không kiểm tra kết nối SMTP lúc startup; outage vẫn recover bằng resend.
- Data Protection sử dụng key ring trên filesystem với application name ổn định. Development mặc định `LocalApplicationData/EStudy/DataProtectionKeys`. Cloud phải cấu hình mount bền vững, thư mục riêng của process user (Linux 0700), ví dụ:
  ```sh
  export DataProtection__KeysPath=/var/lib/estudy/dp-keys
  # Operator: provision private persistent volume, owned by the API service user.
  # Do not put key material in Git, public artifact or shared untrusted directory.
  ```
  Dùng cùng directory/application name trong một deployment khi restart/redeploy; tách key store giữa các environment. Filesystem key ring không tự mã hóa XML keys khi chỉ dùng PersistKeysToFileSystem; yêu cầu private/encrypted storage, ACL, backup và cơ chế bảo vệ key at rest được duyệt trước public deployment. Không xóa key cũ khi rotate. Token phát hành với key ring ephemeral cũ không thể khôi phục; yêu cầu gửi lại email. API không tự chứng minh storage mount tồn tại qua redeploy; operator xác nhận.
- Test nâng cấp M0: `tests/uc01_upgrade.py --sql-container ... --database EStudyM0UpgradeSafe`; chạy với database chưa tồn tại và connection string tương ứng. Chạy fixture thứ hai với `--unsafe-learner` và tên DB khác. Chỉ môi trường test cô lập.

### UC-02: đăng nhập và quên mật khẩu

Đăng nhập/đăng ký từ catalog mở Auth Modal; direct /login, /register, /forgot-password và /resend-confirmation mở modal. Xác thực email bắt buộc. Remember Me mặc định tắt, ticket 8 giờ hoặc 30 ngày nếu bật. Mailpit chứa reset link 30 phút; mở /reset-password từ email, nhập mật khẩu mới và xác nhận; sau thành công đăng nhập lại. Cookie cũ của account bị thu hồi; không thay đổi role. Vẫn cần persistent Data Protection key ring như UC-01. Không migration mới.

```sh
python3 tests/uc02_authentication.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0UC02
```

Chạy trên Linux với database EStudyM0 cô lập đã migrate và connection string tương ứng; Mailpit loopback. Test dùng các địa chỉ source loopback khác nhau để kiểm chứng account throttle độc lập IP, cập nhật suspension chỉ trên account fixture. Không chạy trên DB production/shared. Xem [UC-02 notes](docs/delivery/uc02-authentication.md).

### UC-03 Learning Profile

Sau login hoàn thành sáu bước onboarding trước ghi danh; Settings sửa preferences, Placement Test chưa khả dụng. Áp dụng EF migration theo hướng dẫn hiện tại. Test trên DB cô lập đã migrate: `python3 tests/uc03_profile.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0UC03`. Browser mock: Vite preview loopback port 4173 + Playwright Chromium, `python3 tests/uc03_browser.py`. Xem [UC-03 notes](docs/delivery/uc03-learning-profile.md). Cloud home read-only: cấu hình `DataProtection__KeysPath` private writable theo UC-01.

### Teacher Partnership (TP-02, Development)

After applying migrations, sign in as an active Learner and select **Cài đặt → Đăng ký hợp tác Teacher**. Fill five fields and submit; Settings shows status and supports reapply when a rejected submission exists. The current slice does not open approve/reject until the required Admin security gates and provisioning are implemented.

For the read-only Admin queue, explicitly register/confirm a separate development account and set `LocalSeed__TeacherReviewAdminEmail` to that account before running the existing `--seed-local` command (also supply the existing distinct Creator/Admin emails). This grants only Admin access and Teacher application review to the specified local reviewer; the default role remains unchanged. Log in as that reviewer, choose **Admin · Hồ sơ Teacher**. Do not run the seed on shared or production databases. No activation/recovery or real Teacher account provisioning is enabled.
