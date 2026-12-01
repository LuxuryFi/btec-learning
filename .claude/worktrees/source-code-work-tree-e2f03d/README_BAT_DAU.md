# Learning with CTL – UI redesign + Full 10 Features / Admin & User Edition

**Phiên bản phát triển từ source Learning with CTL của bạn** (ASP.NET Core MVC, .NET 10, Identity + SQLite). Có 3 bài học gốc, 30 câu hỏi, và ngân hàng câu hỏi có thể sửa trong trang quản trị.

## Cách chạy lần đầu trên Windows

1. Cài **.NET 10 SDK** và Visual Studio hỗ trợ .NET 10. Máy phải có Internet để tải NuGet packages lần đầu.
2. Giải nén ZIP vào **một thư mục mới**. Không chép database SQLite cũ vào đây.
3. Nhấp đúp **`START_ACCESSLEARN.bat`**. Script chạy `dotnet restore`, `dotnet build` và `dotnet run --launch-profile http`.
4. Truy cập **http://localhost:5253**. Đăng ký tài khoản tại `/Account/Register` để thử quyền **User**.
5. Nếu muốn dùng Admin, trước tiên nhấp đúp **`SETUP_ADMIN.bat`**, nhập email và password mạnh do chính bạn đặt. Đóng ứng dụng nếu đang chạy, sau đó chạy lại `START_ACCESSLEARN.bat`.
6. Đăng nhập bằng email/password Admin. Truy cập `/Admin/Lessons` để thêm/sửa/xóa bài học, câu hỏi; `/Admin/FeedbackDashboard` để xem thống kê phản hồi; `/Admin/Users` để phân quyền.

**Lưu ý:** Giao diện được nâng cấp trong bản ZIP mới, phần cấu hình streak nằm trong Migration `AddLoginStreak`.

**Không có mật khẩu Admin mặc định trong mã nguồn.** Thiết lập Admin dùng .NET User Secrets trên máy của bạn và chỉ được áp dụng ở môi trường Development. Nếu bạn chỉ cấu hình email trùng với tài khoản đã đăng ký trước đó, chương trình sẽ cấp role Admin cho tài khoản đó khi chạy lại. Nếu cấu hình cả email và password, chương trình tạo một tài khoản Admin mới khi chưa có tài khoản trùng email.

## 10 chức năng hiện có

| # | Chức năng | Đường dẫn / kiểm thử |
|---|-----------|----------------------|
| 1 | Question Navigator | `/Learning/Details/1`, nhảy giữa các câu, lưu tạm câu trả lời |
| 2 | Detailed Answer Review | Sau Submit, viền xanh/đỏ và giải thích. Admin có thể nhập giải thích theo A/B/C/D |
| 3 | Learning Analytics | `/Learning/Insights`, kết quả theo câu hỏi + thời gian + điểm; `/Learning/MyLearning` |
| 4 | Personalized Learning | `/Learning/Recommendations`, ưu tiên bài chưa học và dưới 70% |
| 5 | Advanced Accessibility | Thanh công cụ A+/A−, tương phản cao, dark/reading mode, line spacing và Reduce Motion |
| 6 | Text-to-Speech | Nút `Read page` và nút đọc nội dung bài học (trình duyệt phải hỗ trợ Speech Synthesis) |
| 7 | Bookmarks & Notes | `/Learning/Bookmarks` và form lưu ghi chú trong từng bài |
| 8 | Achievements | `/Learning/Achievements`, huy hiệu dựa trên lịch sử quiz |
| 9 | Feedback Dashboard | `/Admin/FeedbackDashboard`, chỉ Admin, thống kê xếp hạng và nhóm từ khóa |
| 10 | Admin Question Bank | `/Admin/Lessons` → Questions → Add/Edit, khóa sửa cấu trúc bài có lịch sử làm bài |

## Role / permissions

- **User**: đăng ký, đăng nhập, tìm bài, làm quiz, đánh giá độ dễ sử dụng, xem lịch sử riêng, phân tích kết quả, ghi chú, huy hiệu và gợi ý.
- **Admin**: làm được các chức năng học tập, ngoài ra truy cập trang quản trị, quản lý nội dung, xem phản hồi tổng hợp và phân quyền Admin cho tài khoản khác.
- Người chưa đăng nhập vẫn xem trang Home và form Login/Register. Mọi nội dung học tập yêu cầu đăng nhập.
- Trang Admin được bảo vệ phía máy chủ qua `[Authorize(Roles = "Admin")]`, không chỉ ẩn menu.

## Database / Migration

- CSDL `digitalaccessibility.db` tự tạo ở thư mục chạy ứng dụng. Những Migration từ dự án gốc được giữ để tái tạo schema Identity/TaskAttempts/Bookmarks.
- Migration mới `20261104130500_AddLearningContent` thêm bảng `LearningContents` có JSON bài học/câu hỏi. Migration ModelSnapshot đã được cập nhật.
- 3 bài gốc và 30 câu hỏi được seed **một lần khi LearningContents trống**. Sau đó Admin có thể thay đổi thông qua giao diện.
- **Không có dữ liệu cá nhân hoặc password trong ZIP.** Không chép database cũ vào gói phát hành. Nếu bạn muốn nâng cấp database cũ đang có dữ liệu, phải sao lưu và thử trên bản copy trước.
- Các tính năng Survey/Accessibility Research độc lập bị loại khỏi giao diện và Controller. Migration lịch sử khảo sát vẫn được giữ để tái tạo một cơ sở dữ liệu mới; migration cũ sẽ xóa bảng SurveyResponses sau đó.

## Những lỗi phổ biến

- **NETSDK1004**: chưa restore. Chạy `dotnet restore` tại thư mục dự án.
- **Unable to start ... .exe**: Build thất bại; xem lỗi đầu tiên trong cửa sổ Build Output.
- **PendingModelChangesWarning**: không copy model/migration riêng lẻ sang dự án khác. Dùng bộ solution ZIP mới nguyên vẹn và database mới.
- **403/Access denied** tại Admin: bạn đang đăng nhập tài khoản User; cấu hình Admin bằng `SETUP_ADMIN.bat`, chạy lại app, rồi đăng xuất/đăng nhập lại.
- **Text-to-Speech không phát**: trình duyệt thiếu giọng đọc hoặc không hỗ trợ API, thử Microsoft Edge/Chrome.

## Kiểm thử và giới hạn

- Đã kiểm tra **tính đầy đủ file, trùng tên class, cặp dấu ngoặc C#, 3 bài học / 30 câu hỏi và các route/action của 10 tính năng** bằng script tĩnh.
- **Không có .NET SDK trong môi trường đóng gói**, nên chưa thể thực hiện `dotnet restore`, `dotnet build`, kiểm thử UI bằng trình duyệt hoặc test Migration trên ASP.NET Core thực tế. Không thể cam kết 100% không lỗi trước khi chạy trên máy .NET 10 của bạn. Script sẽ báo ngay bước Restore/Build nếu lỗi và giữ Output để bạn gửi lại.
- Dashboard từ khóa chỉ là thống kê từ khóa, không phải nghiên cứu định tính đã xác thực. Số lần làm bài/điểm số không tự chứng minh tác động của accessibility.

## Cấu trúc

- `DigitalAccessibilityResearch1.slnx`: mở bằng Visual Studio.
- `DigitalAccessibilityResearch1/Controllers/{Learning,Admin,Account}Controller.cs`: logic User/Admin.
- `DigitalAccessibilityResearch1/Services/LearningCatalog.cs`: nội dung từ SQLite.
- `DigitalAccessibilityResearch1/Models/ManagementViewModels.cs`: view models Admin/Insights/Feedback.
- `DigitalAccessibilityResearch1/Views/Admin/*`: trang Admin.
- `DigitalAccessibilityResearch1/Views/Learning/*`: trang Learning.
- `DigitalAccessibilityResearch1/Migrations/*`: EF Core schema history.
- `START_ACCESSLEARN.bat`, `SETUP_ADMIN.bat`: công cụ chạy trên Windows.
