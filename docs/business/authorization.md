# Actors and Dynamic RBAC

Guest preview; hai nhóm authenticated target: người dùng nền tảng (Learner, Teacher) và quản lý nền tảng (Admin, dynamic RBAC). Teacher role riêng; Creator là trách nhiệm authoring trong target (diễn giải từ review 3), role Creator của M0 là legacy, chưa thay runtime. Reviewer chỉ là trách nhiệm content review thuộc Admin. Role không đồng nhất workspace. Role templates có thể sửa trong phạm vi cho phép; permission codes do application sở hữu. Identity stores: AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetRoleClaims (Type = permission, Value = code). Không dùng claim role stale trong cookie để authorize business action.

| Permission | Learner | Teacher (target) | Content Admin | User Admin | Support | Super Admin |
|---|---|---|---|---|---|---|
| learner own operations | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| content.create | — | ✓ | — | — | — | theo nhu cầu |
| admin.access | — | — | ✓ | ✓ | ✓ | ✓ |
| content.review | — | — | ✓ | — | — | ✓ |
| content.approve | — | — | ✓ | — | — | ✓ |
| content.publish | — | — | ✓ | — | — | ✓ |
| content.unpublish | — | — | ✓ | — | — | ✓ |
| users.read | — | — | — | ✓ | ✓ | ✓ |
| users.suspend | — | — | — | ✓ | — | ✓ |
| roles.manage / roles.assign | — | — | — | — | — | ✓ |
| reports.resolve | — | — | ✓ | ✓ | scoped | ✓ |
| analytics.read | own | own content | scoped | scoped | — | ✓ |
| system.configure / audit.read | — | — | — | — | — | ✓ |

Starter catalogue: admin.access, content.create, content.review, content.approve, content.publish, roles.manage, roles.assign (hai quyền cuối reserved, chưa có use case). Local seed chỉ Creator + ContentAdmin. Target phải có admin role editor + delegation scope + transactional audit + last-super-admin safeguard trước public. Không hardcode role name trong use case. Reject yêu cầu chỉnh sửa dùng content.review (không tách content.reject trong starter). Người có quyền approve nhưng không review có thể gọi approve trực tiếp; khi cấp role template nên kèm review cho quyền xem hàng chờ. Admin workspace cần admin.access.

Policy: derive actor ID từ server principal; lấy effective permission hiện tại; resource scoped theo owner hoặc permission + assignment nếu bật assignment. Self-review invariant kiểm tra author/contributors. Return 401 chưa xác thực, 403 thiếu quyền, 404 ownership mismatch, 409 stale state. Audit không chứa mật khẩu/token. Local starter khóa login do brute force, chưa có account suspension dài hạn hay revocation cho session cũ ngoài lookup quyền/lockout. Production gate: email verification, reset, CSRF, TLS, session revocation, logs, admin MFA, role assignment concurrency tests.

## Teacher — role riêng (owner-approved)

Learner nộp form xin đối tác Teacher tại Settings; Teacher được tạo và sở hữu course; chỉ Admin có permission mới phân công Teacher vào course khác. Admin có permission approve/reject; approve cấp tài khoản Teacher riêng, Teacher role only, gửi in-app notification cho Learner; không tự cấp quyền khi submit. Form đã duyệt; reject được sửa và gửi lại. Chi tiết activation/recovery/revocation pending. Proposed permission codes teachers.applications.review/approve, teachers.assign, content.create, content.scoring.configure; exact catalogue/delegation pending. Teacher chỉ author/manage course thuộc ownership hoặc scope được Admin cấp, không tự approve/publish hoặc xem learner PII. Teacher không phải Admin; effective permissions vẫn DB lookup/default deny. Matrix Teacher là target proposal, seed Creator M0 không tự chuyển quyền. Threshold editor ghi VersionContributors/audit. Xem [database policy review](../architecture/database/policies-rollout.md).

Teacher/Learner đăng nhập bằng account khác nhau; route vào workspace riêng và API kiểm tra account kind + permission hiện hành, không cho chuyển role/session tự động. Original Learner giữ nguyên role, quyền đăng nhập, lịch sử và notification access (đã duyệt); không chuyển role hoặc vô hiệu sau khi cấp Teacher. Không gửi mật khẩu qua notification; activation bound to applicant + recent reauth, one-time, expiry, audit. Teacher account chưa kích hoạt không login. Future email delivery only. Teacher đăng nhập bằng username duy nhất do hệ thống cấp, tự thiết lập mật khẩu khi kích hoạt (đã duyệt). Exact username generation format/email recovery contract pending; không bỏ unique email constraint.
