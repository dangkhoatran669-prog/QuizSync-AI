# QuizSync.Client — M1 TCP/UDP test client

Yêu cầu .NET 9 SDK. Đây là Console Client phục vụ đúng phạm vi kiểm thử giao thức M1, không phải GUI trắc nghiệm.

## Chạy localhost
Mở terminal 1:

```powershell
cd QuizSync.Server
dotnet run -- 9121 9122
```

Mở terminal 2 và 3 (hai client riêng):

```powershell
cd QuizSync.Client
dotnet run -- 127.0.0.1 9121 9122
```

Client 1 chọn `1` để CREATE, Client 2 chọn `2` để JOIN và nhập mã phòng. Khi đủ hai người, Server phát cùng câu hỏi cho cả hai.

## Chạy hai máy LAN
1. Máy A chạy Server, lấy IPv4 LAN bằng `ipconfig` (ví dụ `192.168.1.10`).
2. Mở inbound Firewall TCP 9121 và UDP 9122 trên máy A.
3. Trên cả hai máy chạy Client với IP máy A:

```powershell
dotnet run -- 192.168.1.10 9121 9122
```

Client A CREATE; Client B JOIN cùng mã phòng.

## Lệnh Client
- `ping`: PING/PONG TCP.
- `start`: yêu cầu phát câu hỏi (chỉ phát khi phòng đủ 2 người và chưa có câu đang chạy).
- `ans B 1`: gửi ANSWER qua UDP.
- `dup`: gửi lại gói vừa gửi để kiểm tra duplicate.
- `finish`: yêu cầu bảng kết quả.
- `leave`: rời phòng an toàn.

Mỗi client tự ghi `client_<ten>_log.txt`; Server ghi log trên terminal. Log có qId, player, seq, status/result và che session token.
