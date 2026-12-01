# Ghi chú đề xuất nâng cấp đồ án

Tài liệu này tổng hợp các ý tưởng đã trao đổi để có thể đọc và chọn việc làm sau. Các chức năng hiện có được đối chiếu theo mô tả dự án; trước khi triển khai, nên kiểm tra lại trên phiên bản code đang dùng.

## 1. Nhận xét về nội dung bài học

Nội dung bài học hiện được cảm nhận là khá đơn giản. Nên ưu tiên làm sâu phần học liệu trước hoặc song song với việc thêm tính năng, để hệ thống có giá trị học tập rõ hơn.

### Cấu trúc gợi ý cho mỗi bài

1. **Mục tiêu học tập:** sau bài, người học có thể làm/giải thích được điều gì.
2. **Kiến thức nền và thuật ngữ:** giải thích từ chuyên môn, không chỉ liệt kê định nghĩa.
3. **Giải thích theo từng ý nhỏ:** chia nội dung thành các mục có tiêu đề, đi từ khái niệm đến áp dụng.
4. **Tình huống thực tế:** ví dụ gắn với website/LMS, sinh viên hoặc quy trình học trực tuyến.
5. **Ví dụ minh họa hoặc hướng dẫn từng bước:** chỉ rõ vấn đề, cách xử lý và lý do.
6. **Góc nhìn trợ năng:** nêu cách vấn đề ảnh hưởng đến người dùng và cách thiết kế bao quát hơn.
7. **Tóm tắt và câu hỏi tự kiểm tra:** giúp người học ôn lại kiến thức.
8. **Nguồn tham khảo:** ghi tên/tổ chức, tiêu đề, liên kết và ngày truy cập; phân biệt thông tin tham khảo với nhận định của nhóm.

### Cách làm bài học hữu ích hơn

- Dùng tình huống và câu hỏi theo ngữ cảnh, không chỉ hỏi nhớ định nghĩa.
- Với câu hỏi quiz, giải thích vì sao đáp án đúng; nếu có thể, giải thích cả những lựa chọn sai thường gặp.
- Tăng dần độ khó: nhận biết khái niệm → phân tích tình huống → đề xuất cách cải thiện.
- Với ví dụ code, trình bày trong khối code riêng, giữ thụt lề và giải thích từng phần liên quan.
- Không để màu sắc là dấu hiệu duy nhất; dùng tiêu đề, nhãn và mô tả rõ ràng.
- Kiểm tra nguồn và độ chính xác của nội dung trước khi đưa vào bài học; AI có thể hỗ trợ soạn nháp nhưng không nên là nguồn xác thực duy nhất.

## 2. Chức năng hiện có — tránh làm trùng

Theo mô tả dự án, hệ thống đã có:

- Đăng ký, đăng nhập, tài khoản User/Admin và phân quyền.
- Danh sách bài học, quiz, điều hướng câu hỏi và xem lại kết quả/giải thích.
- Lịch sử học tập, phân tích điểm số/tiến độ và xuất CSV.
- Gợi ý bài học, ưu tiên bài chưa học hoặc kết quả còn thấp.
- Bookmark bài học và ghi chú.
- Thành tích và chuỗi ngày học (streak).
- Tùy chỉnh trợ năng: cỡ chữ, tương phản cao, dark/reading mode, giãn dòng, giảm chuyển động và đọc nội dung bằng giọng nói.
- Admin quản lý bài học/câu hỏi, người dùng và xem phản hồi tổng hợp.
- Hồ sơ, trang trợ giúp và chức năng phản hồi/khảo sát.

## 3. Chức năng mới có thể bổ sung

| Chức năng | Mức độ trùng lặp | Mô tả |
|---|---|---|
| **Accessibility Scanner** | Mới | Kiểm tra các trang của chính hệ thống, báo lỗi như ảnh thiếu alt, form thiếu nhãn hoặc vấn đề tương phản; kèm mức độ và hướng sửa. Có thể dùng axe-core. |
| **AI giải thích câu trả lời sai** | Mới | Dựa trên nội dung bài học, câu hỏi và lựa chọn của người học để giải thích đáp án, đưa ví dụ hoặc gợi ý phần cần ôn. |
| **Lộ trình học cá nhân theo tuần** | Mở rộng gợi ý hiện có | Gợi ý bài học đã có; phần bổ sung là sắp xếp thành lộ trình có thứ tự, mục tiêu theo tuần và checklist hoàn thành. |
| **Continue Learning** | Mới | Lưu bài gần nhất và vị trí đọc (hoặc tiến độ câu hỏi) để người học tiếp tục từ chỗ đã dừng. Bookmark không thay thế hoàn toàn chức năng này. |
| **Accessible Code Viewer** | Mới | Hiển thị code riêng, giữ thụt lề, cho phép sao chép và cuộn dễ đọc; tô màu cú pháp là tùy chọn. |
| **Focus Mode** | Có thể gần Reading Mode | Ẩn menu/thành phần gây xao nhãng để tập trung vào bài. Chỉ nên làm nếu Reading Mode hiện tại chưa có hành vi này. |
| **Phụ đề video** | Mới, cần có video | Hiển thị phụ đề đồng bộ, có thể bật/tắt và không che nội dung quan trọng. |
| **Transcript video có tìm kiếm** | Mới, cần có video | Hiển thị lời giảng dạng văn bản, tìm từ khóa; có thể bấm vào đoạn có mốc thời gian để chuyển video đến đúng chỗ. |
| **Video chapters** | Mới, cần có video | Danh sách chương/mốc thời gian để mở nhanh phần cần học. |

### Ưu tiên nếu thời gian có hạn

1. Làm sâu nội dung bài học và câu hỏi quiz.
2. Accessibility Scanner: dễ trình diễn lỗi và kết quả cải thiện.
3. AI giải thích câu trả lời sai: tạo điểm nhấn AI trực tiếp trong trải nghiệm học.
4. Continue Learning hoặc lộ trình cá nhân: tận dụng dữ liệu và cấu trúc hiện tại.
5. Làm video, phụ đề, transcript và chapters khi đã có học liệu video phù hợp.

## 4. Cần chuẩn bị hoặc thiết lập bên ngoài

| Chức năng | Chuẩn bị bên ngoài |
|---|---|
| Accessibility Scanner | Thêm thư viện axe-core vào ứng dụng; không cần tài khoản/API. Nên bắt đầu bằng việc kiểm tra các trang của chính hệ thống. |
| AI giải thích đáp án | Chọn nhà cung cấp, tạo API key, kiểm tra hạn mức/điều khoản và chuẩn bị câu hỏi mẫu để thử. |
| Lộ trình học, Continue Learning | Không cần dịch vụ ngoài; cần thống nhất nội dung lộ trình và trạng thái nào cần lưu. |
| Code Viewer | Không cần dịch vụ ngoài nếu dùng HTML/CSS. Thư viện tô màu cú pháp như PrismJS/Highlight.js là tùy chọn; ưu tiên đóng gói cùng ứng dụng thay vì phụ thuộc CDN. |
| Focus Mode | Không cần dịch vụ ngoài; có thể làm bằng CSS/JavaScript. |
| Tính năng video | Chuẩn bị video nhóm có quyền sử dụng, phụ đề `.vtt`, transcript và mốc thời gian. Có thể lưu cùng ứng dụng để demo; không bắt buộc thuê dịch vụ hosting. |

Nếu dùng công cụ tạo transcript tự động, cần kiểm tra ngôn ngữ và độ chính xác thuật ngữ; có thể sửa phụ đề thủ công trước khi đưa vào hệ thống.

## 5. Đề xuất dịch vụ AI

### Lựa chọn phù hợp để thử nghiệm: Gemini Developer API

- Có thể tạo API key bằng [Google AI Studio](https://aistudio.google.com/api-keys).
- Xem [trang giá Gemini API](https://ai.google.dev/gemini-api/docs/pricing) trước khi tích hợp. Gói miễn phí và hạn mức phụ thuộc model/tài khoản và có thể thay đổi.
- Theo thông tin trên trang giá hiện tại, nội dung gửi qua free tier có thể được dùng để cải thiện sản phẩm của Google. Chỉ gửi nội dung bài học/câu hỏi không nhạy cảm; không gửi tên, email, mật khẩu hay dữ liệu cá nhân.
- Gọi API từ backend ASP.NET Core; không để API key trong JavaScript phía trình duyệt.
- Lưu key bằng .NET User Secrets khi phát triển hoặc biến môi trường khi triển khai; không commit key vào Git.
- Chuẩn bị thông báo/lựa chọn dự phòng khi API lỗi, hết hạn mức hoặc chậm.

### Phương án không gọi API bên ngoài

Có thể chạy model cục bộ bằng Ollama để tránh gửi nội dung ra dịch vụ ngoài. Cần cài Ollama/model và thử trên máy demo; hiệu năng phụ thuộc tài nguyên máy.

## 6. Checklist trước khi bắt đầu

- [ ] Chốt phạm vi: làm nội dung học liệu, Scanner, AI, hay nhóm tính năng nào trước.
- [ ] Chọn một bài học để làm mẫu theo cấu trúc sâu hơn, sau đó thống nhất cách áp dụng cho các bài còn lại.
- [ ] Chọn nhà cung cấp AI; kiểm tra quota, điều khoản dữ liệu và cách dự phòng.
- [ ] Tạo API key ở môi trường của nhóm và lưu an toàn, không gửi key trong chat/commit.
- [ ] Chuẩn bị bộ câu hỏi mẫu, gồm đáp án đúng và các đáp án sai, để đánh giá phản hồi AI.
- [ ] Nếu làm video, chuẩn bị video được phép sử dụng, phụ đề, transcript và timestamps.
- [ ] Xác định tiêu chí demo/kiểm thử: lỗi Scanner được phát hiện, giải thích AI bám sát bài học, hoặc tiến độ Continue Learning được khôi phục đúng.
