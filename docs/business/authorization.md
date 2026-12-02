# Actors and Dynamic RBAC

Guest + 4 nhóm authenticated Learner / Teacher / Creator / Admin (quyết định owner 03/12/2026; starter chưa có Teacher). Reviewer chỉ là trách nhiệm content review thuộc Admin. Role không đồng nhất workspace. Role templates có thể sửa trong phạm vi cho phép; permission codes do application sở hữu. Identity stores: AspNetUsers, AspNetRoles, AspNetUserRoles, AspNetRoleClaims (Type = permission, Value = code). Không dùng claim role stale trong cookie để authorize business action.

| Permission | Learner | Creator | Content Admin | User Admin | Support | Super Admin |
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

## Teacher — actor riêng (owner-approved)

Teacher khác Creator; account có thể được cấp nhiều role nhưng không tự cấp quyền. Teacher có quyền cấu hình Passed threshold cho course/lesson thuộc phạm vi được cấp khi version editable, không mặc nhiên được cấp content.create, edit toàn bộ nội dung, approve/publish hay xem dữ liệu học viên. Đề xuất permission `content.scoring.configure` kết hợp course ownership/explicit assignment; assignment authority, scope và capability ngoài scoring cần owner duyệt. Deny mặc định đến khi cấp quyền hợp lệ. Matrix trên là starter/previous target baseline; Teacher template chưa được seed, các ô Teacher khác scoring chưa được định nghĩa. Threshold editor ghi vào VersionContributors và audit, áp dụng no self-review kể cả multi-role. Không tạo identity riêng hay hardcode role name. Xem [database policy review](../architecture/database/policies-rollout.md).
