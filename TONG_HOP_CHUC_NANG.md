# Tổng hợp chức năng hệ thống Learning with CTL (AccessLearn)

Tài liệu liệt kê **toàn bộ chức năng** của hệ thống, chia thành:

- **Chức năng cũ (C):** có sẵn trước đợt nâng cấp.
- **Chức năng mới, đợt 1 (N1–N10, M1–M7):** bài học sâu hơn, hỗ trợ AI, công cụ quét trợ năng, học liên tục.
- **Chức năng mới, đợt 2 (N11–N18, D1–D5):** tài liệu học tập và học qua video.

Cách đọc: xem **Phần 1 – Bảng tổng hợp** để nắm toàn cảnh, rồi tra **Phần 3, 4** theo mã chức năng để xem từng bước, kèm dữ liệu mẫu.
Giao diện hệ thống bằng tiếng Anh, nên tên màn hình và tên nút được giữ nguyên và **in đậm**.

---

## Mục lục

- [Phần 1 – Bảng tổng hợp](#phần-1--bảng-tổng-hợp)
- [Phần 2 – Chuẩn bị và dữ liệu mẫu](#phần-2--chuẩn-bị-và-dữ-liệu-mẫu)
- [Phần 3 – Chi tiết chức năng cũ](#phần-3--chi-tiết-chức-năng-cũ)
- [Phần 4 – Chi tiết chức năng mới](#phần-4--chi-tiết-chức-năng-mới)
- [Phần 5 – Kịch bản kiểm tra nhanh toàn hệ thống](#phần-5--kịch-bản-kiểm-tra-nhanh-toàn-hệ-thống)

---

# Phần 1 – Bảng tổng hợp

## 1.1. Chức năng cũ

| Mã | Chức năng | Màn hình (đường dẫn) | Người dùng |
|---|---|---|---|
| C1 | Đăng ký, đăng nhập, đăng xuất | **Create your account** (`/Account/Register`), **Sign in to Learning with CTL** (`/Account/Login`) | Mọi người |
| C2 | Trang chủ và chuỗi ngày học (streak) | **Home** (`/`) | Mọi người |
| C3 | Danh sách bài học, tìm kiếm, lọc theo chủ đề | **Learning Centre** (`/Learning`) | User, Admin |
| C4 | Học bài và làm quiz (điều hướng câu hỏi, đồng hồ, phản hồi) | Trang bài học (`/Learning/Details/{id}`) | User, Admin |
| C5 | Xem kết quả và giải thích ngay sau khi nộp bài | Trang bài học, phần kết quả | User, Admin |
| C6 | Lịch sử học tập, xu hướng điểm, xuất CSV | **My Learning** (`/Learning/MyLearning`) | User, Admin |
| C7 | Phân tích kết quả theo từng câu hỏi | **Learning Analytics** (`/Learning/Insights`) | User, Admin |
| C8 | Gợi ý bài học (ưu tiên bài chưa học, điểm dưới 70%) | **Your Learning Path**, mục danh sách gợi ý (`/Learning/Recommendations`) | User, Admin |
| C9 | Bookmark bài học và ghi chú | **Bookmarks & Notes** (`/Learning/Bookmarks`) | User, Admin |
| C10 | Huy hiệu thành tích và streak | **Achievements** (`/Learning/Achievements`) | User, Admin |
| C11 | Tùy chỉnh trợ năng và đọc nội dung bằng giọng nói | Thanh **Accessibility settings** trên mọi trang | Mọi người |
| C12 | Khảo sát trải nghiệm | **Student Accessibility Survey** (`/Survey`) | User, Admin |
| C13 | Hồ sơ cá nhân và trợ giúp | **Profile** (`/Account/Profile`), **Help & Support** (`/Home/Help`) | User, Admin |
| C14 | Bài tập trợ năng mẫu (bàn phím) | **Accessibility Learning Centre** (`/Accessibility`) | User, Admin |
| C15 | Quản lý bài học | **Learning Content Management** (`/Admin/Lessons`) | Admin |
| C16 | Ngân hàng câu hỏi | **Question Bank** (`/Admin/Questions/{id}`) | Admin |
| C17 | Thống kê phản hồi | **Learning Feedback Dashboard** (`/Admin/FeedbackDashboard`) | Admin |
| C18 | Phân quyền tài khoản | **User Roles** (`/Admin/Users`) | Admin |

## 1.2. Chức năng mới – đợt 1 (M0–M7)

| Mã | Chức năng | Màn hình (đường dẫn) | Người dùng | Đợt |
|---|---|---|---|---|
| — | Chuyển cơ sở dữ liệu sang MongoDB Atlas, dữ liệu mẫu phong phú | (hạ tầng, không có màn hình riêng) | — | M0 |
| N1 | Xem lại bài làm cũ | **Review answers** → trang bài làm (`/Learning/Attempt/{id}`) | User, Admin | M1 |
| N2 | AI giải thích câu trả lời sai | Nút **Explain my mistake with AI** | User, Admin | M2 |
| N3 | Bài học có cấu trúc (thuật ngữ, tình huống, ví dụ, tự kiểm tra, nguồn) | Trang bài học; Admin soạn trong form bài học | User, Admin | M3 |
| N4 | Trình xem code dễ tiếp cận | Khung code trong bài học | User, Admin | M3 |
| N5 | Bản đơn giản của bài (AI) | Nút **Original / Simplified (AI)** | User, Admin | M4 |
| N6 | Gia sư AI về bài học | Khung **Ask about this lesson** | User, Admin | M4 |
| N7 | Quét lỗi trợ năng tự động | **Accessibility Scanner** (`/Scanner`) | Admin | M5 |
| N8 | AI soạn câu hỏi quiz (Admin duyệt) | **Question Bank** → **Draft questions with AI** | Admin | M6 |
| N9 | Tiếp tục bài đang học | Thẻ **Continue where you left off**; dòng **Continue from there** | User, Admin | M7 |
| N10 | Lộ trình học trong tuần | **Your Learning Path** (`/Learning/Recommendations`) | User, Admin | M7 |

## 1.3. Chức năng mới – đợt 2 (D1–D5): tài liệu và video

| Mã | Chức năng | Màn hình (đường dẫn) | Người dùng | Đợt |
|---|---|---|---|---|
| N11 | Tài liệu của bài học và thư viện tài liệu | Mục **Learning materials** trong bài; **Learning resources** (`/Resources`) | User, Admin | D1 |
| N12 | Xem trước PDF, tải tài liệu | Trang chi tiết tài liệu (`/Resources/Details/{id}`) | User, Admin | D1 |
| N13 | Học qua video (tải lên hoặc YouTube): phụ đề Anh/Việt, transcript, chương, tốc độ | Trang video (`/Resources/Watch/{id}`) | User, Admin | D2 |
| N14 | Tiến độ xem video và **Continue watching** | Trang video; thẻ **Continue watching** | User, Admin | D3 |
| N15 | Câu hỏi trong video | Trang video, khung **Question** | User, Admin | D4 |
| N16 | Lưu khoảnh khắc video kèm ghi chú | Trang video, **Saved moments**; **Bookmarks & Notes** | User, Admin | D4 |
| N17 | Quản lý tài liệu và video; video dùng chung qua GitHub | **Learning resources** (Admin, `/ResourceAdmin`); thư mục `Media/` | Admin | D5 |
| N18 | Thống kê tài liệu, video và kiểm tra lưu trữ | **Resource analytics**, **Storage check** | Admin | D5 |

## 1.4. Các chức năng cũ được mở rộng

| Chức năng cũ | Phần mở rộng |
|---|---|
| C4 Học bài | Nội dung có cấu trúc (N3), khung code (N4), bản đơn giản (N5), gia sư AI (N6), tài liệu và video của bài (N11) |
| C5 Kết quả quiz | Giải thích câu sai bằng AI (N2), xem lại bài làm bất cứ lúc nào (N1) |
| C8 Gợi ý bài học | Thành lộ trình theo tuần có checklist (N10), kèm tài liệu cần ôn (N11) |
| C9 Bookmark | Chứa thêm các khoảnh khắc video đã lưu (N16) |
| C11 Đọc bằng giọng nói | **Listen to lesson** đọc bản đang hiển thị và bỏ qua code |
| C15 Quản lý bài học | Soạn nội dung có cấu trúc (N3); nút **Resources** cho từng bài (N17) |
| C16 Ngân hàng câu hỏi | Soạn câu hỏi bằng AI (N8) |

---

# Phần 2 – Chuẩn bị và dữ liệu mẫu

## 2.1. Mở hệ thống

1. Nhấp đúp `START_ACCESSLEARN.bat`.
2. Mở trình duyệt tới <http://localhost:5253>.

Cài đặt lần đầu (MongoDB, khóa AI) xem [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md).

## 2.2. Tài khoản

| Vai trò | Tài khoản | Ghi chú |
|---|---|---|
| Admin | Tài khoản Admin đã cấu hình trong User Secrets | Dùng được cả chức năng người học |
| Người học demo | `learner01@demo.accesslearn.example` … `learner24@…` | Mật khẩu chung là `DemoSeed:Password` đã cấu hình. Đã có sẵn lịch sử làm bài, bookmark, streak, khảo sát, tiến độ xem video |
| Người học mới | Tự đăng ký (C1) | Dùng khi muốn thử từ đầu, ví dụ Continue watching |

## 2.3. Dữ liệu có sẵn

| Loại | Số lượng | Ví dụ |
|---|---|---|
| Bài học | 16 bài, 134 câu hỏi | *Introduction to Digital Accessibility*, *Keyboard Navigation*, *Text Alternatives for Images*, *Understanding WCAG 2.2* |
| Bài có cấu trúc đầy đủ | 2 bài | *Keyboard Navigation*, *Text Alternatives for Images* |
| Tài liệu | 17 | *Keyboard testing checklist*, *WCAG 2.2 Level A and AA quick reference (PDF)*, *Accessibility test log template (CSV)* |
| Video | 2 | *Introduction to Web Accessibility and W3C Standards* (video tải lên, 4:07, phụ đề Anh/Việt, 8 chương, 2 câu hỏi); *Web Accessibility Perspectives: 10 short scenes* (YouTube, 7:36, phụ đề Anh/Việt, 10 chương, 3 câu hỏi) |

Câu hỏi mẫu dùng nhiều trong tài liệu này (bài *Keyboard Navigation*, câu 1):

> **Which key usually moves focus forward?**  A. Tab ✔ · B. … · C. … · D. …

---

# Phần 3 – Chi tiết chức năng cũ

## C1. Đăng ký, đăng nhập, đăng xuất

**Màn hình:** **Create your account** (`/Account/Register`), **Sign in to Learning with CTL** (`/Account/Login`)

**Dữ liệu mẫu:**

| Ô | Giá trị |
|---|---|
| Full name | `Nguyễn Văn An` |
| University email | `an.nguyen@student.example` |
| Password / Confirm password | `Learn2026A` (ít nhất 8 ký tự, có chữ hoa, chữ thường và số) |

**Các bước đăng ký:**

1. Ở trang chủ, mở **Create your account** (hoặc vào `/Account/Register`).
2. Nhập 4 ô như bảng trên.
3. Bấm **Create account**.
4. **Kết quả:** tài khoản có vai trò **User** được tạo và đăng nhập. Nếu email đã tồn tại hoặc hai mật khẩu khác nhau, form hiện lỗi bằng chữ cạnh ô tương ứng.

**Các bước đăng nhập:**

1. Vào **Sign in** (`/Account/Login`).
2. Nhập **Email address** `an.nguyen@student.example` và **Password** `Learn2026A`. Tích **Remember me** nếu muốn giữ đăng nhập.
3. Bấm **Sign in**.
4. **Kết quả:** chuyển vào hệ thống. Sai mật khẩu 5 lần thì tài khoản bị khóa tạm 5 phút.

**Đăng xuất:** mở menu tài khoản ở góc phải và chọn đăng xuất.

## C2. Trang chủ và chuỗi ngày học (streak)

**Màn hình:** **Home** (`/`)

1. Mở trang chủ khi đã đăng nhập.
2. Trên thanh menu có biểu tượng 🔥 với số ngày học liên tiếp, ví dụ *3*. Trình đọc màn hình đọc là *"Current streak: 3 consecutive days"*.
3. Bấm **Explore lessons** để vào danh sách bài; bấm **Discover your streak →** để xem huy hiệu.

**Quy tắc:** mỗi ngày (giờ Việt Nam) có hoạt động thì streak tăng 1. Bỏ một ngày thì streak tính lại từ đầu.

## C3. Learning Centre: danh sách, tìm kiếm, lọc bài học

**Màn hình:** **Learning Centre** (`/Learning`)

**Dữ liệu mẫu:** từ khóa `keyboard`; chủ đề `Visual Accessibility`.

1. Bấm **Learning Centre** trên menu.
2. Nhập `keyboard` vào ô tìm kiếm rồi tìm. **Kết quả:** hiện bài *Keyboard Navigation*.
3. Xóa từ khóa, chọn chủ đề `Visual Accessibility`. **Kết quả:** 3 bài *Readable Text and Colour Contrast*, *Text Alternatives for Images*, *Zoom, Reflow and Text Spacing*.
4. Mỗi thẻ bài hiện độ khó, thời gian ước tính, số câu hỏi và điểm gần nhất (nếu đã làm).
5. Bấm vào một bài để mở trang bài học.

## C4. Học bài và làm quiz

**Màn hình:** trang bài học, ví dụ *Keyboard Navigation* (`/Learning/Details/3`)

**Dữ liệu mẫu:** trả lời đúng 8/10 câu; mức đánh giá độ dễ sử dụng `4`; phản hồi `The question navigator is easy to use with the keyboard.`

1. Đọc phần **Lesson Content**, **Learning Objectives** và **Accessibility Tip**.
2. Kéo xuống **Knowledge Check**. Thanh trên cùng ghi *Question 1 of 10* và đồng hồ đếm thời gian.
3. Chọn đáp án câu 1: **A. Tab**.
4. Dùng **Next** / **Previous** hoặc bấm số câu trong thanh điều hướng để nhảy giữa các câu. Câu đã trả lời được đánh dấu. Đáp án được lưu tạm, nên tải lại trang không mất bài.
5. (Không bắt buộc) Ở **Learning Experience Feedback**, chọn mức đánh giá `4` và nhập nhận xét.
6. Bấm **Submit All Answers** và xác nhận.
7. **Kết quả:** chuyển sang phần kết quả (C5). Nếu còn câu chưa trả lời, hệ thống báo *Please answer all questions*.

## C5. Kết quả và giải thích ngay sau khi nộp

**Màn hình:** phần kết quả trong trang bài học

1. Sau khi nộp, đầu trang hiện điểm, ví dụ **80%** (*8 of 10 correct*).
2. Mỗi câu có viền và nhãn **Correct** / **Incorrect** (không chỉ dựa vào màu), đáp án bạn chọn, đáp án đúng và lời giải thích.
3. **Kết quả:** bài làm được lưu vào lịch sử (C6). Đạt từ **70%** trở lên được tính là hoàn thành bài.

## C6. My Learning: lịch sử, xu hướng điểm, xuất CSV

**Màn hình:** **My Learning** (`/Learning/MyLearning`)

**Dữ liệu mẫu:** đăng nhập `learner01@demo.accesslearn.example` (đã có nhiều lần làm bài).

1. Bấm **My Learning** trên menu.
2. Xem các ô tổng hợp: **Best score**, **Average quiz time**, **Average score**.
3. Xem mục **Score trend** (điểm qua các lần làm).
4. Xem bảng lịch sử: tên bài, ngày giờ, điểm, thời gian làm.
5. Bấm **Export CSV**. **Kết quả:** tải về file CSV mở được bằng Excel.

## C7. Learning Analytics: phân tích theo câu hỏi

**Màn hình:** **Learning Analytics** (`/Learning/Insights`)

1. Bấm **Insights** trên menu.
2. Với mỗi bài đã làm: số lần làm, điểm, thời gian, và **tỉ lệ đúng của từng câu hỏi**.
3. Bấm **Review lesson** để mở lại bài cần ôn.

## C8. Gợi ý bài học

**Màn hình:** **Your Learning Path** (`/Learning/Recommendations`), mục danh sách gợi ý đầy đủ ở cuối trang

1. Bấm **Learning path** trên menu.
2. Kéo xuống danh sách gợi ý: bài chưa học và bài có điểm gần nhất dưới 70% được xếp trước.

Từ đợt 1, trang này được mở rộng thành lộ trình theo tuần (N10).

## C9. Bookmark và ghi chú

**Màn hình:** cuối trang bài học (**Bookmark this lesson & save notes**), và **Bookmarks & Notes** (`/Learning/Bookmarks`)

**Dữ liệu mẫu:** ghi chú `Tab đi tới, Shift+Tab đi lùi. Không dùng div làm nút.`

1. Trong bài *Keyboard Navigation*, kéo xuống cuối trang.
2. Nhập ghi chú vào **Study notes**, bấm **Save lesson & notes**. **Kết quả:** thông báo *Lesson and notes saved.*
3. Bấm **View saved notes** (hoặc **Bookmarks** trên menu).
4. Ở **Bookmarks & Notes**, sửa ghi chú rồi bấm **Save notes**, hoặc bấm **Remove bookmark** để bỏ lưu.

## C10. Huy hiệu thành tích và streak

**Màn hình:** **Achievements** (`/Learning/Achievements`)

1. Bấm **Achievements** trên menu.
2. Xem streak hiện tại, streak dài nhất, và các huy hiệu kèm tiến độ:

| Huy hiệu | Điều kiện |
|---|---|
| ✦ First Steps | Hoàn thành quiz đầu tiên |
| ★ Perfect Score | Đạt 100% một quiz |
| ◈ Learning Explorer | Làm thử tất cả bài học |
| ✓ Accessibility Champion | Đạt tất cả bài học |
| ⚡ Dedicated Learner | Hoàn thành 5 quiz |
| 🔥 Streak Starter | Học 3 ngày liên tiếp |
| 🌟 Weekly Fire | Học 7 ngày liên tiếp |

## C11. Tùy chỉnh trợ năng và đọc bằng giọng nói

**Màn hình:** nút **Accessibility settings** trên thanh menu, có ở mọi trang

1. Mở **Accessibility settings**.
2. Thử lần lượt:

| Nút | Tác dụng |
|---|---|
| A+ / A− (**Increase / Decrease text size**) | Tăng, giảm cỡ chữ toàn trang |
| High contrast | Tương phản cao |
| Dark mode | Nền tối |
| Reading mode | Chế độ đọc: chữ rộng dòng, bớt thành phần phụ |
| Line spacing | Giãn dòng |
| Reduce motion | Tắt hiệu ứng chuyển động |
| **Read page** | Đọc to nội dung trang |

3. **Kết quả:** cài đặt được ghi nhớ trên trình duyệt, áp dụng cho mọi trang.
4. Trong bài học: bấm **▶ Listen to lesson**, rồi **Pause** / **Stop**. Phần đọc bỏ qua khung code, và đọc bản đơn giản nếu đang hiển thị (N5).

> Đọc bằng giọng nói cần trình duyệt có giọng đọc (Edge hoặc Chrome).

## C12. Khảo sát trải nghiệm

**Màn hình:** **Student Accessibility Survey** (`/Survey`)

**Dữ liệu mẫu:**

| Câu hỏi | Giá trị |
|---|---|
| Ease of use | 4 |
| Readability | 5 |
| Navigation | 4 |
| Task completion | 4 |
| Difficulties | `Focus outline on the quiz buttons is hard to see in dark mode.` |

1. Mở `/Survey`.
2. Chọn điểm 1–5 cho 4 tiêu chí, nhập khó khăn gặp phải.
3. Bấm **Submit survey**. **Kết quả:** phản hồi được lưu và hiện trong thống kê của Admin (C17).

## C13. Hồ sơ cá nhân và trợ giúp

**Màn hình:** **Profile** (`/Account/Profile`), **Help & Support** (`/Home/Help`)

1. Mở menu tài khoản, chọn **Profile**: xem loại tài khoản (**Student account** / **Administrator**), streak hiện tại, số quiz đã hoàn thành, điểm trung bình, số bài đã lưu, và mục **Quick access** dẫn tới Achievements, Recommended lessons, Bookmarks, Help.
2. Mở **Help & Support**: các câu hỏi thường gặp (bắt đầu bài học, streak, cài đặt trợ năng, huy hiệu).
3. Mục **Help us improve** có mẫu báo lỗi (**Problem report template**): sao chép, điền thông tin rồi gửi cho nhóm dự án. Trang này không tự gửi báo cáo.

## C14. Bài tập trợ năng mẫu

**Màn hình:** **Accessibility Learning Centre** (`/Accessibility`)

1. Mở `/Accessibility`, đọc phần **Understanding Digital Accessibility**.
2. Ở **Your accessibility task**, chọn câu trả lời (ví dụ **Tab**) trong **Choose an answer**.
3. Bấm **Submit answer**. **Kết quả:** *Correct! Your answer has been saved.* Nếu sai, hệ thống báo đáp án đúng.

## C15. Quản lý bài học (Admin)

**Màn hình:** **Learning Content Management** (`/Admin/Lessons`); form **Create a new lesson** / **Edit lesson**

**Dữ liệu mẫu (bài mới):**

| Ô | Giá trị |
|---|---|
| Title | `Accessible PDF Documents` |
| Description | `How to create PDFs that work with screen readers.` |
| Category | `Content Structure` |
| Difficulty | `Intermediate` |
| Estimated minutes | `15` |
| Introduction (lesson content) | `A tagged PDF keeps headings, lists and reading order…` |
| Learning objectives (one per line) | `Explain what a tagged PDF is` ⏎ `Check the reading order of a PDF` |
| Accessibility tip | `Always export from the source document with tags enabled.` |
| Publish this lesson to students | Chưa tích (để bổ sung câu hỏi trước) |

1. Đăng nhập Admin, mở menu tài khoản, chọn **Admin Dashboard**.
2. Bấm **+ New lesson**, nhập dữ liệu như bảng, bấm **Save lesson**.
3. **Kết quả:** bài xuất hiện trong bảng với trạng thái **Draft**. Bài chỉ hiện cho người học khi đã được công khai và có ít nhất một câu hỏi.
4. Sửa bài: bấm **Edit lesson**. Xóa bài: bấm **Delete**. Bài đã có lịch sử làm bài, bookmark hoặc tài liệu thì không xóa được, chỉ ẩn được (bỏ tích **Publish**).

## C16. Ngân hàng câu hỏi (Admin)

**Màn hình:** **Question Bank** (`/Admin/Lessons` → **Questions**)

**Dữ liệu mẫu (câu mới cho bài *Accessible PDF Documents*):**

| Ô | Giá trị |
|---|---|
| Question | `What makes a PDF readable by screen readers?` |
| A | `Tags that describe headings, lists and reading order` ✔ |
| B | `A high image resolution` |
| C | `A password on the file` |
| D | `A decorative cover page` |
| Explanation | `Tags expose the document structure to assistive technology.` |
| Giải thích theo từng đáp án | `Correct. Tags…` / `Resolution does not add structure.` / … |

1. Ở dòng bài học, bấm **Questions**.
2. Bấm **+ New question**, nhập dữ liệu, chọn đáp án đúng, bấm **Save question**.
3. Sửa bằng **Edit**, xóa bằng **Delete**.
4. Bài đã có người làm thì bị khóa thay đổi cấu trúc (thêm, xóa câu hoặc đổi đáp án đúng), để điểm cũ vẫn đúng.

## C17. Thống kê phản hồi (Admin)

**Màn hình:** **Learning Feedback Dashboard** (`/Admin/FeedbackDashboard`)

1. Ở **Admin Dashboard**, bấm **Feedback dashboard**.
2. Xem **Rating distribution** (phân bố điểm đánh giá), **Feedback by lesson** (phản hồi theo bài) và **Feedback themes (keyword-based)** (nhóm chủ đề theo từ khóa).

> Nhóm chủ đề chỉ là thống kê từ khóa, không phải phân tích định tính đã được kiểm chứng.

## C18. Phân quyền tài khoản (Admin)

**Màn hình:** **User Roles** (`/Admin/Users`)

**Dữ liệu mẫu:** tài khoản `an.nguyen@student.example` vừa đăng ký ở C1.

1. Ở **Admin Dashboard**, bấm **Manage users**.
2. Ở dòng `an.nguyen@student.example`, bấm **Grant Admin**. **Kết quả:** cột **Roles** có thêm `Admin`. Người đó cần đăng xuất rồi đăng nhập lại để có quyền mới.
3. Bấm **Remove Admin** để thu hồi.

---

# Phần 4 – Chi tiết chức năng mới

## Đợt 1 (M0–M7)

### N1. Xem lại bài làm cũ (M1)

**Màn hình:** **My Learning** → **Review answers** → trang bài làm (`/Learning/Attempt/{id}`)

**Dữ liệu mẫu:** `learner01@demo.accesslearn.example`, một lần làm bài *Keyboard Navigation*.

1. Vào **My Learning**, ở dòng lịch sử bấm **Review answers**.
2. **Kết quả:** trang bài làm hiện điểm, ngày làm, thời gian, và từng câu: bạn chọn gì, đáp án đúng, giải thích.
3. Phía dưới có **Review the lesson materials** (tài liệu và video của bài, xem N11) và nút **Study the lesson and try again**.
4. Chỉ chủ bài làm xem được. Mở bài làm của người khác sẽ báo không tìm thấy.

### N2. AI giải thích câu trả lời sai (M2)

**Màn hình:** phần kết quả (C5) hoặc trang bài làm (N1), ở câu trả lời sai

**Dữ liệu mẫu:** câu *Which key usually moves focus forward?*, cố ý chọn sai **Shift+Tab**.

1. Làm quiz, cố ý sai câu trên, rồi nộp bài.
2. Ở câu sai, bấm **Explain my mistake with AI**.
3. **Kết quả:** khung giải thích có nhãn **AI-generated**, gồm: vì sao lựa chọn của bạn sai, vì sao đáp án đúng đúng, một mẹo ghi nhớ, và phần cần ôn trong bài.
4. Bấm lại lần sau thì kết quả hiện ngay (lấy từ bộ nhớ đệm, không tính vào hạn mức).

> Cần cấu hình khóa Groq. Khi AI lỗi, hệ thống hiện lời giải thích gốc của bài. Giới hạn 5 lần/phút và 40 lần/ngày cho mỗi người.

### N3. Bài học có cấu trúc (M3)

**Màn hình:** trang bài học *Keyboard Navigation* hoặc *Text Alternatives for Images*; Admin soạn trong **Edit lesson**

**Phía người học:**

1. Mở bài *Keyboard Navigation*.
2. Nội dung được chia thành các phần có tiêu đề: thuật ngữ (**Key terms**), các phần giải thích, tình huống (**Real-world scenario**), ví dụ (**Worked example**), góc nhìn trợ năng (**Accessibility perspective**), tóm tắt (**Summary**), tự kiểm tra (**Check your understanding**, bấm để xem đáp án) và nguồn tham khảo (**References**).

**Phía Admin (dữ liệu mẫu):**

| Ô trong **Edit lesson** | Giá trị mẫu |
|---|---|
| Key terms (mỗi dòng `Thuật ngữ | Định nghĩa`) | `Tagged PDF | A PDF that contains structure tags for assistive technology` |
| Sections (mỗi phần bắt đầu bằng `## [Loại] Tiêu đề`; loại là Explanation, Scenario, Example hoặc Accessibility; code đặt giữa hai dòng ```` ``` ````) | `## [Scenario] Opening a lecture PDF` ⏎ `A student using NVDA opens…` |
| Summary | `Use tagged PDFs and check the reading order.` |
| Self-check questions (`Câu hỏi | Đáp án`) | `What is a tagged PDF? | A PDF with structure tags.` |
| References (`Tiêu đề | Tổ chức | URL | Ngày truy cập yyyy-MM-dd`) | `PDF Techniques for WCAG | W3C | https://www.w3.org/WAI/WCAG22/Techniques/#pdf | 2026-12-01` |

1. **Admin Dashboard** → **Edit lesson**.
2. Điền các ô trong phần nội dung có cấu trúc như bảng, bấm **Save lesson**.
3. **Kết quả:** trang bài học hiện đúng các phần theo thứ tự mẫu.

### N4. Trình xem code dễ tiếp cận (M3)

**Màn hình:** khung code trong phần **Example** của bài *Keyboard Navigation*

1. Bấm **Tab** cho đến khi focus vào khung code (có viền nổi bật).
2. Dùng phím mũi tên để cuộn code dài. Thụt lề được giữ nguyên.
3. Bấm **Copy code**. **Kết quả:** thông báo đã sao chép (trình đọc màn hình cũng đọc). Dán (Ctrl+V) vào trình soạn thảo để kiểm tra.

### N5. Bản đơn giản của bài (AI) (M4)

**Màn hình:** đầu mục **Lesson Content** trong trang bài học

1. Bấm **Simplified (AI)**.
2. **Kết quả:** sau vài giây, nội dung chuyển sang bản câu ngắn, từ ngữ đơn giản, nhãn **AI-generated**. Các con số và tiêu chí WCAG được giữ đúng như bản gốc.
3. Bấm **Original** để quay lại bản gốc.

### N6. Gia sư AI về bài học (M4)

**Màn hình:** khung **Ask about this lesson** trong trang bài học

**Dữ liệu mẫu:**

| Câu hỏi | Kết quả mong đợi |
|---|---|
| `Why should I use a button instead of a div for the Next control?` | Câu trả lời dựa trên nội dung bài, nhãn **AI-generated** |
| `What is the capital of France?` | Gia sư từ chối lịch sự và gợi ý hỏi trong phạm vi bài |

1. Nhập câu hỏi, bấm **Ask the tutor**.
2. Đọc câu trả lời. Câu hỏi không được lưu lại, và AI không nhận tên hay email của người học.

### N7. Accessibility Scanner (M5)

**Màn hình:** **Accessibility Scanner** (`/Scanner`), kết quả **Scan #{số}** (`/Scanner/Details/{id}`)

**Dữ liệu mẫu:** quét 4 trang: `/`, `/Learning`, `/Resources`, `/Resources/Watch/1`.

1. **Admin Dashboard** → **Accessibility scanner**.
2. Trong **Pages to scan**, bấm **Select none**, rồi tích 4 trang trên.
3. Bấm **Start scan**, giữ tab mở. Dòng trạng thái báo *Scanning page X of Y…*.
4. **Kết quả:** trang **Scan #…** gồm:
   - Số trang đã quét, số lỗi, số lỗi nghiêm trọng (**Critical or serious**), số mục cần kiểm tra thủ công.
   - **Compared with the previous scan**: lỗi mới và lỗi đã sửa so với lần trước.
   - **Violations by rule**: mức độ, tiêu chí WCAG (ví dụ *1.4.3*), số phần tử lỗi, liên kết **Learn how to fix it** tới bài học tương ứng (ví dụ *Readable Text and Colour Contrast*).
5. Sửa lỗi trong code, quét lại, rồi xem mục lỗi đã sửa.

> Công cụ tự động chỉ tìm được một phần lỗi; vẫn cần thử bằng bàn phím, trình đọc màn hình và phóng to.

### N8. AI soạn câu hỏi quiz (M6)

**Màn hình:** **Question Bank**, mục **Draft questions with AI**

**Dữ liệu mẫu:** bài *Accessible PDF Documents* (bài mới, chưa có ai làm), số câu `3`.

1. Mở **Questions** của bài.
2. Ở **Draft questions with AI**, chọn số câu `3`, bấm **Generate drafts**.
3. **Kết quả:** 3 câu nháp, **chưa hiện cho người học**. Hệ thống đã tự loại câu sai mẫu, câu trùng hoặc gần giống câu có sẵn, và câu nêu số liệu không có trong bài.
4. Câu đạt: bấm **Review and add**, kiểm tra trong form câu hỏi, bấm **Save question**.
5. Câu không đạt: bấm **Reject**.

### N9. Continue Learning: tiếp tục bài đang học (M7)

**Màn hình:** trang bài học; thẻ **Continue where you left off** ở **Home**, **My Learning**, **Learning path**

1. Mở bài *Keyboard Navigation*, cuộn xuống tới phần **Summary**, đợi khoảng 3 giây.
2. Về **Home**. **Kết quả:** thẻ **Continue where you left off** ghi *Keyboard Navigation — you last reached "Summary"*.
3. Bấm **Continue lesson**: trang mở đúng phần **Summary**.
4. Mở lại bài từ danh sách: đầu trang có dòng *Welcome back. You last reached "Summary".* và liên kết **Continue from there**.

Vị trí được lưu trên server, nên đăng nhập ở máy khác vẫn tiếp tục được.

### N10. Lộ trình học trong tuần (M7)

**Màn hình:** **Your Learning Path** (`/Learning/Recommendations`)

**Dữ liệu mẫu:** `learner01@demo.accesslearn.example`.

1. Bấm **Learning path** trên menu.
2. **This week's goals**: 3 bài trong tuần, ưu tiên theo thứ tự:
   - bài có điểm gần nhất dưới 70%,
   - bài đã mở nhưng chưa làm quiz,
   - bài mới, từ dễ đến khó.
3. Mỗi mục có trạng thái **Not started** / **In progress** / **Done**, lý do được chọn (ví dụ *Latest score 60% is below the 70% pass mark*) và **Study materials** (tài liệu, video của bài).
4. **Questions to review**: các câu bạn trả lời đúng dưới 50% số lần.
5. Làm quiz một bài trong danh sách và đạt từ 70%, quay lại trang. **Kết quả:** mục đó chuyển sang **Done** và thanh tiến độ tuần tăng.

Danh sách được tạo vào thứ Hai (giờ Việt Nam) và giữ nguyên cả tuần.

## Đợt 2 (D1–D5): tài liệu và video

### N11. Tài liệu của bài học và thư viện tài liệu (D1)

**Màn hình:** mục **Learning materials** trong trang bài học; **Learning resources** (`/Resources`)

**Dữ liệu mẫu:** bài *Understanding WCAG 2.2*; tìm `checklist`, lọc loại **Documents**.

1. Mở bài *Understanding WCAG 2.2*.
2. Dưới phần giới thiệu là **Learning materials**:
   - **Required** · Video · *Introduction to Web Accessibility and W3C Standards (W3C video)*, 4:07, phụ đề English, Tiếng Việt
   - **Optional** · PDF · *WCAG 2.2 Level A and AA quick reference (PDF)*, PDF, 146 KB
   - **Optional** · Markdown text · *… (text version)*, 5 KB
3. Bấm **Resources** trên menu để mở thư viện của tất cả bài.
4. Nhập `checklist` vào **Search**, chọn **Type** = **Documents**, bấm **Filter**. **Kết quả:** các checklist, nhóm theo bài học.
5. Mục **Recently opened** ở đầu trang liệt kê tài liệu vừa mở.

> Mở tài liệu hay xem video không làm bài được tính là hoàn thành; bài hoàn thành khi quiz đạt từ 70%.

### N12. Xem trước PDF và tải tài liệu (D1)

**Màn hình:** trang chi tiết tài liệu (`/Resources/Details/{id}`)

1. Trong **Learning materials**, bấm *WCAG 2.2 Level A and AA quick reference (PDF)*.
2. Xem thông tin: **Type and size** (*PDF, 146 KB*), bài học, ngày cập nhật, số lần bạn đã mở.
3. Mục **Preview**: PDF hiển thị ngay trong trang.
4. Bấm **Download (PDF, 146 KB)** để tải về, hoặc **Open in a new tab** để dùng công cụ của trình đọc PDF.
5. Thử với *Keyboard testing checklist* (Markdown): không có xem trước, bấm **Download** để mở bằng ứng dụng trên máy.

### N13. Học qua video (D2)

**Màn hình:** trang video (`/Resources/Watch/{id}`)

**Dữ liệu mẫu:** video *Introduction to Web Accessibility and W3C Standards*; tìm `nguyen tac` trong transcript.

1. Trong **Learning materials**, bấm tên video.
2. Bấm phát. Bấm nút **CC** của trình phát, chọn **Tiếng Việt**. **Kết quả:** phụ đề tiếng Việt chạy theo lời nói.
3. Ở **Speed**, chọn **1.5×**. Hệ thống nhớ tốc độ này cho các video sau.
4. Bấm **Back 10 seconds** để nghe lại 10 giây.
5. Ở **Chapters**, bấm **2:30 The four principles (POUR)**. **Kết quả:** video nhảy tới 2:30, chương được đánh dấu, focus vẫn ở nút vừa bấm.
6. Ở **Transcript**, bấm **Tiếng Việt**, nhập `nguyen tac` vào **Search the transcript**. **Kết quả:** *matching lines* hiện các dòng có "nguyên tắc", kể cả khi gõ không dấu.
7. Bấm một dòng transcript: video phát từ đúng dòng đó.
8. Bấm **Download transcript (Tiếng Việt, text)** để tải file chữ.

**Với video YouTube** (*Web Accessibility Perspectives: 10 short scenes*):

- Video phát ngay trong trang (chế độ bảo vệ quyền riêng tư của YouTube).
- Ô **Captions** chọn **English** / **Tiếng Việt** / **Off**. Phụ đề hiện **dưới** khung video, không che hình.
- Chương, tốc độ, transcript, tiến độ, câu hỏi và lưu khoảnh khắc hoạt động giống video tải lên.

### N14. Tiến độ xem video và Continue watching (D3)

**Màn hình:** mục **Your progress** trên trang video; thẻ **Continue watching** ở **Home**, **My Learning**, **Learning path**

**Dữ liệu mẫu:** dùng tài khoản mới đăng ký (C1) để thấy rõ từ 0%.

1. Xem video khoảng 30 giây rồi tạm dừng. **Kết quả:** **Your progress** hiện *Watched 12%* (khoảng).
2. Kéo thanh phát tới gần cuối video. **Kết quả:** tiến độ **không** tăng, vì chỉ phần thật sự được phát mới tính.
3. Quay lại khoảng 2:23, rồi về **Home**. **Kết quả:** thẻ **Continue watching** ghi *Watched 12% · stopped at 2:23* và nút **Continue at 2:23**.
4. Bấm **Continue at 2:23**. **Kết quả:** trang video báo *Welcome back. The video will continue from 2:23.* và video đứng đúng ở 2:23.
5. Bấm **Restart from the beginning** để xem lại từ đầu.
6. Xem đủ **90%** video thì mục tiến độ hiện **Completed**, và video không còn hiện trong **Continue watching**.

### N15. Câu hỏi trong video (D4)

**Màn hình:** trang video, khung **Question**

**Dữ liệu mẫu:** video giới thiệu có câu hỏi ở 2:20 (*Which organisation publishes WCAG?*) và 2:59 (*What do the letters in POUR stand for?*).

1. Bấm chương **2:05 W3C standards and WCAG**, để video chạy.
2. Ở 2:20, video **tự dừng**, khung **Question** hiện ra và focus chuyển tới câu hỏi.
3. Chọn đáp án *The W3C through its Web Accessibility Initiative*, bấm **Check answer**.
4. **Kết quả:** *Correct.* kèm giải thích. Bấm **Continue the video** để xem tiếp. Muốn bỏ qua thì bấm **Skip and continue the video**.
5. Câu hỏi lấy từ quiz của bài, chỉ để luyện tập, **không làm thay đổi điểm quiz**. Tua qua mốc câu hỏi thì câu hỏi không hiện.

### N16. Lưu khoảnh khắc video (D4)

**Màn hình:** trang video, mục **Saved moments**; **Bookmarks & Notes**

**Dữ liệu mẫu:** ghi chú `Four principles: POUR`.

1. Khi video đang ở khoảng 2:23, nhập `Four principles: POUR` vào **Note (optional)**.
2. Bấm **Save this moment**. **Kết quả:** danh sách có dòng *2:23 Four principles: POUR*, kèm thông báo đã lưu vào bookmarks.
3. Bấm dòng đó để quay lại đúng giây 2:23.
4. Mở **Bookmarks**: dưới bài *Understanding WCAG 2.2* có mục **Saved video moments** với dòng trên. Bấm để mở video tại 2:23, hoặc bấm **Delete** để xóa.

> **Remove bookmark** xóa cả ghi chú và các khoảnh khắc của bài đó (hệ thống hỏi lại trước khi xóa).

### N17. Quản lý tài liệu và video (Admin) (D5)

**Màn hình:** **Learning resources** (Admin, `/ResourceAdmin`), form **Add a document** / **Add a video** / **Edit**

**Dữ liệu mẫu 1 – tài liệu:**

| Ô | Giá trị |
|---|---|
| File | `screen-reader-test-plan.pdf` (PDF thật, dưới 20 MB) |
| Title | `Screen reader test plan` |
| Lesson | `ARIA and Screen Reader Basics` |
| Description | `Five tasks to test with NVDA before submitting the project.` |
| Required material for the lesson | Có |
| Order | `2` |
| Published | Có |

1. **Admin Dashboard** → **Learning resources** (hoặc nút **Resources** ở dòng bài học).
2. Bấm **+ Add document**, nhập dữ liệu, bấm **Add**.
3. **Kết quả:** thông báo *"Screen reader test plan" added.*, tài liệu hiện trong bài *ARIA and Screen Reader Basics*.
4. Thử chọn một file `.txt` đổi tên thành `.pdf`. **Kết quả:** lỗi *The file content does not match a PDF file.*

**Dữ liệu mẫu 2 – video YouTube:**

| Ô | Giá trị |
|---|---|
| Where does the video play from? | **YouTube video** |
| YouTube link | `https://www.youtube.com/watch?v=20SHvU2PKsM` |
| Title | `Introduction to Web Accessibility (YouTube)` |
| Lesson | `Introduction to Digital Accessibility` |
| Captions (WebVTT) | English: `intro.en.vtt`; Vietnamese: `intro.vi.vtt` (hoặc tích **The YouTube video has accurate captions**) |
| Chapters | `00:00 Introduction` ⏎ `02:30 The four principles` |
| Questions during the video | `01:30 1` (ở 1:30 hỏi câu 1 của quiz bài) |
| The narration describes the important visual information | Có |
| Source or attribution page (https) | `https://www.w3.org/WAI/videos/standards-and-benefits/` |
| Published | Có |

1. Bấm **+ Add video**, chọn **YouTube video**, nhập dữ liệu, bấm **Add**.
2. Nếu thiếu phụ đề hoặc chưa xác nhận mục thuyết minh mà vẫn bật **Published**, hệ thống báo việc còn thiếu (*To publish: …*) và không lưu.
3. Trong danh sách: **Edit** để sửa, **Publish** / **Unpublish** để hiện hoặc ẩn, **View** để xem như người học, **Delete** để xóa. Tài liệu đã có người dùng chỉ ẩn được, không xóa được.

**Dữ liệu mẫu 3 – video dùng chung qua GitHub** (khuyên dùng cho cả nhóm):

1. Chép `keyboard-demo.mp4` (dưới 50 MB), `keyboard-demo.en.vtt` và `keyboard-demo.vi.vtt` vào `DigitalAccessibilityResearch1/Media/videos/`.
2. (Không bắt buộc) Thêm một mục vào `Media/media.json` để gắn bài học, chương, câu hỏi và tự công khai. Xem [Media/README.md](DigitalAccessibilityResearch1/Media/README.md).
3. Commit và push lên GitHub. Các máy khác pull về rồi khởi động lại ứng dụng.
4. **Kết quả:** video xuất hiện trong **Learning resources** (Published nếu đã khai báo trong `media.json`, nếu không thì **Draft**).

### N18. Thống kê tài liệu, video và kiểm tra lưu trữ (Admin) (D5)

**Màn hình:** **Resource analytics** (`/ResourceAdmin/Analytics`), **Storage check** (`/ResourceAdmin/StorageCheck`)

1. Trong **Learning resources**, bấm **Resource analytics**.
2. Bảng **Videos**: số người học, số người bắt đầu xem, số người xem xong và tỉ lệ, phần trăm xem trung bình, **Typical drop-off** (điểm người chưa xem xong thường dừng), và điểm quiz trung bình của nhóm xem xong so với nhóm chưa xem xong.
   - Ví dụ với dữ liệu demo: *Introduction to Web Accessibility… — 5 started, 4 completed (80%), average 82%, drop-off 58% of the video*.
   - So sánh điểm quiz chỉ cho thấy **mối liên hệ**, không chứng minh video làm điểm tăng.
3. Bảng **Documents**: số người đã mở và tổng lượt mở/tải của từng tài liệu.
4. Bấm **Storage check**:
   - **Records whose file is missing**: tài liệu có trong danh sách nhưng thiếu file (thường do tải lên ở máy khác).
   - **Uploaded files not used by any record**: file thừa, có nút **Delete unused uploaded files**.
   - **Media folder files not registered**: file trong thư mục Media chưa được đăng ký (khởi động lại ứng dụng để đăng ký).

---

# Phần 5 – Kịch bản kiểm tra nhanh toàn hệ thống

Khoảng 15 phút, đi qua các chức năng chính theo đúng trải nghiệm thật.

| Bước | Tài khoản | Thao tác | Chức năng | Kết quả mong đợi |
|---|---|---|---|---|
| 1 | Khách | Đăng ký `an.nguyen@student.example` / `Learn2026A` | C1 | Vào hệ thống với vai trò User |
| 2 | An | Bật **Accessibility settings** → A+, Dark mode | C11 | Chữ lớn hơn, nền tối, được ghi nhớ |
| 3 | An | **Learning Centre** → tìm `keyboard` → mở bài | C3, N3 | Bài có thuật ngữ, tình huống, ví dụ, tự kiểm tra |
| 4 | An | Tab vào khung code → **Copy code** | N4 | Thông báo đã sao chép |
| 5 | An | **Simplified (AI)** → **Listen to lesson** | N5, C11 | Bản đơn giản được đọc to, bỏ qua code |
| 6 | An | Hỏi gia sư `Why use a button instead of a div?` | N6 | Câu trả lời dựa trên bài |
| 7 | An | Làm quiz, cố ý sai câu 1 → **Submit All Answers** | C4, C5 | Điểm 90%, câu 1 đánh dấu **Incorrect** |
| 8 | An | **Explain my mistake with AI** | N2 | Giải thích nhãn **AI-generated** |
| 9 | An | Lưu ghi chú `Tab đi tới, Shift+Tab đi lùi` | C9 | Xuất hiện trong **Bookmarks & Notes** |
| 10 | An | Mở bài *Understanding WCAG 2.2* → video trong **Learning materials** | N11, N13 | Phụ đề Anh/Việt, 8 chương, transcript |
| 11 | An | Chương **2:05** → để chạy tới 2:20 → trả lời câu hỏi | N15 | Video dừng, *Correct.*, điểm quiz không đổi |
| 12 | An | **Save this moment** `Four principles: POUR` → về **Home** | N16, N14 | Thẻ **Continue watching** ở 2:2x |
| 13 | An | Mở PDF quick reference → **Download** | N12 | Xem trước được, tải về được |
| 14 | An | **My Learning** → **Review answers**; **Learning path** | C6, N1, N10 | Xem lại bài làm; mục tiêu tuần có **Study materials** |
| 15 | Admin | Thêm tài liệu PDF cho bài *ARIA and Screen Reader Basics*; thử file giả | N17 | PDF thật được nhận, file giả bị từ chối |
| 16 | Admin | **Generate drafts** cho một bài chưa có người làm → duyệt 1, loại 1 | N8 | Chỉ câu đã duyệt hiện cho người học |
| 17 | Admin | **Accessibility scanner** quét `/Resources` và trang video | N7 | Kết quả theo rule, liên kết **Learn how to fix it** |
| 18 | Admin | **Resource analytics**, **Storage check**, **Feedback dashboard** | N18, C17 | Có số liệu; không có file bị thiếu |
| 19 | Admin | **Manage users** → **Grant Admin** cho An | C18 | Cột Roles có `Admin` |

---

Tài liệu liên quan:

- Hướng dẫn sử dụng chi tiết, có mục đích từng chức năng và giải thích thuật ngữ: [HUONG_DAN_SU_DUNG.md](HUONG_DAN_SU_DUNG.md)
- Cài đặt, cấu hình, lưu trữ file: [README_MONGODB_SETUP.md](README_MONGODB_SETUP.md)
- Thêm video và tài liệu qua GitHub: [DigitalAccessibilityResearch1/Media/README.md](DigitalAccessibilityResearch1/Media/README.md)
