# Phương án migrate và nâng cấp AIStudy Mentor sang DigitalAccess Research

## 1. Mục tiêu

Chuyển các luồng AI hữu ích từ Android AIStudy Mentor sang ứng dụng ASP.NET Core DigitalAccess Research, nhưng giữ DigitalAccess Research làm sản phẩm trung tâm:

- Dùng chung tài khoản, dữ liệu học tập, tiến độ, lịch sử và giao diện hiện có.
- Không tạo một “AIStudy” tách rời bên trong website.
- Không để AI tự sửa điểm, hồ sơ, huy hiệu, khảo sát hoặc dữ liệu nghiên cứu.
- Tách bí mật API khỏi trình duyệt và mã nguồn.
- Giữ UI nhất quán với theme Learning with CTL, responsive và hỗ trợ tiếp cận.

## 2. Hiện trạng đã xác nhận

### AIStudy Mentor Android

- Hỏi đáp với Groq, model `llama-3.1-8b-instant`; câu trả lời có nội dung chính, giải thích đơn giản, từng bước, cách tiếp cận khác, khái niệm chính, lỗi thường gặp và câu hỏi tiếp theo.
- Hỏi từ ảnh bằng OCR ML Kit trên thiết bị rồi gửi văn bản OCR cho Groq. Đây không phải xử lý ảnh trực tiếp bằng model vision.
- Tạo quiz trắc nghiệm theo môn và độ khó; hiện yêu cầu 5 câu, mỗi câu 4 lựa chọn.
- “AI Insights” trong app hiện là quy tắc dựa trên số liệu, không gọi model AI.
- Android đang đưa Groq key vào BuildConfig của ứng dụng. Không nên chuyển tiếp mô hình lưu key này sang web.

### DigitalAccess Research

- Đã có ASP.NET Core MVC, ASP.NET Identity, các khu vực Learning, Survey, Accessibility và quản lý admin.
- Learning có trang bài học và quiz, lưu `TaskAttempt`, lịch sử/kết quả trong My Learning, analytics, bookmarks, recommendations và achievements.
- Profile đã tổng hợp số lần làm quiz, điểm trung bình, bài lưu và streak.
- Achievements đã có các huy hiệu về quiz, hoàn thành bài, điểm tuyệt đối và streak.
- Theme đang dùng Bootstrap, Inter, các màu CTL xanh dương/xanh ngọc, card bo góc, responsive và các chế độ hỗ trợ tiếp cận như tương phản cao, dark mode, tăng cỡ chữ, giảm chuyển động.
- `TaskAttempt` hiện gắn với một bài học. Quiz AI tạo từ chủ đề tự do không nên bị gán giả vào một bài có sẵn.

## 3. Nguyên tắc liên kết dữ liệu

### Một tài khoản và một nguồn dữ liệu tiến độ

Mọi cuộc trò chuyện, quiz AI, lần làm quiz và lịch sử mới phải gắn với `UserId` của ASP.NET Identity. Mỗi truy vấn lịch sử/tiến độ phải giới hạn theo người dùng hiện tại; không nhận `UserId` tùy ý từ form để đọc hay sửa dữ liệu của tài khoản khác.

### Không làm sai ý nghĩa dữ liệu hiện có

Đề xuất lưu quiz AI trong các bảng riêng, vì câu hỏi được tạo động và không nhất thiết thuộc quiz chính thức của bài học:

- `AiConversation`: chủ sở hữu, tiêu đề, bài học liên quan nếu có, ngày tạo/cập nhật.
- `AiMessage`: conversation, vai trò, nội dung, thời điểm; có giới hạn độ dài/lưu trữ.
- `AiQuiz`: chủ sở hữu, bài học liên quan nếu có, chủ đề, độ khó, câu hỏi/đáp án đã kiểm tra, thời điểm tạo.
- `AiQuizAttempt`: quiz, chủ sở hữu, câu trả lời, số câu đúng, tổng câu, điểm, thời gian hoàn thành.

Khi có đủ dữ liệu, một `LearningProgressService` tổng hợp `TaskAttempt` hiện có và `AiQuizAttempt` để cung cấp lịch sử/metrics nhất quán cho My Learning, Profile và Insights. Giữ `TaskAttempt` cho quiz của bài học hiện tại; không ghi quiz tùy ý vào một `LessonId` giả.

### Quy tắc tính tiến độ và thành tích phải minh bạch

- Các thống kê “số quiz đã làm”, điểm trung bình và xu hướng điểm có thể tính cả lần làm quiz AI đã hoàn tất, đồng thời hiển thị nhãn nguồn `Lesson quiz` hoặc `AI practice`.
- Huy hiệu tổng số quiz có thể tính các lần AI practice hợp lệ.
- Huy hiệu gắn với việc hoàn thành/đạt một bài học chỉ tính quiz chuẩn của bài học đó. Quiz AI chỉ được tính cho bài học khi nó thật sự gắn với bài học và quy tắc thành tích được công bố rõ ràng.
- Không cho điểm chưa hoàn tất, quiz lỗi hoặc kết quả fallback giả đóng góp vào hồ sơ/thành tích.
- Quy tắc AI có thể gợi ý học tiếp, nhưng không tự trao huy hiệu hoặc thay đổi điểm đã lưu.

## 4. Chức năng sau migrate

### 4.1 AI Tutor trong bài học

Thêm hành động **“Ask AI about this lesson”** trên trang Details. Khi mở từ một bài học, backend gửi model một context giới hạn gồm tiêu đề, mô tả, nội dung, mục tiêu và accessibility tip của bài đó cùng với câu hỏi. Người dùng cũng có thể hỏi câu hỏi chung từ Learning Centre.

Giao diện câu trả lời chia thành các phần dễ quét:

1. Trả lời ngắn gọn.
2. Giải thích đơn giản / từng bước.
3. Khái niệm liên quan và lỗi thường gặp.
4. Câu hỏi gợi ý để học tiếp.

Chỉ render văn bản đã được xử lý an toàn; không render HTML tùy ý từ model. Hiển thị rõ AI có thể sai và nên đối chiếu nội dung bài học.

### 4.2 Hỏi từ ảnh / OCR

Giữ trải nghiệm chọn ảnh, xem trước và xác nhận văn bản OCR trước khi gửi. Phương án MVP là OCR ở phía trình duyệt bằng thư viện OCR phù hợp (không cần API key OCR riêng); cần kiểm thử chất lượng tiếng Anh/tiếng Việt, hiệu năng thiết bị và khả năng sử dụng bằng bàn phím trước khi chốt thư viện.

Chỉ gửi văn bản người dùng đã xác nhận cho AI. Giới hạn loại/kích thước file; thông báo nội dung ảnh/văn bản nào sẽ được gửi ra dịch vụ AI. Không lưu ảnh mặc định. Nếu người dùng lưu cuộc hội thoại, cần cho biết phần văn bản OCR sẽ nằm trong lịch sử và cho phép xóa.

### 4.3 Quiz AI gắn với bài học hoặc chủ đề

- Từ trang Details: tạo quiz theo đúng nội dung bài học đang xem.
- Từ Learning Centre: tạo quiz theo chủ đề tự do, độ khó và số câu trong giới hạn server quy định.
- Server kiểm tra cấu trúc đầu ra: số câu, bốn lựa chọn, chỉ số đáp án đúng hợp lệ, độ dài văn bản. Nếu sai, báo lỗi rõ ràng hoặc thử lại có giới hạn; không thay bằng bộ câu hỏi mẫu không liên quan.
- Khi nộp bài, lưu `AiQuizAttempt`, hiển thị đáp án/giải thích, điểm, thời gian và liên kết tới bài học nếu có.
- Từ kết quả có thể chuyển tới bài học liên quan, xem lại câu sai, tạo lượt luyện tập mới hoặc lưu bài học vào Bookmarks.

### 4.4 Tiến độ, history, Profile và Achievements

- **My Learning:** trộn các loại lần làm theo thời gian, có bộ lọc `All / Lesson quizzes / AI practice`, điểm, trạng thái và liên kết xem chi tiết. Xuất CSV cần đánh dấu rõ nguồn dữ liệu.
- **Insights:** dùng các metrics hiện có và kết quả quiz AI hợp lệ để tính độ chính xác, xu hướng và nội dung yếu; câu gợi ý từ AI là lớp bổ sung, không thay thế số liệu gốc.
- **Profile:** tiếp tục dùng hồ sơ Identity hiện tại; bổ sung AI practice nếu có ích nhưng tránh nhồi các chỉ số trùng lặp.
- **Achievements:** dùng lại trang/badge CTL hiện có; giải thích rõ điều kiện huy hiệu nào tính quiz AI.
- **Bài học gần nhất:** lấy từ hoạt động mới nhất và tạo lối tắt “Continue learning”. Nếu muốn quay lại đúng vị trí đọc dở (không chỉ bài đã làm quiz), cần thêm lưu vị trí đọc theo người dùng; đây là chức năng mới, không suy ra được từ `TaskAttempt`.
- **AI history:** trang lịch sử riêng hoặc tab trong My Learning, tìm/xem lại hội thoại và quiz đã tạo, xóa từng mục. Dữ liệu lịch sử chỉ người tạo xem được.

## 5. Kiến trúc đề xuất

```text
Razor Views / Bootstrap
        |
Authenticated MVC actions (anti-forgery + validation)
        |
LearningProgressService  <----> EF Core / SQLite
        |
IAiStudyService
        |
Groq HTTP API (key chỉ ở backend)
```

- Đăng ký typed `HttpClient` và service AI trong DI; tách giao tiếp provider khỏi Controller và Razor.
- Dùng DTO riêng cho request/response, kiểm tra đầu vào và parse đầu ra có cấu trúc. Có timeout, retry/backoff giới hạn cho rate limit, thông báo lỗi phù hợp và logging không chứa nội dung riêng tư/key.
- Controller chỉ nhận yêu cầu, kiểm tra người dùng/CSRF/quyền sở hữu, gọi service và trả kết quả.
- Cần giới hạn request, token/độ dài prompt, tần suất và chi phí theo người dùng. Không log API key, prompt đầy đủ, câu trả lời hay văn bản OCR.
- Không đưa câu trả lời khảo sát hoặc dữ liệu người tham gia nghiên cứu vào prompt. Context mặc định chỉ là bài học công khai và dữ liệu học tập tối thiểu của chính người dùng.
- AI đưa ra nội dung tham khảo, không thực hiện quyết định hoặc chỉnh sửa dữ liệu nghiên cứu.

### Cấu hình API key

Groq là provider hiện có nên không cần đổi sang provider mới để bắt đầu. Tuy nhiên, key đang có trong cấu hình Android không nên dùng lại: key được lưu trong project và được đưa vào BuildConfig, nên cần thu hồi/rotate rồi chỉ cấu hình key mới cho server.

Phát triển local:

```powershell
dotnet user-secrets set "Groq:ApiKey" "<GROQ_API_KEY_MOI>" --project DigitalAccessibilityResearch1\DigitalAccessibilityResearch1.csproj
```

Production: cấu hình secret `Groq__ApiKey` trong hệ thống quản lý secrets của nơi host. Không đặt key trong `appsettings.json`, Razor, JavaScript, query string, git hoặc Android/web client. Model/provider nên cấu hình phía server để có thể thay đổi mà không phát hành lại client.

## 6. Phương án giao diện hòa hợp với theme hiện tại

### Vị trí và điều hướng

- Không thêm nhiều mục cấp cao vào navbar vốn đã có Learning Centre, My Learning, Bookmarks, Achievements, Recommendations và Insights.
- Đặt điểm vào AI ở Learning Centre, trang Details và My Learning; thêm shortcut lịch sử AI ở Profile/My Learning.
- Trong Details, đặt AI Tutor cạnh nội dung bài học và trước quiz chính thức; người dùng luôn nhìn thấy bài học đang làm context cho AI.
- Trên di động, xếp thành một cột và dùng panel/accordion; không ép giao diện chat chia đôi màn hình.

### Quy tắc visual

- Tái sử dụng `ctl-redesign.css`, Bootstrap và design tokens hiện có (`--ctl-ink`, `--ctl-sub`, `--ctl-blue`, `--ctl-border`, `--ctl-radius`); ưu tiên card nền trắng, xanh CTL và điểm nhấn teal.
- Dùng kiểu card, border, radius, khoảng cách, typography và button đang có. Không mang nguyên màu sắc/layout Android sang web.
- Giới hạn nội dung mỗi màn; tách phần trả lời thành heading ngắn, danh sách và khối “Next step”. Không để response dài thành một khối văn bản.
- Có trạng thái chờ, tiến trình, lỗi, thử lại và trạng thái rỗng rõ ràng. Không tự chuyển trang hoặc xóa câu hỏi khi có lỗi.
- Giữ ngôn ngữ nhất quán với website hiện tại; không trộn nhãn tiếng Việt/Anh trong cùng luồng nếu chưa có kế hoạch localization.

### Trải nghiệm dễ dùng và hỗ trợ tiếp cận

- Form có label/hướng dẫn rõ; mọi nút hoạt động bằng bàn phím và có focus rõ; trạng thái phản hồi dùng `aria-live` phù hợp.
- Không chỉ dùng màu để thể hiện đúng/sai, tiến độ hay trạng thái huy hiệu; kèm nhãn/văn bản/icon có tên truy cập được.
- Đảm bảo tương phản ở light/dark/high-contrast; layout không vỡ khi phóng to chữ; hỗ trợ màn hình hẹp, keyboard-only, reduced motion và screen reader.
- Với OCR, cho xem/sửa văn bản nhận diện trước khi gửi, báo lỗi dễ hiểu và cho phép bỏ ảnh để tiếp tục bằng nhập tay.
- Không tạo hiệu ứng nhấp nháy, tự phát âm thanh hoặc hoạt ảnh gây mất tập trung. Tôn trọng các cài đặt accessibility hiện có.

## 7. Các giai đoạn triển khai

### Giai đoạn 0 — Chuẩn bị và bảo mật

- Thu hồi key cũ, tạo key mới và cấu hình bằng User Secrets.
- Chốt giới hạn nội dung, lịch sử lưu bao lâu, cách xóa và quota/rate limit.
- Giữ nguyên hành vi hiện có của quiz, tiến độ và lịch sử.

### Giai đoạn 1 — Backend AI an toàn

- Thêm options/configuration, typed HttpClient và service provider.
- Xây luồng hỏi đáp có/không có lesson context.
- Validate đầu vào/đầu ra, xử lý lỗi provider, timeout và giới hạn retry.
- Viết unit tests với HTTP handler giả; không cần gọi Groq thật trong test.

### Giai đoạn 2 — Lưu trữ và tổng hợp hoạt động

- Thêm entity/migration cho hội thoại, quiz AI và quiz attempts.
- Thêm `LearningProgressService` để tổng hợp dữ liệu mà không làm hỏng ý nghĩa của `TaskAttempt`.
- Cập nhật các truy vấn Profile, My Learning, Insights, Achievements và export theo quy tắc đã công bố.
- Bảo đảm mọi truy vấn lịch sử/chi tiết được kiểm tra quyền sở hữu.

### Giai đoạn 3 — Tutor và quiz theo bài học

- Thêm giao diện hỏi đáp vào Details.
- Thêm tạo quiz từ lesson context, lưu attempt và hiển thị review.
- Nối result với My Learning, bài học liên quan, insights và achievements theo quy tắc.

### Giai đoạn 4 — Chủ đề tự do, history và OCR

- Mở quiz AI chủ đề tự do; giữ record riêng, không giả `LessonId`.
- Thêm lịch sử hội thoại/quiz và thao tác xóa.
- Thử nghiệm OCR client-side; chỉ phát hành khi đạt chất lượng, quyền riêng tư và accessibility.

### Giai đoạn 5 — UI polish và rollout

- Kiểm tra responsive, theme, dark/high contrast, keyboard và screen reader.
- Giới hạn quota ban đầu; theo dõi lỗi/rate limit bằng log đã loại bỏ dữ liệu nhạy cảm.
- Chạy thử với nhóm nhỏ, thu phản hồi, sau đó mới bật rộng.

## 8. Kiểm thử và điều kiện nghiệm thu

### Chức năng và dữ liệu

- Hỏi đáp từ Details dùng đúng lesson context; câu hỏi chung không vô tình nhận dữ liệu từ bài/người dùng khác.
- Quiz AI chỉ được chấp nhận khi cấu trúc hợp lệ; số câu/đáp án/chỉ số đúng được kiểm tra server-side.
- Lần làm quiz AI xuất hiện trong history và metrics đúng nguồn; dữ liệu built-in quiz cũ vẫn hiển thị như trước.
- Tổng quiz, điểm trung bình, tiến độ và huy hiệu khớp với quy tắc đã mô tả.
- “Bài học gần nhất” và “tiếp tục đọc” không bị nhầm: chỉ thêm resume position khi đã lưu vị trí đọc.
- Lỗi provider, rate limit, JSON hỏng, OCR rỗng và request timeout đều có thông báo/trạng thái phục hồi; không trả quiz mẫu giả làm kết quả AI.

### Bảo mật và quyền riêng tư

- Không có API key trong HTML, JavaScript, network response, repository hoặc log.
- User A không thể xem/xóa hội thoại, quiz hoặc attempt của User B bằng cách đổi ID.
- POST có antiforgery; file upload và kích thước prompt có giới hạn; có rate limiting.
- Có thể xóa lịch sử AI; dữ liệu AI không dùng lại dữ liệu Survey/participant.

### Giao diện và accessibility

- Các luồng chạy được trên desktop và mobile; không cần thao tác hover.
- Keyboard, focus, screen reader status, contrast, zoom và reduced-motion được kiểm tra.
- Giữ nguyên look-and-feel, Profile, navbar, Learning, My Learning, Achievements và các luồng đang hoạt động.

## 9. Phạm vi MVP khuyến nghị

Đợt đầu nên làm:

1. AI Tutor có context bài học, gọi Groq từ backend.
2. Tạo quiz AI gắn với bài học, lưu `AiQuizAttempt`.
3. Hiển thị kết quả trong My Learning và cập nhật metrics tổng hợp.
4. Giữ các achievements hiện tại, chỉ mở rộng huy hiệu tổng số quiz theo quy tắc minh bạch.
5. Chưa bật OCR và quiz chủ đề tự do cho tới khi flow lưu trữ, quota và UX đã ổn định.

Sau khi MVP chạy ổn định, bổ sung AI history, OCR, quiz chủ đề tự do và resume reading. Cách chia này đưa được giá trị sớm nhưng vẫn giữ liên kết dữ liệu đúng, tránh tạo trải nghiệm AI rời rạc hoặc làm sai thành tích hiện tại.
