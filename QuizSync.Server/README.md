# QuizSync.Server — M1: TCP Room + UDP ANSWER

## Chạy Server
Yêu cầu .NET 9 SDK.

```powershell
cd QuizSync.Server
dotnet run -- 9121 9122
```

Server bind `0.0.0.0`: nhận localhost và các máy trong LAN. TCP mặc định `9121`, UDP mặc định `9122`.

## Luồng giao thức
- TCP: `CREATE` / `JOIN` -> `WELCOME`, `ROSTER`, `QUESTION`.
- UDP: Client gửi `ANSWER` gồm `roomCode`, `gameId`, `sessionToken`, `questionId`, `choice`, `seq`.
- Server xác thực phiên/phòng/câu/thời hạn, khóa chấm một lần cho mỗi người chơi và câu.
- Server gọi `Game.Grade(...)`, sau đó trả `ACK` và `RESULT` liên tiếp qua TCP.
- `LEAVE` chỉ dọn đúng client đó; server và người chơi còn lại tiếp tục hoạt động.

## Ghi chú
- TCP dùng NDJSON: mỗi thông điệp JSON nằm trên một dòng.
- Thay `SampleQ1` trong `Program.cs` bằng nội dung chính xác từ Todo M1-TV4 nếu bản bàn giao mẫu của nhóm khác.
- Log chỉ ghi `token=***`, không ghi session token thật.
- Mở Firewall inbound TCP 9121 và UDP 9122 khi thử LAN.
