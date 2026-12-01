# Hướng dẫn sử dụng các chức năng mới — Learning with CTL

Tài liệu hướng dẫn các chức năng được thêm trong đợt nâng cấp (M1–M7), cùng tài liệu học tập và học qua video (D1–D5). Giao diện của hệ thống bằng tiếng Anh, nên tên nút và tên mục bên dưới được giữ nguyên **in đậm** để dễ tìm.

- **Phần A** dành cho người học (tài khoản User).
- **Phần B** dành cho quản trị viên (tài khoản Admin).
- **Phần C** là kịch bản demo khoảng 7 phút.

Gặp từ chuyên môn chưa rõ (code, focus, WCAG…), xem mục [Giải thích thuật ngữ](#giải-thích-thuật-ngữ).

Cài đặt và cấu hình (MongoDB, khóa Groq) xem trong [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md).

---

## Mục đích

### Mục đích của đợt nâng cấp

Learning with CTL là nền tảng giúp sinh viên **hiểu về trợ năng số (digital accessibility)** và **trải nghiệm việc học trên một hệ thống dễ tiếp cận**. Đợt nâng cấp nhằm:

1. **Làm sâu nội dung học:** bài học không chỉ là định nghĩa ngắn, mà có thuật ngữ, tình huống thực tế, ví dụ kèm code (đoạn mã lệnh dùng để tạo trang web), góc nhìn trợ năng, câu hỏi tự kiểm tra và nguồn tham khảo đáng tin cậy.
2. **Hỗ trợ người học đúng lúc họ cần:** khi bài khó đọc, khi có thắc mắc, hoặc khi làm sai, người học được hỗ trợ ngay trong trang đang học thay vì phải tìm ở nơi khác.
3. **Giúp việc học liên tục và có định hướng:** người học biết mình đang dừng ở đâu, tuần này nên học gì, và câu nào hay làm sai.
4. **Biến kiến thức thành thực hành:** Admin dùng công cụ quét để tìm lỗi trợ năng trên chính hệ thống, và mỗi lỗi dẫn về bài học dạy cách sửa.
5. **Giảm công soạn bài mà vẫn giữ chất lượng:** AI hỗ trợ soạn câu hỏi, nhưng con người luôn là người duyệt cuối cùng.
6. **Học qua nhiều định dạng:** mỗi bài có thể kèm tài liệu tải về và video có phụ đề Anh/Việt, transcript và câu hỏi ngay trong video, để người học chọn cách học phù hợp với mình.

### Nguyên tắc khi dùng AI

- **AI là trợ giúp, không phải nguồn chân lý:** mọi nội dung AI đều có nhãn **AI-generated**, luôn kèm nội dung gốc, và hệ thống tự loại câu trả lời nêu số liệu không có trong bài.
- **Bảo vệ dữ liệu cá nhân:** AI không nhận tên hay email của người học, và câu hỏi gửi cho gia sư không được lưu lại.
- **Luôn có phương án dự phòng:** khi AI lỗi hoặc hết hạn mức, người học vẫn học được bằng nội dung gốc.

### Mục đích của tài liệu này

Giúp người học và Admin **biết chức năng mới nằm ở đâu, dùng để làm gì và dùng như thế nào**, đồng thời cung cấp một kịch bản để trình diễn hệ thống khi bảo vệ đồ án.

---

## Giải thích thuật ngữ

Các từ dưới đây được dùng trong tài liệu và trên giao diện hệ thống.

### Từ chung

| Thuật ngữ | Giải thích |
|---|---|
| **Admin / User** | Hai loại tài khoản. **User** là người học. **Admin** (quản trị viên) có thêm quyền quản lý bài học, câu hỏi, người dùng và dùng công cụ quét lỗi |
| **AI** | Trí tuệ nhân tạo: phần mềm có thể đọc và viết văn bản. Trong hệ thống, AI viết bản đơn giản của bài, trả lời câu hỏi, giải thích câu sai và soạn câu hỏi nháp |
| **Groq** | Dịch vụ cung cấp AI mà hệ thống sử dụng. **Khóa Groq** (API key) là "mật khẩu" để hệ thống được phép gọi dịch vụ này |
| **Quiz** | Bài kiểm tra trắc nghiệm ở cuối mỗi bài học (phần **Knowledge Check**) |
| **Bookmark** | Đánh dấu một bài học, kèm ghi chú của bạn, để mở lại nhanh |
| **Dashboard** | Trang tổng quan, ví dụ **Admin Dashboard** là trang quản trị |
| **Form** | Khung nhập liệu gồm các ô để điền và nút để gửi, ví dụ form soạn câu hỏi |
| **Demo** | Phần trình diễn hệ thống, ví dụ khi bảo vệ đồ án |
| **Liên kết (link)** | Chữ hoặc nút bấm vào để mở trang khác |
| **Tab (trình duyệt)** | Một trang đang mở trong trình duyệt. "Mở trong tab mới" nghĩa là trang hiện ra bên cạnh, trang cũ vẫn còn. Khác với **phím Tab** bên dưới |
| **Tài liệu học tập (Learning resources)** | Tài liệu (PDF, Word, checklist…) và video gắn với bài học. **Required** là bắt buộc, **Optional** là đọc thêm |
| **Tải xuống (download) / tải lên (upload)** | Tải xuống: lưu file từ hệ thống về máy. Tải lên: đưa file từ máy lên hệ thống |
| **YouTube** | Trang chia sẻ video. Hệ thống phát video YouTube ngay trong trang học, ở chế độ bảo vệ quyền riêng tư |
| **GitHub / push** | GitHub là nơi nhóm lưu mã nguồn. *Push* là đưa thay đổi từ máy mình lên GitHub, để cả nhóm cùng nhận được |

### Trợ năng (accessibility)

| Thuật ngữ | Giải thích |
|---|---|
| **Trợ năng số (digital accessibility)** | Thiết kế website và tài liệu số sao cho mọi người, kể cả người khuyết tật, đều dùng được |
| **WCAG** | Bộ tiêu chuẩn quốc tế về trợ năng web do tổ chức W3C ban hành. Mỗi yêu cầu có một số hiệu, ví dụ **1.4.3** là yêu cầu về độ tương phản màu chữ |
| **Trình đọc màn hình (screen reader)** | Phần mềm đọc to nội dung trên màn hình, giúp người khiếm thị dùng máy tính. Ví dụ: NVDA (Windows), VoiceOver (iPhone, Mac) |
| **Phím Tab** | Phím trên bàn phím dùng để di chuyển giữa các nút, liên kết và ô nhập liệu. **Shift+Tab** để đi ngược lại |
| **Focus (tiêu điểm)** | Vị trí đang được chọn khi dùng bàn phím, thường có viền bao quanh. Bấm Tab để chuyển focus sang phần tử tiếp theo |
| **Độ tương phản (contrast)** | Mức chênh lệch độ sáng giữa màu chữ và màu nền. Tương phản thấp thì chữ khó đọc |
| **Dyslexia** | Chứng khó đọc: khó nhận diện và xử lý chữ viết, dù trí tuệ bình thường |
| **Phóng to 200–400%** | Dùng **Ctrl** và **+** trong trình duyệt để phóng to trang, giống cách người thị lực kém thường dùng |
| **Phụ đề (captions)** | Chữ chạy theo lời nói trong video, có cả âm thanh quan trọng. Giúp người khiếm thính, và người đang ở nơi ồn ào hoặc cần yên lặng |
| **Transcript (bản ghi lời)** | Toàn bộ lời nói của video dưới dạng văn bản, đọc và tìm kiếm được |
| **Mô tả hình ảnh (audio description)** | Lời thuyết minh nói ra những thông tin chỉ có trên hình, giúp người khiếm thị hiểu video |

### Kỹ thuật

| Thuật ngữ | Giải thích |
|---|---|
| **Code (mã lệnh)** | Những dòng lệnh viết bằng ngôn ngữ lập trình để tạo ra trang web. Trong bài học, code là ví dụ minh họa cách làm đúng hoặc sai |
| **HTML** | Ngôn ngữ dùng để tạo nội dung trang web, như tiêu đề, đoạn văn, nút bấm. Ví dụ: `<button>Next question</button>` tạo ra một nút bấm |
| **CSS** | Ngôn ngữ dùng để trang trí trang web: màu sắc, cỡ chữ, khoảng cách |
| **`div` / `button`** | Hai thành phần HTML. `button` là nút bấm thật, dùng được với bàn phím. `div` chỉ là khung chứa, không bấm được bằng bàn phím nếu không lập trình thêm |
| **Thụt lề** | Khoảng trắng ở đầu dòng code, giúp code dễ đọc. Khung code giữ nguyên khoảng trắng này |
| **Copy / Ctrl+C** | Sao chép nội dung. Nhấn **Ctrl+C** để sao chép, **Ctrl+V** để dán |
| **Phần tử (element)** | Một thành phần trên trang web, như một nút, một ảnh hay một ô nhập liệu |
| **Server (máy chủ)** | Máy tính chạy hệ thống và lưu dữ liệu. Dữ liệu lưu trên server dùng được từ mọi máy |
| **Database / MongoDB** | Cơ sở dữ liệu, nơi lưu tài khoản, bài học và kết quả học. Hệ thống dùng MongoDB Atlas (lưu trên internet) |
| **Bộ nhớ đệm (cache)** | Kết quả AI đã tạo được lưu lại để lần sau hiện ngay, không cần gọi AI lần nữa |
| **Hạn mức (quota)** | Số lần tối đa được dùng một dịch vụ trong một khoảng thời gian |
| **Phiên đăng nhập** | Khoảng thời gian bạn đang đăng nhập. Hết phiên thì phải đăng nhập lại |
| **Quét (scan) / rule** | Quét là cho công cụ tự động kiểm tra lỗi trợ năng trên trang. Mỗi **rule** là một loại lỗi mà công cụ kiểm tra |
| **axe-core / Deque** | axe-core là công cụ kiểm tra trợ năng tự động, do công ty Deque phát triển. Trang hướng dẫn của Deque giải thích chi tiết cách sửa từng lỗi |
| **localhost / file .bat** | `localhost` là địa chỉ để mở hệ thống đang chạy ngay trên máy của bạn. File `.bat` là file chạy trên Windows: nhấp đúp để thực hiện một loạt lệnh |
| **README** | Tài liệu hướng dẫn kỹ thuật đi kèm mã nguồn |
| **PDF / Markdown (.md) / CSV** | PDF: tài liệu xem được trên mọi máy. Markdown: file văn bản thuần có tiêu đề và danh sách, đọc được bằng mọi trình soạn thảo. CSV: bảng tính đơn giản, mở bằng Excel |
| **MP4 / WebVTT (.vtt)** | MP4: định dạng video phổ biến. WebVTT: file phụ đề, mỗi đoạn có mốc thời gian và lời nói |

---

## Trước khi bắt đầu

| Việc | Cách làm |
|---|---|
| Mở hệ thống | Chạy `START_ACCESSLEARN.bat`, rồi mở <http://localhost:5253> |
| Đăng nhập Admin | Dùng tài khoản Admin đã được cấp (Admin cũng dùng được mọi chức năng của người học) |
| Đăng nhập người học thử | Đăng ký tài khoản mới tại **Get started**, hoặc dùng tài khoản demo `learner01@demo.accesslearn.example` với mật khẩu demo đã cấu hình |
| Chức năng AI | Chỉ hiện khi đã cấu hình khóa Groq. Nếu không thấy nút AI, xem mục 8 của README cài đặt |

> Mọi nội dung do AI tạo đều có nhãn **AI-generated**. AI có thể sai, vì vậy luôn đối chiếu với nội dung bài học.

---

# Phần A — Người học

## A1. Đọc bài học có cấu trúc

**Mục đích:** giúp người học đi từ khái niệm đến áp dụng theo một trình tự rõ ràng (thuật ngữ → giải thích → tình huống → ví dụ → tự kiểm tra), thay vì chỉ đọc một đoạn văn dài. Cấu trúc tiêu đề rõ ràng còn giúp người dùng trình đọc màn hình di chuyển nhanh giữa các phần.

Mở **Learning Centre**, chọn một bài, ví dụ **Keyboard Navigation** hoặc **Text Alternatives for Images** (hai bài mẫu có đầy đủ cấu trúc).

Một bài học có cấu trúc gồm các phần:

1. **Giới thiệu**: đoạn mở đầu.
2. **Key terms**: thuật ngữ và định nghĩa.
3. **Các phần nội dung**, mỗi phần có nhãn:
   - phần giải thích (không có nhãn),
   - **Real-world scenario**: tình huống thực tế,
   - **Worked example**: ví dụ từng bước, thường kèm code,
   - **Accessibility perspective**: góc nhìn trợ năng.
4. **Summary**: tóm tắt.
5. **Check your understanding**: câu hỏi tự kiểm tra. Hãy tự nghĩ câu trả lời trước, rồi bấm vào câu hỏi để xem đáp án.
6. **References**: nguồn tham khảo, mở trong tab mới.

### Xem và sao chép code

**Mục đích:** code là phần khó đọc nhất với người dùng phóng to, người dùng bàn phím và trình đọc màn hình. Khung code giữ nguyên thụt lề, cuộn được bằng bàn phím và sao chép bằng một nút bấm, nên người học có thể thực hành ngay.

- Code được hiển thị trong khung riêng, giữ nguyên thụt lề.
- Code dài thì cuộn **ngay trong khung**: bấm **Tab** để đưa focus vào khung, rồi dùng phím mũi tên.
- Bấm **Copy code** để sao chép. Dòng thông báo "Code copied." sẽ hiện ra, và trình đọc màn hình cũng đọc thông báo này.
- Nếu trình duyệt không cho sao chép tự động, code sẽ được bôi đen sẵn để bạn nhấn **Ctrl+C**.

### Nghe bài học

**Mục đích:** hỗ trợ người khiếm thị nhẹ, người khó đọc (dyslexia) hoặc người muốn vừa nghe vừa nhìn; bỏ qua code để phần nghe không bị rối.

Bấm **▶ Listen to lesson** (có **Pause** và **Stop**). Hệ thống đọc nội dung đang hiển thị (bản gốc hoặc bản đơn giản) và **bỏ qua code**.

## A2. Xem bản đơn giản của bài (AI)

**Mục đích:** hỗ trợ người gặp khó khăn về nhận thức hoặc đọc hiểu, người học bằng ngôn ngữ thứ hai, hoặc bất kỳ ai thấy bài quá nặng. Bản đơn giản giữ đúng các con số và tiêu chí WCAG, và người học luôn có thể quay lại bản gốc.

Ở đầu khung **Lesson Content**:

1. Bấm **Simplified (AI)**. Lần đầu mất khoảng 5–30 giây; dòng trạng thái bên dưới cho biết tiến trình.
2. Bản đơn giản có câu ngắn và từ ngữ dễ hiểu, kèm mục **Words to know** giải thích từ khó.
3. Bấm **Original** để quay lại bản gốc. Bản gốc không bao giờ bị thay thế.

Những lần sau, bản đơn giản hiện ra ngay vì đã được lưu sẵn cho mọi người học. Nếu AI không trả lời được, hệ thống thông báo và giữ nguyên bản gốc.

## A3. Hỏi gia sư AI về bài học

**Mục đích:** giải đáp thắc mắc ngay khi đang học, không phải rời trang. Gia sư chỉ trả lời trong phạm vi bài để tránh thông tin sai lệch, và hướng người học tới đúng bài khi câu hỏi nằm ngoài phạm vi.

Kéo xuống khung **Ask about this lesson**:

1. Gõ câu hỏi vào ô **Your question** (3–500 ký tự), ví dụ: *"Why should I use a button instead of a div?"*
2. Bấm **Ask the tutor**. Câu trả lời hiện bên dưới, gồm câu trả lời chính, **Key points** và có thể có **Lessons that may help**.

Lưu ý:
- Gia sư **chỉ trả lời dựa trên bài đang mở**. Nếu câu hỏi nằm ngoài bài, gia sư nói rõ và gợi ý những bài học có thật trong hệ thống.
- Câu hỏi **không được lưu lại**. Không nhập thông tin cá nhân.

## A4. Làm quiz, xem lại bài làm và nhờ AI giải thích câu sai

**Mục đích:** biến mỗi lần làm sai thành một lần học. Người học xem lại được bài làm bất cứ lúc nào, hiểu vì sao mình sai, và biết cần ôn lại phần nào, thay vì chỉ nhìn thấy điểm số.

1. Làm phần **Knowledge Check** ở cuối bài và nộp bài như trước.
2. Phần **Answer Review** hiện ngay sau khi nộp. Mỗi câu ghi rõ **Correct** hoặc **Incorrect**, đáp án bạn chọn, đáp án đúng và lời giải thích.
3. Ở mỗi câu sai có nút **Explain my mistake with AI**. Bấm vào để xem:
   - **Why your answer is incorrect**: vì sao đáp án bạn chọn chưa đúng,
   - **The key idea**: ý chính,
   - **Example**: ví dụ thực tế,
   - **What to review**: nên ôn phần nào,
   - liên kết quay lại bài học và các bài liên quan.
4. Muốn xem lại sau: vào **My Learning**, trong bảng lịch sử bấm **Review answers** ở lần làm bài cần xem. Trang này luôn mở lại được, và chỉ bạn xem được bài làm của mình.

## A5. Tiếp tục bài đang học (Continue Learning)

**Mục đích:** giảm công sức tìm lại chỗ đang học, đặc biệt hữu ích với người học bị gián đoạn, người cần nghỉ giữa chừng hoặc học trên nhiều thiết bị.

- Khi bạn cuộn qua các phần của bài, hệ thống tự ghi nhớ phần xa nhất bạn đã đọc. Vị trí được lưu trên server nên dùng được ở máy khác.
- Lần sau mở lại bài sẽ thấy dòng *"Welcome back. You last reached …"*. Bấm **Continue from there** để nhảy tới đúng phần đó.
- Ở **Home** và **My Learning** có thẻ **Continue where you left off** dẫn tới bài đang học dở.

Chức năng này khác với **Bookmarks**: Bookmark là bài và ghi chú do bạn tự lưu, còn Continue Learning do hệ thống tự ghi nhớ.

## A6. Lộ trình học trong tuần (Learning path)

**Mục đích:** biến dữ liệu học tập (điểm quiz, bài đã mở, câu hay sai) thành kế hoạch cụ thể và vừa sức cho từng tuần, giúp người học biết nên bắt đầu từ đâu và thấy được tiến bộ của mình.

Bấm **Learning path** trên thanh menu.

| Mục | Ý nghĩa |
|---|---|
| **This week's goals** | 3 bài cần học trong tuần, ưu tiên theo thứ tự: bài có điểm gần nhất dưới 70%, bài đã mở nhưng chưa làm quiz, rồi bài mới từ dễ đến khó |
| Trạng thái | **Not started** (chưa học) / **In progress** (đã mở hoặc đã làm nhưng chưa đạt) / **Done** (đã đạt từ 70% trở lên trong tuần này) |
| Thanh tiến độ | Số mục tiêu đã hoàn thành trong tuần |
| **Questions to review** | Những câu bạn trả lời đúng dưới 50% số lần, kèm liên kết tới bài để ôn |
| **All lessons in recommended order** | Toàn bộ danh sách gợi ý như trước |

Danh sách mục tiêu được tạo vào thứ Hai và giữ nguyên cả tuần. Khi bạn đạt một bài, bài đó được đánh dấu **Done** chứ không bị thay bằng bài khác.

Với mục tiêu chưa xong, dòng **Study materials** gợi ý tài liệu và video của bài đó (tài liệu bắt buộc trước).

## A7. Tài liệu học tập (Learning materials và Resources)

**Mục đích:** mỗi bài có thêm tài liệu để đọc, in hoặc dùng khi thực hành (checklist, bảng tra cứu, mẫu ghi lỗi), ngay trong trang học thay vì phải tìm ở nơi khác.

- Trong trang bài học, mục **Learning materials** nằm ngay dưới phần giới thiệu. Tài liệu **Required** (bắt buộc) đứng trước **Optional** (đọc thêm).
- Bấm tên tài liệu để xem chi tiết: loại file, dung lượng, ngày cập nhật, số lần bạn đã mở.
  - **PDF** xem được ngay trên trang (mục **Preview**), hoặc **Open in a new tab** để dùng công cụ phóng to của trình đọc PDF.
  - Các loại khác (Word, Excel, Markdown, CSV) được tải về và mở bằng ứng dụng trên máy.
- Nút tải luôn ghi rõ loại và dung lượng, ví dụ *Download (PDF, 146 KB)*, để bạn biết trước sẽ nhận được gì.
- Menu **Resources** mở thư viện tài liệu của tất cả bài học, tìm và lọc theo bài, chủ đề, loại (tài liệu/video). Mục **Recently opened** ở đầu trang giúp mở lại nhanh.

> Mở tài liệu hay xem video **không** làm bài học được tính là hoàn thành. Bài học hoàn thành khi bạn đạt quiz từ 70% trở lên.

## A8. Học qua video

**Mục đích:** học qua hình ảnh và lời giảng, với đầy đủ hỗ trợ cho người khiếm thính, người khiếm thị, người học bằng bàn phím và người thích đọc hơn nghe.

Bấm một video trong **Learning materials** hoặc **Resources**. Trang video gồm:

| Phần | Cách dùng |
|---|---|
| Khung video | Dùng các nút của trình phát. Video tải lên có nút **CC** để bật/tắt phụ đề và chọn **English** / **Tiếng Việt** |
| **Back 10 seconds**, **Speed** | Lùi 10 giây; chọn tốc độ 0.75× đến 2× (hệ thống nhớ tốc độ bạn chọn) |
| **Captions** (video YouTube) | Chọn ngôn ngữ phụ đề. Phụ đề hiện **bên dưới** khung video nên không che hình |
| **Chapters** | Danh sách các phần của video. Bấm một chương để nhảy tới; chương đang xem được đánh dấu |
| **Transcript** | Toàn bộ lời nói, đổi được Anh/Việt. Bấm một dòng để phát từ chỗ đó. Ô **Search the transcript** tìm được cả khi gõ tiếng Việt không dấu. **Download transcript** tải về file chữ |
| **Your progress** | Phần trăm video bạn đã thật sự xem. Video được tính là **Completed** khi đã xem 90%; tua nhanh tới cuối không được tính |
| **Question** | Ở một số mốc, video tự dừng và hỏi một câu trong quiz của bài. Trả lời để xem giải thích, rồi bấm **Continue the video**. Câu hỏi này để luyện tập, **không** tính vào điểm quiz |

**Xem tiếp lần sau:** vị trí xem được lưu tự động (cả khi bạn đóng trang). Lần sau mở lại, video tiếp tục từ chỗ cũ, kèm nút **Restart from the beginning**. Trang **Home**, **My Learning** và **Learning path** có thẻ **Continue watching** dẫn thẳng tới đúng giây bạn dừng.

## A9. Lưu khoảnh khắc trong video (Saved moments)

**Mục đích:** đánh dấu những đoạn quan trọng (một ví dụ hay, một định nghĩa) để ôn lại trước khi làm quiz, không phải xem lại cả video.

1. Khi đang xem, gõ ghi chú (không bắt buộc) vào ô **Note**, rồi bấm **Save this moment**. Hệ thống lưu đúng giây đang phát.
2. Khoảnh khắc hiện trong danh sách **Saved moments** bên cạnh video. Bấm để quay lại đúng chỗ đó.
3. Khoảnh khắc cũng hiện trong trang **Bookmarks**, dưới bài học tương ứng. Bấm để mở video tại đúng giây đó.

> Bấm **Remove bookmark** của một bài sẽ xóa cả ghi chú và các khoảnh khắc video của bài đó (hệ thống hỏi lại trước khi xóa).

---

# Phần B — Quản trị viên (Admin)

Mở menu tài khoản (góc phải), chọn **Admin Dashboard**.

## B1. Soạn bài học có cấu trúc

**Mục đích:** để giảng viên hoặc Admin tự làm sâu nội dung theo cùng một khuôn mẫu, không cần sửa code. Định dạng văn bản thường giúp nội dung luôn dễ tiếp cận và dễ kiểm tra.

Vào **Edit lesson** (hoặc **+ New lesson**), kéo xuống mục **Structured content (optional)**. Tất cả các ô đều là văn bản thường; để trống thì bài chỉ hiển thị phần giới thiệu.

**Key terms**: mỗi dòng một thuật ngữ, dạng `Thuật ngữ | Định nghĩa`

```
Focus indicator | The visible outline that shows which element has keyboard focus.
Skip link | A link that moves focus past repeated navigation.
```

**Sections**: mỗi phần bắt đầu bằng `## [Loại] Tiêu đề`. Loại là một trong: `Explanation`, `Scenario`, `Example`, `Accessibility`.
- Để một dòng trống giữa các đoạn văn.
- Dòng bắt đầu bằng `- ` tạo thành danh sách.
- Code đặt giữa hai dòng ` ``` `. Dòng mở có thể ghi ngôn ngữ và chú thích.

````
## [Scenario] Taking a quiz without a mouse
Minh uses only the keyboard.

- The Next control is a div, so Tab skips it.

## [Example] Fixing the Next control
Replace the div with a native button.

```HTML After: a native button
<button type="button">Next question</button>
```
````

**Summary**: đoạn tóm tắt.

**Self-check questions**: mỗi dòng dạng `Câu hỏi | Đáp án`.

**References**: mỗi dòng dạng `Tiêu đề | Tổ chức | https://địa-chỉ | yyyy-MM-dd`. Đường dẫn phải bắt đầu bằng `http(s)://`; ngày là ngày bạn truy cập nguồn.

Nếu sai định dạng, form báo lỗi kèm số dòng để sửa. Hãy kiểm tra kỹ nguồn tham khảo trước khi đưa vào bài.

## B2. Tạo câu hỏi quiz bằng AI

**Mục đích:** rút ngắn thời gian soạn ngân hàng câu hỏi, đặc biệt các câu theo tình huống thực tế. Bước duyệt bắt buộc giúp đảm bảo mọi câu hỏi đến tay người học đều đã được con người kiểm tra.

1. Vào **Questions** của một bài. Chỉ dùng được với bài **chưa có ai làm quiz**, vì bài đã có lượt làm sẽ bị khóa câu hỏi.
2. Ở mục **Draft questions with AI**, chọn **Number of drafts** (1–5), rồi bấm **Generate drafts**. Quá trình có thể mất đến khoảng 1 phút.
3. Các câu nháp hiện trong mục **AI drafts awaiting review**, kèm đáp án đúng và lời giải thích.
4. Với từng câu nháp:
   - **Review and add**: mở form câu hỏi đã điền sẵn. Kiểm tra câu hỏi, đáp án đúng, lời giải thích và phản hồi cho từng đáp án; sửa nếu cần, rồi bấm **Save question**.
   - **Reject**: loại bỏ câu nháp.

Câu nháp **không bao giờ hiển thị cho người học** cho đến khi Admin lưu. Hệ thống tự loại những câu sai mẫu, câu gần giống câu đã có, và câu nêu số liệu không có trong bài.

## B3. Quét lỗi trợ năng (Accessibility Scanner)

**Mục đích:** kiểm tra chính hệ thống có tuân thủ những gì nó dạy hay không; theo dõi lỗi qua từng lần quét để thấy rõ tiến bộ sau khi sửa; và nối mỗi lỗi với bài học tương ứng, để người sửa lỗi cũng là người học.

1. Vào **Admin Dashboard**, chọn **Accessibility scanner**.
2. Trong **Pages to scan**, chọn các trang cần quét (**Select all** / **Select none**), rồi bấm **Start scan**.
3. Chờ dòng trạng thái *"Scanning page X of Y…"* chạy xong, khoảng vài giây mỗi trang. **Giữ tab này mở** trong lúc quét.
4. Trang kết quả gồm:
   - Số trang đã quét, số lỗi, số lỗi nghiêm trọng (**Critical or serious**), số mục cần kiểm tra thủ công.
   - **Compared with the previous scan**: lỗi mới và lỗi đã sửa so với lần quét trước.
   - **Violations by rule**: mỗi lỗi có mức độ, tiêu chí WCAG, số phần tử bị ảnh hưởng, **Learn how to fix it** (liên kết tới bài học trong khóa) và hướng dẫn của Deque. Mở **Element** để xem đoạn HTML lỗi và mục **How to fix**.
   - **Needs manual review**: những mục công cụ không tự kết luận được.
5. Lịch sử các lần quét nằm ở cuối trang Scanner.

> Công cụ tự động chỉ phát hiện **một phần** lỗi. Kết quả không có lỗi không có nghĩa là đạt chuẩn WCAG. Vẫn cần thử bằng bàn phím, trình đọc màn hình và phóng to 200–400%.

**Quy trình gợi ý:** quét → sửa lỗi trong code → quét lại → mục **Compared with the previous scan** cho thấy những lỗi đã sửa.

Danh sách trang quét có thêm thư viện **Resources**, trang quản lý tài liệu và từng trang video, tài liệu đã công khai.

## B4. Quản lý tài liệu và video

**Mục đích:** gắn tài liệu và video vào đúng bài học theo cùng một quy trình, và bảo đảm mọi video đến tay người học đều có phụ đề.

Vào **Admin Dashboard** → **Learning resources** (hoặc nút **Resources** ở từng bài).

**Thêm tài liệu:** bấm **+ Add document**, chọn file, bài học, tiêu đề, mô tả, đánh dấu **Required material** nếu là tài liệu bắt buộc, rồi bật **Published**.

- Nhận: PDF, Word (.docx), PowerPoint (.pptx), Excel (.xlsx), .md, .txt, .csv, tối đa 20 MB.
- Từ chối: file có macro, file Office đời cũ, trang web, ảnh SVG, file nén. Hệ thống kiểm tra cả **nội dung** file, nên đổi đuôi một file khác thành `.pdf` sẽ không qua được.

**Thêm video:** bấm **+ Add video**, chọn một trong hai cách:

| Cách | Khi nào dùng |
|---|---|
| **Upload a video file** | Video ngắn (MP4 khuyên dùng, tối đa 500 MB). Độ dài video được tự điền |
| **YouTube video** | Dán đường link YouTube. Mọi chức năng (tiến độ, chương, transcript, câu hỏi) vẫn hoạt động |
| Thư mục **Media** (qua GitHub) | Video dùng chung cho cả nhóm: chép video và phụ đề cùng tên vào `Media/videos`, push lên GitHub. Xem `Media/README.md` |

Các mục của video:

- **Captions (WebVTT)**: tải file `.vtt` tiếng Anh và/hoặc tiếng Việt. File này tạo ra cả phụ đề lẫn transcript.
- **Chapters**: mỗi dòng một chương, ví dụ `02:15 Understanding WCAG`.
- **Questions during the video**: mỗi dòng gồm thời điểm và số thứ tự câu hỏi trong quiz của bài, ví dụ `01:30 2`. Bấm **Quiz questions of the selected lesson** để xem danh sách câu.
- **The narration describes the important visual information**: xác nhận lời thuyết minh đã nói ra những gì chỉ có trên hình.

> Video **chỉ được công khai** khi có phụ đề (hoặc xác nhận phụ đề YouTube chính xác) và đã xác nhận mục thuyết minh. Nếu thiếu, hệ thống liệt kê việc còn thiếu ngay trong danh sách.

Trong danh sách: **Publish/Unpublish** để ẩn hoặc hiện. **Delete** chỉ xóa được tài liệu chưa có ai dùng; tài liệu đã có người học mở thì chỉ ẩn được, để giữ lịch sử học.

## B5. Thống kê tài liệu và kiểm tra lưu trữ

**Mục đích:** biết tài liệu và video nào thật sự được dùng, video nào người học hay bỏ dở, để cải thiện nội dung.

- **Resource analytics**: với video có số người bắt đầu xem, số người xem xong (và tỉ lệ), phần trăm xem trung bình, **Typical drop-off** (điểm mà người chưa xem xong thường dừng), và điểm quiz trung bình của nhóm đã xem xong so với nhóm chưa xem xong. Với tài liệu có số người mở và tổng lượt mở/tải.
  - So sánh điểm quiz chỉ cho thấy **mối liên hệ**, không chứng minh video làm điểm tăng.
- **Storage check**: liệt kê tài liệu bị thiếu file (thường do tải lên ở máy khác), file thừa không thuộc tài liệu nào (có nút xóa), và file trong thư mục Media chưa được đăng ký.

---

# Giới hạn và xử lý sự cố

**Mục đích:** giới hạn số lần dùng AI giúp hạn mức miễn phí của nhà cung cấp đủ dùng cho cả lớp, và tránh việc một người dùng làm gián đoạn người khác.

| Tình huống | Giải thích và cách xử lý |
|---|---|
| Không thấy các nút AI | Server chưa cấu hình khóa Groq (README, mục 8) |
| *"Too many AI requests…"* | Mỗi người tối đa **5 yêu cầu AI mỗi phút**. Đợi 1 phút rồi thử lại |
| *"You have reached today's limit…"* | Tối đa **40 lần gọi AI mỗi ngày** cho mỗi người. Nội dung lấy từ bộ nhớ đệm không tính vào giới hạn này |
| AI chậm hoặc lỗi | Hệ thống hiển thị nội dung gốc hoặc lời giải thích gốc của bài, kèm thông báo |
| Scanner báo một trang *"redirected"* | Phiên đăng nhập đã hết hạn. Đăng nhập lại rồi quét lại |
| Không thấy **Continue from there** | Cần cuộn qua ít nhất một phần của bài và đợi vài giây để hệ thống lưu vị trí |
| Tài liệu báo *File not available* | File được tải lên ở máy khác. Tải lại file trên máy đang chạy, hoặc đặt file vào thư mục Media và push lên GitHub |
| Không thấy video vừa push lên GitHub | Pull code về rồi **khởi động lại** ứng dụng. Video không có trong `media.json` sẽ ở dạng **Draft**, Admin cần mở và công khai |
| Video YouTube không phát | Mạng chặn YouTube. Transcript vẫn đọc được; bấm **Open on YouTube** để xem trực tiếp |
| Không thấy **Continue watching** | Cần xem video ít nhất vài giây. Video đã xem xong (90%) không hiện trong thẻ này |

---

# Phần C — Kịch bản demo gợi ý (khoảng 7 phút)

**Mục đích:** trình bày nhanh và mạch lạc toàn bộ chức năng mới khi bảo vệ đồ án. Kịch bản đi theo trải nghiệm thật của một người học, rồi đến công việc của Admin.

1. **Người học** (đăng nhập `learner01…`): mở **Learning path**, giới thiệu mục tiêu tuần và mục **Questions to review**.
2. Mở bài **Keyboard Navigation**: giới thiệu cấu trúc bài, dùng **Tab** vào khung code, bấm **Copy code**.
3. Bấm **Simplified (AI)**, sau đó **Listen to lesson** để cho thấy phần đọc to dùng bản đơn giản và bỏ qua code.
4. Hỏi gia sư một câu trong bài, rồi một câu ngoài bài, để cho thấy gia sư biết giới hạn của mình.
5. Làm quiz và cố ý sai một câu, rồi bấm **Explain my mistake with AI**.
6. Quay lại **Home** để thấy thẻ **Continue where you left off**.
7. **Admin**: tạo 2 câu hỏi bằng AI, duyệt một câu, loại một câu.
8. **Admin**: chạy **Accessibility scanner** trên vài trang, mở một lỗi và bấm **Learn how to fix it** để đến bài học tương ứng. Nếu đã sửa lỗi, quét lại để thấy mục lỗi đã sửa.

**Phần mở rộng: tài liệu và video (thêm khoảng 4 phút)**

9. **Người học**: mở bài **Understanding WCAG 2.2**, chỉ mục **Learning materials**. Mở PDF quick reference để xem trước trên trang.
10. Mở video W3C: bật phụ đề **Tiếng Việt**, bấm chương **The four principles (POUR)**, tìm "nguyen tac" trong transcript.
11. Bấm chương **W3C standards and WCAG** rồi để video chạy: ở 2:20 video tự dừng và hỏi câu trong quiz. Trả lời rồi **Continue the video**.
12. Bấm **Save this moment** với ghi chú, rồi về **Home** để thấy thẻ **Continue watching**. Mở **Bookmarks** để thấy khoảnh khắc vừa lưu.
13. **Admin**: mở **Learning resources** → **Resource analytics** để xem tỉ lệ xem hết video và điểm drop-off.
