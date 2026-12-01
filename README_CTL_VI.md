# Learning with CTL — Bản thiết kế lại giao diện + Daily Streak

> **Đã lỗi thời phần database:** các ghi chú về SQLite/EF Migration bên dưới không còn áp dụng. Từ M0, ứng dụng dùng MongoDB Atlas. Xem [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md).

## Những gì đã thay đổi

- Đổi toàn bộ tên hiển thị thành **Learning with CTL**, logo CTL ở navbar/footer và tab trình duyệt.
- Bỏ mục `Accessibility tools` trong navbar và bỏ **thanh công cụ accessibility nằm ngang** dưới navbar.
- Chuyển các nút thay đổi giao diện vào **Tên người dùng → Settings & privacy → Appearance & accessibility** theo hướng menu tài khoản trong ảnh tham khảo. Khi chưa đăng nhập, dùng biểu tượng ⚙ gần nút Sign in.
- Menu tài khoản gồm avatar/tên/email, View your profile, Settings & privacy, Appearance & accessibility, Help & support, Report a problem (hướng dẫn copy mẫu báo cáo), Sign out. Menu được điều khiển bằng JavaScript và có hỗ trợ Escape.
- Trang **Achievements** được thiết kế lại: điểm thống kê, thẻ streak lửa, 7 mốc ngày, huy hiệu 3 ngày và 7 ngày, progress bars, màu sắc và responsive.
- Thêm trang `/Account/Profile` và `/Home/Help`.
- Streak được tính trên **ngày lịch tại Việt Nam (UTC+7)**: một ngày chỉ tính một lần, ngày kế tiếp +1, bỏ lỡ ngày thì chuỗi hiện tại bắt đầu lại từ 1. Kỷ lục cao nhất vẫn lưu; huy hiệu 3 ngày được giữ sau khi đạt.
- `Remember me`: khi quay lại và cookie đăng nhập còn hiệu lực, lần truy cập có xác thực đầu tiên trong ngày cũng ghi nhận hoạt động. Không cần logout rồi login lại.
- Các phần cũ: Lesson, Quiz, My Learning, Bookmarks, Recommendations, Admin và Identity roles được giữ nguyên.

## Cách chạy AN TOÀN trên Windows

1. **Giải nén ZIP vào thư mục mới**, ví dụ `C:\Users\<tên-user>\source\repos\LearningWithCTL`. Không ghi đè dự án hoặc database mà bạn đang dùng.
2. Cài **.NET 10 SDK** và Visual Studio có hỗ trợ .NET 10.
3. Mở `DigitalAccessibilityResearch1.slnx` để xem code, hoặc chạy `RUN_LEARNING_WITH_CTL.bat` để tự động Restore → Build → Run.
4. Mở **http://localhost:5253** (hoặc địa chỉ được ứng dụng in trong terminal). Đăng ký User mới để kiểm tra.
5. Nếu muốn thử role Admin, chạy `SETUP_ADMIN.bat` và nhập email/mật khẩu của chính bạn, sau đó khởi động lại ứng dụng.

**Lưu ý Migration:** Trong ZIP đã có `20261104151000_AddLoginStreak.cs` và ModelSnapshot đồng bộ. `Program.cs` dùng `Database.MigrateAsync()` khi khởi động, nên bản database mới tự được tạo. **Không chạy `Add-Migration AddLoginStreak` lần nữa.**

**Nếu muốn ghép vào project hiện tại:** Project của bạn trước đây đã có `AddLoginStreak` với ID khác. Đừng chép nguyên folder `Migrations` hoặc `Program.cs` đè lên project cũ. Hãy sao lưu database, so sánh và chỉ chuyển các file giao diện nếu cần; với database hiện có, việc ghép migration cần xử lý lịch sử `__EFMigrationsHistory` một cách có kiểm soát. Không xóa DB để sửa lỗi.

## Kiểm tra tính năng

1. Mở `/Learning/Achievements` sau khi đăng nhập: hiện `🔥 1` trên navbar và trong streak card (nếu ngày đầu tiên).
2. Thử đăng xuất/đăng nhập nhiều lần cùng ngày: streak vẫn = 1.
3. Trở lại ngày tiếp theo (UTC+7): streak = 2; ngày thứ ba: streak = 3 và huy hiệu Streak Starter mở.
4. Nhấn tên trên navbar: menu tài khoản mở; thử nút Profile, Settings, Appearance, Text size, Contrast, Dark Mode, Line Spacing, Read Page, Reduce Motion, Reset và Escape.
5. Kiểm tra Learning Centre, quiz, My Learning, Bookmark và Admin như cũ.
6. Trên thiết bị nhỏ, mở navbar bằng nút menu; kiểm tra khả năng bấm và cuộn trong dropdown.

## File đã sửa/thêm

- `Views/Shared/_Layout.cshtml` — giao diện menu mới, logo/tên website, accessibility settings đặt trong menu.
- `wwwroot/css/ctl-redesign.css` — toàn bộ phong cách mới, responsive.
- `wwwroot/js/ctl-ui.js` — mở/đóng menu, submenu, Escape, highlight nav, copy report.
- `Views/Learning/Achievements.cshtml`, `Models/AchievementsPageViewModel.cs`, `LearningController.cs` — thẻ thành tích, streak.
- `Models/LoginStreak.cs`, `Models/StreakSummary.cs`, `Services/LoginStreakService.cs`, `ApplicationDbContext.cs`, `Program.cs`, `AccountController.cs` — database và logic ghi nhận ngày.
- `Migrations/20261104151000_AddLoginStreak.cs` (+ Designer), `ApplicationDbContextModelSnapshot.cs` — migration SQLite.
- `Views/Account/Profile.cshtml`, `Models/ProfileViewModel.cs`, `Views/Home/Help.cshtml`, `HomeController.cs` — trang cá nhân/trợ giúp.
- `Views/Home/Index.cshtml`, `Views/Account/Login.cshtml`, `Views/Account/Register.cshtml` — tên website và nội dung trang Home.

## Lưu ý về chạy thử

Môi trường tạo ZIP này **không có .NET SDK** để chạy `dotnet restore`, `dotnet build`, kiểm thử EF Migration hoặc chạy ASP.NET Core trực tiếp. Đã kiểm tra cú pháp JavaScript bằng Node.js, chạy thử menu/điều khiển bằng trình duyệt mock, kiểm tra cấu trúc source, file và giao diện CSS bằng hình preview. Vì vậy, chưa thể cam kết bản ZIP sẽ không có lỗi build/runtime trên máy bạn.

Máy bạn trước đó từng báo **`Application Control policy has blocked this file (0x800711C7)`**. Đây là giới hạn chính sách Windows, thay đổi code/giao diện không tự sửa được. Nếu còn lỗi này, kiểm tra Windows Event Viewer → CodeIntegrity/Operational và cấu hình cho phép phù hợp, không tắt phần mềm bảo mật.

`DESIGN_PREVIEW.html` là **mô phỏng giao diện với dữ liệu ví dụ**, không phải ứng dụng ASP.NET đã chạy. Trang thật đọc dữ liệu từ SQLite.
