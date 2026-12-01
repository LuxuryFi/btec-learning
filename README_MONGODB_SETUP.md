# Hướng dẫn cài đặt MongoDB Atlas cho AccessLearn

Từ milestone M0, ứng dụng **không dùng SQLite nữa** mà lưu toàn bộ dữ liệu (tài khoản, bài học, kết quả quiz, bookmark, streak, khảo sát) trong **MongoDB Atlas**.

> **Quan trọng:** dữ liệu trong file SQLite cũ (`digitalaccessibility.db`) **không được chuyển sang**. File này vẫn nằm trên máy để làm bản sao lưu, nhưng đã được bỏ khỏi Git (`git rm --cached`). Khi thành viên khác pull commit này, Git sẽ xóa file `.db` trong thư mục của họ. Ai cần giữ dữ liệu cũ hãy **sao chép file đó ra ngoài thư mục dự án trước khi pull**.

---

## 1. Việc cần làm trên Atlas (chỉ làm một lần cho cả nhóm)

1. Đăng nhập <https://cloud.mongodb.com> (trang đăng nhập là `auth.mongodb.com`).
2. **Tạo Project**, ví dụ `AccessLearn`.
3. **Tạo cluster** → chọn gói **Free (M0)**. Chọn region gần Việt Nam (ví dụ AWS / Singapore `ap-southeast-1`) để giảm độ trễ.
4. **Security → Database Access → Add New Database User**
   - Authentication Method: **Password**.
   - Username, ví dụ `accesslearn_app`. Nên dùng mật khẩu **chỉ gồm chữ và số** để không phải mã hóa URL (Atlas có nút *Autogenerate Secure Password*).
   - Database User Privileges: **Read and write to any database** (hoặc *Specific Privileges* → `readWrite` trên database `accesslearn`).
5. **Security → Network Access → Add IP Address**
   - Chọn **Add Current IP Address** cho máy đang chạy ứng dụng. Mỗi thành viên cần thêm IP của mình.
   - Chỉ dùng `0.0.0.0/0` (cho phép mọi IP) trong thời gian ngắn khi demo ở mạng lạ, và xóa ngay sau đó, vì như vậy chỉ còn mật khẩu bảo vệ database.
6. **Database → Connect → Drivers → C# / .NET**: sao chép chuỗi kết nối, có dạng:
   ```
   mongodb+srv://accesslearn_app:<db_password>@cluster0.xxxxx.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0
   ```
   Thay `<db_password>` bằng mật khẩu thật. Nếu mật khẩu có ký tự đặc biệt thì phải mã hóa URL, ví dụ `@` → `%40`, `:` → `%3A`, `/` → `%2F`, `#` → `%23`, `%` → `%25`.

**Không** cần tạo database hoặc collection bằng tay: ứng dụng tự tạo database `accesslearn`, các collection và index khi khởi động lần đầu.

---

## 2. Cấu hình trên từng máy

### Cách nhanh (Windows)

Nhấp đúp **`SETUP_MONGODB.bat`** rồi làm theo hướng dẫn: dán chuỗi kết nối, nhập tên database và (tùy chọn) mật khẩu cho tài khoản demo. Giá trị được lưu bằng **.NET User Secrets** trên máy này (`%APPDATA%\Microsoft\UserSecrets\AccessLearn-DigitalAccessibilityResearch1-LocalDev\secrets.json`), **không nằm trong thư mục dự án và không bị commit**.

Nếu cần tài khoản Admin, chạy thêm **`SETUP_ADMIN.bat`**.

### Cách thủ công (dòng lệnh)

Chạy trong thư mục `DigitalAccessibilityResearch1/` (thư mục chứa file `.csproj`):

```powershell
dotnet user-secrets set "MongoDb:ConnectionString" "mongodb+srv://accesslearn_app:MẬT_KHẨU@cluster0.xxxxx.mongodb.net/?retryWrites=true&w=majority&appName=Cluster0"
dotnet user-secrets set "MongoDb:DatabaseName" "accesslearn"

# Tùy chọn, chỉ dùng cho môi trường Development
dotnet user-secrets set "AdminSeed:Email" "email-admin-cua-ban@example.com"
dotnet user-secrets set "AdminSeed:Password" "MatKhauManh123"
dotnet user-secrets set "DemoSeed:Password" "DemoLearner2026"

dotnet user-secrets list   # kiểm tra (lệnh này in ra cả bí mật, đừng chia sẻ màn hình)
```

### Dùng biến môi trường (khi deploy hoặc chạy CI)

ASP.NET Core đọc biến môi trường với `__` (**hai** dấu gạch dưới) thay cho dấu `:`:

```powershell
# Chỉ áp dụng cho cửa sổ PowerShell hiện tại
$env:MongoDb__ConnectionString = "mongodb+srv://..."
$env:MongoDb__DatabaseName     = "accesslearn"
```

Thứ tự ưu tiên: biến môi trường > User Secrets > `appsettings.{Environment}.json` > `appsettings.json`.

### Bảng tất cả cấu hình

| Khóa | Bắt buộc | Lưu ở đâu | Ý nghĩa |
|---|---|---|---|
| `MongoDb:ConnectionString` | **Có** | User Secrets / biến môi trường | Chuỗi kết nối Atlas. **Bí mật**: không đưa vào `appsettings*.json` hoặc Git. |
| `MongoDb:DatabaseName` | Không (mặc định `accesslearn`) | `appsettings.json` hoặc User Secrets | Tên database. Dùng tên khác (ví dụ `accesslearn_dev_an`) nếu muốn dữ liệu riêng cho từng người. |
| `AdminSeed:Email` | Không | User Secrets | Chỉ ở Development: tạo hoặc cấp quyền Admin cho email này. |
| `AdminSeed:Password` | Không | User Secrets | Mật khẩu khi tạo mới tài khoản Admin (8+ ký tự, có chữ hoa, chữ thường và số). |
| `DemoSeed:Enabled` | Không | Đã bật sẵn trong `appsettings.Development.json` | Bật tạo học viên demo. Tắt ở `appsettings.json`. |
| `DemoSeed:Password` | Có, nếu muốn có demo | User Secrets | Mật khẩu chung cho các tài khoản demo. Để trống thì không tạo demo. |
| `DemoSeed:LearnerCount` | Không (mặc định 24) | `appsettings.json` | Số học viên demo (tối đa 30). |
| `ACCESSLEARN_TEST_MONGODB` | Không | Biến môi trường | Chuỗi kết nối dùng để chạy integration test (xem mục 6). |
| `Ai:ApiKey` | Không (cần cho tính năng AI) | User Secrets / biến `Ai__ApiKey` | Khóa Groq. Không có khóa thì các nút AI bị ẩn, ứng dụng vẫn chạy bình thường. Xem mục 8. |
| `Ai:Model`, `Ai:DailyRequestsPerUser`… | Không | `appsettings.json` | Cấu hình AI không bí mật (xem mục 8). |
| `Storage:UploadPath` | Không (mặc định `App_Data/storage`) | `appsettings.json` / biến `Storage__UploadPath` | Thư mục lưu file Admin tải lên (ngoài `wwwroot`). Khi deploy nên trỏ tới ổ đĩa lưu bền. Xem mục 12. |
| `Storage:MediaPath` | Không (mặc định `Media`) | `appsettings.json` | Thư mục video và tài liệu dùng chung qua GitHub. |
| `Storage:MaxDocumentMegabytes`, `MaxVideoMegabytes`, `MaxCaptionKilobytes` | Không (20 MB / 500 MB / 1024 KB) | `appsettings.json` | Giới hạn kích thước file tải lên. |
| `Video:CompletionPercent` | Không (mặc định 90) | `appsettings.json` | Tỉ lệ video phải được phát thật (không tính tua) để tính là đã xem xong. |

---

## 3. Chạy ứng dụng

Nhấp đúp **`START_ACCESSLEARN.bat`** (hoặc `dotnet run --launch-profile http` trong thư mục dự án), sau đó mở <http://localhost:5253>.

Lần khởi động đầu tiên, ứng dụng tự động:

1. Tạo các index (bookmark không trùng, streak mỗi người một bản ghi, chỉ mục truy vấn theo người học…).
2. Tạo role `User` và `Admin`.
3. Seed **16 bài học / 134 câu hỏi** từ `DigitalAccessibilityResearch1/Data/Seed/lessons.json`: 3 bài gốc cùng 13 bài mới theo WCAG 2.2, mỗi câu hỏi mới có giải thích cho từng đáp án.
4. Ở Development: tạo Admin (nếu đã cấu hình `AdminSeed`) và **24 học viên demo**, gồm lịch sử làm quiz trong khoảng 40 ngày, đánh giá độ dễ dùng, bình luận, bookmark, streak và phản hồi khảo sát.

Học viên demo đăng nhập bằng `learner01@demo.accesslearn.example` … `learner24@demo.accesslearn.example` và mật khẩu `DemoSeed:Password`. Đây là **dữ liệu giả lập để demo dashboard**: điểm số được tính bằng chính hàm chấm điểm của hệ thống, nhưng không phải kết quả học thật. Không dùng số liệu này làm bằng chứng nghiên cứu.

Có thể xem dữ liệu trong Atlas: **Database → Browse Collections**.

### Seed hoạt động thế nào

- Bài **Keyboard Navigation** và **Text Alternatives for Images** đã có cấu trúc đầy đủ: thuật ngữ, giải thích, tình huống thực tế, ví dụ kèm code, góc nhìn trợ năng, tóm tắt, câu hỏi tự kiểm tra và nguồn tham khảo (đã kiểm tra liên kết ngày 01/12/2026). Đây là mẫu để làm sâu các bài còn lại.
- Muốn đưa nội dung mới vào database đã seed: tăng `seedVersion` của bài trong `lessons.json`. Khi khởi động, bài đó chỉ được bổ sung phần có cấu trúc nếu bản trong database **chưa có** phần này. Phần Admin đã viết và câu hỏi quiz không bao giờ bị thay đổi.

- Mỗi bài trong `lessons.json` chỉ được thêm **một lần**. Thông tin đã seed được ghi vào collection `SeedHistory`, nên bài mà Admin đã sửa hoặc xóa **sẽ không bị ghi đè hay tạo lại**.
- **Thêm bài mới:** thêm một object vào cuối `lessons.json` với `title` chưa tồn tại, rồi chạy lại ứng dụng. Test `SeedContentTests` kiểm tra file hợp lệ: đủ 4 đáp án, `correctOption` từ 0 đến 3, có giải thích…
- Học viên demo đã tồn tại sẽ được bỏ qua, nên khởi động lại nhiều lần không tạo dữ liệu trùng.
- **Làm lại từ đầu:** Atlas → Browse Collections → xóa database `accesslearn` (thao tác này **xóa toàn bộ tài khoản và dữ liệu**), rồi chạy lại ứng dụng.

### Collections

| Collection | Nội dung |
|---|---|
| `Users`, `Roles` | Tài khoản và role (ASP.NET Identity, thư viện `AspNetCore.Identity.Mongo`). Mật khẩu được lưu ở dạng hash. |
| `LearningContents` | Bài học, với câu hỏi được nhúng ngay trong từng bài. |
| `TaskAttempts` | Kết quả mỗi lần làm quiz. |
| `LearningBookmarks` | Bookmark và ghi chú, kèm các khoảnh khắc video đã lưu (`Moments`) của bài đó. |
| `LoginStreaks` | Chuỗi ngày học. |
| `SurveyResponses` | Khảo sát. |
| `Counters` | Bộ đếm sinh ID số nguyên, để giữ các URL dạng `/Learning/Details/5`. |
| `SeedHistory`, `_Migrations` | Lịch sử seed (kèm `Version` của từng bài) và lịch sử schema của thư viện Identity. |
| `AiResponseCache` | Kết quả AI dùng chung (giải thích đáp án sai, bản đơn giản của bài học). Không chứa dữ liệu cá nhân. |
| `AiUsageLogs` | Thống kê sử dụng AI (người dùng, tính năng, kết quả, thời gian, số token). **Không lưu nội dung câu hỏi hay câu trả lời.** Tự xóa sau 90 ngày. |
| `AccessibilityScans` | Lịch sử quét trợ năng: mỗi lần quét là một document, chứa kết quả theo trang, rule và WCAG. |
| `QuestionDrafts` | Câu hỏi AI tạo, đang chờ Admin duyệt (`Pending` / `Accepted` / `Rejected`). |
| `LearningResumes` | Vị trí học gần nhất trong mỗi bài của từng người (Continue Learning). |
| `WeeklyPlans` | Danh sách bài học trong tuần của từng người, giữ cố định suốt tuần. |
| `LearningResources` | Tài liệu và video của từng bài học (metadata, đường dẫn file nội bộ, phụ đề, chương, câu hỏi trong video). **File không nằm trong database.** |
| `ResourceProgress` | Hoạt động của từng người với từng tài liệu/video: số lần mở, vị trí xem, các đoạn 5 giây đã phát, thời điểm hoàn thành, câu trả lời trong video. |

---

## 4. Làm việc theo nhóm

- Cả nhóm có thể dùng chung một cluster. Gửi chuỗi kết nối cho nhau qua kênh riêng tư (không qua Git, issue hay nhóm chat công khai). Tốt hơn nữa, mỗi người tạo một database user riêng để có thể thu hồi quyền từng người.
- Muốn dữ liệu riêng mà vẫn dùng chung cluster, mỗi người đặt `MongoDb:DatabaseName` khác nhau.
- Mỗi người phải thêm IP của mình trong Network Access.

---

## 5. Xử lý lỗi thường gặp

| Thông báo | Nguyên nhân và cách sửa |
|---|---|
| `MongoDb:ConnectionString is not configured` | Chưa chạy `SETUP_MONGODB.bat`, hoặc đã chạy `user-secrets` ở sai thư mục (phải chạy trong thư mục chứa `.csproj`). |
| `Could not reach MongoDB…` (timeout) | IP chưa được thêm trong Network Access, cluster đang bị tạm dừng (cluster M0 tự pause khi không dùng lâu; vào Atlas bấm **Resume**), hoặc mạng (trường học, công ty) chặn cổng 27017. Thử mạng khác hoặc hotspot điện thoại. |
| `MongoDB rejected the username/password…` | Sai user hoặc mật khẩu, hoặc mật khẩu có ký tự đặc biệt chưa được mã hóa URL. |
| `querySrv` / lỗi DNS | Mạng chặn bản ghi DNS SRV. Thử mạng khác hoặc dùng chuỗi kết nối dạng `mongodb://host1,host2,host3/...` (Atlas hiển thị dạng này khi chọn phiên bản driver cũ). |
| `not a valid MongoDB URI` | Chuỗi bị thiếu hoặc thừa ký tự khi dán. Sao chép lại từ Atlas. |
| Không thấy học viên demo | Chưa đặt `DemoSeed:Password`, hoặc ứng dụng không chạy ở Development (xem log cảnh báo khi khởi động). |

---

## 6. Kiểm thử

```powershell
dotnet test DigitalAccessibilityResearch1.slnx
```

- **Unit test** (không cần MongoDB): kiểm tra tính hợp lệ của toàn bộ nội dung seed, chấm điểm quiz, quy tắc streak và xử lý chuỗi kết nối.
- **Integration test** với MongoDB thật: được báo là *Skipped* nếu chưa đặt biến môi trường. Để chạy:
  ```powershell
  $env:ACCESSLEARN_TEST_MONGODB = "mongodb+srv://...chuỗi kết nối..."
  dotnet test DigitalAccessibilityResearch1.slnx
  ```
  Mỗi lần chạy test tạo một database tạm `accesslearn_test_<ngẫu nhiên>` và xóa các collection của nó khi kết thúc. Test **không** đụng tới database `accesslearn`. Nên dùng một database user riêng cho việc test.

---

## 7. Bảo mật

- Không commit chuỗi kết nối, mật khẩu hoặc API key. `.gitignore` đã chặn `secrets.json`, `*.db` và `appsettings.Development.json`. Lưu ý: file `appsettings.Development.json` hiện vẫn được Git theo dõi vì đã được commit từ trước, nên **không** đặt bí mật vào file này.
- Nếu chuỗi kết nối bị lộ: Atlas → Database Access → **Edit Password** cho user đó, rồi cập nhật User Secrets trên các máy.
- Khóa Groq từng được build vào APK của dự án Android AIstudy. Nếu APK đó đã được chia sẻ, hãy **thu hồi khóa đó trên console.groq.com** và tạo khóa mới cho M2. Khóa mới chỉ được lưu ở server (User Secrets), không bao giờ đưa vào JavaScript phía trình duyệt.

---

## 8. Tính năng AI (Groq)

Khi đã cấu hình khóa, có 3 tính năng AI. Khi chưa có khóa, các nút này được ẩn:

| Tính năng | Ở đâu | Cache dùng chung |
|---|---|---|
| Giải thích đáp án sai | Trang xem lại bài làm và ngay sau khi nộp quiz: nút **Explain my mistake with AI** | Có |
| Bản đơn giản của bài học | Trang bài học: nút **Original / Simplified (AI)**. Nội dung gốc không bị thay thế, và đọc bằng giọng nói sẽ đọc bản đang hiển thị | Có |
| Gia sư hỏi đáp theo bài | Trang bài học: khung **Ask about this lesson**. Câu hỏi **không được lưu**; chỉ trả lời dựa trên bài học này, và chỉ gợi ý những bài học thật sự có trong hệ thống | Không (vì câu hỏi do người học tự viết) |

### Lấy và lưu khóa

1. Đăng nhập <https://console.groq.com>, vào **API Keys → Create API Key**.
2. Nhấp đúp **`SETUP_AI.bat`** và dán khóa vào. Cách thủ công: `dotnet user-secrets set "Ai:ApiKey" "gsk_..."` trong thư mục chứa `.csproj`.
3. Khởi động lại ứng dụng. Log khởi động sẽ hiện `AI explanations enabled (Groq, model openai/gpt-oss-120b)`.

Khóa chỉ được dùng ở server. Trình duyệt không bao giờ nhận được khóa.

### Model

Mặc định là `openai/gpt-oss-120b`. Theo trang deprecations của Groq, `llama-3.1-8b-instant` (model mà dự án AIstudy dùng) và `llama-3.3-70b-versatile` đã ngừng hoạt động từ 16/08/2026. Nếu muốn nhanh hơn, có thể đổi sang `openai/gpt-oss-20b` trong `appsettings.json` → `Ai:Model`. Trước khi demo, hãy kiểm tra hạn mức của tài khoản tại <https://console.groq.com/settings/limits>.

### Bảo vệ hạn mức và chất lượng

- **Cache dùng chung:** cùng câu hỏi và cùng đáp án sai (hoặc cùng bài học khi làm bản đơn giản) thì chỉ gọi Groq một lần. Các lần sau lấy từ cache, không tốn hạn mức. Cache tự bỏ qua bản cũ khi nội dung bài học thay đổi hoặc khi đổi model.
- **Giới hạn mỗi người:** `Ai:RequestsPerMinutePerUser` (mặc định 5 lần/phút, tính chung cho cả 3 tính năng) và `Ai:DailyRequestsPerUser` (mặc định 40 lần gọi Groq/ngày; lần lấy từ cache không tính).
- **Giới hạn trong bài học:** prompt chỉ chứa nội dung bài học (riêng gia sư thì thêm câu hỏi của người học), không chứa tên hay email. Câu trả lời nêu số tiêu chí WCAG, tỷ lệ tương phản hoặc phần trăm **không có trong bài** sẽ bị loại. Nhờ vậy AI không thể đổi `4.5:1` thành một con số khác.
- **Dự phòng:** khi Groq lỗi, quá chậm (`Ai:TimeoutSeconds`, mặc định 25 giây), hết hạn mức hoặc trả lời không hợp lệ, trang hiển thị nội dung gốc kèm thông báo. Hệ thống không bao giờ tự bịa nội dung.

### Chạy offline bằng Ollama (tùy chọn)

Cài Ollama, chạy `ollama pull <model>`, rồi đặt: `Ai:BaseUrl` = `http://localhost:11434/v1/`, `Ai:Model` = tên model, `Ai:ApiKey` = `ollama` (giá trị bất kỳ, Ollama không kiểm tra), `Ai:ReasoningEffort` = rỗng, `Ai:IncludeReasoning` = rỗng.

---

## 9. Accessibility Scanner (Admin)

Vào **Admin → Accessibility scanner** (`/Scanner`), chọn các trang cần quét, rồi bấm **Start scan**.

- Thư viện **axe-core 4.14.1** được đóng gói sẵn trong `wwwroot/lib/axe-core/` (giấy phép MPL-2.0, giữ nguyên file gốc, đã kiểm tra mã băm với npm ngày 01/12/2026). Không cần tài khoản, API hay CDN.
- Mỗi trang được mở trong một khung ẩn trên trình duyệt của Admin, nên kết quả đúng như người dùng thấy. Kết quả được lưu vào lịch sử. Mỗi lỗi có mức độ, tiêu chí WCAG, phần tử bị lỗi, cách sửa và **liên kết tới bài học dạy cách sửa**. Trang kết quả còn so sánh với lần quét trước (lỗi mới, lỗi đã sửa).
- Công cụ tự động chỉ tìm được **một phần** lỗi. Kết quả "sạch" không có nghĩa là đạt WCAG; vẫn cần kiểm thử bằng bàn phím, trình đọc màn hình và phóng to.

## 10. AI tạo câu hỏi (Admin)

Trong **Admin → Questions** của một bài **chưa có lượt làm bài**, mục **Draft questions with AI** tạo từ 1 đến 5 câu hỏi nháp từ nội dung bài học.

- Bản nháp **không hiển thị cho người học**. Admin bấm **Review and add**, kiểm tra trong form câu hỏi quen thuộc, rồi mới lưu. Có thể **Reject** bản nháp không đạt.
- Hệ thống tự loại câu hỏi không đúng mẫu (không đủ 4 đáp án, đáp án trùng nhau, "all of the above"), câu gần giống câu đã có, và câu nêu số liệu không có trong bài. Vị trí đáp án đúng được xáo trộn.

## 11. Continue Learning và lộ trình học theo tuần

- Khi người học cuộn qua các phần của bài, vị trí xa nhất được lưu lên server, nên dùng được trên mọi thiết bị. Khi mở lại bài sẽ có liên kết **Continue from there**, và trang chủ cùng My Learning có thẻ **Continue where you left off**. Phần này tách biệt với Bookmark.
- Trang **Learning path** (`/Learning/Recommendations`) có:
  - 3 mục tiêu trong tuần, ưu tiên theo thứ tự: bài có điểm gần nhất dưới 70%, bài đã mở nhưng chưa làm quiz, rồi bài mới từ dễ đến khó.
  - Checklist trạng thái từng mục, và câu hỏi hay làm sai (đúng dưới 50%).
  - Danh sách gợi ý đầy đủ như trước.
- Danh sách tuần được lưu một lần vào thứ Hai (giờ Việt Nam) nên giữ nguyên suốt tuần. Một mục được tính là xong khi người học đạt từ 70% điểm trở lên trong tuần đó.

---

## 12. Tài liệu và video học tập

### File được lưu ở đâu

| Nguồn | Thư mục | Đưa lên Git? | Dùng khi |
|---|---|---|---|
| **Thư mục Media** | `DigitalAccessibilityResearch1/Media/videos` và `Media/documents` | **Có** | Video, phụ đề và tài liệu dùng chung cho cả nhóm. Mỗi lần khởi động, ứng dụng tự đăng ký file mới. Hướng dẫn chi tiết: [Media/README.md](DigitalAccessibilityResearch1/Media/README.md) |
| **Admin tải lên** | `Storage:UploadPath` (mặc định `DigitalAccessibilityResearch1/App_Data/storage`) | **Không** (đã có trong `.gitignore`) | Tải file trực tiếp trên trang Admin |
| **YouTube** | Không lưu file | Chỉ lưu đường link | Video dài, hoặc không muốn đưa lên Git |

- Database chỉ lưu **thông tin** về file (tên, loại, dung lượng, khóa lưu trữ). File không bao giờ nằm trong `wwwroot`. Mọi lượt tải đều đi qua `ResourcesController`, nơi kiểm tra đăng nhập và trạng thái công khai.
- Video được phát theo từng đoạn (HTTP Range), nên tua được và không phải tải hết file.

### Lưu ý khi cả nhóm dùng chung một Atlas

File Admin **tải lên** chỉ nằm trên máy đã tải. Máy khác vẫn thấy tài liệu trong danh sách (vì dùng chung database) nhưng mở ra sẽ báo *File not available*.
Cách tránh:

- Video và tài liệu dùng chung thì **đặt vào thư mục Media rồi push lên GitHub**.
- Hoặc demo và tải file trên **một máy** duy nhất.
- Trang **Admin → Learning resources → Storage check** liệt kê file bị thiếu và file thừa.

### Sao lưu

Atlas gói miễn phí (M0) **không có sao lưu tự động**. Trước khi demo, nên:

1. Sao lưu database: `mongodump --uri "<chuỗi kết nối>" --db accesslearn --out backup/`
2. Sao chép thư mục `App_Data/storage` (nếu có file tải lên). Thư mục Media đã nằm trong Git.

### Khi deploy

- Đặt `Storage__UploadPath` trỏ tới ổ đĩa không bị xóa khi deploy lại (ví dụ ổ dữ liệu của server, hoặc volume của container).
- Thư mục `Media` được copy theo khi `dotnet publish`.
- Nếu chạy nhiều server cùng lúc, cần một nơi lưu file dùng chung. Toàn bộ code chỉ làm việc qua interface `IFileStore`, nên có thể thêm nơi lưu khác (ví dụ cloud storage) mà không phải sửa phần còn lại.

