# QuizSync AI · B06

**Lập trình mạng | Nhóm 4 thành viên | 21/12/2026 – 17/01/2027**  
Nhóm trưởng: Trần Đăng Khoa · [Quy định làm việc](CONTRIBUTING.md)

QuizSync AI giúp sinh viên ôn bài cùng nhau trên mạng LAN. Chủ phòng cung cấp tài liệu, AI soạn câu hỏi trắc nghiệm và giải thích đáp án. Người chơi cùng trả lời trên máy của mình. Server điều phối trận đấu, chấm điểm và công bố bảng xếp hạng.

**Mốc đầu tiên ngày 27/12** — Hai máy cùng vào phòng, nhận một câu hỏi mẫu, gửi đáp án qua UDP và thấy kết quả. Cả nhóm phải chạy được luồng này ngay cả khi AI chưa sẵn sàng.

## 1. Yêu cầu của đề B06

| Hạng mục | Nhóm cần chứng minh |
|---|---|
| TCP | Người chơi vào, rời phòng và nhận trạng thái phòng qua kết nối TCP. |
| UDP | Mỗi lượt trả lời có số thứ tự. Server nhận biết gói trùng và xử lý gói đến trễ. |
| AI dẫn chương trình | Từ một tài liệu học tập, AI tạo câu hỏi và nhận xét câu trả lời. |
| Báo cáo kỹ thuật | Đo độ lệch lúc bắt đầu câu hỏi giữa các máy, kiểm tra gói trễ và trùng, đánh giá tính công bằng khi độ trễ khác nhau. |

## 2. Kịch bản demo dự kiến

1. Chủ phòng tạo phòng. Các máy khác nhập tên và mã phòng để tham gia.
2. Chủ phòng nhập văn bản bài học, kiểm tra bộ câu hỏi do AI tạo rồi bắt đầu.
3. Server gửi nội dung và mốc bắt đầu qua TCP. Client hiển thị câu hỏi theo đồng hồ đã hiệu chỉnh.
4. Người chơi chọn đáp án. Client gửi bản tin UDP, server xác nhận trạng thái nhận và chỉ tính điểm một lần.
5. Khi hết giờ, server công bố đáp án, điểm và nhận xét của AI. Kết thúc trận, các máy cùng thấy một bảng xếp hạng.

**Phạm vi đề xuất:** Một phòng trên LAN, 4 người chơi, 5 câu mỗi trận. Dùng câu hỏi JSON đã kiểm tra khi dịch vụ AI lỗi và ghi rõ chế độ dự phòng. Demo AI thật vẫn là tiêu chí nghiệm thu. Hoãn tài khoản, lịch sử trận, giọng nói và hiệu ứng đến khi luồng chính ổn định.

## 3. Ai làm gì trong tuần đầu?

Phân công dự kiến. Nhóm sẽ điền tên TV2–TV4 khi chốt vai trò.

| Người phụ trách | Thư mục trong src/ | Bàn giao trước khi ghép ngày 27/12 |
|---|---|---|
| TV1 · Đăng Khoa | QuizSync.Shared, QuizSync.Game | Chốt bản tin mẫu ngày 23/12. Viết luật chấm điểm, ghép các module và điều phối demo. |
| TV2 · Mạng | QuizSync.Server | Cho hai client vào cùng phòng qua TCP, nhận đáp án UDP và ghi log lý do chấp nhận hoặc từ chối. |
| TV3 · Giao diện | QuizSync.Client | Cho phép nhập IP, vào phòng, hiển thị câu hỏi mẫu, gửi đáp án và xem kết quả từ server. |
| TV4 · AI và kiểm thử | QuizSync.AI | Đưa một bài học và bộ câu hỏi mẫu vào samples/ trước 23/12, thử sinh câu hỏi thật và chuẩn bị ca kiểm thử. |

## 4. Thống nhất trước khi viết code

Đề xuất dùng C# với .NET 10, Server Console, Client WinForms, JSON UTF-8. TCP 9121 và UDP 9122 là cổng mặc định dự kiến, cho phép đổi qua cấu hình.

- **TV1, TV2 và TV3** chốt cách tách bản tin TCP, tên trường, kiểu dữ liệu, đơn vị thời gian, thời hạn nhận và cách phản hồi khi mất gói trong `docs/protocol.md` trước khi triển khai độc lập.
- **TV1 và TV4** thống nhất mẫu câu hỏi. Server giữ đáp án đúng đến khi hết giờ. Client chỉ nhận nội dung và các lựa chọn khi bắt đầu.
- **Cả nhóm** dùng chung kiểu dữ liệu trong `QuizSync.Shared`. Khi đổi cấu trúc bản tin, cập nhật mẫu JSON, tài liệu và kiểm thử trong cùng đợt thay đổi.
- **Ví dụ kiểm thử:** P01 gửi đáp án B cho câu Q03 với số thứ tự 7 hai lần. Server ghi hai lần nhận nhưng chỉ chấm một lần. Nếu cùng gói đến khi Q04 đã mở, điểm Q04 phải giữ nguyên.
- **Nhịp tích hợp:** Mỗi 2–3 ngày, một người khác lấy code từ develop và chạy thử trên máy của họ. Ghi lỗi vào Issue kèm phiên bản, bước tái hiện, kết quả mong đợi và kết quả thực tế.

## 5. Kế hoạch nghiệm thu 4 tuần

| Tuần | Hạn | Điều kiện hoàn thành |
|---|---|---|
| 1 · Nền tảng | 27/12/2026 | Hai máy chạy trọn luồng một câu hỏi mẫu qua TCP và UDP. |
| 2 · Trận đấu | 03/01/2027 | Chơi hết 5 câu, có AI sinh câu hỏi và nhận xét, bảng điểm nhất quán, gói trùng không làm tăng điểm. |
| 3 · Demo | 10/01/2027 | Chạy thử ngày 08/01, sau đó hoàn thành 3 trận liên tiếp với 4 người chơi. Có log và bản bắt gói. Chốt tính năng. |
| 4 · Bàn giao | 17/01/2027 | Máy khác chạy được theo hướng dẫn. Hoàn tất sửa lỗi, báo cáo, slide, video dự phòng và tổng duyệt. |

Từ 18/01 đến buổi cuối 26/01 dành cho tình huống phát sinh và chuẩn bị bảo vệ.

## 6. Minh chứng kỹ thuật cần thu từ tuần đầu

| Thử nghiệm | Cách kiểm tra | Minh chứng |
|---|---|---|
| Đồng bộ | Ghi lúc mỗi client thực sự hiện câu hỏi, quy về cùng mốc thời gian sau hiệu chỉnh. Tính chênh lệch lớn nhất giữa các máy theo từng câu. | Log client, bảng độ lệch theo mili giây |
| Gói trễ và trùng | Gửi lặp cùng bản tin, gửi sau hạn và gửi lại đáp án câu trước. Đối chiếu gói nhận với điểm được ghi. | Wireshark, log server và bảng điểm |
| Công bằng | Giữ nguyên đáp án và thời gian phản ứng mô phỏng, chỉ thay đổi độ trễ mạng. So sánh tỉ lệ được nhận và điểm giữa các máy qua nhiều lượt. | Bảng kết quả, cách tính điểm và hạn chế |

Lưu minh chứng đã loại thông tin nhạy cảm vào `docs/report/`. Mỗi người viết phần báo cáo mình phụ trách.

## 7. Quy trình bàn giao

Nhận Issue → tạo nhánh từ develop → kiểm thử → mở Pull Request vào develop → người khác review → ghép và chạy thử → chuyển Done. Leader điều phối đưa bản ổn định từ develop vào main.

Trong mỗi Pull Request, ghi rõ cách chạy, dữ liệu mẫu, kết quả mong đợi và thay đổi ảnh hưởng đến thành viên khác. Không đưa khóa API vào Git.
