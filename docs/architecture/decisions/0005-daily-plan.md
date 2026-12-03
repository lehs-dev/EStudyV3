# ADR-0005 — Daily Plan theo study day

**Đề xuất, chờ D04.** FR-22, UC-X02. Daily Plan là danh sách việc học dự kiến. Daily Goal, check-in, streak và XP giữ nguồn và policy riêng theo E01–E03. [Rules](../../business/rules.md#xp-daily-goal-và-streak)

## Lựa chọn

Một projection tức thời đòi ít schema nhưng có thể đổi task khi due list, timezone hoặc publication đổi giữa ngày. Plan versioned pin theo study day giữ ID/UX ổn định và cần persistence, idempotency cùng quy tắc regenerate. Đề xuất pinned plan khi bắt đầu lát tích hợp. Home có thể dùng Continue/next và due counts thực từ các projection trong Slice 2.

- Input có scope gồm current/target CEFR đã biết, goal, timezone, active path, outstanding sessions, due senses và assignments nếu D02 duyệt. Sắp theo phiên đang mở, due review và item path hợp lệ theo tie-break ổn định, assignment priority và task limit cần D04. Không đủ dữ liệu thì trả partial/empty với lối vào catalog.
- Pin study date/timezone theo rule study day, ghi revision và algorithm version. Materialize lần đầu qua command hoặc trigger đã duyệt, unique Learner + study day. Dùng server clock. GET chi tiết phục vụ đọc. Thay timezone chỉ tác động study day kế tiếp và history giữ ngày đã pin.
- Task có key xác định từ plan, type và canonical resource/version hoặc due batch scope. Regenerate theo revision/idempotency, giữ completed và đang làm hợp lệ, thay pending unavailable, trả pending/removed reason có thể đọc. Due count biến động thể hiện live summary, task scope ghi theo plan. Assignment không thể xuất hiện khi relationship hết quyền.
- Deep link có opaque task ID để khôi phục context. Server kiểm owner, resource/version, publication và actual launch. Task complete chỉ từ committed facts phù hợp với mapping. Estimated duration chia budget UI, active time tính từ intervals được chấp nhận. Các sự kiện học dùng một ledger và stable fact keys.
- Emergency takedown đổi availability và next action, giữ history. Rollout ban đầu chưa cấp XP cho bản thân task/plan và không backfill plan không có evidence.

Gate E2E-16, simultaneous first materialization, clock biên ngày/DST, duplicate regen/complete, publication revoked, due changes, empty plan, consistency SQL và no private cross-account. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions)
