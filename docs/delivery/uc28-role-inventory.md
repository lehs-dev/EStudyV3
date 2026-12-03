# UC-28 — role inventory (phần độc lập)

Base: `6830f277900c284c5d2427775622402dc45ba171`. P-09 chưa duyệt exact capability set, bootstrap/recovery, delegation scope; scope suspend/reinstate cũng chưa duyệt. Không tạo role hoặc grant mới, không thay đổi claims, AccountStates, bootstrap, migration hay audit schema. Không coi role name là authorization.

## Hợp đồng chỉ đọc

GET /api/v1/admin/roles?page=1: cookie hợp lệ + effective DB grants admin.access AND roles.manage; 401/403; 400 page ngoài phạm vi. Tối đa 50 role/trang, thứ tự NormalizedName rồi Id; hasMore; catalogue là Permissions.All hiện tại, không phải grantable scope. Chỉ trả id, name và permission claims được runtime hỗ trợ; không trả membership, PII, non-permission claims hoặc giá trị claim chưa hỗ trợ. Đọc inventory toàn cục cho người có roles.manage là giả định tối thiểu của role editor; cần review nếu áp dụng scope đọc riêng. No-store. UI không có mutation; API vẫn kiểm quyền khi gọi trực tiếp. Không thêm permission vào seed.

## Các quyết định bắt buộc trước mutation

- Capability set nào xác định Super Admin? Union qua nhiều role hay role template đặc biệt? Trạng thái login eligibility (email, activation, lockout, MFA, recovery) ảnh hưởng thế nào?
- Grantable scope lưu ở đâu, ai được thay đổi, revoke trong/ngoài scope, role chứa quyền ngoài scope, delegation transitive?
- Bootstrap admin đầu tiên, recovery khi mất quyền, cách serialize bootstrap/recovery với mọi mutation và xử lý zero-admin DB cũ.
- Ai được suspend/reinstate account nào (Learner, Teacher, Admin, bản thân, peer, Super Admin); quyền action, reason, session stamp và reinstate session.
- Audit schema, quyền đọc/retention, reason bắt buộc; migration không được thay đổi grants cũ.

Sau khi duyệt: dùng SQL transaction chung + DB lock cho mọi đường mutation, re-read quyền của actor và target trong lock; check hậu trạng thái còn >=1 admin hợp lệ; audit cùng commit. Không chỉ check count trước transaction. Race revoke/suspend/edit, rollback audit, self-escalation trực tiếp/gián tiếp và populated upgrade vẫn là acceptance gates chưa hoàn thành. Không mở public deployment.

## Kiểm thử

`dotnet test EStudy.slnx -c Release --no-build`: RoleInventoryTests kiểm both grants, deny before query, invalid page, bounded query. `npm run build` trong client. CI HTTP SQL Server: `python3 tests/uc28_role_inventory.py --sql-container ... --database EStudyM0UC28` trên database mới đã migrate, Mailpit local. Fixture dùng SQL chỉ để thiết lập/thu hồi claims trong DB test, không mô phỏng API mutation; test 401/403, live grant/revoke cùng cookie, whitelist, no mutation endpoint. Chưa có chứng cứ CI xanh tại thời điểm viết.
