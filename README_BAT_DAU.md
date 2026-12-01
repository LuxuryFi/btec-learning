# Learning with CTL – UI redesign + Full 10 Features / Admin & User Edition

**Phiên bản phát triển từ source Learning with CTL của bạn** (ASP.NET Core MVC, .NET 10, Identity + **MongoDB Atlas**). Có 16 bài học / 134 câu hỏi seed sẵn, và ngân hàng câu hỏi có thể sửa trong trang quản trị.

> **Từ M0 dùng MongoDB.** Làm theo [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md) trước khi chạy lần đầu.

## Cách chạy lần đầu trên Windows

1. Cài **.NET 10 SDK** và Visual Studio hỗ trợ .NET 10. Máy phải có Internet để tải NuGet packages lần đầu.
2. Tạo cluster MongoDB Atlas và chạy **`SETUP_MONGODB.bat`** theo [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md).
3. Nhấp đúp **`START_ACCESSLEARN.bat`**. Script chạy `dotnet restore`, `dotnet build` và `dotnet run --launch-profile http`.
4. Truy cập **http://localhost:5253**. Đăng ký tài khoản tại `/Account/Register` để thử quyền **User**.
5. Nếu muốn dùng Admin, trước tiên nhấp đúp **`SETUP_ADMIN.bat`**, nhập email và password mạnh do chính bạn đặt. Đóng ứng dụng nếu đang chạy, sau đó chạy lại `START_ACCESSLEARN.bat`.
6. Đăng nhập bằng email/password Admin. Truy cập `/Admin/Lessons` để thêm/sửa/xóa bài học, câu hỏi; `/Admin/FeedbackDashboard` để xem thống kê phản hồi; `/Admin/Users` để phân quyền.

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
| 11 | Attempt Review (M1) | `/Learning/MyLearning` → **Review answers** → `/Learning/Attempt/{id}`, chỉ chủ bài làm xem được |
| 12 | AI giải thích đáp án sai (M2) | Nút *Explain my mistake with AI* ở câu sai; cần `Ai:ApiKey` (xem README_MONGODB_SETUP.md, mục 8) |
| 13 | Bài học có cấu trúc (M3) | Thuật ngữ, các phần giải thích, tình huống, ví dụ, góc nhìn trợ năng, tóm tắt, tự kiểm tra, nguồn. Admin soạn trong mục *Structured content* của form bài học |
| 14 | Trình xem code dễ tiếp cận (M3) | Giữ thụt lề, cuộn được bằng bàn phím, có nút *Copy code* và thông báo kết quả; trình đọc giọng nói bỏ qua code |
| 15 | Bản đơn giản và gia sư AI (M4) | Nút *Original / Simplified (AI)* và khung *Ask about this lesson* trên trang bài học |
| 16 | Accessibility Scanner (M5) | `/Scanner` (Admin): quét bằng axe-core, lưu lịch sử, so sánh với lần quét trước, liên kết tới bài học |
| 17 | AI tạo câu hỏi (M6) | Admin → Questions → *Draft questions with AI*, Admin duyệt từng câu trước khi thêm |
| 18 | Continue Learning (M7) | Lưu vị trí học trên server; thẻ *Continue where you left off* ở Home và My Learning |
| 19 | Lộ trình học theo tuần (M7) | `/Learning/Recommendations`: mục tiêu tuần, checklist, câu hỏi hay làm sai |
| 20 | Tài liệu học tập (D1) | Mục *Learning materials* trong bài học; thư viện `/Resources` có bộ lọc; xem PDF ngay trên trang, tải file |
| 21 | Học qua video (D2) | `/Resources/Watch/{id}`: video tải lên hoặc YouTube, phụ đề Anh/Việt, transcript tìm kiếm được, chương, tốc độ |
| 22 | Continue watching (D3) | Lưu vị trí xem và phần đã xem; thẻ *Continue watching* ở Home, My Learning, Learning path |
| 23 | Khoảnh khắc video và câu hỏi trong video (D4) | *Save this moment* (hiện trong Bookmarks); video tự dừng và hỏi câu trong quiz của bài |
| 24 | Quản lý tài liệu, video và thống kê (D5) | `/ResourceAdmin` (Admin): thêm/sửa/ẩn, *Storage check*, *Resource analytics*; video dùng chung đặt trong `Media/` |

## Role / permissions

- **User**: đăng ký, đăng nhập, tìm bài, làm quiz, đánh giá độ dễ sử dụng, xem lịch sử riêng, phân tích kết quả, ghi chú, huy hiệu và gợi ý.
- **Admin**: làm được các chức năng học tập, ngoài ra truy cập trang quản trị, quản lý nội dung, xem phản hồi tổng hợp và phân quyền Admin cho tài khoản khác.
- Người chưa đăng nhập vẫn xem trang Home và form Login/Register. Mọi nội dung học tập yêu cầu đăng nhập.
- Trang Admin được bảo vệ phía máy chủ qua `[Authorize(Roles = "Admin")]`, không chỉ ẩn menu.

## Database

- Dữ liệu nằm trong **MongoDB Atlas**. Chuỗi kết nối được lưu bằng User Secrets, không nằm trong mã nguồn. Xem [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md).
- Không còn EF Core Migrations. Collection và index được tạo tự động khi khởi động.
- Bài học được seed **một lần cho mỗi bài** từ `Data/Seed/lessons.json`. Bài mà Admin đã sửa hoặc xóa sẽ không bị ghi đè.
- Dữ liệu SQLite cũ không được chuyển sang. File `digitalaccessibility.db` đã bị bỏ khỏi Git.

## Những lỗi phổ biến

- **NETSDK1004**: chưa restore. Chạy `dotnet restore` tại thư mục dự án.
- **Unable to start ... .exe**: Build thất bại; xem lỗi đầu tiên trong cửa sổ Build Output.
- **Lỗi kết nối MongoDB** (timeout, sai mật khẩu, DNS): xem mục *Xử lý lỗi thường gặp* trong [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md).
- **403/Access denied** tại Admin: bạn đang đăng nhập tài khoản User; cấu hình Admin bằng `SETUP_ADMIN.bat`, chạy lại app, rồi đăng xuất/đăng nhập lại.
- **Text-to-Speech không phát**: trình duyệt thiếu giọng đọc hoặc không hỗ trợ API, thử Microsoft Edge/Chrome.

## Kiểm thử và giới hạn

- Chạy `dotnet test DigitalAccessibilityResearch1.slnx`: unit test chạy không cần database. Integration test với MongoDB chỉ chạy khi đặt biến `ACCESSLEARN_TEST_MONGODB` (xem README_MONGODB_SETUP.md, mục 6).
- Dashboard từ khóa chỉ là thống kê từ khóa, không phải nghiên cứu định tính đã xác thực. Số lần làm bài/điểm số không tự chứng minh tác động của accessibility.

## Cấu trúc

- `DigitalAccessibilityResearch1.slnx`: mở bằng Visual Studio.
- `DigitalAccessibilityResearch1/Controllers/{Learning,Admin,Account}Controller.cs`: logic User/Admin.
- `DigitalAccessibilityResearch1/Services/LearningCatalog.cs`: đọc/ghi bài học trong MongoDB.
- `DigitalAccessibilityResearch1/Data/`: kết nối MongoDB (`MongoDbContext`), seed bài học/demo (`Seeding/`, `Seed/lessons.json`).
- `DigitalAccessibilityResearch1/Models/ManagementViewModels.cs`: view models Admin/Insights/Feedback.
- `DigitalAccessibilityResearch1/Views/Admin/*`: trang Admin.
- `DigitalAccessibilityResearch1/Views/Learning/*`: trang Learning.
- `DigitalAccessibilityResearch1.Tests/`: unit test và integration test (xUnit).
- `DigitalAccessibilityResearch1/Services/LearningProgressService.cs`: quy tắc tiến độ dùng chung (điểm đạt 70%, gợi ý, thành tích, phân tích).
- `DigitalAccessibilityResearch1/Services/Ai/`: tầng AI (client Groq/OpenAI-compatible, prompt, cache, giới hạn).
- `START_ACCESSLEARN.bat`, `SETUP_MONGODB.bat`, `SETUP_ADMIN.bat`, `SETUP_AI.bat`: công cụ chạy trên Windows.
