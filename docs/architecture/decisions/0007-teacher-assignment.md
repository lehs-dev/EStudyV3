# ADR-0007 — Teacher Assignment qua engine dùng chung

**Đề xuất, chờ D02 và TG-01–03.** FR-30, UC-X07. Teacher có thể hướng dẫn Learner bằng nhiệm vụ học. Assignment là orchestration của một resource đã duyệt trong quan hệ học tập đang active. [ADR-0002](0002-teacher-guided-learning.md)

## Lựa chọn

Có thể gửi link thủ công, dùng profile/course-wide task hoặc persist assignment theo LearningRelationship. Link đơn lẻ không có version, scope và completion đáng tin. Course-wide task dễ mở dữ liệu ngoài quan hệ đã đồng ý. Đề xuất persist một assignment tới một lesson đủ điều kiện trong pinned Enrollment, với optional due date, authored instructions, audit và provenance. Chapter, nhóm từ, Grammar và multi-activity mở sau khi có typed eligibility chung. Không thêm classroom, chat hoặc engine đánh giá khác.

- Create/cancel/reissue kiểm Teacher active, permission hiện hành, exact active relation, allowed course/version và current revision. Learner nhận item qua own projection, có deep link vào Session/Result chung. Relation end/revoke chặn Teacher reads, writes và thông báo, giữ Learner history theo content policy.
- Đề xuất chỉ completion fact của session trong quan hệ và sau khi item được giao mới tính. D02 chốt trường hợp existing completion, score/pass requirement, bắt đầu trước khi giao, deadline, late completion, feedback và cancellation. Đề xuất stored due time UTC với timezone nhập, late giữ fact và phân loại riêng. Không write Progress/XP từ assignment.
- Cập nhật read projection từ committed events/idempotent fact link. Nhận xét ngắn và notification nếu được duyệt giữ audit và dữ liệu đúng purpose. Không expose answers, unrelated history, cumulative vocabulary/SRS hoặc security data. Chưa đưa vào Daily Plan ngoài khi D02/D04 duyệt priority và availability.
- Khi artifact unavailable do takedown, task cho biết không thể mở và giữ evidence. Không revive assignment ngầm sau reinstate/transfer. Reassignment là command có provenance mới.

E2E-21 gồm foreign Teacher/foreign version denied, same key replay, concurrent duplicate, due boundary fake clock, session dùng engine chung, late/withdraw giữ Learner history, revoked Teacher denies cache/API và một fact/XP. Migration chưa được chọn. Backfill không giả lập assignment. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions)
