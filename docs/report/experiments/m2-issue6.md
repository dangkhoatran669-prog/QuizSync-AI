# M2 · Kiểm tra tích hợp Server cho #6

Ngày 02/01/2027 · Windows · .NET 10.0.405 · hai client trên cùng máy qua TCP và UDP. Dùng dữ liệu mẫu, không dùng khóa AI.

## Phạm vi bàn giao

- Nền `develop` tại `a61fa96`. Giữ phần kiểm tra UDP, log JSONL, chế độ thử mất ACK và bài thử hai client từ đóng góp TV2 ở `5f1df83`.
- Dùng solution, các project và `samples/questions/demo.json` của nhóm. Bộ đề là mảng có trường `correct`. Server chép tệp sang thư mục chạy khi build.
- Sau WELCOME, server chặn CREATE và JOIN lặp lại, tiếp tục nhận PING và LEAVE. PONG trả lại `clientTimeMs`. FINISH mang cùng `gameId` với QUESTION và RESULT.
- Sau khi nhận đáp án hợp lệ, gửi lại lựa chọn ngoài A–D trả `invalid` kể cả khi trùng seq. Lựa chọn hợp lệ gửi lại trả `duplicate`, không thay đổi điểm.

## Chạy lại trong hai cửa sổ PowerShell từ thư mục gốc

**Cửa sổ chạy server** · Dùng hai cổng mặc định đang trống. Mỗi câu dài 2 giây để thử nhanh.

```powershell
dotnet build QuizSync.slnx -c Release
dotnet test QuizSync.slnx -c Release --no-build
$env:QUIZSYNC_TCP_PORT = '9121'
$env:QUIZSYNC_UDP_PORT = '9122'
$env:QUIZSYNC_QUESTIONS = $null
$env:QUIZSYNC_QUESTION_SECONDS = '2'
$env:QUIZSYNC_TEST_DROP_FIRST_ACK = '0'
dotnet run --project src/QuizSync.Server -c Release --no-build
```

**Cửa sổ chạy bài thử** · Cần Python 3, chỉ dùng thư viện chuẩn.

```powershell
python tests/two_client_smoke.py --full-match
```

**Thử mất ACK** · Dừng server bằng Ctrl+C. Trong cửa sổ server, bật cờ thử rồi chạy lại. Mỗi lần khởi động chỉ bỏ đúng một ACK đầu tiên có trạng thái `accepted` trong toàn bộ tiến trình. Không để client khác gửi đáp án trước bài thử.

```powershell
$env:QUIZSYNC_TEST_DROP_FIRST_ACK = '1'
dotnet run --project src/QuizSync.Server -c Release --no-build
```

Trong cửa sổ còn lại, chạy lệnh dưới đây. Tắt cờ thử và khởi động lại server khi trở về chế độ bình thường.

```powershell
python tests/two_client_smoke.py --drop-first-ack --full-match
```

## Kết quả đã đo

| Kịch bản | Quan sát |
|---|---|
| Build và test | Build Release 0 lỗi, 0 cảnh báo. 38/38 unit test trên nền develop đạt. |
| Hai lần chạy Python | Cả hai chạy hết 5 câu. Client 1 sai câu đầu, client 2 đúng. Bỏ 4 câu sau, điểm cuối là 0 và 1. FINISH khớp trên hai kết nối. |
| Sai phòng, sai người, sai ván, câu cũ | ACK invalid. Gói trước giờ mở hoặc sau khóa trả late. Phiên không tồn tại không nhận ACK. |
| Gửi sát nhau, đổi seq, gửi lại | Chỉ tính lần hợp lệ đầu. Thử độc lập cho hai người hòa 1–1, cùng hạng 1. Không thấy mã phiên của hai người thử trong log. |
| Mã kết nối của PR #37 tại bb69a2c | Khi bỏ một ACK, client gửi lại cùng seq 1, nhận duplicate ở lần gửi thứ hai. Hai client nhận cùng bảng hạng 3–2 sau câu thứ năm. |

Log mặc định nằm trong thư mục `logs` bên cạnh ứng dụng server đã build. Đối chiếu các sự kiện `udp_answer`, `ack_suppressed_test`, `ack_sent` và `result`. Không đưa log chứa dữ liệu thật vào Git.

**Cần xác nhận với TV3 trước khi đóng #6** · Chạy WinForms trên hai máy LAN, đối chiếu thời điểm mở và khóa câu, kiểm tra client dừng sau tối đa hai lần gửi lại hoặc khi hết hạn. Kết quả trên dùng lớp kết nối của client, chưa đo giao diện hai máy thật.
