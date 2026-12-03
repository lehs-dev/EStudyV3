# EStudy V3 — Specification baseline v0.1

EStudy dùng .NET 10, C# 14, EF Core, SQL Server và React theo Clean Architecture/Rich Domain. Tài liệu ghi quyết định của chủ dự án cho Self-learning, Teacher-guided learning và Admin phân quyền linh động. Phân tích AIO English dựa trên mô tả screencast được cung cấp, với thuật toán, giao diện Admin, font và quyền asset chưa xác minh.

## Thứ tự đọc và nguồn chuẩn
| Tài liệu | Nội dung |
|---|---|
| [product/vision.md](product/vision.md) | Self-learning, Teacher-guided learning, phạm vi và chỉ số |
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
| [architecture/decisions/0002-teacher-guided-learning.md](architecture/decisions/0002-teacher-guided-learning.md) | Gap analysis và quyết định còn mở cho Teacher-guided learning |
| [architecture/decisions/0003-learning-attempt-modes.md](architecture/decisions/0003-learning-attempt-modes.md) | Study/Practice retry, Test final và ACK |
| [testing/acceptance-test-plan.md](testing/acceptance-test-plan.md) | Test scenarios, demo, gates |
| [delivery/backlog.md](delivery/backlog.md) | Milestones và task dependencies |
| [delivery/verification.md](delivery/verification.md) | Trạng thái thực tế, hạn chế, kiểm chứng |
| [delivery/integration-plan.md](delivery/integration-plan.md) | Baseline, thứ tự review và merge, rủi ro tích hợp |

BR/AUTH, [chính sách rollout](architecture/database/policies-rollout.md) và ADR ghi hợp đồng target. [Trạng thái UC](delivery/uc-status.md) và [kiểm chứng](delivery/verification.md) ghi phạm vi runtime theo SHA. XP, ngưỡng đạt mặc định 80% và lịch SRS theo chính sách đã duyệt. Các khoảng thời gian hoặc giới hạn được ghi là khởi điểm cần được kiểm chứng khi triển khai.

- [UC-01 registration and verification](delivery/uc01-registration.md) — M1 implementation notes and test scope.

- [UC-02 đăng nhập và khôi phục mật khẩu](delivery/uc02-authentication.md) — Contract, policy, test commands và verification.

- [UC-03 Learning Profile và Onboarding](delivery/uc03-learning-profile.md) — policy, API, verification, Muse handoff.
