# UC-11 — Contract SRS và scheduling (Draft)

Base SHA: `6830f277900c284c5d2427775622402dc45ba171`. BR-030–035, P-05, FR-08, US-11.
UC-10 chưa có trên main, không có PR mở/branch kho từ khi kiểm tra ban đầu. Đây là phần triển khai độc lập, chưa expose HTTP, chưa có adapter SQL/migration, chưa có UI hoạt động. Không tạo bảng kho từ thứ hai.

## Giao kèo đề xuất để UC-10 xác nhận

- Một aggregate LearnerVocabulary theo (UserId, EntryId); EntryId là sense identity chuẩn. Id của endpoint là LearnerVocabulary.Id, không phải EntryId. UC-10 khởi tạo bằng ReviewSchedule.NewlyAdded(server UTC): stage 0, due now; add lại không reset lịch. Dùng cùng Revision (GUID), Stage, DueAt, IsSuspended, LastReviewedAt và policy. Không tự tạo dữ liệu dictionary, không duplicate kho.
- P-05/v1 là mã policy bất biến đề xuất; khi có ops.PolicyVersions thì map tới PolicyId tương ứng, lưu FK trên schedule/log. Không tự tạo một hệ thống policy song song. Policy hiện hành áp dụng ở lần review hợp lệ kế tiếp. ReviewSchedule dùng UTC, due inclusive, transition giữ old/new; Hard/Good/Easy khi WasDue mới đủ điều kiện due XP; chưa cấp XP (UC-15).
- Query port chỉ trả kho actor, unsuspended, DueAt <= cutoff UTC duy nhất; thứ tự DueAt ASC, Id ASC. Count/page cùng cutoff; không hứa snapshot giữa các HTTP request. Page 1–1000, pageSize 1–100 (đề xuất mặc định 1/20). Empty hợp lệ trả items=[] và total=0. Không dùng giờ client.
- POST chấp nhận tên rating chính xác, requestKey 1–64 ký tự ASCII [A-Za-z0-9_-], expectedRevision GUID. Key scope theo LearnerVocabularyId, case-sensitive/ordinal; hash SHA-256 của id|rating|expectedRevision canonical. Reuse key khác payload 409. Replay trả chính log/result cũ kể cả schedule đã đổi. Revision precondition (đề xuất) chặn hai writer cùng snapshot, không tự retry một rating khác key. Foreign/missing 404, non-Learner/onboarding 403, suspended 409, rating/key/page/revision sai 400. Không nhận userId từ request.
- Adapter SQL phải cập nhật aggregate có concurrency token Revision và thêm ReviewLog append-only cùng transaction; unique (LearnerVocabularyId, RequestKey), kiểm tra owner/suspension/revision lúc commit, rollback cả hai nếu lỗi. Chỉ translate xung đột đã biết; clear tracking rồi đọc lại log cho replay. Không dùng SQLite/InMemory thay SQL Server.
- Cần chốt với UC-10: tên/mapping aggregate, policy FK/version, collation key, API vocabulary DTO; sau đó generate migration bằng dotnet ef theo README và kiểm tra snapshot. Không sửa migration đã áp dụng. Không hand-write generated output.

## HTTP contract dự kiến (chưa expose)

GET /api/v1/vocabulary/due?page=1&pageSize=20 → 200 {items:[{id,entryId,displayTerm,meaning,ipa,stage,dueAt,revision}],total,page,pageSize}.

POST /api/v1/vocabulary/{id}/review → {rating,requestKey,expectedRevision}; 200 {id,learnerVocabularyId,rating,wasDue,policyVersion,previousStage,previousDueAt,nextStage,nextDueAt,reviewedAt,dueXpEligible,revision}. id là ReviewLog.Id. Cookie + CSRF; Problem Details với code. Client giữ nguyên key và payload nếu retry do network; 409 reload, không tự gửi rating mới. Sau 200 fetch lại due queue từ server.

## Verification

Đã đọc ReviewSchedule, UC-10/11, BR-030–035, P-05, database dictionary, AGENTS và verify workflow. Unit tests mới: 4 ratings ở stage 0/6, đủ 7 intervals, inclusive boundary +/- tick, early review với 4 ratings, UTC, invalid rating/stage. Application ports/use cases chưa được nối adapter. Local environment không có dotnet/gh và không resolve github.com; connector GitHub dùng để commit và đọc CI. Chưa tuyên bố test pass.

Gate còn thiếu: SQL Server test hai writer (same/different key), replay sau rating tiếp theo, reuse key khác payload, rollback log/schedule, learner isolation, empty/pagination, ownership, invalid rating, early review không đủ điều kiện XP; API/browser thật rate rồi reload due list; CI phải chạy các bài này và migration pending check, frontend build. Không Ready for review trước khi tích hợp UC-10 và tất cả gate xanh trên head cuối.
