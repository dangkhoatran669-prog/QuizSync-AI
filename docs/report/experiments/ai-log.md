# AI Experiment Log

## 1. Mục tiêu

Tích hợp Gemini AI để tạo 5 câu hỏi trắc nghiệm từ tài liệu nguồn của QuizSync. Kiểm tra cấu trúc dữ liệu trả về và đối chiếu nội dung câu hỏi với tài liệu nguồn.

Ngoài ra, xây dựng chương trình kiểm thử độc lập `AiSmoke` để:
- Gọi Gemini AI thật.
- Kiểm tra cấu trúc câu hỏi bằng `QuizValidator`.
- Tự động sử dụng bộ câu hỏi dự phòng khi thiếu API Key hoặc Gemini gặp lỗi.
- Đảm bảo bộ câu hỏi dự phòng tương thích với validator hiện tại.

## 2. Tài liệu nguồn

- File: `samples/documents/network.txt`

Nội dung:

TCP cung cấp luồng byte có thứ tự.  
UDP truyền datagram.  
Trong QuizSync, TCP quản lý phòng và UDP gửi đáp án.

## 3. Cấu hình thử nghiệm

- Model: `gemini-3.5-flash-lite`.
- API: Gemini generateContent.
- API Key: Đọc từ biến môi trường `GEMINI_API_KEY`.
- API Key chỉ được sử dụng ở phía Server.
- Không lưu API Key trong mã nguồn, GitHub hoặc nhật ký.
- .NET SDK: `10.0.302`.
- Target Framework: `net10.0`.
- Chương trình kiểm thử độc lập: `tests/AiSmoke`.

## 4. Prompt thực tế đã sử dụng

Dua vao tai lieu sau, hay tao dung 5 cau hoi trac nghiem.

Yeu cau:
- Moi cau co 4 lua chon A, B, C, D.
- Moi cau chi co mot dap an dung.
- Co loi giai thich cho tung cau.
- Noi dung phai dua tren tai lieu nguon.
- Khong tu bia thong tin.

Chi tra ve JSON hop le theo cau truc:

```json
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
```

Tai lieu nguon:

TCP cung cap luong byte co thu tu. UDP truyen datagram. Trong QuizSync, TCP quan ly phong va UDP gui dap an.

## 5. Cách chạy thử nghiệm

### 5.1. Build chương trình kiểm thử

Lệnh:

```bash
dotnet build tests/AiSmoke/AiSmoke.csproj
```

Kết quả:
- Build thành công.
- Không có lỗi biên dịch.

### 5.2. Chạy chương trình kiểm thử

Lệnh:

```bash
dotnet run --project tests/AiSmoke
```

Chương trình thực hiện:
- Tìm thư mục gốc của repository.
- Đọc tài liệu nguồn `samples/documents/network.txt`.
- Đọc API Key từ biến môi trường `GEMINI_API_KEY`.
- Gọi Gemini AI nếu có API Key.
- Kiểm tra JSON trả về bằng `QuizValidator.Validate()`.
- Nếu thiếu API Key hoặc Gemini gặp lỗi, chuyển sang đọc `samples/questions/demo.json`.
- Kiểm tra bộ câu hỏi dự phòng bằng `QuizValidator`.
- In nguồn dữ liệu và số lượng câu hỏi sau khi kiểm tra thành công.

### 5.3. Kiểm tra bộ câu hỏi dự phòng

File:

`samples/questions/demo.json`

File JSON giữ nguyên cấu trúc mảng câu hỏi ở cấp gốc để tương thích với CI.

Trong `AiSmoke`, dữ liệu được bọc thành đối tượng có thuộc tính `questions` trong bộ nhớ để sử dụng `QuizValidator`, không thay đổi file mẫu.

## 6. Kết quả gọi AI thật

- Ngày thử nghiệm: 26/12/2026.
- Model: `gemini-3.5-flash-lite`.
- Lần thử đầu: HTTP 404 Not Found.
- Lần thử tiếp theo: Thành công.

Thông báo terminal ở lần thử trước:

```text
QuizSync Server setup OK.
AI tao 5 cau hoi hop le.
```

Gemini đã trả về JSON gồm 5 câu hỏi trắc nghiệm.

## 7. Phản hồi JSON thực tế từ Gemini

```json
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
      "explanation": "Theo tài liệu, TCP cung cấp luồng byte có thứ tự."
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
      "explanation": "Theo tài liệu, UDP truyền datagram."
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
      "explanation": "Theo tài liệu, TCP quản lý phòng và UDP gửi đáp án."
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
      "explanation": "Theo tài liệu, TCP quản lý phòng và UDP gửi đáp án."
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
      "explanation": "Theo tài liệu, TCP quản lý phòng và UDP gửi đáp án."
    }
  ]
}
```

## 8. Kiểm tra cấu trúc dữ liệu

- Validator: `QuizValidator.Validate()`.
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

- Lần đầu sử dụng model `gemini-2.5-flash` gặp lỗi HTTP 404 Not Found.
- Đã đổi model sang `gemini-3.5-flash-lite`.
- Bổ sung xử lý lỗi HTTP để hiển thị mã trạng thái khi API gặp lỗi.
- Tách chương trình kiểm thử AI khỏi `src/QuizSync.Server/Program.cs` sang `tests/AiSmoke`.
- Bổ sung cơ chế fallback sang `samples/questions/demo.json`.
- Không đưa API Key vào mã nguồn hoặc nhật ký.

## 11. Kết quả kiểm thử AiSmoke

### 11.1. Kiểm thử khi có API Key

Lệnh:

```bash
dotnet run --project tests/AiSmoke
```

Điều kiện:
- Biến môi trường `GEMINI_API_KEY` đã được thiết lập trong phiên PowerShell.

Kết quả thực tế:

```text
Nguon: Gemini
So cau hoi: 5
```

Đánh giá:
- Gọi Gemini AI thành công.
- JSON được kiểm tra bằng `QuizValidator`.
- Có đủ 5 câu hỏi hợp lệ.
- Chương trình xác định đúng nguồn dữ liệu là Gemini.

### 11.2. Kiểm thử khi không có API Key

Lệnh thực hiện trong PowerShell:

```powershell
Remove-Item Env:GEMINI_API_KEY -ErrorAction SilentlyContinue
dotnet run --project tests/AiSmoke
```

Kết quả thực tế:

```text
Khong co GEMINI_API_KEY. Su dung demo.json.
Nguon: demo.json
So cau hoi: 5
```

Đánh giá:
- Chương trình phát hiện không có API Key.
- Tự động đọc `samples/questions/demo.json`.
- Bộ câu hỏi dự phòng vượt qua kiểm tra của `QuizValidator`.
- Có đủ 5 câu hỏi hợp lệ.

### 11.3. Tổng hợp kết quả

| Nội dung kiểm thử | Kết quả |
|---|---|
| Build AiSmoke | Thành công |
| Gọi Gemini AI thật | Thành công |
| Kiểm tra JSON Gemini | Hợp lệ |
| Kiểm thử khi thiếu API Key | Thành công |
| Đọc demo.json | Thành công |
| Kiểm tra JSON demo.json | Hợp lệ |
| Số câu hỏi dự phòng | 5 |

## 12. Kết luận

Đã gọi Gemini AI thật bằng model `gemini-3.5-flash-lite` và kiểm tra kết quả bằng `QuizValidator`.

Đã xây dựng chương trình `tests/AiSmoke` độc lập với Server, hỗ trợ tự động chuyển sang bộ câu hỏi dự phòng khi thiếu API Key hoặc quá trình gọi AI không thành công.

Cả hai trường hợp kiểm thử thực tế đều đạt:
- Có API Key: Gemini tạo thành công 5 câu hỏi hợp lệ.
- Không có API Key: Chương trình sử dụng `demo.json` và kiểm tra thành công 5 câu hỏi.

Bộ câu hỏi dự phòng được lưu tại `samples/questions/demo.json`, giữ nguyên định dạng tương thích với CI.
