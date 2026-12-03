# Use Cases

Precondition, main flow, alternate/exception, postcondition (trạng thái cuối main flow) và trace ID. User = account authenticated. Admin thực hiện review theo quyền, không có actor Reviewer.

## UC-01 — Đăng ký
**Actor:** Guest. **Trigger:** actor chọn đăng ký. **Preconditions:** Email/password/confirm password hợp lệ; display name tùy chọn.

**Main flow / success outcome:** Tạo Identity account + Learner Role + AccountState atomically; tên hiển thị tùy chọn. SMTP gửi link xác thực 24h sau commit; xác thực thành công trước khi đăng nhập UC-02.

**Exceptions / alternate:** Email trùng trả phản hồi chung không tiết lộ account; invalid input trả 400. Lỗi DB rollback; lỗi SMTP giữ account chưa xác thực, cho gửi lại link. CSRF và rate limit bắt buộc. **Rules:** BR-001–004.

## UC-02 — Đăng nhập
**Actor:** Guest/User (email account). **Trigger:** đăng nhập hoặc quên mật khẩu. **Preconditions:** account có email đã xác thực, active, không suspend/lockout khi đăng nhập; Teacher username login/recovery thuộc Teacher Partnership.

**Main flow / success outcome:** Identity kiểm tra credentials; cookie HttpOnly/SameSite=Lax, 8 giờ hoặc 30 ngày nếu Remember Me (mặc định tắt), thời hạn cố định. Logout xóa cookie hiện tại. Kiểm tra SecurityStamp và account state ở request xác thực kế tiếp. Email chưa xác thực dùng resend của UC-01.

**Recovery:** email hợp lệ nhận 204 chung; account đủ điều kiện nhận reset link 30 phút. Reset token được bind user/purpose/stamp; nhập mật khẩu mới + xác nhận theo UC-01; một lần thành công, cập nhật hash/stamp atomically, tất cả phiên cũ mất hiệu lực ở request kế tiếp; gửi email thông báo sau commit, không auto login.

**Exceptions / alternate:** Sai credentials/lockout/unconfirmed/suspended → 401 chung; token sai/hết hạn/đã dùng → 400; IP throttled → 429; account throttled không tiết lộ existence (204). SMTP lỗi không rollback password đã đổi; có thể yêu cầu link mới. CSRF bắt buộc. **Rules:** BR-001–004, AUTH-009/012.

## UC-03 — Thiết lập profile
**Actor:** Learner. **Trigger:** actor chọn thiết lập profile. **Preconditions:** Đã đăng nhập.

**Main flow / success outcome:** Onboarding bắt buộc trước ghi danh/học; tự chọn CEFR A1–C2, goal preset/custom, accent US/UK/null, default 15 phút (5–180), IANA timezone từ browser (chuẩn hóa alias; nếu không ánh xạ được thì bắt buộc chọn), ShowName/Anonymous và alias tùy chọn. Lưu hồ sơ, sửa trong Settings. Placement Test là extension chưa triển khai, không sinh kết quả giả. Guest/Learner catalog và preview không bị khóa kể cả trước onboarding; bấm ghi danh chuyển đến wizard, hoàn tất rồi chủ động ghi danh lại. Legacy management không bị khóa.

**Exceptions / alternate:** Input invalid → 400; incomplete profile → 403 khi ghi danh; revision/account conflict → 409, không partial commit. **Rules:** BR-005–007, BR-041/043.

## UC-04 — Khám phá khóa học
**Actor:** Guest/Learner. **Trigger:** actor chọn khám phá khóa học. **Preconditions:** Catalog khả dụng.

**Main flow / success outcome:** Lọc level/topic; chỉ Published; preview. Không yêu cầu LearningProfile để khám phá hoặc xem trước.

**Exceptions / alternate:** Empty/error state. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-012.

## UC-05 — Enroll
**Actor:** Learner. **Trigger:** actor chọn enroll. **Preconditions:** Version published, quyền truy cập.

**Main flow / success outcome:** Tạo unique enrollment version.

**Exceptions / alternate:** Retry trả enrollment hiện tại. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-019.

## UC-06 — Bắt đầu bài
**Actor:** Learner. **Trigger:** actor chọn bắt đầu bài. **Preconditions:** Enrollment và lesson hợp lệ.

**Main flow / success outcome:** Chọn mode, tạo session snapshot; hiển thị activity đầu.

**Exceptions / alternate:** Resume session cũ hoặc tạo mới có chủ ý. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-019–020.

## UC-07 — Trả lời câu hỏi
**Actor:** Learner. **Trigger:** actor chọn trả lời câu hỏi. **Preconditions:** Session active, exercise thuộc snapshot.

**Main flow / success outcome:** Validate answer, chấm đáp án xác định bằng evaluator deterministic (BR-059), ghi submission, trả feedback; không phụ thuộc AI.

**Exceptions / alternate:** Stale/duplicate key xử lý. Pending assessment do AI chỉ là thiết kế tương lai của UC-16, không thuộc M0–M7. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-021,059.

## UC-08 — Hoàn thành bài
**Actor:** Learner. **Trigger:** actor chọn hoàn thành bài. **Preconditions:** Session có mọi required activity.

**Main flow / success outcome:** Tính score, commit result/progress, event XP/SRS.

**Exceptions / alternate:** Thiếu activity → conflict; retry trả kết quả cũ. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-022–029.

## UC-09 — Tiếp tục bài
**Actor:** Learner. **Trigger:** actor chọn tiếp tục bài. **Preconditions:** Session paused/in progress.

**Main flow / success outcome:** Khôi phục cursor, submissions/settings.

**Exceptions / alternate:** Snapshot bị gỡ khẩn cấp → thông báo. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-020,025.

## UC-10 — Học từ vựng
**Actor:** Learner. **Trigger:** actor chọn học từ vựng. **Preconditions:** Có word entry hợp lệ.

**Main flow / success outcome:** Xem nghĩa/IPA/audio, recall, thêm kho.

**Exceptions / alternate:** Entry đã có → không trùng. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-030–036.

## UC-11 — Ôn từ đến hạn
**Actor:** Learner. **Trigger:** actor chọn ôn từ đến hạn. **Preconditions:** Kho cá nhân.

**Main flow / success outcome:** Lấy due, đánh giá, rate, reschedule, log.

**Exceptions / alternate:** Empty; duplicate không cập nhật hai lần. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-030–035.

## UC-12 — Tra từ điển
**Actor:** Learner. **Trigger:** actor chọn tra từ điển. **Preconditions:** Query hợp lệ.

**Main flow / success outcome:** Search entry/sense, audio, save.

**Exceptions / alternate:** Không tìm thấy; nguồn/license. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-017,030.

## UC-13 — Xem tiến độ
**Actor:** Learner. **Trigger:** actor chọn xem tiến độ. **Preconditions:** Đã đăng nhập.

**Main flow / success outcome:** Đọc progress snapshot, score, activity.

**Exceptions / alternate:** Không có dữ liệu → empty. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-005,026.

## UC-14 — Đặt mục tiêu
**Actor:** Learner. **Trigger:** actor chọn đặt mục tiêu. **Preconditions:** Profile tồn tại.

**Main flow / success outcome:** Đặt daily minutes; timezone.

**Exceptions / alternate:** Invalid range → 400. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-006,041.

## UC-15 — Check-in/thành tích
**Actor:** Learner. **Trigger:** actor chọn check-in/thành tích. **Preconditions:** Đã đăng nhập.

**Main flow / success outcome:** Hiện XP/streak; check-in không thưởng XP.

**Exceptions / alternate:** Duplicate day không tăng. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-037–044.

## UC-16 — AI hỗ trợ
**Trạng thái: Hoãn (M0–M7), chỉ thiết kế kiến trúc tương lai.** Theo [P-12 và quyết định AI](../architecture/database/policies-rollout.md#54-ai--deferred-architecture-only-approved), FR-11 không có runtime trong các mốc hiện tại. Không triển khai provider/model SDK, migration/table, endpoint, worker/job, quota/consent AI hoặc UI AI; không tạo port giả định. Chỉ xem xét sau phê duyệt riêng. UC-07 và mọi đáp án xác định vẫn dùng evaluator deterministic, không LLM (BR-059).

**Actor / trigger / preconditions (tương lai):** Learner chọn AI hỗ trợ; cần consent theo purpose và quota đã được duyệt.

**Main flow / success outcome (tương lai):** Gửi tối thiểu dữ liệu; trả feedback có nhãn AI, rubric và model/policy version. Nội dung do AI tạo cần human review trước publish; không đổi đáp án published.

**Exceptions / alternate (tương lai):** Timeout/pending/retry hoặc alternative, không tự chấm sai; không commit trạng thái dở dang. **Rules:** BR-053–058 hoãn tích hợp; BR-059 áp dụng hiện tại.

## UC-17 — Review/report
**Actor:** Learner. **Trigger:** actor chọn review/report. **Preconditions:** Enroll để review.

**Main flow / success outcome:** Upsert rating; report có reason.

**Exceptions / alternate:** Không enroll → deny; abuse rate-limit. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-048–052.

## UC-18 — Tạo course
**Actor:** Creator. **Trigger:** actor chọn tạo course. **Preconditions:** content.create.

**Main flow / success outcome:** Tạo course identity + draft version với title và level bắt buộc; Summary (≤2000 ký tự) và Objective (≤1000 ký tự) tùy chọn, để trống thì lưu null; Topics tối đa 3, khác nhau, chỉ chọn từ danh sách có sẵn (grammar, vocabulary, speaking, listening, reading, writing, pronunciation, travel).

**Exceptions / alternate:** Invalid title/level → 400; topic không có trong danh sách, trùng topic hoặc quá 3 topic → 400 (`content.invalid_topic`). Khi lỗi không commit trạng thái dở dang. **Rules:** BR-010,013.

## UC-19 — Tổ chức section/lesson
**Actor:** Creator. **Trigger:** actor chọn tổ chức section/lesson. **Preconditions:** Owner + draft (Draft/ChangesRequested).

**Main flow / success outcome:** Thêm section (title bắt buộc ≤160 ký tự, objective tùy chọn ≤1000 ký tự); đổi tên/mục tiêu section; thêm bài vào một section; sửa title/instruction của bài; reorder section trong version và reorder bài trong section bằng danh sách id đã xếp (server gán lại position 1..n); chuyển bài sang section khác (kèm vị trí mới, bỏ trống = cuối section đích). Bài thêm không chỉ section vào section mặc định "Bài học" (tự tạo khi cần; migration tạo sẵn cho version đã có bài). Position liên tục 1..n trong mỗi version (section) và trong mỗi section (bài).

**Exceptions / alternate:** Version InReview/Approved/Published → 409 `content.not_editable`; section/bài không tồn tại → 404 `content.not_found`; danh sách reorder thiếu/thừa/trùng id → 400 `content.invalid_order`; vị trí chuyển ngoài khoảng → 400 `content.invalid_position`; revision cũ → 409 `content.stale_revision`. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-008–009,047.

## UC-20 — Tạo exercise
**Actor:** Creator. **Trigger:** actor chọn tạo exercise hoặc đoạn text trong một bài. **Preconditions:** Owner + draft (ChangesRequested cũng sửa được).

**Main flow / success outcome:** Bài gồm các block theo thứ tự: instruction block chứa text, exercise block chứa prompt và gắn một exercise. Tạo instruction block: nhập text (≤4000) → thêm vào cuối bài. Tạo exercise: chọn type (mcq, fill-blank, typing), nhập prompt theo schema của type, đáp án, feedback (tùy chọn, ≤2000), points (1–100, mặc định 1), required (mặc định có); hệ thống validate schema → tạo exercise block cuối bài + exercise (evaluator version ghim theo type, vd `mcq/1`) → trả về course kèm blocks để Studio preview (xem như learner: ẩn đáp án; creator vẫn xem được đáp án trong Studio). Lesson mới tạo luôn có instruction block đầu tiên từ instruction; instruction cũ (cột đơn) đã chuyển thành block đầu tiên bằng migration, cột cũ bỏ.

**Exceptions / alternate:** Invalid schema (MCQ <2 lựa chọn, đáp án đúng không thuộc options, fill-blank thiếu blank hoặc đáp án không đủ số blank, typing thiếu đáp án mẫu; type lạ; points ngoài 1–100) → 400 `content.invalid_exercise`, không lưu. Lesson không tồn tại → 404 `content.not_found`. Version khóa (InReview trở đi) → conflict. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-011.

## UC-21 — Quản lý media
**Actor:** Creator. **Trigger:** actor chọn quản lý media. **Preconditions:** Owner/rights.

**Main flow / success outcome:** Upload, validate type/size/license, attach.

**Exceptions / alternate:** Quarantine hoặc lỗi upload. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-017.

## UC-22 — Preview
**Actor:** Creator. **Trigger:** actor chọn preview. **Preconditions:** Owner/authorized.

**Main flow / success outcome:** Render draft bằng engine thật, không progress/XP.

**Exceptions / alternate:** Invalid block cảnh báo. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-011,037.

## UC-23 — Gửi xét duyệt
**Actor:** Creator. **Trigger:** actor chọn gửi xét duyệt. **Preconditions:** Owner, hợp lệ.

**Main flow / success outcome:** Chuyển InReview, tạo review request.

**Exceptions / alternate:** Thiếu content/đáp án → conflict. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-008,045,047.

## UC-24 — Cập nhật version
**Actor:** Creator. **Trigger:** actor chọn cập nhật version. **Preconditions:** Owner, Published exists.

**Main flow / success outcome:** Clone snapshot mới, duyệt lại, giữ history.

**Exceptions / alternate:** Không overwrite version cũ. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-014–016.

## UC-25 — Analytics
**Actor:** Creator. **Trigger:** actor chọn analytics. **Preconditions:** Owner.

**Main flow / success outcome:** Aggregate completion/error rate theo version.

**Exceptions / alternate:** Không lộ PII; empty cohort. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-052.

## UC-26 — Kiểm tra nội dung
**Actor:** Admin. **Trigger:** actor chọn kiểm tra nội dung. **Preconditions:** admin.access + content.review.

**Main flow / success outcome:** Xem hàng chờ, nội dung/version; assignment nếu có.

**Exceptions / alternate:** Không được sửa trực tiếp. Khi lỗi không commit trạng thái dở dang. **Rules:** AUTH-010–011.

## UC-27 — Duyệt/trả lại/xuất bản
**Actor:** Admin. **Trigger:** actor chọn duyệt/trả lại/xuất bản. **Preconditions:** Permission tương ứng, không self-review.

**Main flow / success outcome:** Approve hoặc return reason; publish sau approve.

**Exceptions / alternate:** Stale/self-review/invalid state → conflict. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-012,018,046.

## UC-28 — Quản lý role/user
**Actor:** Admin. **Trigger:** actor chọn quản lý role/user. **Preconditions:** roles.manage/assign hoặc users.*.

**Main flow / success outcome:** Create/edit role, assign/revoke, suspend; audit.

**Exceptions / alternate:** Escalation hoặc last super admin → deny. Khi lỗi không commit trạng thái dở dang. **Rules:** AUTH-005–009.

## UC-29 — Xử lý report
**Actor:** Admin. **Trigger:** actor chọn xử lý report. **Preconditions:** reports.resolve.

**Main flow / success outcome:** Assign, investigate, resolve/dismiss, audit/unpublish nếu quyền.

**Exceptions / alternate:** Reason required; concurrent update. Khi lỗi không commit trạng thái dở dang. **Rules:** BR-050–051.

## UC-30 — Cấu hình/thống kê
**Actor:** Admin. **Trigger:** actor chọn cấu hình/thống kê. **Preconditions:** system.configure/analytics.read.

**Main flow / success outcome:** Đọc thống kê, chỉnh policy versioned; audit.

**Exceptions / alternate:** Không quyền → deny. Khi lỗi không commit trạng thái dở dang. **Rules:** AUTH-004,008.
