# ADR-0006 — InteractionMode và Difficulty theo capability

**Đề xuất, chờ D05.** FR-27, UC-X03. [ADR-0003](0003-learning-attempt-modes.md) tiếp tục là nguồn cho Study/Practice/Test và attempt policy.

| Chiều | Trách nhiệm |
|---|---|
| LearningMode | Retry, hint/reveal, feedback, scoring và Test answer secrecy theo B01–B04. |
| InteractionMode | Cách trình bày/input trong capability của activity, ví dụ Typing, Listening/typing với audio hợp lệ và ListenAndSpeak tự luyện nếu được duyệt. Grammar guided có thể là template. Video chỉ khai báo supported modes khi renderer và media sẵn sàng. |
| Difficulty | Authored variant hoặc mức hỗ trợ đã duyệt, được versioned với schema. Giá trị UI không tự nới lỏng rubric hoặc Test feedback. |

Phương án enum duy nhất tạo tổ hợp khó kiểm chứng và làm nhập nhằng grading. Đề xuất shape typed theo activity, advertise allowed combinations từ published/pinned resource, validate lại khi Start. Default legacy là behavior đã có, với version rõ ràng. Chọn settings ở setup, pin capability/interaction, difficulty và compatible settings version trong snapshot. Resume đọc snapshot. Đổi có chủ ý cần start/restart theo policy hiện có và một key mới. Unsupported/unknown version bị từ chối trước mutation, thiếu asset sau khi start trả controlled availability theo publication scope. Query route chỉ preselect sau validation.

Tách audio playback, mic local playback và automatic assessment. Record cần explicit interaction và privacy review D09, speech/translation grading tự động thuộc scope hoãn. Một renderer/evaluator và một schema owner #45/#39/#27. Chưa sinh Session migration cho tới khi contract chung ổn định. D05 chốt ảnh hưởng hints, authored difficulty, equivalent scoring và migration mặc định. E2E-18 gồm unsupported combo, refresh/resume, request replay theo fingerprint, no leakage và Test result release. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions)
