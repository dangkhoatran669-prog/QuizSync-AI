# QuizSync AI

**B06 · Lập trình mạng · 21/12/2026 – 29/01/2027**

QuizSync AI là trò chơi ôn tập nhiều người qua mạng LAN. Chủ phòng đưa vào một bài học, AI soạn câu hỏi trắc nghiệm và nhận xét câu trả lời. Người chơi cùng nhận câu hỏi trên máy của mình. Server kiểm tra đáp án, tính điểm và công bố bảng xếp hạng.

[Tổng quan dự án](QuizSync_Overview.md) · [Quy định đóng góp](CONTRIBUTING.md) · [Phân công](#3-phân-công-dự-kiến) · [Lộ trình](#4-lộ-trình-sáu-mốc)

> **Giai đoạn khởi tạo.** Repo đã có cấu trúc thư mục và tài liệu làm việc. Các chức năng dưới đây là mục tiêu triển khai. Mốc đầu tiên vào **27/12** là hai máy cùng chơi được một câu hỏi mẫu từ đầu đến cuối.

## 1. Một lượt chơi diễn ra thế nào?

1. Chủ phòng tạo phòng. Người chơi khác nhập tên và mã phòng để tham gia.
2. AI tạo bộ câu hỏi từ tài liệu. Chủ phòng kiểm tra câu hỏi trước khi bắt đầu.
3. Server gửi nội dung và thời điểm bắt đầu. Các máy hiển thị câu hỏi theo đồng hồ đã hiệu chỉnh.
4. Mỗi máy gửi lựa chọn qua UDP. Server kiểm tra người chơi, câu hỏi, số thứ tự và hạn nhận trước khi tính điểm.
5. Hết giờ, người chơi xem đáp án, nhận xét của AI và bảng điểm mới.

**Phạm vi demo dự kiến** gồm một phòng, bốn người chơi và năm câu hỏi. Khi dịch vụ AI gián đoạn, nhóm có thể dùng bộ câu hỏi mẫu để kiểm thử phần mạng. Buổi nghiệm thu vẫn cần trình diễn chức năng AI thật.

## 2. Kiến trúc và công nghệ

```mermaid
flowchart LR
    C["Client x 4<br/>WinForms"] <-->|"TCP · Phòng, câu hỏi, kết quả"| S["Server<br/>C# Console"]
    C -->|"UDP · Đáp án có số thứ tự"| S
    S <--> G["Game<br/>Thời gian và điểm"]
    S <--> A["AI<br/>Câu hỏi và nhận xét"]
    S --> L["Log thực nghiệm"]
```

| Thành phần | Lựa chọn dự kiến | Quy ước tích hợp |
|---|---|---|
| Nền tảng | C# · .NET 10 · Windows | Các máy dùng cùng phiên bản SDK đã thống nhất. |
| Quản lý phòng | TCP 9121 | Thống nhất cách tách từng bản tin trong luồng TCP. |
| Gửi đáp án | UDP 9122 | Một lượt trả lời hợp lệ chỉ được tính điểm một lần. |
| Dữ liệu | JSON · UTF-8 · mili giây | Client và Server dùng chung kiểu dữ liệu trong QuizSync.Shared. |
| AI | API mô hình ngôn ngữ | Server giữ khóa API và đáp án đúng. Client chỉ nhận đáp án sau khi hết giờ. |

Hai cổng trên là giá trị mặc định đề xuất. Địa chỉ server và cổng cần cấu hình được trên từng máy.

## 3. Phân công dự kiến

| Thành viên | Phần phụ trách | Việc đầu tiên cần bàn giao |
|---|---|---|
| TV1 · [Trần Đăng Khoa](https://github.com/dangkhoatran669-prog) · Nhóm trưởng | QuizSync.Shared, QuizSync.Game và tích hợp | Chốt bản tin mẫu cùng TV2 và TV3 ngày 24/12, thống nhất luật tính điểm. |
| TV2 · Mạng | QuizSync.Server | Cho hai máy vào phòng, nhận UDP và ghi lý do chấp nhận hoặc từ chối đáp án. |
| TV3 · Giao diện | QuizSync.Client | Nhập IP, vào phòng, hiển thị câu hỏi, gửi đáp án và nhận điểm từ server. |
| TV4 · AI và kiểm thử | QuizSync.AI, samples | Bàn giao bài học và câu hỏi JSON mẫu ngày 24/12 để cả nhóm thử trước khi AI sẵn sàng. |

## 4. Lộ trình sáu mốc

| Mốc | Hạn Việt Nam | Nghiệm thu |
|---|---|---|
| [M1](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/1) | 27/12/2026 | Hai máy vào một phòng TCP, nhận câu mẫu, gửi UDP và xem điểm. |
| [M2](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/2) | 03/01/2027 | Chơi đủ 5 câu, chống chấm trùng và chạy test tự động. |
| [M3](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/3) | 10/01/2027 | Ghép 08/01, 4 người chơi 3 trận. Kiểm tra REST, đăng nhập và AI dự phòng. |
| [M4](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/4) | 17/01/2027 | Beta trên máy mới, TLS và phiên UDP, thử công cụ 50 client. |
| [M5](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/5) | 24/01/2027 | Đo 50 phiên đồng thời, đồng bộ, gói trễ và trùng, công bằng. |
| [M6](https://github.com/dangkhoatran669-prog/QuizSync-AI/milestone/6) | 29/01/2027 | Đủ 5 thành phần, thử ZIP trên máy khác và tổng duyệt 10–15 phút. |

**30/01–01/02** dành cho sửa lỗi và diễn tập. Ngày bảo vệ chờ giảng viên xác nhận. Sau góp ý kiểm lại hồ sơ trước hạn Moodle **23h59 ngày 15/02/2027**.

[Phân công và 28 Issue](docs/roadmap.md) · [Checklist](docs/acceptance-criteria.md)

Bản nghiệm thu có REST/HTTPS cho đăng nhập, TLS cho TCP và xác thực riêng cho UDP. Đo tải với ít nhất 50 client mô phỏng, tách khỏi demo 4 người.

## 5. Kiểm thử và báo cáo kỹ thuật

| Câu hỏi cần trả lời | Thực nghiệm | Minh chứng |
|---|---|---|
| Các máy bắt đầu lệch nhau bao lâu? | Quy thời điểm hiển thị thực tế về cùng mốc đồng hồ. Lấy thời điểm muộn nhất trừ thời điểm sớm nhất cho từng câu. | Log từng máy và bảng độ lệch theo ms |
| Server có chấm trùng hoặc nhận nhầm câu cũ? | Gửi cùng đáp án hai lần rồi gửi lại khi câu tiếp theo đã mở. | Bản bắt gói Wireshark, log xử lý và điểm trước/sau |
| Mạng chậm có làm người chơi thiệt điểm? | Giữ nguyên đáp án và thời gian phản ứng mô phỏng, thay đổi độ trễ qua nhiều lượt. | Tỉ lệ đáp án được nhận và điểm theo từng mức trễ |

Lưu minh chứng đã loại thông tin nhạy cảm vào [docs/report](docs/report/). Ghi kèm mã commit và điều kiện thử để thành viên khác có thể lặp lại.

## 6. Bắt đầu đóng góp

Đọc [tổng quan](QuizSync_Overview.md) và [quy định làm việc](CONTRIBUTING.md) trước khi nhận Issue. Khi nhánh thiết lập đã được ghép vào develop, mở PowerShell tại thư mục repo và kiểm tra môi trường:

```powershell
git status
dotnet --list-sdks
```

Khi không còn thay đổi dở dang, tạo nhánh từ develop. Ví dụ cho người phụ trách TCP Server:

```powershell
git switch develop
git pull --ff-only origin develop
git switch -c feature/tcp-server
```

Mở Pull Request vào **develop**, ghi cách kiểm thử và nhờ một người khác chạy lại. Nhóm ghép thử mỗi 2–3 ngày. Leader điều phối đưa phiên bản ổn định từ **develop** vào **main** sau khi nghiệm thu.

## 7. Tìm tài liệu và mã nguồn

| Đường dẫn | Nội dung |
|---|---|
| [QuizSync_Overview.md](QuizSync_Overview.md) | Phạm vi, kịch bản demo và tiêu chí nghiệm thu |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Quy ước Git, commit và review |
| [src/](src/) | Năm module của ứng dụng |
| [samples/](samples/) | Nơi lưu bài học và câu hỏi mẫu |
| [tests/](tests/) | Kiểm thử đơn vị, tích hợp và mạng |
| [docs/](docs/) | Sơ đồ, tài liệu thành viên và báo cáo |
| [tools/](tools/) | Công cụ hỗ trợ phát triển và thử nghiệm |
