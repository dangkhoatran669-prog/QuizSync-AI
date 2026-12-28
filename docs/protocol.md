# QuizSync-AI · Giao thức M1 (B06, nhóm 15)

Bản đề xuất v0.2 ngày 28/12/2026 để TV2 và TV3 tích hợp. Tài liệu mô tả hành vi cần đạt. Nhóm cần kiểm chứng trên LAN trước khi xác nhận hoàn thành M1.

## 1. Kênh truyền và định khung

| Kênh | Cổng server mặc định | Quy tắc |
|---|---:|---|
| TCP | 9121 | Một đối tượng JSON UTF-8 gọn trên mỗi dòng, kết thúc bằng LF (byte 0x0A). |
| UDP | 9122 | Một đối tượng ANSWER UTF-8 trong một datagram, không cần LF. |

Cấu hình IP và cổng ở hai đầu cho khớp. Mỗi client dùng một cổng nguồn UDP riêng. Server duy trì kết nối TCP cho từng client để gửi phản hồi đúng phiên.

TCP là luồng byte. Giữ lại phần chưa có LF trong bộ đệm, tách tất cả dòng hoàn chỉnh rồi giải mã từng dòng. Bỏ phần dở dang khi mất kết nối. Không coi một lần đọc là một bản tin. LF chỉ xác định ranh giới, vẫn cần kiểm tra JSON, trường và phiên.

Tên trường dùng camelCase, type viết hoa. ID phòng, ván, người chơi và phiên là chuỗi. questionId và seq là số nguyên. Thời gian dùng Unix mili giây. Chỉ dùng dữ liệu giả trong ví dụ và minh chứng. Che sessionId thật trong log và ảnh.

## 2. Danh sách bản tin

Mọi bản tin đều có type. Các trường dưới đây là tên chuẩn khi gửi. Dùng roomId, sessionId và options xuyên suốt hai đầu.

| type | Hướng | Trường ngoài type và mục đích |
|---|---|---|
| CREATE | TCP client → server | name để tạo phòng |
| JOIN | TCP client → server | name, roomId để vào phòng |
| WELCOME | TCP server → client | roomId, playerId, sessionId cấp riêng cho kết nối |
| ROSTER | TCP server → phòng | roomId, players là mảng gồm các đối tượng có playerId và name |
| PING | TCP client → server | clientTimeMs |
| PONG | TCP server → client | clientTimeMs, serverTimeMs |
| QUESTION | TCP server → phòng | gameId, questionId, text, options gồm A–D, startAtMs, deadlineMs. Giữ kín đáp án đúng. |
| ANSWER | UDP client → server | roomId, gameId, playerId, sessionId, questionId, seq, choice |
| ACK | TCP server → client | questionId, seq, status. Có thể thêm reason và gameId. |
| RESULT | TCP server → client | gameId, questionId, yourChoice (có thể bỏ nếu chưa trả lời), correctChoice, correct, roundScore, score và explanation nếu có |
| FINISH | TCP server → phòng | gameId, ranking là mảng gồm rank, playerId, name, score |
| LEAVE | TCP client → server | Không cần thêm trường. Kết thúc phiên và cập nhật danh sách. |
| ERROR | TCP server → client | message mô tả lỗi, có thể kèm code |

## 3. Ví dụ một lượt

Mỗi dòng minh họa một bản tin riêng theo thứ tự trao đổi. Chỉ dòng ANSWER đi qua UDP. Trong ví dụ, server nhận ANSWER trong hạn và gửi RESULT sau khi đóng câu.

~~~json
{"type":"JOIN","name":"Demo01","roomId":"R1"}
{"type":"WELCOME","roomId":"R1","playerId":"P1","sessionId":"demo"}
{"type":"QUESTION","gameId":"G1","questionId":1,"text":"2 + 2 bằng bao nhiêu?","options":{"A":"3","B":"4","C":"5","D":"6"},"startAtMs":1800000000000,"deadlineMs":1800000010000}
{"type":"ANSWER","roomId":"R1","gameId":"G1","playerId":"P1","sessionId":"demo","questionId":1,"seq":1,"choice":"B"}
{"type":"ACK","questionId":1,"seq":1,"status":"accepted"}
{"type":"RESULT","gameId":"G1","questionId":1,"yourChoice":"B","correctChoice":"B","correct":true,"roundScore":1,"score":1,"explanation":"2 + 2 = 4"}
{"type":"FINISH","gameId":"G1","ranking":[{"rank":1,"playerId":"P1","name":"Demo01","score":1}]}
~~~

## 4. Đồng bộ, thử lại và tính điểm

1. Client dùng PING/PONG để ước lượng lệch giờ. Nếu gửi lúc t0 và nhận lúc t1, ước lượng độ lệch bằng serverTimeMs − (t0 + t1)/2. Các máy cùng hiển thị theo startAtMs sau hiệu chỉnh. Độ trễ hai chiều không đều có thể làm lệch ước lượng.
2. Mỗi lượt mới tăng seq trong phiên. Khi chưa nhận ACK khớp questionId và seq, thử lại sau mỗi 250 ms, tối đa hai lần nếu còn hạn. Giữ nguyên toàn bộ ANSWER. Dừng khi nhận ACK hoặc hết hạn. Thiếu ACK không chứng minh server chưa nhận.
3. TV2 ghi nhận giờ server ngay khi nhận UDP, xác thực roomId, playerId và sessionId trước khi gọi GameRules.SubmitAnswer. Loại gói không xác định được phiên, không gửi phản hồi tới người chơi khác. Dùng chung một GameRules cho mỗi ván.
4. Với phiên hợp lệ, trả ACK theo kết quả bên dưới. Dùng thời điểm server nhận, không dùng giờ client tự khai.
5. Khi đến deadlineMs, gọi CloseQuestion một lần rồi gửi RESULT riêng cho từng người. Đúng +1, sai hoặc bỏ qua +0. Dùng GameRanking cho FINISH. Bằng điểm cùng hạng, ví dụ 1, 2, 2, 4. Không cộng điểm lần nữa trong server.

| status | Điều kiện theo thứ tự kiểm tra của GameRules |
|---|---|
| invalid | Sai type, ván, câu hoặc người chơi chưa đăng ký |
| late | Câu đã đóng, nhận trước startAtMs hoặc nhận từ deadlineMs trở đi |
| invalid | seq ≤ 0 hoặc choice ngoài A–D sau chuẩn hóa |
| duplicate | Đã ghi nhận bộ (gameId, playerId, questionId), kể cả khi đổi seq hoặc đáp án |
| accepted | Đã lưu lựa chọn hợp lệ đầu tiên. Chưa kết luận đúng hay sai. |

## 5. Lỗi và thời gian chờ

Client TV3 chờ kết nối TCP 5 giây, WELCOME 5 giây và PONG 1 giây. Khi kết nối hoặc vào phòng thất bại, báo lỗi để người dùng thử lại. Khi thiếu PONG, bỏ mẫu đo đó.

Các mã dự kiến thống nhất với TV2 trước nghiệm thu, kèm message để client hiển thị.

| Mã | Xử lý |
|---|---|
| INVALID_JSON, UNKNOWN_COMMAND | Bỏ dòng sai, kiểm tra định dạng và type |
| ROOM_NOT_FOUND, ROOM_CREATE_FAILED | Kiểm tra mã phòng hoặc thử tạo lại |
| ALREADY_IN_ROOM, NOT_IN_ROOM | Kiểm tra trạng thái phòng trước khi gửi lại |
| WAITING_FOR_PLAYER | Chờ thêm người chơi |

## 6. Nghiệm thu M1

- [ ] Tách đúng hai dòng TCP trong một lần đọc và một dòng bị chia qua hai lần đọc.
- [ ] Hai máy LAN cùng phòng nhận cùng câu. Ghi giờ hiển thị đã hiệu chỉnh để so sánh.
- [ ] Gửi đúng, sai và bỏ qua. Xác nhận ACK không lộ đáp án, RESULT chỉ đến sau khi khóa.
- [ ] Thử lại cùng seq và đổi seq trong hạn. Chỉ lựa chọn hợp lệ đầu tiên được chấm.
- [ ] Kiểm tra tại startAtMs được nhận, tại deadlineMs bị late. Phiên sai không thay đổi điểm.
- [ ] Kiểm tra FINISH khi bằng điểm và ROSTER khi một client rời phòng.
- [ ] Gắn ảnh hoặc log đã che bí mật, mã commit và kết quả thực tế vào PR hoặc Issue.

Đối chiếu mã tại src/QuizSync.Shared/Protocol/, src/QuizSync.Game/ và tests/UnitTests/. Đo tải 50 client và so sánh công bằng theo độ trễ cần thí nghiệm riêng.
