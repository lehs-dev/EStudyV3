# UC-22 — Preview bản nháp (Draft)

Base: `6830f277900c284c5d2427775622402dc45ba171`.
Branch: `chatgpt/uc22-draft-preview-20261203`.
Trace: [UC-22](../business/use-cases.md#uc-22--preview), BR-011/037, FR-16,
[contract phối hợp UC-07](chatgpt-pr-prompts.md#12--uc-07-chấm-bài-và-uc-22-preview-thật).

## Biên giới và contract đề xuất để UC-07 review

- GET `/api/v1/studio/courses/{versionId}/lessons/{lessonId}/preview?revision={revision}`.
- POST cùng prefix `/exercises/{exerciseId}/submit`: `{revision, answer}` (CSRF).
  Shape đề xuất: MCQ `{selectedOptionIds: string[]}`, fill-blank `{answers: string[]}`, typing `{text: string}`.
  Chấm theo version pin trên server, không nhận rubric/points từ client.
- Cả GET/POST: 401 không có actor, 403 thiếu grant `content.create`, 404 không phải owner/lesson/exercise không thuộc resource,
  409 stale revision trước state check, 409 `content.not_editable` nếu không phải Draft/ChangesRequested.
  Locked policy là giả định an toàn theo UC-20, chờ đồng thuận. Không bật assignment chưa có policy.
- ActivityViewDto là allowlist: id, position, type, schemaVersion, exerciseId, evaluatorVersion, text,
  options(id/text), blankCount, maxPoints, required, error; không truyền raw payload, đáp án, rubric, feedback.
  Block lạ/sai schema thành cảnh báo, không gửi raw JSON. Không thay Studio DTO đặc quyền.
- `ActivityRenderer` nhận DTO an toàn + callback submit, không phụ thuộc Studio, đã dùng cho instruction legacy Learner.
  UC-07/06 cần dùng cùng component cho interactive snapshots.
- `IPreviewActivityEvaluator` là seam tạm để UC-07 adapter vào evaluator chung; chưa đăng ký adapter.
  Không có evaluator → 503 `content.preview_evaluator_unavailable`, không tự chấm giả.
  P-13 normalization và P-03 hint/reveal/ack chưa được chốt, không tự quyết.
  Result sau submit chỉ gồm exerciseId, correct, earnedPoints, maxPoints, feedback, simulated=true.
- Reader EF AsNoTracking, không UnitOfWork/SaveChanges, không gọi learning/session/enrollment/XP services.
  Kiểm quyền + revision + status mỗi request; preview đọc snapshot tại thời điểm query, không lock ghi.

## Kiểm chứng và gate

- Unit: `dotnet test tests/EStudy.Application.UnitTests/EStudy.Application.UnitTests.csproj -c Release --filter FullyQualifiedName~DraftPreviewTests`.
  Kiểm projection ba exercise, không lộ cả field lạ trong prompt/options, 403/404/409 hai endpoint use case,
  delegation bằng spy (không phải bằng chứng grading), không mutate revision/status, fail closed khi chưa tích hợp.
- CI baseline `verify` gồm build/test/EF + npm build; chưa có SQL/Chromium gate UC-22.
- Chưa chạy local .NET/SQL/Chromium: môi trường chat không có SDK và không clone được GitHub.
- Còn thiếu adapter/encoder thống nhất với UC-07, HTTP SQL counts trước/sau, unsupported persisted row, ChangesRequested,
  parity Chromium với Learner ba loại, CI head cuối. Giữ Draft, không tuyên bố hoàn thành.
- Baseline có lỗi SQL reorder UC-19, fixture UC-03 và malformed UC-20 được ghi trong verification.md; không sửa ngoài scope.
