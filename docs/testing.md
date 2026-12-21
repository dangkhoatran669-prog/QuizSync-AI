# Kế hoạch đo

1. Lấy nhiều mẫu PING/PONG. Ước lượng offset bằng giờ server phản hồi trừ trung điểm thời gian gửi và nhận client. Ưu tiên mẫu RTT thấp. Đổi giờ hiển thị thực tế về giờ server rồi tính max − min cho mỗi câu. Ghi RTT và hạn chế nếu đường truyền bất đối xứng.
2. Gửi cùng gói hai lần, đổi seq cho cùng câu, gửi sau hạn, gửi lại câu cũ và bỏ ACK đầu tiên. Đối chiếu điểm với log và Wireshark. Lọc bằng tcp.port == 9121 || udp.port == 9122.
3. Giữ cố định đáp án và thời gian phản ứng, thử cả sát hạn. Thêm trễ chiều gửi 0/50/100/200 ms, đề xuất 20 lượt mỗi mức. So sánh tỉ lệ nhận và điểm trung bình. Không kết luận công bằng chỉ vì tính điểm không thưởng tốc độ.

Lưu ở docs/report/experiments. Ghi phiên bản, máy, điều kiện thử, số lượt, hạn chế. Loại mã phiên và dữ liệu cá nhân trước khi chia sẻ.
