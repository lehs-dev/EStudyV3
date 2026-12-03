# M6 — Leaderboard: chuẩn bị calendar và kế hoạch tích hợp

**Draft / chưa hoàn thành.** Base `6830f277900c284c5d2427775622402dc45ba171` (main, 03/12/2026), branch `chatgpt/m6-leaderboard-periods-6830f27`. FR-24 vẫn Planned; không đánh dấu UC-15/M6 hoàn thành. [FR-24](../requirements/functional.md), [BR-043/044](../business/rules.md), [P-11 và 5.3](../architecture/database/policies-rollout.md), [UC-15](../business/use-cases.md), [UC-03](uc03-learning-profile.md), [UC status](uc-status.md).

## Slice độc lập

Domain `LeaderboardPeriod.At(kind, instant)`: UTC instant truyền tường minh từ caller; một timezone IANA Asia/Ho_Chi_Minh, không nhận timezone profile, không lấy ambient now. Ngày midnight, tuần thứ Hai, tháng ngày 1. Khoảng UTC [start,end), all-time không giới hạn calendar. `Contains` chỉ kiểm tra thuộc kỳ, không chứng minh XP đã commit/eligibility; query tương lai phải dùng cùng bounds trong SQL. Không reset ledger, không DB mutation, không endpoint, permission seed, migration, fake XP hoặc UI giả. Không đụng snapshot/CI chung đang được phiên khác sửa. Không thêm dependency. Scope chỉ calendar hiện đại của ứng dụng; không yêu cầu xếp hạng historical trước runtime EStudy.

## Quyết định trước tích hợp

Đã duyệt: learner đủ điều kiện bắt buộc tham gia; ShowName mặc định UC-03, Anonymous chỉ đổi danh tính; exclusion do gian lận với audit. Chưa duyệt các chi tiết dưới đây, không bật runtime theo đề xuất:

| Hạng mục | Đề xuất để owner xác nhận |
|---|---|
| Eligible cohort | Chỉ Learner active, confirmed, đủ điều kiện học theo UC-03; không tự suy ra từ role cookie; chốt legacy, suspended, XP=0 và tài khoản chưa onboarding |
| Guest visibility | Authenticated-only read; cần xác nhận workspace/actor nào được xem |
| Tie/pagination | Competition rank 1,2,2,4; rank tính trên toàn cohort trước paging; sort XP desc rồi stable internal key, không xuất internal ID hoặc dùng alias để sort |
| Alias | Tên do learner chọn, fallback nhãn opaque khi thiếu/không an toàn; Anonymous không trả tên, avatar, profile link, email, legal name hoặc ID. Chốt alias ổn định theo kỳ, cơ chế chống trùng và chống alias trùng identifier; không dùng email/username làm fallback |
| Reversal | Đề xuất trừ vào kỳ của grant gốc kể cả reversal commit ở kỳ sau; all-time SUM(delta) bigint; chốt sửa lịch sử, zero/negative và thời điểm hiệu lực; không tạo ledger thứ hai |
| Exclusion | Chốt scope/time/restore và permission code theo current dynamic DB permissions, audit reason/actor/time cùng transaction, không ghi PII dư thừa; không tự seed quyền hay sửa XP gốc |

## Ranh giới triển khai sau ledger

- UC-15 là nguồn duy nhất, chỉ đọc committed rows; phối hợp một migration owner. Xác nhận ledger contract thực tế (timestamp, source, signed delta, grant/reversal link, transaction). Không suy luận từ bảng proposed. Query port Application, SQL Server adapter Infrastructure, authorization/DTO allowlist, API no-store và React chỉ dùng DTO công khai. Không đọc uncommitted hoặc NOLOCK. Cần tính consistent rank/totals/pagination trong một snapshot đọc phù hợp. Privacy từ profile hiện hành, không cache identity cũ; không lấy legal name/identifier làm tên.
- Exclusion write use case riêng, kiểm quyền tại DB, CSRF, validate target/reason, audit và exclusion cùng commit; xử lý concurrent requests/revoke và rollback. Không public reason/internal actor ID. Chưa chốt permission/scope nên không mở endpoint.
- Client cần trạng thái loading/empty/error/auth, kỳ xếp hạng rõ, pagination, keyboard/mobile; refresh sau thay đổi settings, bỏ response stale khi account/period đổi. Không lưu PII hoặc rank cache trong localStorage.

## Acceptance / evidence

| Ca kiểm tra | Nơi chạy | Hiện trạng |
|---|---|---|
| UTC+7 midnight ±1 tick, Monday, đầu tháng/năm, leap/nonleap, instant offset khác, half-open, all-time, invalid kind | xUnit `LeaderboardPeriodTests` trong solution hiện có | Đã thêm test source, chờ CI |
| Grant trước/đúng/sau boundary, independent profile timezone, transaction chưa commit/rollback | SQL Server + HTTP | Chờ ledger/API |
| Ties qua page boundary, stable ordering, full cohort rank, invalid page, empty | SQL Server + HTTP | Chờ policy/ledger |
| Reversal cùng/khác kỳ, replay, exclusion/restore, thiếu quyền, audit rollback | SQL Server + HTTP | Chờ policy/ledger |
| Guest, Learner/Teacher/Admin/legacy/suspended, zero XP | SQL Server + HTTP | Chờ policy |
| ShowName → Anonymous → ShowName ngay query sau; cùng XP/rank/page; alias thiếu/trùng PII; không có ID/email/legal name | SQL Server + HTTP | Chờ projection |
| Chromium thực tế với API/SQL, tab ngày/tuần/tháng/all-time, pagination, settings privacy đổi, stale response, 320/768/1280px | Browser | Chờ client/API |

`dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~LeaderboardPeriodTests`; CI hiện có `.github/workflows/ci.yml` chạy toàn solution xUnit trên push/PR, EF model drift và frontend build. Local sandbox không có .NET SDK/Docker, DNS GitHub thất bại; ghi nhận kết quả Actions theo head, chưa claim pass. Chromium có sẵn nhưng không có leaderboard API/client để test. Baseline verification báo lỗi UC19 reorder và UC03 fixture Instruction sau UC20; không sửa ngoài scope, phối hợp PR tương ứng. Không thay SQL Server bằng fake provider.

Release gate: ledger tích hợp, owner xác nhận policy còn mở, src/tests/docs/client thật, SQL/HTTP + browser + full CI xanh đúng head cuối, cập nhật FR/verification/UC status với bằng chứng. Giữ Draft, không tự merge.
