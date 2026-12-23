# Nghiệm thu QuizSync-AI

## [#1](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/1) · [M1-TV1] Chốt bản tin và luật điểm

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 27/12/2026 · giờ Việt Nam

Trưa 24/12 bàn giao cấu trúc chung cho TV2 và TV3. Sau đó hoàn thiện luật điểm.

### Điều kiện hoàn thành

- [ ] Chốt DTO trong Shared và ví dụ JSON UTF-8. TCP 9121 kết thúc bằng LF, UDP 9122 mỗi gói một ANSWER.
- [ ] Ghi loại bản tin, trường bắt buộc, giới hạn kích thước, mã lỗi, timeout và retry trong docs/protocol.md. Không gửi đáp án đúng trước khi khóa câu.
- [ ] Game chỉ chấm lựa chọn hợp lệ đầu tiên theo trận, người, câu. Đúng +1, sai 0, đồng điểm cùng hạng.
- [ ] Thử gửi lại cùng seq và đổi seq. Cả hai trường hợp đều không cộng thêm điểm.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#2](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/2) · [M1-TV2] Mở phòng TCP và nhận UDP

**Chủ trì** TV2  
**Hạn nghiệm thu** 27/12/2026 · giờ Việt Nam

Theo #1. Bàn giao IP, cổng và lệnh chạy cho #3 tối 25/12.

### Điều kiện hoàn thành

- [ ] Hai máy tạo và vào cùng phòng qua TCP, nhận cùng câu mẫu từ #4.
- [ ] Nhận ANSWER qua UDP, kiểm tra phòng, phiên và câu. Gọi Game rồi trả ACK và RESULT qua TCP.
- [ ] Một client rời phòng không làm dừng server hoặc ngắt người còn lại.
- [ ] Đính kèm log 2 client có mã câu, người chơi mô phỏng, seq và kết quả. Ẩn mã phiên.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV3 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#3](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/3) · [M1-TV3] Kết nối hai máy và gửi lựa chọn

**Chủ trì** TV3  
**Hạn nghiệm thu** 27/12/2026 · giờ Việt Nam

Dùng DTO #1 và kết nối #2. Ưu tiên luồng chơi một câu, chưa cần hiệu ứng.

### Điều kiện hoàn thành

- [ ] Nhập IP, cổng, tên mô phỏng. Hiện trạng thái tạo hoặc vào phòng và báo lỗi khi server chưa chạy.
- [ ] Hiện câu mẫu và bốn lựa chọn A–D. Gửi ANSWER qua UDP, nhận ACK và điểm qua TCP.
- [ ] Giao diện vẫn phản hồi khi chờ mạng. Không tự tính điểm ở client.
- [ ] Đưa ảnh hoặc video ngắn của hai máy cùng phòng vào PR, kiểm tra lại khi ngắt một máy.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#4](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/4) · [M1-TV4] Bàn giao mẫu và thử AI

**Chủ trì** TV4  
**Hạn nghiệm thu** 27/12/2026 · giờ Việt Nam

Cuối 24/12 bàn giao bộ đề dự phòng cho TV1 và TV2. Thử AI riêng để không chặn phần mạng.

### Điều kiện hoàn thành

- [ ] Chuẩn bị tài liệu công khai hoặc mô phỏng và bộ 5 câu có A–D, một đáp án đúng, lời giải. Giữ mẫu demo.json tương thích CI.
- [ ] Chỉ server đọc đáp án và khóa API. Đọc khóa từ biến môi trường, loại .env khỏi Git.
- [ ] Gọi AI thật ít nhất một lần, kiểm tra cấu trúc và đối chiếu nội dung với nguồn.
- [ ] Lưu prompt, phản hồi đã loại bí mật, kết quả kiểm tra và phần đã sửa trong nhật ký AI.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV1 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#5](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/5) · [M2-TV1] Điều phối 5 câu và bảng điểm

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 03/01/2027 · giờ Việt Nam

Tích hợp #1, #6 và #7.

### Điều kiện hoàn thành

- [ ] Chuyển đúng Waiting → Ready → Question → Result → Finished, dừng sau câu 5.
- [ ] Hai client thấy cùng điểm và thứ hạng, kể cả đồng điểm.
- [ ] Có test cho đúng, sai, bỏ câu, gửi lại và kết thúc trận.
- [ ] Chạy trọn một trận bằng dữ liệu dự phòng khi không có AI.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#6](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/6) · [M2-TV2] Lọc trùng, trễ và xác nhận

**Chủ trì** TV2  
**Hạn nghiệm thu** 03/01/2027 · giờ Việt Nam

Dùng giờ server và quy tắc trong #1.

### Điều kiện hoàn thành

- [ ] Kiểm tra phiên, phòng, câu và khoảng [startAtMs, deadlineMs). Từ chối gói sớm, trễ, câu cũ và sai phiên.
- [ ] Thử cùng seq hai lần và đổi seq cho câu đã chốt. Chỉ chấm một lần kể cả khi hai gói đến gần nhau.
- [ ] Trả ACK qua TCP với trạng thái accepted, duplicate, late hoặc invalid.
- [ ] Phối hợp #7 bỏ qua ACK đầu trong thử nghiệm. Kiểm tra gửi lại cùng seq tối đa 2 lần, cách 250 ms và còn hạn. Lưu log đối chiếu điểm.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV3 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#7](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/7) · [M2-TV3] Hiển thị giờ và kết quả

**Chủ trì** TV3  
**Hạn nghiệm thu** 03/01/2027 · giờ Việt Nam

Phối hợp #6 và chuẩn bị dữ liệu cho #11.

### Điều kiện hoàn thành

- [ ] Lấy nhiều mẫu PING/PONG để ước lượng độ lệch đồng hồ, ghi RTT.
- [ ] Hiện câu theo startAtMs đã hiệu chỉnh, khóa lựa chọn tại deadlineMs.
- [ ] Xử lý ACK, thử lại cùng seq tối đa 2 lần cách 250 ms khi còn hạn. Không để treo UI.
- [ ] Hiển thị RESULT và FINISH do server trả. Ghi thời điểm câu thực sự xuất hiện.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#8](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/8) · [M2-TV4] Sinh đề và nhận xét thật

**Chủ trì** TV4  
**Hạn nghiệm thu** 03/01/2027 · giờ Việt Nam

Mở rộng mẫu #4, phối hợp #12.

### Điều kiện hoàn thành

- [ ] Sinh 5 câu từ tài liệu, kiểm tra A–D, một đáp án và lời giải. Cho chủ phòng duyệt trước trận.
- [ ] Nhận xét lựa chọn sau khi khóa câu, không cho AI quyết định điểm.
- [ ] Đặt giới hạn chờ có cấu hình, dùng dữ liệu dự phòng khi lỗi, phản hồi chậm hoặc JSON sai.
- [ ] Ghi mô hình, thời gian, token nếu có và ví dụ kết quả đã kiểm chứng.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV1 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#9](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/9) · [M3-TV1] Ghép bản demo 4 người

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 10/01/2027 · giờ Việt Nam

Chạy thử 08/01. Chốt gameplay và AI chính ngày 10/01.

### Điều kiện hoàn thành

- [ ] Bốn người hoàn thành ba trận liên tục, mỗi trận 5 câu, không khởi động lại server.
- [ ] Có trận dùng AI thật và trận dự phòng. So sánh điểm giữa server và các máy.
- [ ] Ghi phiên bản, môi trường, log và lỗi còn lại kèm người xử lý. Không công bố bản cuối ở M3.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#10](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/10) · [M3-TV2] Đo độ trễ và ghi gói

**Chủ trì** TV2  
**Hạn nghiệm thu** 10/01/2027 · giờ Việt Nam

Thu bằng chứng cho mục 4 và 7, cùng lượt chơi với #11.

### Điều kiện hoàn thành

- [ ] Lưu bản bắt gói và ảnh Wireshark có chú thích TCP 9121, UDP 9122 và thời gian.
- [ ] Đối chiếu PING/PONG, ANSWER và ACK bằng log cùng câu và seq. Có ca trùng và trễ.
- [ ] Ghi cấu hình, cách lặp lại và RTT. Với TLS dùng log đã che bí mật để đối chiếu, không tắt bảo mật bản nghiệm thu.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV3 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#11](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/11) · [M3-TV3] Ghi thời điểm hiển thị

**Chủ trì** TV3  
**Hạn nghiệm thu** 10/01/2027 · giờ Việt Nam

Phối hợp #7, #10, đo trên nhiều máy thật.

### Điều kiện hoàn thành

- [ ] Xuất CSV theo trận, câu và người mô phỏng gồm startAtMs, thời điểm thực hiện hiển thị, offset và RTT.
- [ ] Quy đổi thời điểm về cùng đồng hồ server. Tính max − min mỗi câu và ghi đơn vị ms.
- [ ] Lưu dữ liệu gốc đã ẩn thông tin nhạy cảm, cách tính và giới hạn khi đường truyền bất đối xứng.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#12](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/12) · [M3-TV4] Thử lỗi AI và đối chiếu điểm

**Chủ trì** TV4  
**Hạn nghiệm thu** 10/01/2027 · giờ Việt Nam

Phối hợp #8, kiểm tra trước trận và giữa trận.

### Điều kiện hoàn thành

- [ ] Thử mất kết nối, timeout, khóa không hợp lệ, JSON lỗi, thiếu đáp án và lỗi nhận xét.
- [ ] Mỗi ca có kết quả mong đợi, thực tế và thông báo dùng dữ liệu dự phòng. Trận vẫn hoàn thành.
- [ ] Đối chiếu điểm với bộ đáp án cố định khi có và khi không có AI. Không ghi khóa thật.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV1 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#13](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/13) · [M4-TV1] Tích hợp hệ thống và phát hành bản Beta

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Nghiệm thu v1.0.0-beta, để tổng duyệt chính thức ở M6.

### Điều kiện hoàn thành

- [ ] Clone mới, build và chạy bộ test. Kiểm tra REST, đăng nhập, TLS, phiên UDP và AI dự phòng.
- [ ] Chơi lại trên LAN, chạy thử tải ban đầu. Đính kèm commit và kết quả CI.
- [ ] Ghi lỗi còn lại, mức độ, người xử lý và hạn. Chỉ đánh dấu bản Beta khi luồng chính chạy được.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#14](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/14) · [M4-TV2] Hoàn thiện tài liệu giao thức và bằng chứng mạng

**Chủ trì** TV2  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Soạn mục 3, 4 và phần bảo mật mạng của mục 6. Số liệu chính thức hoàn thiện ở M5.

### Điều kiện hoàn thành

- [ ] Vẽ sơ đồ thành phần và tuần tự, giải thích lựa chọn TCP, UDP và REST so với phương án khác.
- [ ] Mô tả framing, loại tin, lỗi, timeout, retry, đồng bộ, xử lý trùng và trễ.
- [ ] Gắn ảnh Wireshark từ #10, mô tả TLS và bảo vệ UDP. Ghi cách tính sai số và liên kết dữ liệu #11.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV3 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#15](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/15) · [M4-TV3] Kiểm tra cài đặt và kết nối trên máy mới

**Chủ trì** TV3  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Một thành viên khác chạy theo README. Video dự phòng là tùy chọn.

### Điều kiện hoàn thành

- [ ] Ghi điều kiện .NET 10, cấu hình LAN, cổng, chứng chỉ và tên biến môi trường, không ghi khóa thật.
- [ ] Máy mới build, đăng nhập, vào phòng và chơi hết một trận, thử khi AI lỗi.
- [ ] Ghi máy, commit, lỗi đã sửa và bằng chứng chạy lại. Cập nhật README nếu thiếu bước.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#16](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/16) · [M4-TV4] Chuẩn bị kịch bản kiểm thử và tổng hợp kết quả AI

**Chủ trì** TV4  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Chuẩn bị đầu vào cho M5. Slide cuối chuyển sang M6.

### Điều kiện hoàn thành

- [ ] Tổng hợp #8 và #12 thành bảng ca thử AI, thời gian, token, chi phí và kết quả dự phòng.
- [ ] Chuẩn bị kịch bản 50 client và mẫu bảng so sánh độ trễ 0/50/100/200 ms với cùng đáp án và thời gian phản ứng.
- [ ] Ghi môi trường, đơn vị, cách lặp lại và người đo. Ô chưa đo để trống, không tạo số liệu giả.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV1 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#18](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/18) · [M1-TV1] Khởi tạo báo cáo 10 mục và nhật ký AI

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 27/12/2026 · giờ Việt Nam

Mỗi người tự ghi nhật ký ngay từ M1.

### Điều kiện hoàn thành

- [ ] Tạo B06_Nhom15 với 01_BaoCao, 02_Slide, 03_AI_Log, 04_MaNguon và README.txt.
- [ ] Tạo BCKT_B06_Nhom15.docx đủ 10 đề mục, ghi người viết từng phần và tiêu chí đo cho F1–F5.
- [ ] Tạo AI_LOG_B06_Nhom15.xlsx gồm ngày, thành viên, công cụ, prompt, kết quả, phần đã dùng, cách kiểm chứng hoặc sửa. Lưu bản xuất hoặc link phiên chat đã loại bí mật.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#19](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/19) · [M2-TV1] Xây dựng automated test và cập nhật GitHub Actions

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 03/01/2027 · giờ Việt Nam

Phối hợp #5 và #6.

### Điều kiện hoàn thành

- [ ] Thêm project test vào Solution, kiểm thử luật điểm, framing TCP khi chia hoặc gộp bản tin, UDP trùng và trễ.
- [ ] CI chạy dotnet test sau build, thất bại khi có test lỗi. Lưu kết quả có số test thực chạy.
- [ ] Cập nhật cách chạy cục bộ và đảm bảo test không cần khóa AI thật.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#20](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/20) · [M3-TV1] Xây dựng REST API và đăng nhập

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 10/01/2027 · giờ Việt Nam

Chốt hợp đồng API với TV3 từ M2.

### Điều kiện hoàn thành

- [ ] Dùng HTTPS cho đăng nhập, kiểm tra sức khỏe và danh sách phòng. Tài khoản mô phỏng, bí mật ngoài Git.
- [ ] Chứng minh đăng nhập đúng, sai và phiên hết hạn. Từ chối xem phòng khi chưa xác thực.
- [ ] Gắn phiên với người chơi trên server. Ghi API, mã lỗi và lệnh chạy, không log bí mật.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#21](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/21) · [M3-TV3] Tích hợp giao diện đăng nhập

**Chủ trì** TV3  
**Hạn nghiệm thu** 10/01/2027 · giờ Việt Nam

Thống nhất API với TV1 trước khi ghép.

### Điều kiện hoàn thành

- [ ] Đăng nhập qua HTTPS và xác minh chứng chỉ. Chỉ vào phòng sau xác thực.
- [ ] Hiện lỗi sai thông tin, hết hạn và mất mạng. Đăng xuất xóa phiên, không lưu mật khẩu vào log.
- [ ] Demo thành công và thất bại với tài khoản mô phỏng.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#22](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/22) · [M4-TV2] Tích hợp TLS và bảo vệ phiên UDP

**Chủ trì** TV2  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Bắt đầu thiết kế từ M2 với TV1 và TV3.

### Điều kiện hoàn thành

- [ ] Bật TLS cho TCP, kiểm tra chứng chỉ và từ chối chứng chỉ không tin cậy. Kiểm tra HTTPS đăng nhập.
- [ ] Xác thực riêng thông điệp UDP theo phiên bằng thư viện chuẩn. Không dùng sessionId công khai làm bằng chứng duy nhất.
- [ ] Test sai phiên, gói sửa đổi, phát lại và kết nối hợp lệ. Không commit khóa, .env hoặc chứng chỉ riêng.
- [ ] Ghi giới hạn bảo vệ từng kênh và minh chứng Wireshark đã lọc dữ liệu.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV3 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#23](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/23) · [M4-TV4] Kiểm thử prompt injection, token và chi phí AI

**Chủ trì** TV4  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Dùng tài liệu mô phỏng, không dùng thông tin cá nhân.

### Điều kiện hoàn thành

- [ ] Tách chỉ dẫn và tài liệu, kiểm tra đầu ra. Thử tài liệu có chỉ dẫn lạc nhiệm vụ và kiểm tra phản hồi an toàn.
- [ ] Ghi mong đợi, thực tế và cách xử lý khi đầu ra sai. Chứng minh game vẫn chạy.
- [ ] Thống kê token vào, ra và chi phí theo mô hình, nguồn giá và ngày. Đánh dấu số ước tính hoặc thiếu dữ liệu.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV1 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#24](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/24) · [M4-TV3] Xây dựng chương trình giả lập 50 client

**Chủ trì** TV3  
**Hạn nghiệm thu** 17/01/2027 · giờ Việt Nam

Dùng client không giao diện, tách mã giao tiếp dùng chung từ M2.

### Điều kiện hoàn thành

- [ ] Cấu hình số client, địa chỉ, kịch bản và thời gian phản ứng. Dữ liệu mô phỏng trong lab.
- [ ] 50 phiên đồng thời vào phòng qua TCP, trả lời qua UDP có seq và nhận ACK, kết quả.
- [ ] Xuất CSV về kết nối, RTT, lỗi và điểm. Ghi lệnh chạy, phiên bản và xác minh số phiên đồng thời thực tế.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#25](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/25) · [M5-TV2] Đo tải 50 client và xuất kết quả

**Chủ trì** TV2  
**Hạn nghiệm thu** 24/01/2027 · giờ Việt Nam

TV3 hỗ trợ chạy công cụ. Đo trên bản Beta.

### Điều kiện hoàn thành

- [ ] Đo các mức 5, 10, 25, 50 client với cùng kịch bản. Ghi số đồng thời thực đạt, tỷ lệ hoàn thành, lỗi và độ trễ P95.
- [ ] Lưu CSV, log và ảnh Wireshark đã loại bí mật. Tách kết quả đo thật khỏi mục tiêu.
- [ ] Ghi máy, commit, lệnh, số lượt và cách lặp lại. Nếu chưa đạt 50 phiên, sửa và đo lại trước nghiệm thu.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV3 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#26](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/26) · [M5-TV1] Đánh giá đồng bộ, gói trễ, gói trùng và công bằng

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 24/01/2027 · giờ Việt Nam

TV2 và TV3 cung cấp log #10, #11.

### Điều kiện hoàn thành

- [ ] Đo max − min theo câu trên nhiều máy sau hiệu chỉnh đồng hồ. Nêu sai số và giới hạn.
- [ ] Thử trùng seq, đổi seq, gói cũ, mất ACK và sát hạn. Đối chiếu số bị loại với điểm.
- [ ] Giữ cùng đáp án, thời gian phản ứng. Thử trễ gửi 0/50/100/200 ms, mục tiêu 20 lượt mỗi mức. So sánh tỷ lệ nhận và điểm, giải thích bất lợi còn lại.
- [ ] Đưa dữ liệu, cách lặp lại và nhận xét vào mục 4, 5, 7.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#27](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/27) · [M6-TV1] Hoàn thiện báo cáo kỹ thuật 10 mục

**Chủ trì** TV1 · Đăng Khoa  
**Hạn nghiệm thu** 29/01/2027 · giờ Việt Nam

Cả nhóm viết và đối chiếu chéo.

### Điều kiện hoàn thành

- [ ] Mục 1–3 gồm tóm tắt tối đa một trang, 5 chức năng đo được, yêu cầu tải và độ trễ, sơ đồ thành phần và tuần tự, lý do chọn giao thức.
- [ ] Mục 4–7 gồm giao thức, AI, bảo mật và đo kiểm. Có Wireshark, chi phí token, prompt injection, 50 client và ba trọng tâm B06.
- [ ] Mục 8–10 gồm nhật ký, lỗi AI thực tế và cách sửa, kết luận theo từng tiêu chí, hạn chế, hướng phát triển, IEEE, link GitHub và Drive, phân công.
- [ ] Kiểm tra Word theo Rubric 4 với trọng số 10/10/40/20/20.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#28](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/28) · [M6-TV4] Hoàn thiện slide và chuẩn bị vấn đáp

**Chủ trì** TV4  
**Hạn nghiệm thu** 29/01/2027 · giờ Việt Nam

TV3 hỗ trợ trình diễn. Cả nhóm tập bảo vệ.

### Điều kiện hoàn thành

- [ ] Slide có kiến trúc, giao thức, AI, kết quả đo B06, 50 client và phân công.
- [ ] Tổng duyệt 10–15 phút gồm demo AI thật và tình huống AI lỗi. Chuẩn bị dữ liệu dự phòng.
- [ ] Mỗi thành viên giải thích phần mã, test, đóng góp và việc kiểm chứng AI. Ghi thời lượng và lỗi cần sửa.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV1 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.

## [#29](https://github.com/dangkhoatran669-prog/QuizSync-AI/issues/29) · [M6-TV3] Kiểm tra và đóng gói 5 thành phần nộp bài

**Chủ trì** TV3  
**Hạn nghiệm thu** 29/01/2027 · giờ Việt Nam

TV1 xác nhận commit cuối. Chuẩn bị hồ sơ, không tự nộp Moodle.

### Điều kiện hoàn thành

- [ ] Kiểm đủ BCKT_B06_Nhom15.docx, SLIDE_B06_Nhom15.pptx, AI_LOG_B06_Nhom15.xlsx kèm phiên chat, GitHub và MANGUON_B06_Nhom15.zip.
- [ ] ZIP khớp commit ghi trong README.txt cùng thành viên và GitHub. Loại .env, bin, obj, node_modules và bí mật. Thử giải nén chạy máy khác.
- [ ] Kiểm tra từng người có commit, nhật ký và phân công. Kiểm tra quyền thầy với repo riêng và Drive chỉ xem, tải được trong cửa sổ ẩn danh.
- [ ] Chuẩn bị Word và PowerPoint cho Moodle, hai link GitHub và Drive. Sau góp ý kiểm lại phiên bản trước hạn 23h59 ngày 15/02/2027.

### Bàn giao

- [ ] Gắn PR vào `develop` hoặc link minh chứng, ghi cách kiểm tra và kết quả thực tế. Cập nhật nhật ký AI nếu có sử dụng.
- [ ] Nhờ TV2 kiểm tra trước khi đóng. Báo vướng mắc trong Issue trong vòng 24 giờ.
