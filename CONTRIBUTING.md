# CONTRIBUTING – QuizSync AI

> Quy định làm việc và phát triển dự án
>
> Học phần: Lập trình mạng
>
> Mã đề tài: B06
>
> Phiên bản tài liệu: 1.0
>
> Ngày khởi tạo: 21/12/2026

---

## 1. Mục đích

Tài liệu này quy định quy trình làm việc, quản lý mã nguồn,
phối hợp giữa các thành viên và tiêu chuẩn tích hợp hệ thống.

Tất cả thành viên có trách nhiệm đọc và tuân thủ tài liệu
trước khi bắt đầu phát triển chức năng.

## 2. Môi trường phát triển

Cấu hình dự kiến của dự án:

| Thành phần | Công nghệ |
|---|---|
| Language | C# |
| SDK | .NET 10 |
| Operating System | Windows |
| IDE | Visual Studio / VS Code |
| Server | Console Application |
| Client | Windows Forms |
| Network | TCP / UDP Socket |
| Data Format | JSON |
| Encoding | UTF-8 |
| Version Control | Git & GitHub |
| Network Analysis | Wireshark |

Kiểm tra môi trường trước khi bắt đầu:

```bash
git --version
dotnet --version
dotnet --list-sdks
```

Không tự ý thay đổi phiên bản SDK, framework hoặc thư viện
dùng chung khi chưa thống nhất với nhóm.

---

## 3. Quy định quản lý nhánh

Dự án sử dụng mô hình Git Flow rút gọn.

| Branch | Mục đích |
|---|---|
| main | Phiên bản ổn định |
| develop | Tích hợp và kiểm thử |
| feature/* | Phát triển chức năng |
| fix/* | Sửa lỗi |
| docs/* | Cập nhật tài liệu |
| refactor/* | Cải thiện cấu trúc code |
| test/* | Xây dựng kiểm thử |

### Quy định bắt buộc

- Không push trực tiếp lên main.
- Không push trực tiếp lên develop.
- Không tự ý merge Pull Request của bản thân.
- Không sử dụng force push trên nhánh dùng chung.
- Không tự ý xóa nhánh của thành viên khác.
- Mỗi nhiệm vụ sử dụng một nhánh riêng.
- Nhánh chức năng được tạo từ develop.
- Chỉ Leader điều phối việc merge develop vào main.

### Ví dụ đặt tên nhánh

- feature/tcp-server
- feature/udp-handler
- feature/game-logic
- feature/login-ui
- feature/ai-generator
- fix/duplicate-answer
- docs/project-setup
- test/network-latency

---

## 4. Quy trình làm việc

### Bước 1. Nhận nhiệm vụ

- Kiểm tra GitHub Projects.
- Đọc nội dung Issue.
- Xác nhận deadline và tiêu chí nghiệm thu.
- Chuyển trạng thái sang In Progress.

### Bước 2. Cập nhật mã nguồn

```bash
git switch develop
git pull --ff-only origin develop
```

### Bước 3. Tạo nhánh chức năng

```bash
git switch -c feature/ten-chuc-nang
```

### Bước 4. Phát triển và kiểm thử

- Thực hiện chức năng được giao.
- Kiểm tra khả năng build.
- Kiểm thử chức năng.
- Kiểm tra ảnh hưởng đến module khác.

### Bước 5. Commit và Push

```bash
git status
git add <duong-dan-file>
git commit -m "feat: implement TCP server"
git push -u origin feature/ten-chuc-nang
```

Chỉ thêm những file liên quan đến nhiệm vụ đang thực hiện.

### Bước 6. Tạo Pull Request

- Base branch: develop.
- Compare branch: nhánh chức năng.
- Mô tả chức năng đã thực hiện.
- Liên kết Issue tương ứng.
- Cung cấp hướng dẫn kiểm thử và minh chứng.
- Yêu cầu thành viên khác review.
- Chuyển trạng thái Issue sang In Review.

### Bước 7. Hoàn thành

Sau khi Pull Request được duyệt, merge và kiểm thử tích hợp
thành công, chuyển Issue sang Done.

---

## 5. Quy chuẩn Commit Message

Sử dụng cấu trúc:

```text
<type>: <description>
```

| Type | Ý nghĩa |
|---|---|
| feat | Thêm chức năng |
| fix | Sửa lỗi |
| docs | Cập nhật tài liệu |
| refactor | Cải thiện cấu trúc code |
| test | Thêm kiểm thử |
| style | Định dạng code |
| chore | Cấu hình và bảo trì dự án |

Ví dụ:

```text
feat: implement TCP server
feat: add multiplayer waiting room
fix: prevent duplicate UDP answers
docs: update network protocol
test: add latency test cases
refactor: simplify game controller
```

Không sử dụng commit message thiếu thông tin như:

```text
update
done
fix
abc
code moi
```

---

## 6. Quy định phối hợp kỹ thuật

### 6.1. Kiến trúc hệ thống

Các thành viên phải tuân thủ kiến trúc đã thống nhất.

Không tự ý:

- Thay đổi cấu trúc Solution.
- Đổi tên Project hoặc namespace dùng chung.
- Di chuyển thư mục của module khác.
- Thêm thư viện ảnh hưởng toàn hệ thống.
- Thay đổi cấu hình build chung.

### 6.2. Giao thức mạng

Các thông số dự kiến:

| Thành phần | Giá trị |
|---|---|
| TCP Port | 9121 |
| UDP Port | 9122 |
| Data Format | JSON |
| Encoding | UTF-8 |
| Time Unit | Milliseconds |

Các thành viên phải tuân thủ docs/protocol.md sau khi
tài liệu được thống nhất.

Không tự ý thay đổi:

- Tên trường dữ liệu.
- Kiểu dữ liệu.
- Cấu trúc bản tin.
- Quy tắc phân tách bản tin TCP.
- Quy tắc đánh số thứ tự UDP.
- Cơ chế đồng bộ thời gian.
- Đơn vị thời gian.

Mọi thay đổi giao thức phải được thông báo, review
và cập nhật tài liệu trước khi tích hợp.

### 6.3. Thư viện dùng chung

Các Model, Message, Enum và Constant dùng chung
được quản lý tại QuizSync.Shared.

Không tạo các phiên bản Model trùng lặp tại
Server, Client hoặc AI Service.

### 6.4. Cấu hình

- Không hard-code địa chỉ IP của máy cá nhân.
- Không sử dụng đường dẫn tuyệt đối trên máy cá nhân.
- Không commit API Key, mật khẩu hoặc token.
- Sử dụng biến môi trường cho thông tin bí mật.
- Cung cấp cấu hình mẫu để thành viên khác có thể chạy.

---

## 7. Quy định tích hợp hệ thống

Nhóm thực hiện tích hợp định kỳ trong suốt dự án.

| Thời điểm | Công việc |
|---|---|
| Đầu mỗi nhiệm vụ | Cập nhật develop |
| Mỗi 2–3 ngày | Tích hợp và kiểm thử |
| Thứ 5 | Kiểm tra tiến độ |
| Chủ nhật | Demo và nghiệm thu |
| Cuối mỗi giai đoạn | Phát hành phiên bản ổn định |

Khi đang làm trên nhánh chức năng, có thể cập nhật
các thay đổi mới từ develop bằng:

```bash
git fetch origin
git merge origin/develop
```

Cần commit hoặc lưu tạm thay đổi trước khi merge.

Nếu xảy ra conflict liên quan đến module của người khác,
phải trao đổi với người phụ trách trước khi giải quyết.

Không chờ đến cuối dự án mới tích hợp mã nguồn.

---

## 8. Tiêu chuẩn Pull Request

Mỗi Pull Request cần có đầy đủ các nội dung sau:

### Thông tin

- Chức năng đã thực hiện.
- Issue liên quan.
- Danh sách thay đổi chính.
- Hướng dẫn kiểm thử.
- Kết quả kiểm thử.
- Vấn đề còn tồn tại, nếu có.

### Checklist

- [ ] Code build thành công.
- [ ] Chức năng hoạt động đúng yêu cầu.
- [ ] Đã kiểm thử trên máy cá nhân.
- [ ] Đã cập nhật thay đổi từ develop.
- [ ] Không làm hỏng chức năng hiện có.
- [ ] Tuân thủ giao thức dùng chung.
- [ ] Không chứa thông tin bí mật.
- [ ] Không chứa file build không cần thiết.
- [ ] Đã cập nhật tài liệu liên quan.
- [ ] Có ít nhất một thành viên khác review.

Đối với Pull Request chỉ thay đổi tài liệu,
các tiêu chí build và test code không áp dụng.

---

## 9. Quản lý tiến độ

Sử dụng GitHub Projects với 5 trạng thái:

| Trạng thái | Ý nghĩa |
|---|---|
| Backlog | Công việc chưa lên lịch |
| To Do | Công việc cần thực hiện |
| In Progress | Đang thực hiện |
| In Review | Chờ kiểm tra |
| Done | Đã nghiệm thu |

Mỗi nhiệm vụ cần có:

- Người phụ trách.
- Mô tả công việc.
- Deadline.
- Mức độ ưu tiên.
- Tiêu chí nghiệm thu.

Thành viên có trách nhiệm chủ động cập nhật tiến độ.

Nếu gặp khó khăn ảnh hưởng đến deadline,
phải thông báo cho nhóm trong vòng 24 giờ.

---

## 10. Quy định báo cáo và tài liệu

Mỗi thành viên chịu trách nhiệm:

- Ghi lại quá trình thực hiện nhiệm vụ.
- Lưu minh chứng kiểm thử.
- Ghi nhận lỗi và phương án giải quyết.
- Viết báo cáo phần mình phụ trách.
- Hiểu và giải thích được mã nguồn đã thực hiện.
- Chuẩn bị nội dung phản biện.
- Ghi nhận quá trình sử dụng AI khi có yêu cầu.

Không sử dụng mã nguồn do AI tạo ra khi chưa hiểu,
kiểm tra và xác minh khả năng hoạt động.

---

## 11. Các mốc nghiệm thu

| Milestone | Deadline | Mục tiêu |
|---|---|---|
| M1 | 27/12/2026 | Foundation |
| M2 | 03/01/2027 | Core Development |
| M3 | 10/01/2027 | Integration & Demo |
| M4 | 17/01/2027 | Final Release |

Sau ngày 10/01/2027, ưu tiên kiểm thử, sửa lỗi,
hoàn thiện báo cáo và chuẩn bị bảo vệ.

Các chức năng mới chỉ được bổ sung khi cả nhóm
thống nhất và không ảnh hưởng đến tiến độ.

---

## 12. Nguyên tắc chung

- Chủ động trao đổi và phối hợp.
- Tôn trọng phạm vi công việc của từng thành viên.
- Ưu tiên khả năng hoạt động ổn định của hệ thống.
- Đảm bảo tính minh bạch trong đóng góp cá nhân.
- Mọi thành viên đều có trách nhiệm với sản phẩm chung.