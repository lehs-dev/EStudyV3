# Từ vựng mẫu EStudy cho môi trường Development

Mười hai nghĩa và câu ví dụ trong `LocalDemoVocabulary.cs` được viết cho demo EStudy V3. Mã `EStudy-Authored-Development-Demo` ghi phạm vi sử dụng nội bộ của bộ mẫu. Dữ liệu lưu riêng thông tin nguồn, attribution và tham chiếu nội bộ tới nội dung trong repo. Không sử dụng bộ từ, bản dịch, ảnh hay âm thanh từ nguồn khảo sát. Bộ mẫu chỉ gồm văn bản.

Nhóm dưới đây hướng dẫn chọn nội dung theo trình độ. Trình độ và chủ đề là nhãn biên tập trong tài liệu, vì mô hình canonical sense hiện chưa lưu collection hoặc group.

| Trình độ | Chủ đề gợi ý | Mục từ |
|---|---|---|
| A1 | Đi lại và đời sống | station, ticket, book (sách), quiet |
| A2 | Di chuyển và dịch vụ | book (đặt trước), platform, receipt, on time |
| B1 | Sắp xếp lịch và di chuyển | confirm, reschedule, refund, transfer |

## Chạy trên máy phát triển

Trỏ `ConnectionStrings__StudyDb` tới SQL Server loopback và một database riêng có tên bắt đầu bằng `EStudyM0Demo`. Migrate database đó theo README, rồi chạy từ thư mục gốc:

```sh
dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http -- --seed-demo-vocabulary
```

Đăng ký hoặc đăng nhập Learner đã hoàn thành hồ sơ, mở **Từ vựng**, tìm `book` và chọn đúng nghĩa để thêm vào kho. Sau khi thêm, mục từ hiện trong **Ôn từ đến hạn** ở stage 0. Chạy lệnh lại giữ nguyên nội dung đã tồn tại, canonical ID và lịch ôn của Learner. Hai invocation đồng thời được tuần tự hóa trong SQL Server. Command chỉ thêm các nghĩa còn thiếu, không tạo tài khoản, thay đổi role hoặc ghi dữ liệu học.

## Kiểm chứng

Sau khi build Release và migrate DB cô lập mới, chạy với SQL Server và Mailpit local:

```sh
python3 tests/uc10_demo_seed.py --sql-container "$(docker compose ps -q sqlserver)" --database EStudyM0DemoVocabulary
```

Bộ test chạy seed Production để kiểm từ chối và chạy hai seed Development đồng thời. HTTP kiểm đúng 12 nghĩa, hai nghĩa riêng của `book`, nội dung audio để trống, evidence nội bộ và thao tác Add tự chọn. Sau khi chạy seed thêm lần nữa, kiểm giữ nguyên mục từ và trạng thái ôn qua restart API.

Kiểm chứng local trên `EStudyM0DemoVocabularyResume` đã migrate đủ. `python3 -B tests/uc10_demo_seed.py --sql-container <container> --database EStudyM0DemoVocabularyResume` đạt: Production bị từ chối, hai lần seed đồng thời chỉ tạo 12 nghĩa, hai nghĩa của `book` giữ ID khác nhau, và seed lại sau Add giữ schedule của Learner. Workflow retention chạy cùng ca kiểm trên DB riêng.
