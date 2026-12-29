# TV3 · Nhật ký đóng góp

GitHub: anhvnv8076-sys · Võ Ngọc Vân Anh.

|Ngày|Issue / PR|Kết quả chạy thử|Vướng mắc và cách xử lý|AI đã dùng và cách xác minh|
|---|---|---|---|---|
|25/12/2026|#3 · nhánh `feature/tv3-connect-and-answer` (PR vào `develop`)|Build Release 0 lỗi. Hai client trên cùng máy (loopback) vào phòng R1, hiển thị câu 1 lúc 21:39:02.402 và 21:39:02.403 (giờ server), gửi ANSWER được ACK accepted (An chọn B, Bình chọn A), nhận RESULT và FINISH khớp nhau (An 1 điểm, Bình 0 điểm). Thử rơi ACK lần đầu: cả hai gửi lại cùng seq 1 sau ~256–262 ms, nhận ACK duplicate, điểm không đổi. Thử server chưa chạy: báo lỗi kết nối. Đóng client Bình: client An vẫn chạy và danh sách còn 1 người. Bấm Rời phòng quay lại màn hình kết nối. Ảnh: `docs/report/screenshots/m1-tv3-local/`.|Server của TV2 (#2) chưa có trên `develop` nên chưa ghép thật; đã dùng server mô phỏng tạm ngoài repo theo `docs/protocol.md` để kiểm thử. Lỗi tìm thấy và đã sửa: (1) ListBox hiện `PlayerInfo { ... }` → bật `FormattingEnabled` và `Format`; (2) client chưa gọi đo PING/PONG → gọi `SyncClockAsync` sau WELCOME; (3) client vào phòng lúc server gửi `QUESTION` ngay bị mất bản tin do sự kiện phát qua context của form đăng nhập đã đóng → chuyển sang hàng đợi bản tin trong `QuizConnection`, form chơi lấy bản tin theo timer; (4) `FINISH` ghi đè `RESULT` quá nhanh → giữ dòng RESULT rồi nối bảng hạng. Chưa thử trên hai máy thật trong LAN vì thiếu server #2.|Dùng trợ lý AI Freebuff viết mã nguồn client, ghi chú này và chụp ảnh minh chứng. Xác minh bằng `dotnet build QuizSync.slnx -c Release` (0 lỗi, 0 cảnh báo), chạy hai client thật với server mô phỏng qua UI Automation, đối chiếu log hai client với log server. Cần TV2 chạy lại với server thật #2 và chạy lại trên hai máy LAN trước khi đóng issue.|
|26/12/2026|#3 · đồng bộ `develop` theo bình luận của chủ repo|Gộp `origin/develop` (b2b840b, PR #31 của #1) vào nhánh, không conflict. 4 file `src/QuizSync.Shared/Protocol/` trên `develop` trùng khớp với nhánh nên không đổi giao thức. `dotnet build QuizSync.slnx -c Release`: 0 lỗi, 0 cảnh báo. Commit gộp f55861c.|Server thật của TV2 (#2) chưa có trên `develop`; vẫn chờ TV2 để chạy hai máy LAN, chụp ảnh/video và kiểm tra ngắt một máy rồi mới đóng issue.|Dùng trợ lý AI Freebuff gộp `origin/develop`, build và cập nhật file này. Xác minh bằng `git diff 343fbcc origin/develop -- src/QuizSync.Shared` (rỗng) và kết quả build Release. Đã trả lời dưới issue #3 theo mẫu chủ repo yêu cầu.|
|29/12/2026|#7 · nhánh `feature/tv3-timing-and-result` (PR #37 vào `develop`, commit `cec428c`)|Build Release 0 lỗi, 0 cảnh báo; 38/38 test unit qua. Hai client thật trên cùng máy với server mô phỏng tạm ngoài repo (giờ server cố ý lệch +5000 ms, bỏ ACK đầu của P1 ở câu 1): cả hai đo được lệch 5000 ms, RTT 0–1 ms, 5 mẫu/vòng, đo lại mỗi 5 giây. Câu 1 hiện lúc 22:26:15.249 (P1) / 22:26:15.248 (P2), `startAtMs` 1798557975235 → trễ +14/+13 ms. P1 gửi `B`, ACK đầu bị bỏ → gửi lại cùng `seq 1` sau 253 ms, nhận ACK `duplicate`, điểm không đổi. Câu 2 hiện lúc 22:26:25.407 ở cả hai máy, `startAtMs` 1798557985402 → trễ +5 ms. RESULT và FINISH khớp nhau và khớp log server: An 2 điểm, Binh 0 điểm; `#1 An – 2 điểm | #2 Binh – 0 điểm`. Sau khi hết giờ, cả 4 nút đáp án bị khóa. Ảnh: `docs/report/screenshots/m2-tv3-local/`; log: `docs/report/experiments/m2-tv3-local-*-log.txt`.|Server thật của TV2 (#2/#6) chưa có trên `develop`, nên chưa ghép thật và chưa thử trên hai máy LAN; đã dùng server mô phỏng tạm ngoài repo theo `docs/protocol.md`. Lỗi tìm thấy và đã sửa: (1) giờ server tính theo giờ hệ thống máy nên bị ảnh hưởng nếu đổi giờ máy → neo theo `Stopwatch`; (2) câu có thể hiện khi chưa đo xong giờ → chờ có offset (hoặc hết vòng đo đầu) rồi mới hiện; (3) nhịp timer 50 ms làm hiện câu trễ tới 50 ms và nút có thể còn bấm được sau hạn → timer 15 ms và kiểm tra lại `deadlineMs` ngay lúc bấm; (4) ACK về muộn ghi đè dòng kết quả trên giao diện → chỉ cập nhật trạng thái khi chưa có RESULT; (5) chưa ghi thời điểm câu thực sự xuất hiện → hiện trên giao diện và ghi log kèm `startAtMs`, độ trễ, offset, RTT, lưu bản ghi cho #11. Còn chờ TV2 kiểm tra và chạy lại với server thật.|Dùng trợ lý AI Freebuff viết mã nguồn client, ghi chú này, chạy thử bằng script điều khiển giao diện Win32 và chụp ảnh. Xác minh bằng `dotnet build QuizSync.slnx -c Release`, `dotnet test tests/UnitTests/QuizSync.UnitTests.csproj -c Release`, đối chiếu log hai client với log server mô phỏng (giờ nhận UDP, ACK, thời điểm hiện câu). Đã đăng kết quả và nhờ TV2 kiểm tra dưới issue #7.|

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

## Ghi chú tích hợp #7 · M2-TV3

### File thay đổi
- `src/QuizSync.Client/Networking/QuizConnection.cs`: đo giờ bằng 5 mẫu PING/PONG mỗi vòng (cách 80 ms), ghi RTT từng mẫu, chọn mẫu RTT nhỏ nhất; lặp lại mỗi 5 giây khi còn kết nối (thử lại sau 1 giây nếu chưa có mẫu). Giờ server `ServerNowMs` neo theo `Stopwatch` từ mốc PONG tốt nhất nên không phụ thuộc giờ hệ thống máy. Thêm `ClockRound`, `ClockSamples`, `ClockSample`.
- `src/QuizSync.Client/UI/GameForm.cs`: timer 15 ms; chờ đồng bộ giờ trước khi hiện câu; hiện câu và khóa lựa chọn theo `startAtMs`/`deadlineMs` đã hiệu chỉnh (kiểm tra lại lúc bấm); hiện `Hiện lúc HH:mm:ss.fff` trên giao diện; ghi log thời điểm hiện câu, độ trễ so với `startAtMs`, offset, RTT; ghi thời điểm nhận RESULT/FINISH; giữ dòng RESULT khi FINISH tới; ACK về muộn không ghi đè kết quả; lưu danh sách `DisplayRecord` trong bộ nhớ để dùng cho #11.

### Hành vi theo #7
- **Lấy mẫu PING/PONG:** mỗi vòng 5 mẫu; log `Đồng bộ giờ: lệch …, RTT …, chọn mẫu RTT nhỏ nhất trong 5 mẫu (RTT từng mẫu: …)`. Mẫu thiếu PONG bị bỏ qua; PONG chờ tối đa 1 giây.
- **Hiện câu và khóa lựa chọn:** câu chỉ hiện khi giờ server đã hiệu chỉnh đạt `startAtMs`; nút A–D bị khóa ngay khi hết `deadlineMs` hoặc sau khi bấm một lần. Nếu bấm đúng lúc đã quá hạn thì client không gửi và đóng câu.
- **ACK và thử lại:** mỗi lượt mới tăng `seq`; khi chưa có ACK khớp `(questionId, seq)` thì gửi lại cùng gói sau 250 ms, tối đa 2 lần, chỉ khi còn trước `deadlineMs`; toàn bộ là bất đồng bộ nên giao diện không treo.
- **RESULT/FINISH:** chỉ hiện dữ liệu server gửi (đúng/sai, lựa chọn, đáp án đúng, điểm câu, tổng điểm, giải thích, bảng hạng); không tự tính điểm.
- **Thời điểm hiển thị:** ghi theo giờ server đã hiệu chỉnh, kèm `startAtMs` gốc, để #11 quy đổi và xuất CSV.

### Cách kiểm tra lại
1. `dotnet build QuizSync.slnx -c Release` và `dotnet test tests/UnitTests/QuizSync.UnitTests.csproj -c Release`.
2. Chạy server thật của TV2 (hoặc server mô phỏng theo `docs/protocol.md`), mở hai client, một máy bấm **Tạo phòng**, máy kia nhập mã phòng rồi **Vào phòng**.
3. Khi câu hiện, xem dòng `Còn … giây · Hiện lúc …` và log `Hiển thị câu …`; trả lời A–D; kiểm tra ACK, RESULT, FINISH trong khung kết quả và nhật ký.
4. Bằng chứng lần chạy 29/12/2026: ảnh `docs/report/screenshots/m2-tv3-local/01..04-*.png`, log `docs/report/experiments/m2-tv3-local-host-log.txt`, `m2-tv3-local-guest-log.txt`, `m2-tv3-local-server-log.txt` (chạy hai client trên cùng máy, server mô phỏng ngoài repo, giờ server lệch cố ý +5000 ms).

### Còn lại cho #7
- Nhờ TV2 xác nhận trường bản tin (`QUESTION`, `ACK`, `RESULT`, `FINISH`) và chạy lại với server thật trên hai máy LAN trước khi đóng issue (đã bình luận nhờ kiểm tra dưới #7).
- Xuất CSV thời điểm hiển thị theo trận/câu/người và quy đổi về đồng hồ server là việc của #11 (dùng dữ liệu `DisplayRecord` đã ghi).
