# ADR-0004 — Learning Path và Curriculum đa module

**Đề xuất, chờ D03.** FR-26 và UC-X01. Track gõ câu có thể dùng Course/Section/Lesson. Curriculum có thể phối hợp bài gõ câu, grammar và một nhóm từ mà Learner đã truy cập ở module tương ứng. C23 §§2 và 9 cho thấy hai cấu trúc khác nhau. [Reference](../../product/reference-analysis.md)

## Lựa chọn

| Phương án | Tác động |
|---|---|
| Dùng Course như Curriculum | Reuse authoring/publication và enrollment. Phù hợp một track có bài sở hữu bởi cùng version. Khó ghép resource khác module mà vẫn giữ version và provenance. |
| Composite Curriculum version | Một mapping đọc được, có chapter/item ordering, version và publication rule riêng. Thêm lifecycle/change-control cho composition. |
| Query từ metadata/tags | Phù hợp catalog browse và thí nghiệm UI. Membership thay đổi khó giải thích completion và lịch sử chương. |

Đề xuất dùng Course cho track đơn module và dùng composite khi cần publish lộ trình đa module. Bắt đầu với projection trên nội dung đã publish và dữ liệu test có provenance. Khi D03 duyệt persistence, `LearningPath` có stable ID và một active composition, `CurriculumVersion` có Chapter/Item có thứ tự và reference typed đến published resource version. LearnerPathEnrollment (nếu cần lưu lựa chọn) pin version. PathProgress là read model từ committed facts cùng resource/version. Stable logical item key giữ nghĩa qua phiên bản chỉ khi provenance khớp. Không ghép hai item theo tên hoặc số lượng bài. [ERD impacts](../database/erd.md#9-phase-2-domain-và-schema-impact)

## Quy tắc đề xuất

- Lát đầu chọn path/CEFR, đưa next action từ items có quyền và tiến độ đã commit. Khi chưa có policy prerequisite, cho chọn chương hợp lệ và hiển thị thứ tự đề xuất. D03 quyết định hard lock và hành vi khi chuyển version.
- Canonical lesson launch sử dụng pinned Enrollment và engine hiện có. Hai entry points dẫn tới cùng Lesson version giữ một ngữ nghĩa hoàn thành. XP lấy logical lesson/section và BR-038, tránh nhân đôi khi cùng activity xuất hiện tại nhiều nơi.
- Validate reference và quyền khi publish, đọc và start. Ordinary supersession giữ lịch sử theo policy. Emergency block làm item unavailable với alternative hợp lệ, dữ liệu cũ giữ nguyên.
- Teacher có thể sử dụng cùng reference trong assignment sau TG-05. Việc chia sẻ path history cần policy dữ liệu riêng.

Gate E2E-17, concurrent publication, hidden item ở direct URL, back/refresh đúng chapter, two entry points same facts, fresh/populated upgrade nếu tạo schema. Thiếu mapping có provenance thì giữ flagged records để review. [Decision register](../database/policies-rollout.md#phase-2-owner-decisions) · [Acceptance](../../testing/acceptance-test-plan.md#phase-2-e2e-14-25)
