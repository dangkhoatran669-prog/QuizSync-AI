# QuizSync-AI · B06 · Nhóm 15

| Mốc | Hạn Việt Nam | Nghiệm thu |
|---|---|---|
| [M1](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/1) | 27/12/2026 | Hai máy vào một phòng TCP, nhận câu mẫu, gửi UDP và xem điểm. |
| [M2](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/2) | 03/01/2027 | Chơi đủ 5 câu, chống chấm trùng và chạy test tự động. |
| [M3](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/3) | 10/01/2027 | Ghép 08/01, 4 người chơi 3 trận. Kiểm tra REST, đăng nhập và AI dự phòng. |
| [M4](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/4) | 17/01/2027 | Beta trên máy mới, TLS và phiên UDP, thử công cụ 50 client. |
| [M5](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/5) | 24/01/2027 | Đo 50 phiên đồng thời, đồng bộ, gói trễ và trùng, công bằng. |
| [M6](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/6) | 29/01/2027 | Đủ 5 thành phần, thử ZIP trên máy khác và tổng duyệt 10–15 phút. |

**30/01–01/02** dành cho sửa lỗi và diễn tập. Ngày bảo vệ chờ giảng viên xác nhận. Sau góp ý kiểm lại hồ sơ trước hạn Moodle **23h59 ngày 15/02/2027**.

## Bắt đầu M1 · 24–27/12

- 24/12 trưa TV1 chốt DTO với TV2 và TV3. Cuối ngày TV4 bàn giao 5 câu mẫu, TV1 mở nhật ký AI.
- 25/12 tối thử TCP và UDP. Ngày 26/12 ghép hai máy, đối chiếu log.
- 27/12 lúc 20h demo một câu từ đầu đến cuối. Dùng đề dự phòng khi AI chậm.

## Bàn giao

Tạo nhánh từ `develop`, ghi kết quả thật và PR vào Issue. Cập nhật nhật ký AI ngay khi dùng. Báo vướng trong 24 giờ. Bắt đầu thiết kế TLS và công cụ mô phỏng từ M2. Giảm việc mới vào tuần giữa kỳ.

[Điều kiện hoàn thành](acceptance-criteria.md) · [Giao thức](protocol.md) · [Đo kiểm](testing.md)

### M1 · 27/12/2026

- [#1](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/1) · TV1 · Chốt bản tin và luật điểm
- [#2](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/2) · TV2 · Mở phòng TCP và nhận UDP
- [#3](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/3) · TV3 · Kết nối hai máy và gửi lựa chọn
- [#4](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/4) · TV4 · Bàn giao mẫu và thử AI
- [#18](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/18) · TV1 · Khởi tạo báo cáo 10 mục và nhật ký AI

### M2 · 03/01/2027

- [#5](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/5) · TV1 · Điều phối 5 câu và bảng điểm
- [#6](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/6) · TV2 · Lọc trùng, trễ và xác nhận
- [#7](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/7) · TV3 · Hiển thị giờ và kết quả
- [#8](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/8) · TV4 · Sinh đề và nhận xét thật
- [#19](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/19) · TV1 · Xây dựng automated test và cập nhật GitHub Actions

### M3 · 10/01/2027

- [#9](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/9) · TV1 · Ghép bản demo 4 người
- [#10](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/10) · TV2 · Đo độ trễ và ghi gói
- [#11](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/11) · TV3 · Ghi thời điểm hiển thị
- [#12](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/12) · TV4 · Thử lỗi AI và đối chiếu điểm
- [#20](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/20) · TV1 · Xây dựng REST API và đăng nhập
- [#21](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/21) · TV3 · Tích hợp giao diện đăng nhập

### M4 · 17/01/2027

- [#13](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/13) · TV1 · Tích hợp hệ thống và phát hành bản Beta
- [#14](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/14) · TV2 · Hoàn thiện tài liệu giao thức và bằng chứng mạng
- [#15](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/15) · TV3 · Kiểm tra cài đặt và kết nối trên máy mới
- [#16](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/16) · TV4 · Chuẩn bị kịch bản kiểm thử và tổng hợp kết quả AI
- [#22](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/22) · TV2 · Tích hợp TLS và bảo vệ phiên UDP
- [#23](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/23) · TV4 · Kiểm thử prompt injection, token và chi phí AI
- [#24](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/24) · TV3 · Xây dựng chương trình giả lập 50 client

### M5 · 24/01/2027

- [#25](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/25) · TV2 · Đo tải 50 client và xuất kết quả
- [#26](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/26) · TV1 · Đánh giá đồng bộ, gói trễ, gói trùng và công bằng

### M6 · 29/01/2027

- [#27](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/27) · TV1 · Hoàn thiện báo cáo kỹ thuật 10 mục
- [#28](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/28) · TV4 · Hoàn thiện slide và chuẩn bị vấn đáp
- [#29](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/29) · TV3 · Kiểm tra và đóng gói 5 thành phần nộp bài
