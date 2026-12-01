# Thư mục Media: video và tài liệu dùng chung qua GitHub

File đặt trong thư mục này được đưa lên GitHub cùng mã nguồn. Mỗi lần khởi động, ứng dụng tự đăng ký chúng thành **tài liệu học tập** (Learning resources). Nhờ vậy, mọi máy pull code về đều có cùng video và tài liệu.

```
Media/
├── media.json        ← (không bắt buộc) gắn file vào bài học, đặt tiêu đề, chương, câu hỏi
├── videos/           ← video .mp4 / .webm và file phụ đề .vtt
└── documents/        ← tài liệu .pdf, .docx, .pptx, .xlsx, .md, .txt, .csv
```

## 1. Thêm một video

1. Chép video vào `Media/videos/`, ví dụ `keyboard-demo.mp4`.
   - Nên dùng **MP4 (H.264 + AAC)**: mọi trình duyệt đều phát được.
   - Nên giữ mỗi file **dưới 50 MB**. GitHub cảnh báo với file trên 50 MB và **từ chối file trên 100 MB**.
     Video dài thì nén lại (ví dụ HandBrake, preset "Fast 720p30") hoặc đưa lên YouTube (xem mục 4).
2. Chép phụ đề **cùng tên** với video vào cùng thư mục:

   | Tên file | Ngôn ngữ |
   |---|---|
   | `keyboard-demo.vtt` hoặc `keyboard-demo.en.vtt` | Tiếng Anh |
   | `keyboard-demo.vi.vtt` | Tiếng Việt |

   File phụ đề phải là **WebVTT** (dòng đầu là `WEBVTT`). Nếu có file `.srt`, đổi sang `.vtt` bằng công cụ chuyển đổi trực tuyến
   hoặc sửa tay: thêm dòng `WEBVTT` ở đầu và đổi dấu phẩy trong mốc thời gian thành dấu chấm (`00:00:01,000` → `00:00:01.000`).
3. Commit và push lên GitHub. Các máy khác pull về rồi **khởi động lại ứng dụng**.

Nếu chỉ làm vậy (không sửa `media.json`), video xuất hiện ở **Admin → Learning resources** dưới dạng **Draft** (chưa công khai).
Admin bấm **Edit** để chọn bài học, viết mô tả, thêm chương, rồi bật **Published**.

> Video **chỉ được công khai khi có phụ đề**, và Admin xác nhận lời thuyết minh đã mô tả các thông tin hình ảnh quan trọng
> (WCAG 1.2.2 và 1.2.5). Khi quay, hãy vừa thao tác vừa nói thành lời những gì hiện trên màn hình.

## 2. Thêm một tài liệu

Chép file vào `Media/documents/`. Định dạng được chấp nhận: PDF, Word (.docx), PowerPoint (.pptx), Excel (.xlsx), .md, .txt, .csv (tối đa 20 MB).
File có macro (.docm…), file Office đời cũ (.doc, .ppt, .xls), trang web (.html), ảnh SVG và file nén (.zip) **không** được nhận.
Ứng dụng kiểm tra cả **nội dung** file, nên đổi đuôi một file khác thành `.pdf` sẽ bị từ chối.

## 3. Gắn sẵn vào bài học bằng `media.json` (khuyên dùng)

Thêm một mục vào mảng `resources` trong `media.json`, để khi khởi động video tự gắn vào bài và tự công khai:

```jsonc
{
  "file": "videos/keyboard-demo.mp4",
  "lesson": "Keyboard Navigation",              // đúng tên bài học (không phân biệt hoa thường)
  "title": "Keyboard navigation demo",
  "description": "Nhóm thử điều hướng trang bằng bàn phím.",
  "required": true,                             // tài liệu bắt buộc của bài
  "order": 1,                                   // thứ tự trong bài
  "publish": true,
  "narrationDescribesVisuals": true,            // lời thuyết minh đã mô tả hình ảnh quan trọng
  "chapters": [ "00:00 Introduction", "01:15 Tab and Shift+Tab" ],
  "checkpoints": [ "01:10 1" ]                  // ở 1:10 dừng video và hỏi câu 1 trong quiz của bài
}
```

- Mục nào **mới** hoặc **được sửa** thì được áp dụng ở lần khởi động tiếp theo. Mục không đổi thì giữ nguyên các thay đổi Admin đã làm trên web
  (ví dụ Admin tạm ẩn một video).
- Nếu `publish: true` nhưng chưa có phụ đề, video ở dạng Draft và sẽ được công khai tự động khi phụ đề được push lên.
- Câu hỏi trong video (`checkpoints`) lấy từ **quiz có sẵn của bài**, chỉ để luyện tập và không làm thay đổi điểm quiz.

## 4. Video YouTube

Không cần file video, chỉ cần đường link:

```jsonc
{
  "youtube": "https://www.youtube.com/watch?v=3f31oufqFSM",
  "captions": "videos/w3c-perspectives-compilation",   // dùng phụ đề .en.vtt / .vi.vtt của mình (không bắt buộc)
  "durationSeconds": 456,
  "lesson": "Introduction to Digital Accessibility",
  "title": "…",
  "publish": true,
  "narrationDescribesVisuals": true,
  "youTubeHasCaptions": false        // true nếu không có file .vtt nhưng phụ đề trên YouTube đã chính xác
}
```

Video YouTube có đủ các chức năng như video tải lên: lưu vị trí xem, tiến độ, chương, tốc độ, transcript, câu hỏi trong video, lưu khoảnh khắc.
Nếu có file `.vtt`, phụ đề của mình hiển thị **dưới** khung video (không che hình) và người học chọn được Anh/Việt.

## 5. Kiểm tra trước khi push

Chạy `dotnet test`. Bài kiểm tra `MediaFolderTests` báo lỗi nếu: file trong `media.json` không tồn tại hoặc sai định dạng,
tên bài học sai, chương/câu hỏi viết sai, hoặc phụ đề tiếng Anh và tiếng Việt có số đoạn khác nhau.

## Nguồn của các file mẫu

- `videos/w3c-intro-web-accessibility.mp4` và phụ đề tiếng Anh: W3C WAI, *Video Introduction to Web Accessibility and W3C Standards*,
  https://www.w3.org/WAI/videos/standards-and-benefits/. W3C cho phép dùng video khi ghi nguồn kèm liên kết.
- `videos/w3c-perspectives-compilation.en.vtt`: phụ đề của W3C (chuyển từ SRT) cho video YouTube *Web Accessibility Perspectives*,
  https://www.w3.org/WAI/perspective-videos/.
- Phụ đề tiếng Việt (`*.vi.vtt`) và toàn bộ thư mục `documents/`: do nhóm AccessLearn biên soạn.
