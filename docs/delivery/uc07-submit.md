# UC-07 — evaluator dùng chung với UC-22 (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`. Branch riêng `feat/uc07-submit-evaluator`.
Nguồn: [UC-07/20/22](../business/use-cases.md), [BR-021/059](../business/rules.md), [P-03/13](../architecture/database/policies-rollout.md).

## Contract phối hợp với UC-22 PR #32

`EStudy.Domain.Content.ExerciseEvaluator.Evaluate(version, promptJson, rubricJson, maxPoints, responseJson)` là hàm thuần, không ghi dữ liệu, không đọc clock/DB, không phụ thuộc mode, không trả rubric. UC-22 gọi cùng evaluator sau khi authorize draft (shape selectedOptionIds / answers / text khớp contract PR #32); UC-07 chỉ truyền prompt/rubric từ activity snapshot đã pin.

| Version UC-20 | Response JSON | Chấm |
|---|---|---|
| mcq/1 | {"selectedOptionIds":["a"]} | Tập ID đúng chính xác, thứ tự không ảnh hưởng; ID lạ/trùng/mảng rỗng là malformed. |
| fill-blank/1 | {"answers":["one","two"]} | Theo thứ tự blank; mỗi blank khớp một accepted answer; đủ số blank. |
| typing/1 | {"text":"Hello"} | So với expected. |

P-13: NFC, trim và collapse Unicode whitespace; ordinal, giữ dấu, case và punctuation. UC-20 v1 chưa có cấu hình case/punctuation, không tự bỏ dấu hay tự nhận cấu hình mới. Mỗi exercise v1 chấm all-or-nothing (0 hoặc MaxPoints), không partial credit; cần owner xác nhận nếu muốn khác. Unknown version fail closed. Shape sai (kể cả duplicate/extra property, empty/whitespace-only) là lỗi, không phải attempt sai hợp lệ. Lỗi không chứa rubric/đáp án.

Feedback đã triển khai theo giả định bảo thủ, CHƯA chốt với owner: Study/Practice trả đúng/sai, điểm và feedback authored sau submit; Test chỉ xác nhận đã ghi, chưa trả điểm/đúng sai/rubric. Không trả answer key trong public DTO. Preview dùng projection như Study, không ghi attempts/progress/XP.

## Điều kiện tích hợp

- UC-06 branch snapshot: chỉ activity server đã pin; legacy text session không được submit bài từ course live.
- UC-09: dùng một guard deadline server `LastActivityAt + 120s`; authorize trước replay, replay cùng payload không mutation; request mới kiểm revision/state/deadline.
- Application là transaction owner; DB unique (SessionId, RequestKey), (SessionId, ExerciseId, AttemptNumber); update session revision/accepted submission nguyên tử, replay kiểm fingerprint, không sửa final attempt. Không tự merge.
- UI cùng response schema UC-22, không giữ rubric; giữ key khi retry network; key mới khi người dùng đổi đáp án.
- P-03 hint/reveal/ack còn mở, không tự áp penalty.

## Verification

Unit tests: `dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~ExerciseEvaluatorTests`. CI evaluator: 179/179; stack 6d7de4e: 201/201 unit tests, build Release và frontend pass; EF pending-model check fail trước khi scaffold. EF CLI đã tạo migration tại b7ba190. Acceptance UC-07 SQL/HTTP/Chromium riêng được thêm dưới đây; chỉ ghi nhận pass sau khi Actions xác nhận.

## Tích hợp stack (đang kiểm chứng)

UC-06 PR #45 tại 19f5cd30e279cf70ba8917ebbcf48cefb63b03ef; UC-09 PR #39 tại e93ca946a93fec017858e8740a7b146da046b029. Stack chỉ trên branch UC-07, không merge bất kỳ PR nào vào main. Giữ snapshot migration sinh bởi UC-06. Session root ghi final AnswerSubmission từ SessionActivity đã pin, không query course live. Latest derive theo max AttemptNumber. EF unique key/attempt, FK snapshot, optimistic Revision, SaveChanges transaction; same-key race re-read, distinct-key stale 409. Fingerprint SHA256 trên exerciseId, expected revision và answer JSON compact (giữ giá trị string/array, không dùng grading normalization). Request key trim, SQL BIN2/ordinal. Invalid không consume key. Idle guard UC-09 dùng trực tiếp; accepted answer refresh clock, replay không refresh. Test mode chỉ ACK là giả định bảo thủ cần owner review, không leak correct/points/feedback. Session DTO allowlist ordered activities và latest post-submit result; client dùng renderer UC-22 đã pin, thêm null result cho Test.
 
HTTP: POST /api/v1/sessions/{id}/answers {exerciseId,revision,requestKey,answer}; owner/onboarding + CSRF, stale/paused/terminal 409, exercise ngoài snapshot 404. Result: submissionId,exerciseId,attemptNumber,revision,occurredAt,evaluatorVersion,correct?,earnedPoints?,maxPoints,feedback?. Không gửi raw rubric/response. Replay trả result revision đã ghi. Chưa xác nhận SQL/HTTP/Chromium; cần migration bằng EF runner và test thật. Không chuyển Ready trước các gate.

UC-09 #39 head 401d33d7: dùng chính xác shared `SessionIdleGuard.RequireActiveAsync` trước stage attempt (sau authorize, replay lookup và validation không mutation), `RecordAcceptedActivity` khi accepted. Read dùng ObserveAsync. Dùng idle timeout đã pin hoặc legacy fallback 120. UC-06 head d725bc76: reconcile ordered activities và start/restart race fix, không lấy migration cạnh tranh. Các Draft vẫn review tuần tự; không merge main.

Acceptance: kiểm tra fresh migration và populated upgrade bằng DB cô lập (revert riêng migration UC07 khi table attempts trống, reapply; giữ snapshot/revision/start history), exercise thật của lesson khác, Practice projection, SQL race/rollback và Chromium real API. Không chạy downgrade trên DB chứa attempt hoặc deployment. Head 06fd445 đã pass HTTP/SQL và Chromium; head 57308aa đã pass verify trước khi mở rộng acceptance.
