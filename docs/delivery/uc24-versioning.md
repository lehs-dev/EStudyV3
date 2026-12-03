# UC-24 — Clone snapshot (lát cắt Domain, chưa phát hành)

Base: `6830f277900c284c5d2427775622402dc45ba171`. Branch: `feat/uc24-clone-snapshot-6830f27`. Đối chiếu [UC-24](../business/use-cases.md#uc-24--cập-nhật-version), BR-014–016, FR-18, P-07/P-08. Không đánh dấu UC hoàn thành.

## Phạm vi và acceptance

Actor mục tiêu: Creator/Teacher có grant content.create và quyền trên resource; ở starter dùng AuthorId, không suy diễn ownership/assignment mới. Application phải kiểm grant hiện tại, owner và expected revision; foreign owner trả 404 theo convention. Domain slice chưa có endpoint hoặc commit. Không expose UI để tránh publish bằng cơ chế starter chưa có atomic switch.

| AC | Bằng chứng/phạm vi |
|---|---|
| Clone từ Published, cùng CourseId, draft mới, không copy reviewer/review note/PublishedAt | CourseCloneTests: ClonePreservesOrderedSnapshotWithFreshPhysicalIdsAndRequiresReview |
| Copy title/level/summary/objective/topic, section (default/empty/order), lesson, instruction/exercise block, schema/evaluator/rubric/feedback/required/points | Test trên cùng aggregate, map physical IDs rõ ràng; Topic là lookup bất biến dùng chung. |
| IDs mới, FK tới bản clone, source không đổi khi sửa draft; số version lớn hơn source; review lại | Test positive/negative, không phải bằng chứng SQL. Caller phải cấp map đầy đủ và number đã reserve. |
| Không clone Draft, lỗi map/revision/number không đổi source | CourseCloneTests negative. |

Physical ID map ở đây chỉ là map trong lần clone, **không** phải logical identity hoặc provenance bền vững. Domain không tự sinh GUID/clock. Không đổi schema, không sinh migration ở lát cắt này. Không expose API/Studio; chưa tích hợp use case. Không thêm threshold override.

## Hợp đồng cần thống nhất với UC-27 / UC-06

- P-07 ordinary supersession: version Approved mới thay active publication trong một transaction; old snapshot giữ nguyên dữ liệu và enrollment/session/result vẫn pin physical IDs. Không dùng Archived làm access-deny mặc định; catalog/preview/enroll chỉ active; session của enrollment cũ vẫn được phục vụ. Không hard-delete. Cần chốt publication pointer/constraint, ordering SQL update/insert, audit và concurrency serialization giữa clone, publish, enroll. Hiện Catalog/Preview/Enroll dựa trên Published status; UC-27 phải phối hợp chuyển đồng bộ, không mở endpoint clone trước khi invariant được bảo vệ.
- P-08 chưa approved đầy đủ: unchanged objective -> giữ logical lesson identity theo đề xuất; substantial change -> identity mới kèm reason/review; stable section identity và chống XP farming còn cần chốt. Không tự backfill bằng title hoặc physical ID ghép đoán. Đề nghị owner duyệt mapping, provenance của legacy CourseId/AuthorId, xử lý group có author khác hoặc owner không xác định (fail closed, không cấp quyền tự động). Block/exercise physical IDs mới; logical identity các cấp cần quyết định rõ.
- Emergency takedown tách khỏi supersession; chốt deny new enroll/session/resume và đang chạy, lịch sử giữ theo privacy/legal constraints; access flag/reason phân loại rõ, audit và resolution riêng. Chưa triển khai.
- P-01 threshold override tách cùng UC-06: lesson > course > global, bounds 0–100, pin effective threshold/source khi start, no retroactive change. Không thay threshold code hiện tại.

## Kiểm thử còn thiếu trước Ready

SQL Server fresh và populated upgrade; EF CLI trên Actions nếu đổi schema (không sửa migration merged); clone round-trip qua context mới; race clone/clone và clone/publish, one active publication, rollback/audit, catalog/preview/enrollment, foreign owner/grant, session/result/history giữ nguyên, UI Studio và E2E. Chốt unique version number allocation và rollback/retry; Application là transaction owner, Infrastructure thực hiện constraint/IO.

Unit test dự kiến: `dotnet test tests/EStudy.Domain.UnitTests/EStudy.Domain.UnitTests.csproj -c Release --filter FullyQualifiedName~CourseCloneTests`. CI hiện có build/test, EF model drift, frontend; tại lúc commit chưa quan sát kết quả. Baseline docs ghi SQL reorder/validator/fixture đỏ, phụ thuộc prompt 00; không tuyên bố green. Giữ Draft PR đến khi tích hợp các phụ thuộc và CI đúng final head xanh. Không merge/deploy.
