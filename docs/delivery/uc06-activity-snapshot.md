# UC-06 — Activity snapshot (draft)

Base: [6830f277900c284c5d2427775622402dc45ba171](https://github.com/lehs-dev/EStudyV3/commit/6830f277900c284c5d2427775622402dc45ba171). Branch `chatgpt/uc06-activity-snapshot-6830f27`. Không có PR mở tại lúc khảo sát; đây là contract đề xuất phối hợp, chưa phải xác nhận từ UC-07/09/24.

## Phạm vi và invariants

- BR-019/020: kiểm onboarding, ownership enrollment và lesson trong version đã enroll; không đọc publication mới. Session root ghim enrollment/version/lesson, title, instruction, mode, ngưỡng và nguồn. Activity copy theo block position 1..n trong cùng transaction với SessionStartRequest; cursor zero-based. Mỗi block có identity (SessionId, BlockId), exercise có ExerciseId riêng duy nhất trong session. Copy payload, SchemaVersion, EvaluatorVersion, AnswerJson, Feedback, Required, MaxPoints. Instruction 0 điểm, Required=false không suy diễn acknowledgment chưa duyệt P-03.
- P-01/BR-024: 80 Global vì main chưa có override ở CourseVersion/Lesson. Domain nhận threshold và ThresholdSource đã resolve, UC-24 cần nối lesson > course > global khi phần cấu hình Teacher/scope được duyệt và giao. Không thêm đường ghi override hoặc tự đặt giá trị Teacher.
- P-02/BR-025: unique open enrollment+lesson, request key scope enrollment, same payload replay; khác payload conflict, khác mode conflict đến explicit restart. Không tự replace hoặc drop lịch sử. Race SQL open-index trước key-index phải kiểm request key trước. Explicit restart khác key tranh đồng thời trả conflict thay vì silently resume.
- Mode đã pin trên Session; SnapshotVersion=1, IdleTimeoutSeconds=120 (BR-027), AttemptSelection=LatestValidFinal (BR-025). Chỉ pin setting đã duyệt; hint/reveal/ack và mode-specific feedback còn mở. UC-09 thực thi idle; UC-07 thực thi attempts; UC-06 chưa thực thi hai hành vi đó.
- Legacy SnapshotVersion NULL: không tạo activity/exercise/rubric giả từ authored blocks hiện tại. GET/start replay trả title/instruction đã lưu, mode/settings/threshold lịch sử giữ nguyên. Projection currentActivity là instruction tổng hợp với blockId/exerciseId null, chỉ từ saved text; modeSettings null.

## Handoff UC-07 / UC-09 / UC-24

- `Session.Activities` là nguồn server-side, không query ContentBlock/Exercise hiện tại để evaluate hoặc resume. `SessionActivity.ExerciseId` nhận diện exercise, `BlockId` nhận diện activity, `Position` 1-based và `Cursor` 0-based. UC-07 cần lookup đúng SessionId + ExerciseId, dùng pinned EvaluatorVersion, AnswerJson, Required/MaxPoints, không serialize aggregate. UC-09 dùng cùng DTO mapper và cursor/settings đã pin, không rebuild snapshot.
- Learner response bổ sung `snapshotVersion: 1|null`, `activityCount`, `currentActivity: {blockId,exerciseId,position,type,schemaVersion,evaluatorVersion,payload,required,maxPoints}|null`, `modeSettings: {idleTimeoutSeconds,attemptSelection}|null`. Legacy field title/instruction không bỏ. Payload allowlist theo schema: instruction text, exercise prompt, MCQ option id/text; không truyền thẳng JSON, answer/rubric/feedback. Type/schema lạ không project raw payload. Chưa có submit/next/pause endpoint.
- Snapshot là relational child của Session; các physical content IDs là provenance đã pin và không có lifecycle cascade từ authoring. Khác dictionary đề xuất exercise-only: bao gồm instruction để giữ order hỗn hợp, FK về Session chứa version/lesson. Không có FK exercise mutable hoặc tái tạo từ version mới. UC-24 clone phải có physical IDs mới, không sửa lịch sử, giữ enrollment cũ. Cần xác nhận contract tại các PR liên quan trước Ready.
- Legacy title/instruction giữ cột hiện có, snapshot rows thêm mới, không backfill từ content; rollback migration sẽ mất snapshot mới nên không rollback DB populated mà chưa có kế hoạch.

## Verification

Pending: EF CLI generated migration/designer/snapshot; model drift, Release build, xUnit, frontend build, isolated real SQL fresh/populated upgrade, concurrency and API assertions. Local environment không có dotnet/gh hoặc network trực tiếp; GitHub Actions runner cần chạy kiểm chứng. Không coi kết quả CI cũ là kết quả của branch này.
