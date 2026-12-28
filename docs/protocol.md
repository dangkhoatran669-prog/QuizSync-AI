# Giao thức v0.1 · bàn giao DTO thử nghiệm trưa 24/12

UTF-8. TCP 9121 dùng một JSON gọn mỗi dòng kết thúc LF, đọc đủ dòng trước khi giải mã. UDP 9122 dùng một JSON mỗi datagram. IP và cổng cấu hình được.

1. TCP CREATE hoặc JOIN gửi tên và mã phòng nếu có. WELCOME trả roomId, playerId và sessionId mới. ROSTER thông báo danh sách. LEAVE kết thúc phiên.
2. PING/PONG ước lượng chênh lệch đồng hồ. QUESTION gửi gameId, questionId, text, options, startAtMs và deadlineMs theo Unix ms. Không gửi đáp án.
3. UDP gửi ví dụ sau, tăng seq theo lượt trong phiên. Gửi lại cùng lượt giữ nguyên seq.

~~~json
{"type":"ANSWER","roomId":"R1","gameId":"G1","playerId":"P1","sessionId":"demo","questionId":1,"seq":1,"choice":"B"}
~~~

4. Kiểm tra phiên, phòng, trận, câu, lựa chọn và giờ nhận ở server trong [startAtMs, deadlineMs). Khóa chấm duy nhất theo trận, người và câu kể cả khi đổi seq. Đúng +1, sai 0, đồng điểm cùng hạng. TCP ACK trả questionId, seq và trạng thái accepted, duplicate, late hoặc invalid. Nếu chưa nhận ACK, thử lại tối đa 2 lần cách 250 ms khi còn hạn. Không ghi mã phiên thật vào log.
5. TCP RESULT trả điểm và giải thích sau khi đóng câu. FINISH trả bảng hạng. Không dựa vào giờ tự khai của người chơi.

## Phạm vi bàn giao

- M1 (#1–#4) dùng dữ liệu mô phỏng trong LAN. TV1 chốt kích thước tối đa, mã lỗi và timeout cùng TV2, TV3. Mẫu ANSWER ở trên chỉ minh họa cấu trúc.
- M3–M4 (#20–#22) bổ sung đăng nhập REST/HTTPS và TLS cho TCP. UDP phải được xác thực theo phiên riêng, không dùng mỗi sessionId làm bằng chứng. Không gửi mật khẩu hoặc khóa API qua UDP.
- M5 (#25, #26) so sánh log và Wireshark đã che thông tin nhạy cảm, đo sai số trên nhiều máy và thử tải ít nhất 50 client mô phỏng đồng thời.
