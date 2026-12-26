# AI Experiment Log

## 1. Mục tiêu

Tích hợp Gemini AI để tạo 5 câu hỏi trắc nghiệm từ tài liệu nguồn của QuizSync. Kiểm tra cấu trúc dữ liệu trả về và đối chiếu nội dung câu hỏi với tài liệu nguồn.

## 2. Tài liệu nguồn

- File: `samples/documents/network.txt`

Nội dung:

TCP cung cấp luồng byte có thứ tự.
UDP truyền datagram.
Trong QuizSync, TCP quản lý phòng và UDP gửi đáp án.

## 3. Cấu hình thử nghiệm

- Model: `gemini-3.5-flash-lite`
- API: Gemini generateContent.
- API Key: Đọc từ biến môi trường `GEMINI_API_KEY`.
- API Key chỉ được sử dụng ở phía Server.
- Không lưu API Key trong mã nguồn, GitHub hoặc nhật ký.

## 4. Prompt thực tế đã sử dụng

Dua vao tai lieu sau, hay tao dung 5 cau hoi trac nghiem.
Yeu cau:
- Moi cau co 4 lua chon A, B, C, D.
- Moi cau chi co mot dap an dung.
- Co loi giai thich cho tung cau.
- Noi dung phai dua tren tai lieu nguon.
- Khong tu bia thong tin.

Chi tra ve JSON hop le theo cau truc:
{
  "questions": [
    {
      "text": "Noi dung cau hoi",
      "options": {
        "A": "Lua chon A",
        "B": "Lua chon B",
        "C": "Lua chon C",
        "D": "Lua chon D"
      },
      "correct": "A",
      "explanation": "Giai thich dap an"
    }
  ]
}

Tai lieu nguon:
TCP cung cap luong byte co thu tu. UDP truyen datagram. Trong QuizSync, TCP quan ly phong va UDP gui dap an.

## 5. Cách chạy thử nghiệm

Lệnh chạy:

dotnet run --project .\src\QuizSync.Server\QuizSync.Server.csproj

Chương trình thực hiện:
- Đọc API Key từ biến môi trường GEMINI_API_KEY.
- Đọc tài liệu nguồn network.txt.
- Gửi yêu cầu tạo câu hỏi đến Gemini.
- Nhận phản hồi JSON.
- Kiểm tra dữ liệu bằng QuizValidator.Validate().

## 6. Kết quả gọi AI thật

- Ngày thử nghiệm: 26/12/2026.
- Model: gemini-3.5-flash-lite.
- Lần thử đầu: HTTP 404 Not Found.
- Lần thử tiếp theo: Thành công.

Thông báo terminal:

QuizSync Server setup OK.
AI tao 5 cau hoi hop le.

Gemini đã trả về JSON gồm 5 câu hỏi trắc nghiệm.

## 7. Phản hồi JSON thực tế từ Gemini

{
  "questions": [
    {
      "text": "TCP cung cấp loại luồng dữ liệu nào theo tài liệu?",
      "options": {
        "A": "Luồng byte ngẫu nhiên",
        "B": "Luồng byte có thứ tự",
        "C": "Luồng datagram có thứ tự",
        "D": "Luồng gói tin không thứ tự"
      },
      "correct": "B",
      "explanation": "Theo tài liệu, 'TCP cung cấp luồng byte có thứ tự.'"
    },
    {
      "text": "Giao thức nào được sử dụng để truyền datagram?",
      "options": {
        "A": "TCP",
        "B": "HTTP",
        "C": "UDP",
        "D": "FTP"
      },
      "correct": "C",
      "explanation": "Theo tài liệu, 'UDP truyền datagram.'"
    },
    {
      "text": "Trong QuizSync, giao thức TCP có nhiệm vụ gì?",
      "options": {
        "A": "Gửi đáp án",
        "B": "Quản lý phòng",
        "C": "Truyền datagram",
        "D": "Nhận câu hỏi"
      },
      "correct": "B",
      "explanation": "Theo tài liệu, 'Trong QuizSync, TCP quản lý phòng và UDP gửi đáp án.'"
    },
    {
      "text": "Trong QuizSync, giao thức UDP thực hiện công việc gì?",
      "options": {
        "A": "Quản lý phòng",
        "B": "Cung cấp luồng byte",
        "C": "Gửi đáp án",
        "D": "Tạo kết nối"
      },
      "correct": "C",
      "explanation": "Theo tài liệu, 'Trong QuizSync, TCP quản lý phòng và UDP gửi đáp án.'"
    },
    {
      "text": "Phát biểu nào sau đây đúng theo tài liệu nguồn về QuizSync?",
      "options": {
        "A": "UDP quản lý phòng và TCP gửi đáp án",
        "B": "TCP quản lý phòng và UDP gửi đáp án",
        "C": "Cả TCP và UDP đều dùng để gửi đáp án",
        "D": "Cả TCP và UDP đều dùng để quản lý phòng"
      },
      "correct": "B",
      "explanation": "Theo tài liệu, 'Trong QuizSync, TCP quản lý phòng và UDP gửi đáp án.'"
    }
  ]
}

## 8. Kiểm tra cấu trúc dữ liệu

- Validator: QuizValidator.Validate().
- Kết quả: Hợp lệ.
- Số câu hỏi: 5.
- Số lựa chọn mỗi câu: 4 (A, B, C, D).
- Mỗi câu có một đáp án đúng.
- Mỗi câu có lời giải thích.

## 9. Đối chiếu nội dung với tài liệu nguồn

| Câu | Nội dung kiểm tra | Kết quả |
|---|---|---|
| 1 | TCP cung cấp luồng byte có thứ tự | Đúng |
| 2 | UDP truyền datagram | Đúng |
| 3 | TCP quản lý phòng trong QuizSync | Đúng |
| 4 | UDP gửi đáp án trong QuizSync | Đúng |
| 5 | TCP quản lý phòng và UDP gửi đáp án | Đúng |

Không phát hiện nội dung mâu thuẫn với tài liệu nguồn.

## 10. Lỗi và phần sửa

- Lần đầu sử dụng model gemini-2.5-flash gặp lỗi HTTP 404 Not Found.
- Đã đổi model sang gemini-3.5-flash-lite.
- Bổ sung xử lý lỗi HTTP để hiển thị mã trạng thái và nội dung phản hồi khi API gặp lỗi.
- Lần thử tiếp theo Gemini tạo thành công 5 câu hỏi hợp lệ.

## 11. Kết luận

Đã gọi Gemini AI thật thành công bằng model gemini-3.5-flash-lite.

Kết quả được kiểm tra cấu trúc bằng QuizValidator.Validate() và đối chiếu nội dung với tài liệu nguồn network.txt.

Bộ câu hỏi dự phòng được lưu tại samples/questions/demo.json.

Phần thử nghiệm AI M1 của TV4 đã thực hiện các bước tích hợp AI, gọi AI thật, kiểm tra cấu trúc dữ liệu và đối chiếu nội dung với tài liệu nguồn.
