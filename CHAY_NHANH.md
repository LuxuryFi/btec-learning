# Chạy nhanh sau khi pull code

Bản rút gọn. Chi tiết xem [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md) và [HUONG_DAN_SU_DUNG.md](HUONG_DAN_SU_DUNG.md).

## Cần có

- **.NET 10 SDK** (kiểm tra: `dotnet --list-sdks` có dòng `10.x`)
- Internet (để tải NuGet và kết nối MongoDB Atlas)
- Chuỗi kết nối MongoDB Atlas (xin trưởng nhóm, **không** gửi qua GitHub)
- Groq API key (`gsk_...`) nếu muốn dùng chức năng AI (không bắt buộc)

## Lần đầu trên máy mới (làm 1 lần)

Mở thư mục gốc của repo và nhấp đúp lần lượt:

| Bước | File | Nhập gì |
|---|---|---|
| 1 | `SETUP_MONGODB.bat` | Dán connection string Atlas (mật khẩu thật thay `<db_password>`). Database name: Enter để dùng `accesslearn`. Hỏi tạo demo learners: gõ `y` nếu muốn có dữ liệu mẫu |
| 2 | `SETUP_ADMIN.bat` | Email và mật khẩu Admin (8+ ký tự, có chữ hoa, chữ thường, số) |
| 3 | `SETUP_AI.bat` | Groq API key (bỏ qua nếu không dùng AI) |
| 4 | `START_ACCESSLEARN.bat` | Không nhập gì. Tự restore, build, chạy |

Mở **http://localhost:5253** và đăng nhập bằng tài khoản Admin vừa đặt.

> Các giá trị trên lưu trong .NET User Secrets **của máy bạn**, không nằm trong code. Mỗi máy phải tự làm bước 1–3.
> Cả nhóm dùng chung một database thì nhập cùng connection string và cùng tên database.

## Những lần sau (mỗi lần pull)

1. **Tắt app đang chạy** (đóng cửa sổ console hoặc `Ctrl+C`). Nếu không, build sẽ báo file bị khóa.
2. `git pull`
3. Nhấp đúp `START_ACCESSLEARN.bat`.

Không cần chạy lại các file SETUP. Khi khởi động, app tự tạo collection/index, seed bài học mới và đăng ký video/tài liệu mới trong thư mục `DigitalAccessibilityResearch1/Media/`. Dữ liệu đã có không bị ghi đè.

## Chạy bằng Visual Studio / dòng lệnh (thay cho .bat)

- Visual Studio: mở `DigitalAccessibilityResearch1.slnx`, chọn profile **http**, nhấn F5.
- Dòng lệnh:
  ```
  cd DigitalAccessibilityResearch1
  dotnet run --launch-profile http
  ```

## Kiểm tra nhanh đã chạy đúng

- Log khởi động không có lỗi đỏ; có dòng `Now listening on: http://localhost:5253`.
- Có dòng `AI explanations enabled` nếu đã cấu hình Groq.
- Vào `/Learning` thấy 16 bài học; vào `/Resources` thấy tài liệu và video.

## Lỗi hay gặp

| Lỗi | Cách xử lý |
|---|---|
| `.NET 10 SDK is required` | Cài .NET 10 SDK rồi mở lại cửa sổ |
| `The process cannot access the file ... because it is being used` | App cũ còn chạy: tắt hết cửa sổ `dotnet`, chạy lại |
| Timeout / Authentication failed khi kết nối MongoDB | Sai mật khẩu, hoặc IP máy chưa được thêm vào **Network Access** trên Atlas. Ký tự đặc biệt trong mật khẩu phải URL-encode (`@` → `%40`) |
| 403 khi vào trang Admin | Đang đăng nhập tài khoản User. Chạy `SETUP_ADMIN.bat`, khởi động lại app, đăng xuất rồi đăng nhập lại |
| Nút AI báo chưa cấu hình | Chạy `SETUP_AI.bat`, khởi động lại app |
| Video mới không hiện cho người học | Khởi động lại app. Video chưa khai báo trong `Media/media.json` chỉ được thêm ở dạng nháp: Admin vào `/ResourceAdmin` để publish. Video phải có file `.vtt` cùng tên mới publish được |

## Chạy test (không bắt buộc)

```
dotnet test DigitalAccessibilityResearch1.slnx
```
