# Phạm vi B06

Yêu cầu đề bài: TCP quản lý phòng, UDP gửi lượt trả lời có số thứ tự, AI sinh câu hỏi từ tài liệu và nhận xét. Báo cáo phải đo đồng bộ, xử lý trễ/trùng và công bằng.

## Mức tối thiểu nhóm đề xuất

- F1: Tạo, vào, rời một phòng LAN. Cập nhật danh sách và xử lý ngắt kết nối.
- F2: Chủ phòng duyệt 5 câu AI từ văn bản trước khi bắt đầu. Chặn bộ đề sai cấu trúc.
- F3: Hiện cùng câu theo giờ server. Chỉ nhận lựa chọn hợp lệ đầu tiên trong hạn.
- F4: Server tính điểm, trả kết quả và bảng hạng. AI giải thích sau khi khóa câu.
- F5: Ghi log đủ đối chiếu và chạy tiếp bằng dữ liệu mẫu khi AI lỗi.

Bốn người chơi, ba trận liên tiếp. Không lưu khóa API trong repo. Bản đầu hoãn đăng nhập, lịch sử, giọng nói và nhiều phòng. [Nghiệm thu](acceptance-criteria.md).
