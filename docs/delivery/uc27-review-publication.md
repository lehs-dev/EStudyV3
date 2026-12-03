# UC-27 — Quyết định review và publication (Draft, chưa hoàn tất)

Base: `6830f277900c284c5d2427775622402dc45ba171`. Branch: `feat/uc27-review-publication-6830f277`.
Trace: UC-27, US-27, FR-17, BR-012/018/046, AUTH-009/010/011/012.

## Phạm vi độc lập trong PR này

- Domain: chỉ publish từ Approved với reviewer khác author, reviewer khác Guid.Empty, không có return reason; reject không đổi revision.
- Application: giữ admin.access và grant riêng approve/return/publish, actor lấy từ DB mỗi request; revision cũ trả 409, EF Revision vẫn là concurrency token.
- Public catalog/preview và enrollment mới: chỉ Published có PublishedAt và evidence reviewer độc lập hiện có. Không mở rộng DTO public; AuthorId bổ sung chỉ ở CourseDto đã bảo vệ trong Studio/Admin để UI ẩn self-review. Không thay đổi enrollment/session đã pin.
- Client: reason trim, không gửi rỗng, reload actor/queue khi 401/403/409, không tự retry decision. Ẩn approve/return của author; backend mới là enforcement.

## Quyết định và dependency cần review

1. `docs/delivery/verification.md` phần Phạm vi còn lại: BR-018/AUTH-011 cấm self-approve/return; self-publish sau approval độc lập chưa được owner chốt. Giữ contract M0, không mở rộng lệnh cấm. Unit test ghi nhận hành vi M0, không tuyên bố là policy target.
2. `docs/architecture/database/dictionary.md` đề xuất VersionContributors append-only, `policies-rollout.md` DB-T03 bao gồm removed contributor. Chưa thấy owner approval cho policy contributor cũ/clone provenance; runtime hiện chỉ owner được edit. Không dùng assignment hiện tại để suy luận provenance; không giả tạo contributor cũ. Cần owner xác nhận trước khi mở rộng phạm vi.
3. UC-23/26 (prompt 06): review request theo từng vòng chưa tồn tại ở base. UC-27 cần đóng đúng open round, giữ lịch sử quyết định và ghi governance.AuditLogs trong cùng SaveChanges/transaction với version revision. Không dựng review round/actor/timestamp giả cho legacy. Không tạo schema/snapshot cạnh tranh với owner UC-23.
4. UC-24 (prompt 08, branch feat/uc24-clone-snapshot-6830f27 tại base lúc discovery): UC-27 chỉ xác nhận approval; UC-24 sở hữu active publication pointer, unique active per CourseId và atomic supersession. Khi tích hợp, thay predicate M0 bằng pointer + approval evidence, ghi publish audit và switch trong cùng transaction; không archive hoặc sửa snapshot đang học. P-07/P-08 pending. Cần thống nhất owner migration trước khi đổi EF snapshot.

## Nghiệm thu / evidence

- Unit test: grants từng action, multi-role author, reason, publish trước approve, stale/retry, return/resubmit, independent reviewer. Chạy `dotnet test EStudy.slnx -c Release --no-build` sau restore/build.
- SQL HTTP test riêng trong tests/uc27_review_publication.py (fresh EStudyM0 database, Docker SQL Server + Mailpit, giống README M0). Không phụ thuộc lỗi reorder UC-19. Test failure injection/rollback của state, không thay thế audit rollback chưa có.
- Không có SDK/Docker tại môi trường tác giả, không clone được git qua DNS; không claim local build/test. CI verify baseline chỉ unit/architecture, model drift, client build; job uc27-sql mới chạy SQL HTTP test cô lập. Theo dõi head PR thực tế. Chưa được coi là nghiệm thu UC-27 đến khi review rounds, contributor policy, durable audit, UC-24 switch và SQL CI đầy đủ được xác minh.
