# AI Experiment Log

## 1. Mục tiêu
Tích hợp Gemini AI để tạo 5 câu hỏi trắc nghiệm từ tài liệu nguồn.

## 2. Tài liệu nguồn
- File: `samples/documents/network.txt`
- Nội dung: Kiến thức cơ bản về TCP, UDP và cách sử dụng trong QuizSync.

## 3. Prompt
Yêu cầu Gemini tạo đúng 5 câu hỏi trắc nghiệm dựa trên tài liệu nguồn.
Mỗi câu có nội dung, 4 lựa chọn A–D, một đáp án đúng và lời giải thích.

## 4. Kết quả gọi AI
- Trạng thái: Chưa thực hiện.
- Lý do: Chưa có GEMINI_API_KEY.
- Phản hồi AI: Chưa có.

## 5. Kiểm tra kết quả
- Validator: `QuizValidator.Validate()`.
- Kiểm tra cấu trúc: Đã viết validator, chưa kiểm tra trên phản hồi AI thật.
- Đối chiếu nội dung với tài liệu nguồn: Chưa thực hiện.

## 6. Kết luận
Phần tích hợp và kiểm tra cấu trúc đã được chuẩn bị. Cần API Key để thực hiện thử nghiệm AI thật và ghi nhận kết quả.
