# PRD — EStudy

## Product vision
Nền tảng học tiếng Anh tương tác giúp người học tự định hướng, thực hành, nhận phản hồi, ôn lại kiến thức; đồng thời cho giáo viên/creator biến nội dung thành bài học tương tác mà không cần code. Hai nhóm tạo/tiêu thụ nội dung và một nhóm quản trị. Không lấy thương hiệu hoặc học liệu độc quyền của sản phẩm tham chiếu.

## Problem statement
Learner sử dụng nhiều nguồn rời rạc, không biết học tiếp gì, thiếu phản hồi và ôn tập. Creator có kiến thức nhưng khó tạo học liệu tương tác hoặc hiểu câu nào học viên gặp khó. Admin cần kiểm duyệt và vận hành với quyền hạn giới hạn, audit rõ ràng.

## Actors / persona (giả thuyết)
- Guest: người chưa có tài khoản, xem catalog và preview có giới hạn.
- Learner: sinh viên/người đi làm, A1–B2 ban đầu, học theo thời lượng 10–30 phút mỗi ngày.
- Teacher: role riêng, người dùng cuối, được tự tạo/sở hữu khóa học, biên soạn học liệu, cấu hình threshold và được Admin phân công khóa học khác. Learner xin làm đối tác Teacher qua Settings. Creator là trách nhiệm authoring (M0 legacy role), không phải nhóm end-user riêng trong target.
- Admin: nhân sự nội dung/vận hành có permission riêng; không có actor Reviewer độc lập.
Một account có nhiều role; quyền Teacher/Admin không tự cấp. Không thiết kế theo lớp học trường học/tenant trong MVP.

## Objectives
OBJ-01 tập trung công cụ học; OBJ-02 lộ trình; OBJ-03 ghi nhớ; OBJ-04 phản hồi/tiến độ; OBJ-05 thói quen; OBJ-06 no-code authoring; OBJ-07 mở rộng catalog; OBJ-08 quản trị chất lượng.

## Value loop
Khám phá → enroll → practice → feedback → progress / vocabulary → review → recommend. Creator tạo → xem trước → submit → Admin kiểm duyệt → publish → Learner học → analytics → cải tiến phiên bản.

## MoSCoW (target)
Must: Identity/RBAC, onboarding, catalog/enrollment, course builder/section/lesson/block, workflow duyệt, typing/MCQ/fill blank, session/progress, kho từ/SRS, admin role management/audit, phiên bản xuất bản bất biến. Should: grammar rich text, daily plan, XP/streak, media audio, basic dictionary, analytics creator, tạo version mới. Could: IPA, video/subtitle, leaderboard, đánh giá khóa học. AI authoring/translation feedback deferred: architecture-only trong M0–M7. Won't: payment/revenue split, real-time chat, mobile native, marketplace thương mại, luyện thi đầy đủ. Starter thực thi một lát cắt nội dung đơn giản, không phải toàn bộ Must.

## Success metrics (đề xuất, chưa có dữ liệu)
Activation = số learner hoàn thành bài đầu trong 24h / đăng ký hợp lệ; retention D7 = learner có hoạt động học ngày 7 / cohort ngày 0; completion = enrollment hoàn tất / enrollment; review due completion = mục từ đến hạn được ôn / mục đến hạn; creator activation = creator gửi duyệt lần đầu / creator được cấp quyền; review SLA = median từ submit đến quyết định; question error rate = số lần sai / số lần trả lời hợp lệ. XP không phải thước đo khả năng tiếng Anh. Thu thập event tối thiểu, phân nhóm cohort và loại demo/bot. Mục tiêu định lượng cần baseline thực tế.

## Demo tiêu chí đạt
Hai account Creator/Admin khác nhau; khóa học được tạo, duyệt, xuất bản; learner tìm và học bài, chấm đúng quy tắc, tiến độ/XP/kho từ không trùng; ôn tập xếp lịch; creator xem thống kê tổng hợp. Tất cả deny path và lịch sử nội dung phải chứng minh được. Bản starter chỉ demo đến catalog.

Review 3: hai nhóm account target: Learner/Teacher sử dụng nền tảng, Admin quản lý với dynamic permissions. Teacher partnership application và Admin course assignment; form/review criteria pending. Leaderboard ngày/tuần/tháng/all-time theo Asia/Ho_Chi_Minh, ShowName mặc định, ẩn danh tùy chọn. SRS 7 stages approved.

Teacher Partnership review: authorized Admin approves/rejects; applicant may edit/reapply after rejection. Form: full name, bio, teaching experience, motivation, qualification/certification. Approve provisions a distinct Teacher login/role only and sends in-app notification to original Learner; email future. Teacher workspace/API isolated, no automatic role switch. Approved: retain original Learner account unchanged; separate Teacher login uses a unique system-generated username, password self-set at activation. Proposed activation implementation, expiry/reissue and recovery remain pending. No source/runtime migration implied.
