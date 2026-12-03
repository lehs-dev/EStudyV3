# UC-15 / UC-14 daily progress — lát cắt contract độc lập (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`; lúc kiểm tra không có PR mở. Scope: Domain + xUnit contract tests; chưa phải runtime UC-15. Không đổi migration, API, Settings hay UI của các phiên song song.

## Traceability và acceptance

- UC-14/15, BR-037–042, US-15/16, FR-10, P-04/P-06: backend tạo candidate từ fact hợp lệ; duy nhất theo learner + source key. Amount đã duyệt: complete 20, perfect 10, due successful 2, goal 15. Section 50 giữ deferred đến khi logical section được duyệt. Không grant check-in, early, Again.
- UC-08/UC-24: completion fact bền vững gồm learner, session/result ID, logical lesson ID và server timestamp. Retake/clone cùng logical identity sinh cùng key. Không fallback physical lesson ID. Perfect chỉ khi engine cung cấp eligibility đã duyệt; không dùng rounded display score; P-04 còn mở về eligibility.
- UC-11: ReviewLog ID, old DueAt, server ReviewedAt, Rating, learner. Due inclusive; Hard/Good/Easy thành công. Dùng cùng log ID khi retry; khác payload cùng request key là conflict ở producer.
- UC-09: nhận interval từ server-observed interaction thuộc active session của learner, cap 120s, không tin client duration. Half-open UTC, clip vào pinned day, union trên mọi device/session rồi floor giây một lần. Domain không tự đọc clock; tests truyền timestamp cố định. Auto-pause và resume vẫn thuộc UC-09.
- Goal/timezone dùng LearningProfile Settings; pin Date, TimeZoneId, GoalMinutes và UTC start/end. Day window được lưu và tái sử dụng thay vì pin lại mỗi request. Midnight/DST 23h/25h bình thường; boundary midnight bị skip/repeat fail closed trong contract, cần chính sách rollout cho các zone đó. Không ghi đè ngày cũ. Window resolver phải chọn ngày đang pin trước khi lấy profile mới, chống overlap/duplicate date khi travel; chưa triển khai resolver.
- P-06 streak qualification **proposed**, chưa có phê duyệt; không tự gán qualified từ lesson/review/time. Projection chỉ đếm ngày qualified đã cung cấp liên tiếp, distinct, dừng tại gap. Cách hiển thị current streak khi hôm nay chưa qualified còn cần chốt. Check-in độc lập, không tạo study day/XP. Daily plan chưa duyệt.

## Contract tích hợp (chưa wiring)

Application lấy learner từ authenticated account, kiểm tra role/ownership và source facts server-side; không có endpoint chấp nhận XP amount, eligiblePerfect, logical ID hoặc active duration từ client. Cùng transaction owner với completion/progress, SRS schedule/log, hoặc interval ingestion. SQL Server unique (UserId, SourceKey), PK (UserId, StudyDate), unique check-in (UserId, StudyDate); serialize theo learner trước khi đọc/merge interval và chọn day window. Insert candidate chỉ khi chưa có; race xử lý unique conflict/rollback rồi đọc kết quả đã commit; không nuốt lỗi unrelated constraint. Không double-save giữa repo. Reversal nếu được triển khai phải exact negative, unique per original và audited. Không backfill XP tự động.

Domain candidate equality không phải bằng chứng database uniqueness/race. Chưa có ledger storage, transaction, check-in storage, API/UI hoặc event integration. Không thêm UI giả hoặc đánh dấu UC complete.

## Verification

`dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~EngagementContractTests`

`dotnet restore EStudy.slnx`, `dotnet build EStudy.slnx -c Release --no-restore`, `dotnet test EStudy.slnx -c Release --no-build` và EF consistency + frontend build theo ci.yml.

Local: môi trường tác vụ không có dotnet/gh và không resolve GitHub qua git CLI; connector đọc/ghi được. Chưa chạy local build/test/format. CI push/pull_request sẽ cung cấp kết quả của head này; không coi tests đã pass trước khi quan sát.

Còn cần SQL Server tests: XP concurrent insert/replay, retake/clone thực tế, early/Again thật, duplicate check-in, daily reward race, timezone transition including travel/DST, multi-device interval race, streak gap sau policy duyệt, ledger failure rollback cùng source; HTTP auth/CSRF/cross-owner và browser bằng dữ liệu thật. Không sleep để test deadline; clock điều khiển được. Client chưa đổi vì chưa có API thật.
