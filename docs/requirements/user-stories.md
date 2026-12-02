# User Stories & Acceptance Criteria

Mỗi dòng có dạng Là [actor], tôi muốn [capability], để [value]. AC dùng Given actor/ownership phù hợp; When thực hiện hành động; Then outcomes dưới đây. Chi tiết failure ở UC và test plan.

| ID | Actor | Want | Value | Acceptance criteria |
|---|---|---|---|---|
| US-01 | Learner | chọn trình độ | nhận nội dung phù hợp | Profile valid A1–C2; save/reload; invalid reject |
| US-02 | Learner | đặt mục tiêu ngày | duy trì thói quen | Minutes range 5–180; timezone valid; update persists |
| US-03 | Learner | biết nên học gì tiếp | không mất định hướng | Due review và unfinished lesson ưu tiên; empty state |
| US-04 | Learner | resume bài | không mất công học lại | Resume cursor/version; prior answers intact |
| US-05 | Learner | gõ câu | nhớ cấu trúc | Correct normalized answer passes; wrong highlights; original preserved |
| US-06 | Learner | nghe mẫu | học phát âm | Play/pause/speed; missing audio fallback |
| US-07 | Learner | nhận phản hồi ngay | hiểu lỗi | Correct/incorrect feedback; retry key dedup; reveal tracked |
| US-08 | Learner | xem giải thích | hiểu đáp án | Explanation after submit; no answer leak pre-submit |
| US-09 | Learner | đổi độ khó | học phù hợp | Mode snapshot; settings change next session |
| US-10 | Learner | lưu từ | ôn lại | Unique user/entry; another user denied |
| US-11 | Learner | xem từ đến hạn | không quên | due <= server now; sorted; empty state |
| US-12 | Learner | ghi nhận mức nhớ | lịch ôn phù hợp | Rating updates stage and due; duplicate unchanged |
| US-13 | Learner | xem từ thường sai | tập trung ôn | Own attempts only; deterministic sort |
| US-14 | Learner | xem tiến độ | biết đã đi bao xa | Completed vs passed; pinned version |
| US-15 | Learner | xem streak | duy trì thói quen | Once per valid study day; gap resets |
| US-16 | Learner | nhận XP | có động lực | Server ledger, retry no duplicate |
| US-17 | Learner | ẩn thành tích | bảo vệ riêng tư | Anonymous display hides identity without removing rank/XP; learner participation mandatory (eligible accounts) |
| US-18 | Creator | tạo khóa học no-code | chia sẻ chuyên môn | Granted Creator creates valid draft; learner denied |
| US-19 | Creator | sắp xếp chương/bài | tổ chức nội dung | Unique order, owner only, locked version denied |
| US-20 | Creator | chọn exercise template | tạo bài nhanh | Schema validates per type; invalid answer rejected |
| US-21 | Creator | tái sử dụng học liệu | tiết kiệm thời gian | Copy/reference explicit; published snapshot unchanged |
| US-22 | Creator | preview như Learner | kiểm tra trải nghiệm | No XP/progress; same renderer |
| US-23 | Creator | gửi duyệt | đưa học liệu lên catalog | Valid → InReview; empty/invalid denied; locked editing |
| US-24 | Creator | xem lý do trả lại | sửa học liệu | Reason required and visible to owner; resubmit allowed |
| US-25 | Creator | xem câu sai nhiều | cải thiện bài | Aggregate per version; no learner identity |
| US-26 | Admin | xem hàng chờ | kiểm duyệt | Requires admin.access + content.review; only appropriate states |
| US-27 | Admin | trả lại hoặc duyệt | bảo đảm chất lượng | Reason on return; no self-review; approve then publish; stale 409 |
| US-28 | Admin | quản lý quyền | bảo vệ hệ thống | No escalation; last super admin; audit; next request revoke |
| US-29 | Admin | xử lý báo cáo | duy trì chất lượng | Permission, status, reason and audit |
| US-30 | Admin | xem AI usage | kiểm soát chi phí | Deferred AI integration: future quota enforced; stats no PII; provider errors handled |

Review 03/12/2026: Teacher actor separate from Creator; Teacher threshold override scoped to course/lesson, assignment/capabilities pending. One open session per enrollment+lesson, auto-pause after 120s, latest valid answer determines exercise result; leaderboard daily/weekly/monthly/all-time. AI stories are future design only.

Review 3 target: Teacher role owns/creates courses, Admin assigns additional courses; Learner applies via Settings. Proposed acceptance: submitting form does not grant Teacher, authorized approval grants on separate Teacher account, rejection grants nothing, duplicate pending rejected; exact form/approval criteria pending. Leaderboard UTC+7, ShowName default; SRS 7 stages approved.

Teacher Partnership review: authorized Admin approves/rejects; applicant may edit/reapply after rejection. Form: full name, bio, teaching experience, motivation, qualification/certification. Approve provisions a distinct Teacher login/role only and sends in-app notification to original Learner; email future. Teacher workspace/API isolated, no automatic role switch. Approved: retain original Learner account unchanged; separate Teacher login uses a unique system-generated username, password self-set at activation. Proposed activation implementation, expiry/reissue and recovery remain pending. No source/runtime migration implied.
