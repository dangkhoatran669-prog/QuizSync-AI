
# AI Experiment Log

## 1. Mục tiêu
Tích hợp Gemini AI để tạo 5 câu hỏi trắc nghiệm từ tài liệu nguồn của QuizSync.

## 2. Tài liệu nguồn
- File: `samples/documents/network.txt`
- Nội dung:
  - TCP cung cấp luồng byte có thứ tự.
  - UDP truyền datagram.
  - Trong QuizSync, TCP quản lý phòng và UDP gửi đáp án.

## 3. Cấu hình thử nghiệm
- Model: `gemini-3.5-flash-lite`
- API: Gemini generateContent
- API Key: Đọc từ biến môi trường `GEMINI_API_KEY`.
- Không lưu API Key trong mã nguồn hoặc nhật ký.

## 4. Prompt đã sử dụng
Yêu cầu Gemini:
- Tạo đúng 5 câu hỏi trắc nghiệm.
- Mỗi câu có 4 lựa chọn A, B, C, D.
- Mỗi câu chỉ có một đáp án đúng.
- Có lời giải thích cho từng câu.
- Nội dung dựa trên tài liệu nguồn, không tự bịa thông tin.
- Chỉ trả về JSON hợp lệ.

## 5. Kết quả gọi AI thật
- Ngày thử nghiệm: 26/12/2026.
- Lệnh chạy: `dotnet run --project .\src\QuizSync.Server\QuizSync.Server.csproj`
- Kết quả: Thành công.
- Thông báo: `AI tao 5 cau hoi hop le.`
- Gemini trả về JSON gồm 5 câu hỏi.
- Đã loại API Key khỏi nhật ký.

## 6. Kiểm tra cấu trúc
- Validator: `QuizValidator.Validate()`.
- Kết quả: Hợp lệ.
- Số câu hỏi: 5.
- Số lựa chọn mỗi câu: 4 (A-D).
- Mỗi câu có một đáp án đúng.
- Cả 5 câu đều có lời giải thích.

## 7. Đối chiếu nội dung với tài liệu nguồn

| Câu | Nội dung kiểm tra | Kết quả |
|---|---|---|
| 1 | TCP cung cấp luồng byte có thứ tự | Đúng |
| 2 | UDP truyền datagram | Đúng |
| 3 | TCP quản lý phòng trong QuizSync | Đúng |
| 4 | UDP gửi đáp án trong QuizSync | Đúng |
| 5 | TCP quản lý phòng và UDP gửi đáp án | Đúng |

Không phát hiện nội dung mâu thuẫn với tài liệu nguồn.

## 8. Lỗi và phần sửa
- Lần đầu: HTTP 404 Not Found khi sử dụng model `gemini-2.5-flash`.
- Đã đổi model sang `gemini-3.5-flash-lite`.
- Bổ sung thông báo lỗi HTTP kèm nội dung phản hồi.
- Lần thử tiếp theo: Gemini tạo thành công 5 câu hỏi hợp lệ.

## 9. Kết luận
Đã gọi Gemini AI thật thành công, kiểm tra cấu trúc JSON bằng QuizValidator và đối chiếu nội dung với tài liệu nguồn.

Phần thử nghiệm AI M1 của TV4 đạt kết quả yêu cầu.
