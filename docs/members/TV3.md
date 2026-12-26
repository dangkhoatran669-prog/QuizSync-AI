# TV3 · Nhật ký đóng góp

GitHub: anhvnv8076-sys · Võ Ngọc Vân Anh.

|Ngày|Issue / PR|Kết quả chạy thử|Vướng mắc và cách xử lý|AI đã dùng và cách xác minh|
|---|---|---|---|---|
|25/12/2026|#3 · nhánh `feature/tv3-connect-and-answer` (PR vào `develop`)|Build Release 0 lỗi. Hai client trên cùng máy (loopback) vào phòng R1, hiển thị câu 1 lúc 21:39:02.402 và 21:39:02.403 (giờ server), gửi ANSWER được ACK accepted (An chọn B, Bình chọn A), nhận RESULT và FINISH khớp nhau (An 1 điểm, Bình 0 điểm). Thử rơi ACK lần đầu: cả hai gửi lại cùng seq 1 sau ~256–262 ms, nhận ACK duplicate, điểm không đổi. Thử server chưa chạy: báo lỗi kết nối. Đóng client Bình: client An vẫn chạy và danh sách còn 1 người. Bấm Rời phòng quay lại màn hình kết nối. Ảnh: `docs/report/screenshots/m1-tv3-local/`.|Server của TV2 (#2) chưa có trên `develop` nên chưa ghép thật; đã dùng server mô phỏng tạm ngoài repo theo `docs/protocol.md` để kiểm thử. Lỗi tìm thấy và đã sửa: (1) ListBox hiện `PlayerInfo { ... }` → bật `FormattingEnabled` và `Format`; (2) client chưa gọi đo PING/PONG → gọi `SyncClockAsync` sau WELCOME; (3) client vào phòng lúc server gửi `QUESTION` ngay bị mất bản tin do sự kiện phát qua context của form đăng nhập đã đóng → chuyển sang hàng đợi bản tin trong `QuizConnection`, form chơi lấy bản tin theo timer; (4) `FINISH` ghi đè `RESULT` quá nhanh → giữ dòng RESULT rồi nối bảng hạng. Chưa thử trên hai máy thật trong LAN vì thiếu server #2.|Dùng trợ lý AI Freebuff viết mã nguồn client, ghi chú này và chụp ảnh minh chứng. Xác minh bằng `dotnet build QuizSync.slnx -c Release` (0 lỗi, 0 cảnh báo), chạy hai client thật với server mô phỏng qua UI Automation, đối chiếu log hai client với log server. Cần TV2 chạy lại với server thật #2 và chạy lại trên hai máy LAN trước khi đóng issue.|
|26/12/2026|#3 · đồng bộ `develop` theo bình luận của chủ repo|Gộp `origin/develop` (b2b840b, PR #31 của #1) vào nhánh, không conflict. 4 file `src/QuizSync.Shared/Protocol/` trên `develop` trùng khớp với nhánh nên không đổi giao thức. `dotnet build QuizSync.slnx -c Release`: 0 lỗi, 0 cảnh báo. Commit gộp f55861c.|Server thật của TV2 (#2) chưa có trên `develop`; vẫn chờ TV2 để chạy hai máy LAN, chụp ảnh/video và kiểm tra ngắt một máy rồi mới đóng issue.|Dùng trợ lý AI Freebuff gộp `origin/develop`, build và cập nhật file này. Xác minh bằng `git diff 343fbcc origin/develop -- src/QuizSync.Shared` (rỗng) và kết quả build Release. Đã trả lời dưới issue #3 theo mẫu chủ repo yêu cầu.|

## Ghi chú tích hợp #3 · M1-TV3

### File thay đổi
- `src/QuizSync.Client/Program.cs`: luồng đăng nhập → phòng chơi → quay lại đăng nhập.
- `src/QuizSync.Client/UI/LoginForm.cs`: nhập IP, cổng TCP/UDP, tên, mã phòng; tạo phòng hoặc vào phòng; báo lỗi khi server chưa chạy hoặc nhập sai.
- `src/QuizSync.Client/UI/GameForm.cs`: danh sách người chơi, câu hỏi A–D, đếm ngược theo giờ server, khóa lựa chọn tại hạn, hiện ACK/RESULT/FINISH, nhật ký ngắn (không có `sessionId`).
- `src/QuizSync.Client/Networking/QuizConnection.cs`: TCP một JSON mỗi dòng, UDP một JSON mỗi gói, hàng đợi bản tin, PING/PONG ước lượng đồng hồ, gửi lại cùng `seq` tối đa 2 lần cách 250 ms khi còn hạn.
- `src/QuizSync.Client/Networking/ConnectionSettings.cs`: cấu hình kết nối.
- `src/QuizSync.Shared/Protocol/*`: DTO và bộ đọc bản tin theo `docs/protocol.md` v0.1. Đã đối chiếu: `develop` (từ #1, PR #31) nhận đúng 4 file này, nội dung trùng khớp.
- `docs/report/screenshots/m1-tv3-local/`: ảnh chạy thử trên cùng một máy với server mô phỏng tạm ngoài repo.

### Bản tin client gửi đi
TCP 9121: một dòng JSON gọn, kết thúc bằng `\n`, UTF-8. UDP 9122: một JSON mỗi datagram. Tên trường là camelCase.

- `{"type":"CREATE","name":"An"}`
- `{"type":"JOIN","name":"Bình","roomId":"R1"}`
- `{"type":"LEAVE"}`
- `{"type":"PING","clientTimeMs":1798209540000}`
- UDP ANSWER: `{"type":"ANSWER","roomId":"R1","gameId":"G1","playerId":"P1","sessionId":"…","questionId":1,"seq":1,"choice":"B"}`

`sessionId` chỉ lấy từ WELCOME để gửi kèm ANSWER; không hiển thị và không ghi log.

### Bản tin client nhận và cách đọc
Client bỏ qua trường lạ, không phân biệt hoa thường ở `type`, và chấp nhận vài tên trường thay thế ghi trong ngoặc.

- WELCOME: `{"type":"WELCOME","roomId":"R1","playerId":"P1","sessionId":"…"}`
- ROSTER: `{"type":"ROSTER","roomId":"R1","players":[{"playerId":"P1","name":"An"}]}` (nhận cả mảng chuỗi tên)
- PONG: `{"type":"PONG","clientTimeMs":…,"serverTimeMs":…}`
- QUESTION: `{"type":"QUESTION","gameId":"G1","questionId":1,"text":"…","options":{"A":"…","B":"…","C":"…","D":"…"},"startAtMs":…,"deadlineMs":…}` (nhận cả `options` dạng mảng)
- ACK: `{"type":"ACK","questionId":1,"seq":1,"status":"accepted"}`; `status` là `accepted`, `duplicate`, `late` hoặc `invalid`; thêm `reason` nếu có.
- RESULT: `{"type":"RESULT","questionId":1,"correct":true,"correctChoice":"B","yourChoice":"B","roundScore":1,"score":1,"explanation":"…"}`. `score` là tổng điểm của người chơi sau câu, `roundScore` là điểm câu này; nhận `comment`/`feedback` thay cho `explanation`.
- FINISH: `{"type":"FINISH","ranking":[{"rank":1,"playerId":"P1","name":"An","score":1}]}` (nhận `players` thay cho `ranking`)
- ERROR: `{"type":"ERROR","message":"…"}`

### Hành vi theo yêu cầu #3
- **Đồng bộ giờ (nền cho #7):** sau WELCOME, client gửi 3 PING/PONG, chọn mẫu RTT nhỏ nhất và tính `offset = serverTimeMs − (t0 + t1) / 2`. Form hiện câu khi giờ server đã hiệu chỉnh đạt `startAtMs` và khóa lựa chọn khi đạt `deadlineMs`. Trên loopback đo được lệch 0–1 ms, RTT 1–2 ms.
- **Gửi đáp án:** mỗi câu chỉ chọn một lần, khóa ngay sau khi bấm. `seq` tăng 1 cho mỗi lượt trả lời mới trong phiên. Khi chưa có ACK khớp `(questionId, seq)` qua TCP, client gửi lại cùng `seq` tối đa 2 lần, cách 250 ms, và chỉ gửi lại khi còn trước `deadlineMs` của server.
- **Không tự tính điểm:** client chỉ hiện trạng thái ACK và các trường `RESULT`, `FINISH` do server gửi.
- **Giao diện phản hồi khi chờ mạng:** mọi thao tác kết nối, gửi UDP, chờ ACK đều bất đồng bộ; form không treo.
- **Ngắt kết nối / rời phòng:** đóng cửa sổ thì đóng TCP để server tự loại người chơi; bấm Rời phòng gửi LEAVE rồi quay lại màn hình kết nối. Khi mất kết nối, form hiện thông báo và nút Quay lại kết nối.

### Cách chạy
```powershell
dotnet run --project src/QuizSync.Server   # server thật của TV2 (#2)
dotnet run --project src/QuizSync.Client
```

Nhập IP server (mặc định `127.0.0.1`; khi chạy hai máy trong LAN thì nhập IP LAN của máy chạy server), cổng TCP 9121, cổng UDP 9122 và tên người chơi. Máy chủ bấm **Tạo phòng**; máy kia nhập **Mã phòng** rồi bấm **Vào phòng**.

### Còn lại cho #3
- Chạy lại với server thật của TV2 (#2) trên hai máy trong cùng LAN và chụp ảnh hoặc video ngắn hai máy cùng phòng vào PR (ảnh hiện có là chạy một máy với server mô phỏng tạm).
- Nhờ TV2 kiểm tra và xác nhận tên trường, để nếu server thật khác JSON ở trên thì TV3 sửa bộ đọc bản tin.
- `QuizSync.Shared/Protocol/` trên nhánh trùng với `develop`; nếu TV1 đổi DTO trong #1 sau này thì cập nhật cả client theo.
