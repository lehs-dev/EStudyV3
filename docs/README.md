# EStudy V3 — Specification baseline v0.1

Nguồn: các quyết định của cuộc trao đổi về AIO English (video, phân tích chức năng/UI và định hướng platform); quyết định mới nhất: bỏ Reviewer độc lập, Admin phân quyền linh động; .NET 10/C#14/EF Core/SQL Server/React/Clean Layered/Rich Domain. Không coi thuật toán, Admin, font hay asset của AIO là đã xác minh. Đây là đặc tả đề xuất cho EStudy, không phải tài liệu nội bộ AIO.

## Thứ tự đọc và nguồn chuẩn
| Tài liệu | Nội dung |
|---|---|
| [product/vision.md](product/vision.md) | PRD, mục tiêu, persona, phạm vi, metrics |
| [product/reference-analysis.md](product/reference-analysis.md) | Feature inventory và đánh giá tham chiếu |
| [business/glossary.md](business/glossary.md) | Ubiquitous language |
| [business/rules.md](business/rules.md) | BR-001–059 và AUTH-001–012 |
| [business/authorization.md](business/authorization.md) | Actor, permission matrix và policy |
| [business/use-cases.md](business/use-cases.md) | UC-01–30, exception và outcome |
| [business/workflows.md](business/workflows.md) | Event storming, state machines, transaction |
| [requirements/functional.md](requirements/functional.md) | FR, ưu tiên và traceability |
| [requirements/user-stories.md](requirements/user-stories.md) | US và acceptance criteria |
| [requirements/non-functional.md](requirements/non-functional.md) | NFR và release gates |
| [domain/model.md](domain/model.md) | Context, aggregates, conceptual ERD |
| [domain/data-dictionary.md](domain/data-dictionary.md) | Schema roadmap, constraints, versioning |
| [architecture/database/README.md](architecture/database/README.md) | Đặc tả database target M0–M7 (proposed), ERD, physical data dictionary, policy & rollout; chưa phải migration |
| [design/ux-ui.md](design/ux-ui.md) | IA, journeys, design tokens, assets |
| [architecture/system-design.md](architecture/system-design.md) | Layers, deployment, API, identity |
| [architecture/api-contract.md](architecture/api-contract.md) | API starter và contract dự kiến |
| [architecture/decisions/0001-baseline.md](architecture/decisions/0001-baseline.md) | ADR |
| [testing/acceptance-test-plan.md](testing/acceptance-test-plan.md) | Test scenarios, demo, gates |
| [delivery/backlog.md](delivery/backlog.md) | Milestones và task dependencies |
| [delivery/verification.md](delivery/verification.md) | Trạng thái thực tế, hạn chế, kiểm chứng |

**Quy tắc:** tài liệu mô tả target trừ khi ghi rõ starter. BR/AUTH và ADR là nguồn chuẩn; nếu mâu thuẫn, tạo issue/ADR trước khi đổi hành vi. Không suy luận UI screenshot thành business rule. Các ngưỡng XP, 80% và lịch SRS là giả định cần chủ dự án duyệt.

- [UC-01 registration and verification](delivery/uc01-registration.md) — M1 implementation notes and test scope.

- [UC-02 đăng nhập và khôi phục mật khẩu](delivery/uc02-authentication.md) — Contract, policy, test commands và verification.

- [UC-03 Learning Profile và Onboarding](delivery/uc03-learning-profile.md) — policy, API, verification, Muse handoff.

- [UC-19/20 reorder và exercise regression](delivery/uc19-20-regression.md) — SQL matrix, contract, recovery.

- [UC-09 pause/resume](delivery/uc09-pause-resume.md) — contract, transition tests, integration gates (Draft).
