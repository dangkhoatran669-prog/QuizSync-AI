# Phạm vi B06

Yêu cầu đề bài: TCP quản lý phòng, UDP gửi lượt trả lời có số thứ tự, AI sinh câu hỏi từ tài liệu và nhận xét. Báo cáo phải đo đồng bộ, xử lý trễ/trùng và công bằng.

## Mức tối thiểu nhóm đề xuất

- F1: Tạo, vào, rời một phòng LAN. Cập nhật danh sách và xử lý ngắt kết nối.
- F2: Chủ phòng duyệt 5 câu AI từ văn bản trước khi bắt đầu. Chặn bộ đề sai cấu trúc.
- F3: Hiện cùng câu theo giờ server. Chỉ nhận lựa chọn hợp lệ đầu tiên trong hạn.
- F4: Server tính điểm, trả kết quả và bảng hạng. AI giải thích sau khi khóa câu.
- F5: Ghi log đủ đối chiếu và chạy tiếp bằng dữ liệu mẫu khi AI lỗi.

Bốn người chơi ba trận demo. Thử tải riêng với ít nhất 50 client mô phỏng đồng thời. Trước khi đo, ghi ngưỡng độ trễ nhóm chọn và lý do. Đo P95, sai số hiển thị, điểm và tỷ lệ nhận theo độ trễ. Không chấm trùng hoặc nhận ngoài hạn.

## Điều kiện nghiệm thu

- F1 · Đăng nhập qua REST/HTTPS, tạo và vào phòng bằng TCP/TLS. Thử đúng, sai và phiên hết hạn. Kiểm tra số phiên thực sự đồng thời.
- F2 · Duyệt đủ 5 câu, mỗi câu 4 lựa chọn và đúng một đáp án. Kiểm tra prompt injection, thời gian chờ, token và chi phí.
- F3 · Hiện đúng 5 câu, đo max − min trên các máy đã hiệu chỉnh đồng hồ. Kiểm tra phiên UDP riêng, không tin dữ liệu thời gian do client tự khai.
- F4 · Điểm khớp bộ đáp án kiểm thử, mỗi câu chỉ chấm một lần. Đối chiếu gói trễ, trùng, đổi seq và mất ACK.
- F5 · Hoàn thành trận 5 câu khi AI lỗi trước hoặc giữa trận. Đối chiếu log với ảnh Wireshark đã loại bí mật.

Chỉ dùng dữ liệu công khai hoặc mô phỏng. Khóa API trong biến môi trường server, không commit .env hoặc mật khẩu. Chạy kiểm thử tự động trong CI. Hoãn giọng nói, lịch sử nâng cao và nhiều phòng đồng thời.

[Nghiệm thu](acceptance-criteria.md) · [Lộ trình](roadmap.md)
