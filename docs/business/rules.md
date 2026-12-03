# Business Rules — target

ID giữ theo phân tích trước; các rule dưới đây là đề xuất sản phẩm, không phải AIO internals. Starter chỉ thực hiện subset; xem traceability.

## Account & identity

| ID | Quy tắc |
|---|---|
| BR-001 | Email normalized duy nhất, constraint DB; đăng nhập qua Identity. |
| BR-002 | Account bị khóa/vô hiệu không được thực hiện hành động xác thực. |
| BR-003 | Guest chỉ preview, không lưu tiến độ account. |
| BR-004 | Account có nhiều role. |
| BR-005 | Chỉ quyền phù hợp mới được xem dữ liệu riêng tư. |
| BR-006 | User cập nhật profile/preferences của mình. |
| BR-007 | Đồng ý trước khi gửi nội dung cá nhân sang AI bên ngoài. |

## Content

| ID | Quy tắc |
|---|---|
| BR-008 | Target course phải có ≥1 section và ≥1 lesson; starter tối giản ≥1 lesson trước submit. Bài thêm không chỉ section vào section mặc định "Bài học" (tự tạo khi cần; migration tạo sẵn cho version đã có bài). |
| BR-009 | Lesson thuộc đúng một section của cùng course version; position liên tục 1..n trong mỗi section; section có position liên tục 1..n trong version. Không xóa section/lesson trong UC-19. |
| BR-010 | Course có title và level bắt buộc; Summary (≤2000 ký tự) và Objective (≤1000 ký tự) tùy chọn; Topics tối đa 3, khác nhau, chỉ từ danh sách có sẵn. Lesson có trình độ, mục tiêu và loại nội dung. |
| BR-011 | Exercise phải hợp lệ theo schema và có evaluator/đáp án nếu bắt buộc. Ba loại UC-20: mcq (≥2 lựa chọn, ≥1 đáp án đúng thuộc options), fill-blank (prompt có ≥1 blank `___`, đáp án cho đủ blank), typing (có đáp án mẫu). Points 1–100 (mặc định 1); required mặc định có; feedback tùy chọn ≤2000. Bài là danh sách block theo thứ tự; instruction block chứa text, exercise block chứa prompt và gắn một exercise (evaluator version ghim lúc tạo). Đáp án đúng không lộ trong API học. |
| BR-012 | Catalog chỉ Published, đã được approve. |
| BR-013 | Teacher chỉ sửa nội dung thuộc quyền sở hữu/phạm vi được cấp; chỉ Admin phân công Teacher vào course khác. |
| BR-014 | Sửa nội dung Published phải tạo version mới; snapshot cũ bất biến. |
| BR-015 | Version mới phải qua review trước khi thay thế publication. |
| BR-016 | Không hard-delete content có lịch sử học; archive hoặc unpublish. |
| BR-017 | Teacher biên soạn xác nhận quyền sử dụng nội dung/media. |
| BR-018 | Admin không tự duyệt nội dung mình tạo/cộng tác. |

## Learning

| ID | Quy tắc |
|---|---|
| BR-019 | Enroll version trước khi lưu session/progress; preview không tạo progress. |
| BR-020 | Session gắn learner, enrollment, lesson version, exercise snapshot. |
| BR-021 | Submission gắn session/exercise và idempotency key. |
| BR-022 | Complete khi mọi required activity đã hoàn tất. |
| BR-023 | Completed độc lập Passed. |
| BR-024 | Pass threshold mặc định 80%; Teacher có quyền trong phạm vi khóa học được cấp được cấu hình ở course version hoặc lesson khi còn được phép chỉnh sửa. Ưu tiên lesson > course version > mặc định global; pin effective threshold trong session; điểm = earned/max × 100, không làm tròn trước so sánh; max=0 thì Passed NULL. |
| BR-025 | Cho phép học lại, lưu lịch sử session riêng; tối đa một Active/Paused session trên mỗi enrollment+lesson; trong session tính điểm theo lần trả lời hợp lệ cuối cùng của từng exercise. |
| BR-026 | Không hồi tố điểm khi sửa version/đáp án. |
| BR-027 | Chỉ tính active study interval; sau 120 giây không có tương tác học hợp lệ, tự Pause và ngừng tính thời gian; giữ câu trả lời, resume có chủ ý; không tin thời lượng client. |
| BR-028 | Commit kết quả/progress trước success. |
| BR-029 | Retry cùng key không tạo thêm kết quả/XP; khác payload cùng key → 409. |

## Retention

| ID | Quy tắc |
|---|---|
| BR-030 | Kho từ thuộc learner. |
| BR-031 | Unique learner + entry/sense. |
| BR-032 | Lịch ôn riêng mỗi learner entry. |
| BR-033 | Rating quyết định lịch tiếp theo theo policy version. |
| BR-034 | Từ thuộc vẫn ôn tiếp. |
| BR-035 | Cho phép ôn trước hạn; không thưởng XP due cho early review. |
| BR-036 | Complete bài có thể thêm entry đã cấu hình, không trùng. |

## Engagement

| ID | Quy tắc |
|---|---|
| BR-037 | Chỉ activity học hợp lệ có XP. |
| BR-038 | First completion XP chỉ một lần theo logical lesson + learner, không farm version mới. |
| BR-039 | Backend tính XP; ledger unique source. |
| BR-040 | Streak tăng tối đa một lần mỗi ngày học. |
| BR-041 | Study day theo timezone IANA profile; không hồi tố khi đổi timezone. |
| BR-042 | Bỏ lỡ một ngày reset; check-in đơn thuần không phải study day. |
| BR-043 | Mọi learner đủ điều kiện tham gia leaderboard theo ngày/tuần/tháng/toàn thời gian; reset theo Asia/Ho_Chi_Minh, mặc định hiển thị tên; được ẩn danh khi không muốn lộ tên thật. Ẩn danh không đổi XP/rank. Không công khai email/ID nội bộ. |
| BR-044 | Gian lận có thể bị loại khỏi leaderboard với audit. |

## Governance

| ID | Quy tắc |
|---|---|
| BR-045 | Teacher permission phải được cấp trước submit; Learner xin làm đối tác Teacher qua form trong Settings, đăng ký không tự cấp quyền. |
| BR-046 | Admin trả lại nội dung phải có lý do. |
| BR-047 | Không sửa version InReview. |
| BR-048 | Chỉ learner đã enroll được review course. |
| BR-049 | Một review/learner/course, cập nhật được. |
| BR-050 | Report có trạng thái, assignee và outcome. |
| BR-051 | Unpublish/moderation ghi audit. |
| BR-052 | Teacher chỉ xem analytics tổng hợp nội dung thuộc phạm vi được cấp; không lộ dữ liệu riêng tư. |

## AI — future architecture only, chưa triển khai M0–M7

Các BR-053–059 cho AI là hợp đồng dự kiến khi tích hợp được duyệt sau này; không yêu cầu provider, runtime hay migration AI hiện tại. BR-059 deterministic grading vẫn áp dụng ngay cho đáp án xác định.

| ID | Quy tắc |
|---|---|
| BR-053 | AI-generated content qua kiểm tra con người trước publish. |
| BR-054 | AI feedback ghi rõ tự động, rubric và model/policy version. |
| BR-055 | AI không đổi đáp án published. |
| BR-056 | Quota/rate limit cấu hình server. |
| BR-057 | Lỗi AI không tự chấm sai; pending/retry hoặc alternative. |
| BR-058 | Minimize PII, không ghi prompt chứa secret vào log. |
| BR-059 | Đáp án xác định chấm deterministic, không LLM. |

## Authorization rules
| ID | Quy tắc |
|---|---|
| AUTH-001 | Account nhiều role |
| AUTH-002 | Role chứa nhiều permission |
| AUTH-003 | Effective grants là union của role active; không explicit deny trong MVP |
| AUTH-004 | Default deny |
| AUTH-005 | Chỉ roles.manage mới sửa role; roles.assign mới cấp role |
| AUTH-006 | Không tự nâng quyền; chỉ cấp tập quyền nằm trong grantable scope; không tự sửa role của mình theo hướng tăng quyền |
| AUTH-007 | Không xóa/vô hiệu Super Admin cuối cùng; kiểm tra atomically cùng thay đổi |
| AUTH-008 | Ghi audit các thay đổi quyền |
| AUTH-009 | Thu hồi quyền có hiệu lực từ request kế tiếp; kiểm tra DB/cached version có invalidation |
| AUTH-010 | Ownership và resource eligibility riêng biệt với permission |
| AUTH-011 | Không tự approve/reject nội dung mình biên soạn, kể cả multi-role |
| AUTH-012 | Frontend hide chỉ UX; backend bắt buộc check |

## Chính sách đã duyệt một phần và đề xuất cần nghiệm thu

Ngày 03/12/2026: chủ dự án duyệt threshold mặc định 80% kèm override course/lesson của Teacher, các mức XP và idle cap 120 giây. Review lần 2 xác nhận Teacher là actor riêng biệt với Creator, one open session per lesson, auto-pause, latest attempt, mandatory leaderboard với anonymity và AI architecture-only. Review lần 3: Teacher role riêng có quyền tạo/sở hữu khóa học; Admin phân công Teacher; Learner xin làm đối tác Teacher trong Settings. Hai nhóm target: Learner/Teacher và Admin dynamic RBAC. Creator là authoring responsibility, M0 Creator legacy (diễn giải từ yêu cầu mới). Form fields và Admin approval đã duyệt ở partnership review; review criteria và exact permission codes còn cần duyệt; không tự cấp quyền. Leaderboard UTC+7, ShowName mặc định; SRS 7 stages đã duyệt. Các policy khác vẫn cần duyệt; xem [database policy review](../architecture/database/policies-rollout.md).
- SRS (đã duyệt review 3) stages 0–6: 1, 3, 7, 14, 30, 60, 90 ngày. Again → stage 0, due +10 phút; Hard → -1 (min 0), Good → +1, Easy → +2 (max 6). Dùng thời gian server UTC, lưu rating và policy version. Một review request idempotent. Không khẳng định là FSRS.
- XP (mức điểm đã duyệt 03/12/2026): first lesson complete 20, first perfect +10, due successful review 2, first daily goal 15, first section 50. No XP cho mở app/điểm danh. Unique source key trong ledger. Điều kiện chi tiết và logical section identity cần chốt trước khi code.
- Typing normalization mặc định trim, collapse whitespace, Unicode NFC, tùy bài case/punctuation; không bỏ dấu/đổi nghĩa tùy tiện. Hint/reveal ghi cờ; scoring formula cần chốt từng loại. Trắc nghiệm dùng option ID, không gửi đáp án trước submission.
- Content publication: submit khóa editing; return mở lại, lưu reason; approve chưa public; publish riêng. Version cũ đang học giữ snapshot; gỡ khẩn cấp vi phạm có thể chặn session mới và cần policy riêng cho session đang học.

### Teacher partnership — target bổ sung

Learner nộp form trong Settings. Teacher là role người dùng cuối riêng, Admin là nhóm quản lý nền tảng với quyền linh động. Teacher được tự tạo/sở hữu course, Admin có quyền phân công Teacher vào course khác. Admin có permission duyệt/từ chối hồ sơ. Form gồm họ tên, giới thiệu, kinh nghiệm giảng dạy, lý do, trình độ/chứng chỉ; hồ sơ bị từ chối được chỉnh sửa/gửi lại. Approve cấp tài khoản Teacher riêng và gửi thông báo in-app, mail mở rộng sau; Teacher login vào workspace riêng hoàn toàn với Learner. Giữ nguyên tài khoản Learner gốc, role, quyền đăng nhập, lịch sử học, XP và thông báo (đã duyệt). Teacher đăng nhập bằng username duy nhất hệ thống cấp, tự đặt mật khẩu khi kích hoạt (đã duyệt). Không gửi password qua thông báo; đề xuất activation một lần; revoke/recovery/TTL và định dạng username còn chờ xác nhận. Không cấp quyền chỉ vì submit form; không tạo quyền Admin hoặc tự approve content.

### UC-01 — owner-approved registration policy (03/12/2026)

Guest đăng ký chỉ tạo Learner, email và password/confirmation bắt buộc, display name tùy chọn (không phải họ tên pháp lý). Password 8–128 ký tự, uppercase/lowercase/digit/special; confirm phải khớp. Email unique normalized, xác thực bằng link 24h trước login; resend generic để tránh enumeration. SMTP cấu hình linh động, Mailpit local. Không cấp Teacher/Admin từ đăng ký. Không tự tạo profile onboarding; không gửi credentials hoặc token vào log. Xem [UC-01 notes](../delivery/uc01-registration.md).

### UC-02 — chính sách đăng nhập/khôi phục đã duyệt (03/12/2026)

- Kế thừa xác thực email 24 giờ UC-01; chưa xác thực không login. Email account active, không suspend/lockout; lỗi credential chung 401. 5 lần sai khóa 15 phút (Identity baseline).
- Remember Me mặc định tắt; ticket cố định 8 giờ, cookie session; nếu bật ticket 30 ngày, cookie persistent. Không sliding renewal. SecurityStamp kiểm tra tại mỗi request đã xác thực; quyền vẫn đọc DB như AUTH-009. Logout xóa cookie thiết bị hiện tại; reset thu hồi tất cả phiên cũ từ request tiếp theo, không auto-login.
- Forgot Password trả 204 chung cho email hợp lệ; chỉ account email đã xác thực, eligible (không Teacher, không suspended/pending activation) nhận link 30 phút; throttle 3/15 phút/IP và theo account, single-process baseline. Reset dùng Identity token purpose riêng, một lần thành công; mật khẩu UC-01; hash/stamp atomic, không đổi grants, suspension, learning data hay account liên kết. SMTP gửi thông báo đổi mật khẩu sau commit. Không raw password/token trong log hoặc storage ngoài hash.
- Teacher username login/recovery riêng ở Teacher Partnership; management account recovery/MFA và pre-account-takeover/distributed limits còn public gate. Auth Modal dùng chung đăng ký/đăng nhập/forgot/resend; link email có route riêng.

### UC-03 — owner-approved

Onboarding bắt buộc trước học, CEFR tự chọn A1–C2; một goal preset/custom ≤500, accent US/UK/null, 15 phút mặc định UI (5–180), IANA timezone browser + editable, ShowName mặc định hoặc Anonymous và alias ≤40. Legacy confirmed email eligible không đổi grants. Placement Test tổng quát chừa extension, chưa sinh score. Không auto backfill profile. Goal/timezone không hồi tố lịch sử. Privacy không đổi XP/rank. [UC-03 notes](../delivery/uc03-learning-profile.md).
