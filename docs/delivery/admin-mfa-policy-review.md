# Admin MFA — review chính sách và kế hoạch kiểm chứng (BLOCKED)

Ngày 03/12/2026. Base main: `6830f277900c284c5d2427775622402dc45ba171`. Truy vấn PR open hai lần không có PR, gồm UC-28; điều này không chứng minh không có branch/session đang làm. Không sửa branch khác. **Tài liệu đề xuất, chưa được owner duyệt; không phải implementation hay verification evidence.** Giữ Draft và public guard.

## Nguồn và phạm vi đã duyệt

- [AGENTS](../../AGENTS.md), [auth skill](../../.agents/skills/auth-and-authorization/SKILL.md): dừng phần ảnh hưởng nếu thiếu security policy; không tự đoán.
- [Prompt 02](chatgpt-pr-prompts.md#02--admin-mfa) yêu cầu chốt factor, enrollment, recovery, bootstrap, freshness và remember-device trước phần phụ thuộc. [NFR](../requirements/non-functional.md) yêu cầu Admin MFA trước public.
- [UC-01](uc01-registration.md), [UC-02](uc02-authentication.md), [authorization](../business/authorization.md): xác thực email 24h, lockout password 5/15m, cookie cố định 8h/30d không sliding, SecurityStamp/eligibility mỗi request, password reset 30m không auto-login; DB effective permission hiện hành. Remember Me cookie không đồng nghĩa remember-device MFA.
- [P-09](../architecture/database/policies-rollout.md) vẫn chờ exact capability set và bootstrap/recovery; [UC-28](uc-status.md) role editor/audit/last-super-admin chưa triển khai. Không tự cấp/đổi role, không tự chọn super-admin, không tạo audit schema song song.
- Không tìm thấy phê duyệt MFA cụ thể trên main hoặc PR/issue list đã kiểm tra. Quyết định ngoài GitHub chưa được cung cấp.

## Review tĩnh baseline (không phải test runtime)

| Ưu tiên trước public | Bằng chứng | Rủi ro |
|---|---|---|
| P0 | [IdentityAccess](../../src/EStudy.Infrastructure/Identity/IdentityAccess.cs) trả bool từ PasswordSignInAsync; GetActorAsync đọc role claims whitelist | Password-only Admin có thể có application cookie; result.RequiresTwoFactor chưa có contract challenge; bật TwoFactorEnabled đơn thuần không hoàn thành flow. |
| P0 | [IdentitySessionValidation](../../src/EStudy.Infrastructure/Identity/IdentitySessionValidation.cs) stamp/expiry/state, không có MFA evidence | Cookie legacy hoặc session trước grant chưa được buộc step-up. |
| P0 | [Program](../../src/EStudy.Api/Program.cs) group /admin/courses chỉ RequireAuthorization; [CourseUseCases](../../src/EStudy.Application/Content/CourseUseCases.cs) RequireAdmin chỉ kiểm admin.access và action | GET queue, approve, return, publish thiếu MFA gate; client hide không bảo vệ API. |
| P1 | [PasswordRecoveryAccess](../../src/EStudy.Infrastructure/Identity/PasswordRecoveryAccess.cs) reset hash/stamp; eligibility Learner/legacy email | Không được biến email reset thành MFA recovery hoặc bỏ factor. |
| P1 | [LocalBootstrap](../../src/EStudy.Infrastructure/Identity/LocalBootstrap.cs) seed local ContentAdmin, account đăng ký vẫn có thể AccountKind Learner | Không dùng tên role hay AccountKind đơn độc để xác định yêu cầu MFA; bootstrap production không có. |
| P1 | [api.ts](../../client/src/shared/api.ts), Auth Modal UC-02 | Login 204/401 + actor refresh chưa phân biệt pending MFA; cần clear private data/stale responses khi auth context đổi. |

## Quyết định bắt buộc — đề xuất để owner review, không phải mặc định triển khai

| ID | Cần duyệt | Đề xuất an toàn để thảo luận |
|---|---|---|
| MFA-D01 | Factor được hỗ trợ, nhiều factor hay một, cửa sổ verify/replay, rate limit/lockout và unlock | Identity authenticator TOTP; không email/SMS fallback mặc định; chỉ chấp nhận time-step chưa tiêu thụ, persist race-safe; quyết định skew/TTL và failure budget cụ thể. |
| MFA-D02 | Enrollment/rotation, yêu cầu reauth, enrollment khi Admin chưa có factor, trạng thái session hạn chế | Recent password + factor cũ nếu đã enrolled; pending enrollment/challenge không phải privileged session; confirm factor trước enable, đổi stamp và thu hồi phiên theo contract. |
| MFA-D03 | Recovery codes có dùng không, số lượng/entropy, issue/rotate/redeem, lost-all-factor, actor/phê duyệt/notification | Identity recovery code với exactly-one winner dưới SQL concurrency, không lưu plaintext nếu store mặc định không đáp ứng; không email/password-only bypass; không tự chọn quy trình mất toàn bộ factor. |
| MFA-D04 | Bootstrap Admin đầu tiên, legacy Admin, grant/revoke/regrant giữa phiên, last-super-admin | Cùng UC-28/P-09 xác định eligibility và bootstrap có kiểm soát; grant không tự tạo MFA evidence; revoke chặn ngay; regrant không tái sử dụng evidence stale; xác định grant epoch/invalidation và recovery cuối cùng. |
| MFA-D05 | Freshness cho session và thao tác nhạy cảm, absolute TTL, reauth, status/response contract | Evidence server-issued sau factor thành công, bind user/session/stamp/epoch; hết hạn deny; cookie 30d không kéo dài MFA proof; owner chọn TTL/step-up cụ thể. |
| MFA-D06 | Remember-device, thời hạn, revoke và tương tác Remember Me | Đề xuất không hỗ trợ remember-device ở slice đầu; không phát Identity remember-browser cookie trước khi có policy; Remember Me UC-02 vẫn là lifetime ứng dụng, không bypass MFA. |
| MFA-D07 | Audit contract + transaction boundary chung UC-28, seed protection, retention, operational recovery | Shared append-only audit schema theo dictionary; allowlist action/outcome/actor/target/time/correlation; không OTP, seed, recovery code, password, bearer token/QR URI; keys at rest, secret handling và retention owner duyệt. |

Không chọn giá trị TTL, skew, số recovery code, loại reset authority, permission catalogue hoặc migration trước approval. Không coi các đề xuất trên là quyết định.

## Acceptance criteria và boundary sau approval

- Infrastructure: reuse Identity user/store, token providers và sign-in manager; review API phiên bản 10.0.14, không tự chế crypto. Không dựa vào TwoFactorEnabled như proof. Kiểm tra DB current grant cùng evidence tin cậy ở mỗi privileged request. Bằng chứng phải chỉ sinh sau verify factor hợp lệ (hoặc recovery đã được duyệt), không từ input/role/old cookie. Thiếu evidence, hết hạn, stamp/epoch mismatch, revoke => deny trước side effect. Không cấp privileged application cookie chỉ vì password đúng.
- Application: giữ action permission và resource/domain invariants (self-review, ownership, revision); requirement chung cho privileged boundary, phối hợp UC-28 để mọi entry point dùng cùng contract. Không truyền HTTP principal vào Domain. Định nghĩa trusted context có evidence; không nhận flag từ body. Recheck/serialize security mutations theo P-09; xử lý TOCTOU và last-admin cùng transaction. Không tạo competing audit repository.
- API: enrollment/challenge/recovery explicit pending state, generic credential failures, CSRF cho mọi POST kể cả pre-auth, rate limits account/IP, no-store secret response. Không lộ seed/code trong logs, URL, telemetry, error body; không cung cấp privileged data khi pending.
- Password reset: giữ UC-02 one-time stamp revocation, không disable factor/rotate recovery tự động hoặc auto-login. Factor reset/recovery độc lập, reauth + approved authority, revocation; failure rollback. Xác định logout/challenge cleanup và multiple-device semantics.
- Client: Auth Modal state machine, challenge/enrollment/recovery sau contract, không localStorage/sessionStorage secret, clear inputs/actor/private state khi fail/logout/revoke, refresh CSRF khi identity thay đổi, focus/keyboard/320px, không fake recovery.
- DB: mọi replay/recovery concurrent mutation cần atomic conditional consume/unique constraint/Identity concurrency stamp được kiểm thử SQL Server thật; audit success cùng transaction, failure không ghi state sai. Nếu cần migration, EF CLI sinh designer/snapshot trên main mới nhất; không sửa migration đã merge. Không tự động backfill grant hoặc factor.
- CI: giữ verify hiện có; regression riêng UC01/02/03 trên DB fresh mỗi suite, Mailpit; Chromium mock hiện hữu chỉ là regression UI, không thay live challenge E2E. Không skip khi fail. Baseline đã ghi M0 reorder 500 trong verification; không quy kết MFA hoặc nới assertion.

## Ma trận test bắt buộc (chưa chạy MFA)

| Case | Bằng chứng cần có |
|---|---|
| Password-only Admin, cookie legacy, pending enroll/challenge | Tất cả privileged GET/POST deny; không side effects, không private DTO. |
| Factor thiếu/sai/hết hạn/replay | HTTP negative + clock boundary deterministic; cùng factor không cấp phiên thứ hai, race SQL. |
| Factor valid | Chỉ session vừa verify được phép, action grant vẫn bắt buộc; cookie khác không thừa hưởng proof. |
| Recovery race/replay, rotate/reset | Hai request độc lập cùng code chỉ một thắng; audit/state atomic; old code/stamp/session deny; lost-all path theo owner policy. |
| Lockout/throttle | Sai factor/recovery lặp và nhiều cookie/IP; không bypass bằng restart/session mới; password baseline 5/15m giữ nguyên. |
| Password reset UC-02 | Mailpit reset one-time, old cookie deny, password mới vẫn yêu cầu MFA; factor/grants không mất, unrelated account không đổi. |
| Grant/revoke/regrant trong session | DB current grants tại next request; legacy/pending cookie không tự nâng; revoke mất quyền dù proof valid; regrant theo approved epoch. |
| CSRF | Thiếu/sai/cross-session/pre-login token tại mọi mutation; không consume factor/code hoặc tạo audit success. |
| Session invalidation | Stamp/eligibility/expiry, factor reset/rotation, logout/remember-device theo policy; không sliding. |
| Bootstrap/last admin | Không self-grant, last viable admin preserved, audit rollback, race theo P-09. |
| Audit secret scanning | Không secret trong DB audit/response ngoài intended issuance, logs/artifacts/screenshots; test synthetic secrets, không in chúng. |
| Regression | UC01/02/03 fresh SQL/Mailpit, upgrade fixtures nếu migration, M0 full suite không sửa assertion; Chromium live MFA flow + mock regressions. |

## Trạng thái bàn giao

Chỉ review và regression preparation. Chưa sửa `src/`, `tests/`, `client/` cho MFA vì thiếu quyết định bắt buộc, không đáp ứng implementation DoD. Không mark UC complete, không merge/deploy, không Ready chỉ vì baseline CI xanh. Cần owner duyệt D01–D07 và phối hợp PR UC-28; recheck main/PR head trước khi tiếp tục. Kết quả CI phải lấy từ head cuối, ghi actual results riêng; không coi matrix này là test đã chạy.
