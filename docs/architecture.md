# Kiến trúc dự kiến

Client ↔ Server qua LAN. Server là nơi duy nhất cập nhật trạng thái phòng, thời hạn và điểm. Mỗi phòng xử lý tuần tự các sự kiện nhận để tránh chấm hai lần.

- Client → Shared. Không tham chiếu Server, Game hoặc AI.
- Server → Shared, Game, AI. Game và AI chỉ phụ thuộc Shared.
- Game chuyển Waiting → Ready → Question → Result → Finished.
- AI chạy phía server. Tạo đề trước trận, đặt giới hạn chờ nhận xét và dùng giải thích mẫu nếu lỗi. Không chặn luồng nhận UDP.
- Lưu đáp án đúng ở server. Chỉ gửi nội dung công khai trước khi hết giờ.
