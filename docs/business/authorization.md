# Actors and Dynamic RBAC

Authorization dựa trên actor từ server principal, account state, current grants và resource scope. Mô hình target có bốn actor. Guest truy cập landing, catalog, preview và hồ sơ Teacher được duyệt công khai. Learner dùng workspace tự học và có thể đăng ký khóa học có Teacher. Teacher có account kind và workspace riêng. Admin dùng workspace quản trị với dynamic RBAC. Creator là role legacy M0 và Reviewer là trách nhiệm content review của Admin.

Account kind, quyền hiện hành, course ownership, Admin assignment, learning relationship và version contribution provenance là các căn cứ độc lập. Account link chỉ phục vụ Partnership, activation và audit. Course assignment cấp quyền trong scope đã khai báo, giữ ownership hiện tại. Quyền tutoring progress cần relationship đang hiệu lực, enrollment/course scope và policy dữ liệu tương ứng. Ownership, assignment hoặc quyền aggregate analytics riêng lẻ không cấp quyền xem hồ sơ học cá nhân.

## Permission và scope

| Hành động | Target authorization |
|---|---|
| Learner dùng profile, học, vocabulary hoặc progress | Account kind Learner đang active, cùng Learner identity và resource hợp lệ. Onboarding áp dụng ở use case yêu cầu. |
| Teacher tạo/sửa nội dung hoặc cấu hình threshold | Active Teacher, grant authoring hoặc scoring tương ứng, ownership hoặc assignment scope. Threshold chỉ chỉnh Draft. |
| Admin vào workspace | `admin.access` hiện hành và privileged MFA proof hợp lệ. |
| Admin approve/return/publish | Grant riêng cho từng hành động, review round/revision hợp lệ, độc lập với author/historical contributors và linked identities liên quan. Scope của reviewer assignment áp dụng khi được bật. |
| Admin emergency takedown | Grant unpublish riêng, đủ scope và reason/audit. |
| Admin quản lý role/delegation | Super Admin hợp lệ với `roles.manage` hoặc `roles.assign` tương ứng. |
| Admin suspend/reinstate | Authority và scope trên target account kind, kiểm tra thêm khi quản trị Admin khác. |
| Admin quản lý Teacher Partnership hoặc course assignment | Grant quyết định hoặc assignment tương ứng và current scope. |
| Admin moderation | Grant riêng theo thao tác và scoped case. Resolve/dismiss do assignee đủ quyền. |
| Teacher đọc course aggregate | Current grant và owner/assignment scope, suppression theo BR-052. |
| Admin đọc analytics | `admin.access` + `analytics.read` và explicit scope. |
| Admin cấu hình policy | Super Admin có quyền cấu hình tương ứng trên allowlisted policy. |

Runtime starter đọc các role claims Type = `permission` từ DB và whitelist `admin.access`, `content.create`, `content.review`, `content.approve`, `content.publish`, `roles.manage`, `roles.assign`. Hai code quản lý role được reserve trong starter. Target role templates chỉ là gợi ý phân bổ. Application sở hữu permission catalogue, UI chọn từ code được công bố. Backend kiểm authority tại endpoint và Application. Stale cookie role claims, route và caller-supplied UserId không đủ căn cứ. Lỗi phổ biến là 401 khi chưa xác thực, 403 thiếu grant, 404 khi resource sai scope theo contract, 409 khi stale state.

## A01 — Super Admin và delegation

- Effective grants là hợp của permissions được cấp từ các active roles, đọc theo current DB state. Super Admin là tổ hợp capability hiệu lực, có thể đến từ nhiều role. Capability cốt lõi đề xuất gồm `admin.access`, `roles.manage`, `roles.assign`, quyền suspend/reinstate, `system.configure` và `audit.read`. UC-28 chốt exact catalogue, role lifecycle và lock contract dùng chung.
- Lát đầu chỉ Super Admin có quyền tương ứng thực hiện role management/delegation. Permission được cấp phải thuộc effective permissions của actor và explicit grantable scope. Cấm transitive delegation và self-escalation trực tiếp/gián tiếp, kể cả sửa role đang gán cho mình.
- Admin có `admin.access` + `roles.manage` được đọc role inventory toàn cục, với membership và PII bị giới hạn theo scope. Role mutation, assignment, suspension và các security mutation liên quan serialize trong transaction bằng DB lock chung. Re-read actor, target và hậu trạng thái ở bên trong transaction. Persist audit cùng mutation hoặc rollback cả hai.
- Giữ ít nhất một Super Admin hợp lệ. Suspended hoặc chưa active không được tính. Thiết kế recovery cho lockout tạm thời và mất MFA để tránh khóa toàn hệ thống. Bootstrap qua công cụ vận hành kiểm soát riêng. Recovery/break-glass yêu cầu xác minh và audit, không cấp đường tắt qua public API.
- Thu hồi có hiệu lực ở request kế tiếp. Runtime cần kiểm current grants và account state cả với cookie còn hạn.

## A02 — Suspend và reinstate

Admin đủ authority có thể suspend/reinstate Learner, Teacher hoặc Admin trong scope, với kiểm tra last Super Admin khi tác động Admin. Reason bắt buộc. Cấm self-suspend qua chức năng quản trị. Suspend chặn login/API và vô hiệu phiên hiện tại. Reinstate không hồi sinh cookie cũ. Giữ learning history, course ownership và audit. Teacher suspend/revoke không cascade sang Learner link. Revocation permission và suspension là hai mutation riêng.

## A03 — Admin MFA

- Factor chính là TOTP authenticator với step 30 giây, tối đa ±1 step và replay denial có tính đồng thời. Enrollment/rotation cần recent password reauthentication, thêm old factor proof nếu đã enroll. Pending MFA chưa có privileged access. MVP chưa cung cấp remember-device, email hoặc SMS fallback mặc định.
- Cấp 10 recovery codes entropy mạnh, lưu có bảo vệ, consume atomically một lần. Recovery khi mất toàn bộ factor đi qua quy trình quản trị được kiểm soát và audit. Email/password-only không cấp quyền reset MFA.
- Privileged proof tối đa 8 giờ. Sensitive actions cần recent step-up, mốc khởi điểm đề xuất 5 phút. Rate limit khởi điểm 5 lần thất bại/5 phút cần kiểm với Identity lockout và challenge expiry. Remember Me không gia hạn proof.
- Bind proof với user/session/security stamp/authorization epoch. Grant Admin giữa phiên chưa cấp proof, revoke có hiệu lực ở request kế tiếp và regrant yêu cầu proof mới. Audit loại OTP, seed, recovery code, password, token và QR secret.
- Giữ production guard cho tới khi UC-28 và MFA đạt nghiệm thu trên cùng integration head. Xem [policy rollout](../architecture/database/policies-rollout.md#4-release-sign-off-checklist).

## Teacher Partnership

### Application và review

Learner active nộp trong Settings. Năm trường bắt buộc có nội dung gồm họ tên tối đa 160 ký tự, giới thiệu, kinh nghiệm, động lực và trình độ/chứng chỉ tối đa 2.000 ký tự mỗi trường. Có thể khai chưa có kinh nghiệm hoặc chứng chỉ. MVP review thủ công theo rubric, không bắt buộc scan giấy tờ và không dùng AI. Một pending application mỗi Learner. Reject bắt buộc reason. Reapply tạo immutable submission mới và giữ hồ sơ đã duyệt. Cấm tự approve hoặc tự reject, kể cả linked identities liên quan.

### Provisioning và activation

Approve với current grant và scope provision atomically một Teacher account riêng có UserId riêng, account kind Teacher và trạng thái PendingActivation, lưu outcome/audit và gửi in-app notification cho Learner gốc. Username có prefix dành riêng, phần định danh ngẫu nhiên duy nhất và không chứa PII. Replay trả provisioning outcome cũ. Hồ sơ bị reject chưa cấp quyền, và mỗi Learner chỉ provision một Teacher account. Learner giữ account, session, grants và dữ liệu hiện có.

Teacher tự đặt mật khẩu khi activation, qua original Learner đã xác minh và password reauthentication trong 5 phút. Activation grant có TTL 72 giờ, consume một lần cùng password setup, account activation và audit trong transaction. Notification có thể chứa username và đường dẫn vào activation đã xác thực, không chứa plaintext password hoặc reusable credential. Teacher pending không login. Admin reissue có permission riêng và vô hiệu grant cũ. Recovery qua email riêng đã verify hoặc support workflow được duyệt. Không dùng fake/duplicate normalized email. Giữ email delivery notification ở future, tách khỏi recovery đã verify.

Teacher dùng phiên và workspace/API riêng. Account link không switch identity, chia sẻ cookie hoặc cấp quyền đọc chéo. Teacher active có quyền authoring trong granted scope. Admin có grant mới được phân công Teacher vào course khác. Legacy M0 Creators cần inventory và backfill được review, không tự đổi account kind hoặc nâng grants.

Ứng viên permission codes để UC-28 reconcile gồm `teachers.applications.review`, `teachers.applications.approve`, `teachers.assign`, `teachers.activation.reissue`, `content.create` và `content.scoring.configure`. Review/reject, approve và activation reissue có giới hạn phân quyền riêng. Exact catalogue, grantable scope và recovery authority cần thiết kế và kiểm chứng trước khi bật runtime.
