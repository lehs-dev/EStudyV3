# Xác minh bàn giao M0 — 03/12/2026

Phạm vi là starter Development của EStudy V3. Các kiểm tra chạy trên Linux x86-64, .NET SDK `10.0.114`, ASP.NET Core runtime `10.0.14`, VSTest và xUnit. SQL dùng SQL Server 2022 Developer `16.0.4305.5` trong Docker, bind vào loopback và dùng các cơ sở dữ liệu riêng cho migration, HTTP và trình duyệt. Frontend được kiểm tra trên Node `22.23.5` và npm `10.9.9`.

## SDK, kiến trúc và phụ thuộc

| Kiểm tra | Kết quả thực tế |
|---|---|
| `dotnet --info` và thiết lập MSBuild | **Đạt.** SDK thỏa `global.json`. Các dự án kế thừa `net10.0`, C# `14.0` và nullable từ `Directory.Build.props`. |
| `dotnet restore EStudy.slnx --force-evaluate --disable-build-servers -m:1` và `dotnet build EStudy.slnx -c Release --no-restore --disable-build-servers -m:1` | **Đạt.** Build cuối có 0 cảnh báo, 0 lỗi. |
| `dotnet test EStudy.slnx -c Release --no-build` | **Đạt.** 14/14 kiểm thử, gồm 9 Domain, 4 Application và 1 Architecture. Tham chiếu dự án trỏ vào trong, Domain và Application chỉ dùng các phụ thuộc được cho phép. |
| `dotnet tool restore`, `dotnet ef --version` | **Đạt.** EF CLI `10.0.14` khớp EF Core, Identity và OpenAPI đã ghim. |
| `dotnet package list --project EStudy.slnx --vulnerable --include-transitive --no-restore` | **Đạt.** NuGet.org báo 0 gói có advisory trong cây phụ thuộc đã khôi phục. |
| `npm ci`, `npm run typecheck`, `npm run build` trong `client/` | **Đạt.** Lockfile v3 do npm sinh. Vite build thành công và npm báo 0 lỗ hổng trong 69 gói được audit. |

Ghim driver SQL có sẵn trong cây EF Core từ SqlClient `6.1.7` lên `6.1.8` trong Infrastructure. Kiểm tra lại bằng `dotnet nuget why` xác nhận `System.Security.Cryptography.Pkcs` lên `9.0.21`, xử lý hai cảnh báo NU1902/NU1903 ban đầu. Vite được cập nhật trong nhánh 7 từ `7.1.2` lên `7.3.8` theo kết quả npm audit. [SqlClient 6.1.8](https://github.com/dotnet/SqlClient/releases/tag/v6.1.8), [CVE-2026-70162](https://github.com/advisories/GHSA-2fmv-rv2c-59x7), [CVE-2026-84008](https://github.com/advisories/GHSA-846f-f764-76mx), [Vite 7.3.8](https://github.com/vitejs/vite/releases/tag/v7.3.8).

CI dùng `npm ci` và kiểm tra `has-pending-model-changes` trên bản build Release. Các lệnh tương ứng đã chạy cục bộ. GitHub Actions chưa được chạy trong lần xác minh này.

## Migration và dữ liệu SQL Server

EF CLI sinh `20261202185543_InitialCreate`, designer và snapshot. Migration tạo schema `content`, bảng Identity và khóa ngoại từ lesson tới course version. Các chỉ mục duy nhất bảo vệ `(CourseId, Number)`, `(CourseVersionId, Position)`, tên người dùng chuẩn hóa và email chuẩn hóa khác `NULL`. Model snapshot gắn token đồng thời vào `Revision`. `Up` tạo schema, bảng và chỉ mục. `Down` xóa bảng theo thứ tự phụ thuộc.

Lần áp dụng thử phát hiện khóa tổng hợp mặc định ở `AspNetUserLogins` và `AspNetUserTokens` có thể vượt giới hạn 900 byte của khóa clustered. Mapping giới hạn các cột chuỗi của hai khóa ở 128 ký tự theo cấu hình Identity mặc định tương ứng, đồng thời thêm chỉ mục email chuẩn hóa cho BR-001. EF CLI tạo lại migration đầu tiên trước khi áp dụng vào cơ sở dữ liệu kiểm thử mới. [Cấu hình Identity 10.0.14](https://github.com/dotnet/aspnetcore/blob/v10.0.14/src/Identity/UI/src/IdentityServiceCollectionUIExtensions.cs#L44-L47), [Giới hạn SQL Server](https://learn.microsoft.com/en-us/sql/sql-server/maximum-capacity-specifications-for-sql-server?view=sql-server-ver16).

Các lệnh bên dưới dùng tham số chung `--project src/EStudy.Infrastructure --startup-project src/EStudy.Api --context StudyDbContext --configuration Release --no-build`.

| Kiểm tra | Kết quả thực tế |
|---|---|
| `dotnet ef migrations script --idempotent` | Đã xem SQL và chạy hai lần trên cùng một cơ sở dữ liệu thử nghiệm mới bằng `sqlcmd -I -b`. Cả hai lần thành công, lịch sử chỉ có một bản ghi migration. Tổng cộng 10 bảng, gồm bảng lịch sử. SQL Server không cảnh báo về kích thước khóa. |
| `dotnet ef database update` và `dotnet ef migrations has-pending-model-changes` | Lần cập nhật đầu áp dụng `InitialCreate`; lần thứ hai báo cơ sở dữ liệu đã cập nhật. Snapshot khớp model runtime. |
| EF đọc lại aggregate ở scope mới | Khôi phục `Revision`, trạng thái, level và các lesson với `Position` đã lưu từ private collection. |
| Hai writer EF cùng đọc một revision | Đã kiểm tra cả thêm lesson và xét duyệt. Lần lưu thứ nhất thành công, lần lưu stale trả `409 content.concurrent_update`. Dữ liệu của writer thắng được giữ nguyên. |
| Ràng buộc duy nhất và rollback | SQL Server từ chối course/version trùng, vị trí lesson trùng và email chuẩn hóa trùng dù username khác nhau. Hai tài khoản trong lần ghi email trùng đều được rollback. |
| Khởi động lại API và SQL Server | Sau khi khởi động lại API, danh mục công khai, phiên bản Published và danh sách lesson vẫn đọc được. Phép thử riêng sau khi khởi động lại container SQL cho kết quả như trước khi dừng, gồm lịch sử migration, một course version và một lesson. |

## Luồng Creator → Admin → Published Catalog

`python3 tests/m0_workflow.py --sql-container <container SQL thử nghiệm> --database <DB EStudyM0 mới>` chạy với API Release, cookie Identity thật và SQL Server đã áp dụng migration. Xem [cách chạy lại](../../README.md#4-kiểm-thử-http-m0).

| Mã truy vết | Kết quả kiểm tra HTTP |
|---|---|
| UC-01/02, BR-001, AUTH-004/009 | Đăng ký, đăng nhập và đăng xuất hoạt động. Đăng ký lại email chỉ khác hoa/thường trả 400. Người chưa đăng nhập nhận 401, Learner chưa có grant nhận 403. Thu hồi `content.approve` trong DB có hiệu lực ở yêu cầu kế tiếp dù Admin dùng cùng cookie. |
| AUTH-012, NFR-04 | CSRF thiếu, sai, thuộc phiên khác hoặc thuộc trạng thái trước đăng nhập đều trả 400. Endpoint cấp token có `Cache-Control: no-store`. Cookie đăng nhập có `HttpOnly` và `SameSite=Lax`. JSON sai cú pháp trả 400 với Problem Details chung sau khi sửa ánh xạ `BadHttpRequestException`. |
| BR-013, AUTH-010 | API lấy chủ sở hữu từ phiên đã xác thực. Creator khác không thấy course trong Studio và nhận 404 khi cố sửa hoặc gửi duyệt. |
| BR-008/018/045–047, AUTH-011 | Bản nháp rỗng và revision cũ bị từ chối. `InReview` khóa chỉnh sửa. Tác giả có thêm quyền Admin vẫn bị chặn tự approve và return. Admin khác có thể return kèm lý do, Creator thêm bài và gửi lại. |
| UC-04/18/19/23/26/27, BR-012/014 | Catalog ẩn Draft, InReview, ChangesRequested và Approved. Sau approve rồi publish, khách thấy course mới. Course Published từ chối thêm lesson. |

Smoke trình duyệt chạy với Chrome for Testing `156.0.8078.4` qua Playwright, Vite dev server và API Release trên một cơ sở dữ liệu mới. Hai tài khoản riêng đi qua đầy đủ các bước đăng ký, đăng nhập, tạo course, thêm lesson, gửi, trả lại, gửi lại, duyệt và xuất bản. Đã kiểm tra tên truy cập của các điều khiển được dùng, navigation theo quyền, proxy `/health` và CSRF header trên từng POST của UI. Sau khi khởi động lại API, cửa sổ ẩn danh mới vẫn thấy course Published. Script Playwright dùng tạm cho lần chạy này.

## Phạm vi còn lại

- UC-27 diễn đạt điều kiện self-review chung cho nhóm thao tác. BR-018, AUTH-011 và hợp đồng endpoint giới hạn phép thử ở approve và return. Quyền publish sau phê duyệt độc lập vẫn theo hợp đồng starter. Việc có cấm tác giả giữ quyền publish trong trường hợp này cần được xác nhận trước khi mở rộng governance.
- `dotnet format` đạt khi kiểm tra `Program.cs` và `StudyDbContext.cs`. Kiểm tra toàn giải pháp báo 44 chẩn đoán, gồm định dạng khoảng trắng và dòng cuối trong mã nền, cùng UTF-8 BOM do EF CLI sinh trong file migration. Workspace thiếu metadata để xác minh diff qua Git.
- Đã đọc `Down` của migration và kiểm tra thứ tự xóa bảng. Phép chạy trên SQL Server dùng `Up` và chạy lại theo lịch sử migration.
- Kiểm tra M0 áp dụng cho Development. Xác minh email, khôi phục tài khoản, MFA, role editor, last-admin, audit, triển khai công khai và kiểm thử tải/khả năng tiếp cận đầy đủ nằm trong các mốc sau.

## UC-02 — 03/12/2026, PR #10

- [CI bản tích hợp UC-18/UC-05](https://github.com/lehs-dev/EStudyV3/actions/runs/46987001817): Release build, **65/65 .NET tests** (18 Domain, 45 Application, 1 Architecture, 1 Infrastructure), EF consistency, TypeScript/Vite build đều đạt. Infrastructure test xác nhận cấu hình provider 30m, wrong purpose/security stamp và expired validation với test-only negative lifetime; không đợi mốc 30 phút thực.
- [SQL/Mailpit trước tích hợp UC-05](https://github.com/lehs-dev/EStudyV3/actions/runs/46986060960): migrations, UC-02, UC-01, M0/UC-04 regression đạt; kiểm tra concurrent reset exactly one winner, token replay/binding/purpose, API restart, email changed notice, old password/cookies denied, role preserved, unrelated session, CSRF, IP/account limit, suspended/locked deny. Cookie thường nonpersistent, Remember Me expiration gần 30d.
- [Runner bản tích hợp UC-05](https://github.com/lehs-dev/EStudyV3/actions/runs/46987001793): targeted formatter `--verify-no-changes` đạt (file C# thuộc PR, không generated); Playwright/Chromium với API mock đạt 320/768/1280px, modal focus/Escape/restore, chuyển tab, password matching/visibility, Remember Me, forgot/reset/confirm deep links và giữ search. Bản tích hợp UC-05: UC-02/UC-01 SQL đạt, M0 dừng ở fixture sáu login chạm 429; đã thay bằng sáu cookie jar độc lập của cùng synthetic authenticated account với CSRF riêng. Không nới rate limit hoặc bỏ race.
- Bản code kiểm chứng: `34eb59d`; các commit sau chỉ cập nhật bằng chứng tài liệu. No migration new; migration UC-18/UC-05 từ main giữ nguyên. Temporary runner workflows không thuộc feature PR. Không kết nối Cloud của reviewer/production.
- Chưa đo elapsed boundary đúng 30m/8h/30d; browser mock API không thay full browser-to-live-DB E2E. SMTP notification best effort, no outbox; per-account/IP throttle single-process, mất counter khi restart; timing side-channel, pre-account-takeover UC-01, persistent key store operational assurance/at-rest protection, admin MFA/recovery, Teacher provisioning, audit và session registry còn public gates. Public guard giữ nguyên.

- [SQL regression sau sửa fixture](https://github.com/lehs-dev/EStudyV3/actions/runs/46987482019): Lần chạy cuối sau sửa fixture đã đạt toàn bộ SQL/Mailpit UC-02, UC-01 và M0/UC-04/UC-05, gồm sáu enroll concurrent. [CI sau sửa fixture](https://github.com/lehs-dev/EStudyV3/actions/runs/46987483152) đạt.

### Review PR #10 — P2 session races

- [CI review fix](https://github.com/lehs-dev/EStudyV3/actions/runs/46989314977) at `34ab945`: Release restore/build, 65/65 .NET tests (18 Domain + 45 Application + 1 Architecture + 1 Infrastructure), EF model check and frontend build passed.
- [Chromium review regression](https://github.com/lehs-dev/EStudyV3/actions/runs/46989321388): npm ci/typecheck/build and all six browser checks passed (baseline modal and new session races at 320, 768, 1280px). UC02-T10/T11: held A login across Escape/reopen/tab switch; prevented B POST even with forced submit; success reconciles actor A; failure unlocks retry B; logout 503 preserves session, logout 401 clears session/permissions/private data; late A enrollment GET cannot reappear under B.
- Review follow-up changes only client, tests and docs; no backend or migration change. Prior SQL/Mailpit evidence remains recorded above; not rerun in this frontend-only follow-up. Reviewer reported 16 full-solution formatter diagnostics; no unrelated C# formatting in this fix. Actual elapsed TTL boundaries and live-API browser E2E remain unverified. No merge performed.

### UC-03 — bằng chứng sau tích hợp UC-19

- [EF generation](https://github.com/lehs-dev/EStudyV3/actions/runs/46993397505): baseline `e2d1428`, sinh migration `20261202231911_LearningProfile` thay draft cũ `20261202230910_LearningProfile`. Chỉ CreateTable identity.LearningProfiles; không chỉnh migration đã merge. Copy nguyên migration/designer/snapshot. Release build, 94/94 .NET tests (34 Domain + 58 Application + 1 Architecture + 1 Infrastructure), EF consistency; format không phát sinh diff.
- [CI](https://github.com/lehs-dev/EStudyV3/actions/runs/46993731842): backend/frontend thành công. [Runner SQL/Chromium](https://github.com/lehs-dev/EStudyV3/actions/runs/46993731492): targeted formatter verify thành công; Chromium với mock API UC03 và UC02 (cả session race) pass ở 320/768/1280px. SQL nâng cấp fixture UC19 có account, grants, course, section/lesson, enrollment thành công, không tự tạo profile. Fresh SQL migration và UC03 HTTP pass. Full M0 regression dừng ở UC19: POST /studio/courses/{id}/sections/reorder (đảo lại thứ tự) trả 500 thay vì 200; UC01/UC02 HTTP chưa chạy lại trong run này do fail-fast. Logic CommitReorderAsync giống main e2d1428, nghi vấn offset SQL/EF tracking; chưa tái hiện độc lập trên main để kết luận nguyên nhân. Giữ PR Draft, không tuyên bố full regression pass; cần phối hợp Muse 2 xử lý hoặc xác minh blocker trước merge.
- [Runner trước tích hợp](https://github.com/lehs-dev/EStudyV3/actions/runs/46992529314): SQL UC03/UC01/UC02/M0/UC05 pass. Browser UC03 pass; UC02 race fixture thiếu mock profile, đã sửa và kiểm chứng lại ở run trên. Một lần merge UC19 cần sửa boundary của code trước khi regenerate; bản sau đã build/test thành công.
- Chưa kiểm chứng Cloud/live browser-to-API E2E. Placement Test chỉ là extension có thông báo chưa khả dụng, không đánh giá giả. Privacy setting chưa có public leaderboard projection. Onboarding gate đã áp dụng enrollment; use cases học tập tương lai phải dùng guard. Không deploy/merge tự động.

### UC-03 — PR #16 review round (commit `e1e24e1`, code + tests)

- [CI verify](https://github.com/lehs-dev/EStudyV3/actions/runs/46996103918): Release build, 95/95 .NET (34 Domain + 59 Application + 1 Architecture + 1 Infrastructure), EF no pending model changes, TypeScript và Vite pass.
- [Review regression](https://github.com/lehs-dev/EStudyV3/actions/runs/46996104076): targeted formatter pass; Chromium UC03 tại 320/768/1280 px pass: Catalog/Preview khi chưa profile; click ghi danh → wizard không POST; explicit enrollment sau save; Kolkata alias → Asia/Kolkata; Pacific/Chatham không trong catalogue → bắt buộc chọn; options 503 retry, 401 clear session; stale-account regression. UC02 auth modal/session race ở 3 widths pass. SQL upgrade fixture UC19 populated pass. HTTP fresh SQL Server/Mailpit: UC03, UC02, UC01 đều pass sau review. M0 smoke vẫn fail tại lần thứ hai POST sections/reorder (500 thay vì 200); lỗi baseline đã được reviewer tái hiện độc lập. Giữ test không đổi, không tuyên bố full regression pass.
- Reviewer đã tái hiện lỗi UC19 sections/reorder lần thứ hai trả 500 trên main `e2d1428` (PR #15), không sửa ngoài scope. Không sửa schema hoặc migration, không merge. Browser dùng mocked API; Cloud end-to-end review chưa chạy lại ở commit sửa.

### PR #16 — Đồng bộ UC06 sau conflict (03/12/2026)

- Main `422250c` (PR #15), merge commit `d370d47`; EF migration `20261202235644_LearningProfile` thay draft `20261202231911_LearningProfile`. Không sửa migration đã merge, chỉ tạo LearningProfiles; snapshot giữ Sessions và SessionStartRequests. [EF generation](https://github.com/lehs-dev/EStudyV3/actions/runs/46999023708): Release build, 127/127 .NET (44 Domain, 81 Application, 1 Architecture, 1 Infrastructure), EF consistency, targeted format không diff. Guard UC03 tại session start/read, giữ UC06 và ba review fixes. [CI](https://github.com/lehs-dev/EStudyV3/actions/runs/46999241930): backend/frontend pass.
- [Merged verification](https://github.com/lehs-dev/EStudyV3/actions/runs/46999277319): Chromium UC03/UC02 ở 320/768/1280px và targeted formatter pass. SQL upgrade fixture dừng vì reserved SQL identifier Cursor chưa escape; sửa fixture tại `52284f4` (không đổi schema, runtime hoặc bỏ test). [SQL rerun](https://github.com/lehs-dev/EStudyV3/actions/runs/46999586376): đang chạy lúc ghi nhận, chưa claim pass. Upgrade fixture kiểm tra session + request key; standalone UC06 HTTP fixture kiểm tra start/read/replay, incomplete/foreign deny, không phụ thuộc UC19 reorder.
- PR branch mergeable, behind=0 tại thời điểm kiểm tra; không merge. UC19 reorder baseline 500 chưa được sửa ngoài scope. Cloud live E2E chưa chạy. DB review đã apply migration UC03 draft cũ cần DB cô lập mới hoặc kế hoạch upgrade riêng; không apply chồng draft mới.

## Kiểm tra main `0b7313b` — 03/12/2026

Pull fast-forward đến PR #18 (UC-20). Xem [trạng thái UC-01–30](uc-status.md) và [prompt theo thứ tự PR](chatgpt-pr-prompts.md).

| Kiểm tra | Kết quả |
|---|---|
| GitHub Actions `verify` trên đúng SHA | **Đạt.** Restore, Release build 0 cảnh báo/lỗi, 147/147 xUnit, EF model drift và TypeScript/Vite build. Workflow có hai job backend/frontend. [Run #332](https://github.com/lehs-dev/EStudyV3/actions/runs/47002205362) |
| Cục bộ | **Đạt.** Restore/Release build, 147/147 xUnit, EF `has-pending-model-changes`, `npm ci` và `npm run build`. Restore/build cục bộ có cảnh báo `NU1900` do không truy cập được NuGet vulnerability feed trong sandbox. |
| `dotnet format EStudy.slnx --verify-no-changes --no-restore` | Báo 18 diagnostics có sẵn trên `main` về whitespace, dòng cuối và encoding. |
| SQL Server + Mailpit, UC-01 và UC-02 | **Đạt.** Chạy `tests/uc01_registration.py` và `tests/uc02_authentication.py` trên hai database fresh riêng đã migrate. |
| SQL Server + Mailpit, `tests/m0_workflow.py` | **Lỗi.** Qua login, quyền động, CSRF, ownership, revision/state guards. Lần thứ hai `POST …/sections/reorder` trả 500 (dòng 325), khiến smoke dừng trước UC-20 và các bước sau. |
| SQL Server, `tests/uc03_profile.py` và `tests/uc03_upgrade.py` | **Lỗi fixture.** Cả hai gặp `Invalid column name 'Instruction'` sau khi áp dụng migration UC-20. Profile test vẫn insert vào cột cũ; upgrade test vẫn query cột cũ ở bước kiểm tra sau migration. |
| SQL Server + Mailpit, kiểm chứng UC-03/UC-06 | **Đạt với bản sao fixture tạm.** Profile seed instruction block ở schema hiện hành. Upgrade giữ seed legacy và kiểm tra chính xác block sau backfill. Giữ kiểm tra onboarding, race, UC-06 start/read/replay, quyền, account, enrollment, session và request key. Hai script gốc vẫn đỏ như ghi ở trên. |
| UC-20 malformed answer | Probe .NET gọi validator hiện tại xác nhận MCQ/fill-blank ném `InvalidOperationException` với JSON `null`, mảng, số hoặc boolean. API hiện ánh xạ exception ngoài các nhóm đã xử lý thành 500. Cần ca HTTP regression độc lập trong PR đầu tiên. |

[Run SQL được ghi là đang chạy ở mục PR #16](https://github.com/lehs-dev/EStudyV3/actions/runs/46999586376/job/143888223539) đã kết thúc. Trước khi tích hợp UC-20, upgrade populated UC06, UC03 HTTP/UC06 standalone, UC02 và UC01 đều đạt; full M0 smoke dừng ở chính lần reorder thứ hai. Các ca SQL cục bộ trên `0b7313b` dùng container tạm, loopback và database riêng cho từng script. Chromium chưa chạy lại trong lần đối chiếu này.

### UC-19/20 — regression follow-up

Xem [phân tích, test scope và recovery](uc19-20-regression.md).

Tái hiện độc lập trên code main `6830f277` với test chỉ bổ sung log GET mới: [SQL Studio baseline](https://github.com/lehs-dev/EStudyV3/actions/runs/47058698793/job/144088451363). Trước move: section 1/2, lesson 1/2. Sau move: section 100001/100002, Greetings 100001, Farewells 1. Sau swap section lần đầu: section 1/2, Farewells 100001, Greetings 200001. Swap-back trả HTTP 500. Đây là database SQL Server test cô lập, không phải production. Run baseline cũng đỏ ở hai fixture UC03.

Code head `5852e827cfbad63254c90cb3a28bce06d96842d2`: [PR verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47058237580) và [push verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47058228804) đều xanh 8/8 job (16/16 check). Release build, xUnit 159/159 (70 domain, 87 application, 1 architecture, 1 infrastructure), EF không drift, frontend build; SQL Server + Mailpit: fresh migration/idempotency, populated upgrade, UC01, UC02, UC03 và Studio đều pass. [Studio log](https://github.com/lehs-dev/EStudyV3/actions/runs/47058237580/job/144086938264) xác nhận swap/back/no-op, lesson reorder/move, race, rollback, position liên tục; ba exercise types và malformed answer không đổi revision/blocks; các ca quyền, CSRF, enrollment/session/restart còn xanh. Không có browser E2E mới. Head chứa bản cập nhật tài liệu này phải được kiểm tra lại trước Ready for review.

### Wave 0 — UC-19/20 và UC-04

Ứng viên tích hợp giữ logic reorder/validation ở [#26](https://github.com/lehs-dev/EStudyV3/pull/26) (`1434589543aec783e6fe0f3ca4122235a477358f`) và bộ lọc catalog ở [#43](https://github.com/lehs-dev/EStudyV3/pull/43) (`db88b6d219fc466cecd20441bced77f1781259d2`). Cả hai giữ nguyên thứ tự migration của `main` `6830f277900c284c5d2427775622402dc45ba171`.

- `verify` chạy backend Release/xUnit/EF drift, frontend TypeScript/Vite và Chromium với API mock cho UC-04 ở 375/1280 px. Runner dùng Ubuntu 24.04.
- Bảy job SQL Server + Mailpit dùng cơ sở dữ liệu riêng cho fresh, populated upgrade, UC-01, UC-02, UC-03, UC-04 và Studio. UC-04 giữ fixture HTTP với SQL Server của #43. Mỗi job sinh mật khẩu SA của lần chạy, che mật khẩu trong log và dọn tài nguyên Docker của job.
- Workflow trên head nguồn đã thành công cho [#26](https://github.com/lehs-dev/EStudyV3/actions/runs/47059227572) và [#43](https://github.com/lehs-dev/EStudyV3/actions/runs/47058022289). Gate của ứng viên kiểm tra lại toàn bộ job ở cùng SHA, gồm fresh và populated upgrade. Chromium với mock API và HTTP trên SQL Server là hai kiểm tra riêng. Browser chạy xuyên suốt đến SQL Server vẫn là gate E2E riêng.

### UC-06 — activity snapshot (PR #45)

- Base `6830f277900c284c5d2427775622402dc45ba171`. [EF CLI runner](https://github.com/lehs-dev/EStudyV3/actions/runs/47058001568) generated `20261203072735_AddSessionActivitySnapshots`, designer and model snapshot, with model drift check and idempotent SQL generation. Additive migration; legacy rows retain null SnapshotVersion and saved text, no retroactive rubric backfill.
- Observed checks at implementation commit `5de73cf40bd77e22da06f0e8f1cb0b4c7df5fc52`: [verify](https://github.com/lehs-dev/EStudyV3/actions/runs/47058840436) passed backend/frontend, [SQL Server snapshot](https://github.com/lehs-dev/EStudyV3/actions/runs/47058840449) passed fresh and populated upgrade. SQL tests cover legacy read/replay/restart, mixed ordered blocks and persisted pins, new version isolation, concurrent starts, key replay/conflict, explicit restart/history, owner/onboarding denial and safe responses. A later targeted regression checks the key-lookup/open-lookup interleaving; final head checks are linked in PR #45.
- Scope: separate UC-06 SQL workflow; no claim of full M0 smoke success (known baseline UC-19 reorder and UC-03 fixture issues tracked by #26). No browser-to-live-API E2E, no UC-07 submission or UC-09 lifecycle implementation, no threshold override authoring. See [contract](uc06-activity-snapshot.md).
