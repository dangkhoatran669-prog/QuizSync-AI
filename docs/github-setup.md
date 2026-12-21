# Đưa kế hoạch lên GitHub

Trong PowerShell, kiểm tra đúng repo đích trong tools/seed.ps1. Cần GitHub CLI và quyền quản lý Issues. Xem trước bằng ./tools/seed.ps1 rồi mới chạy ./tools/seed.ps1 -Apply. Script tạo M1–M4 và 16 Issue chưa gán người, bỏ qua tiêu đề đã có. Không đổi hạn milestone có sẵn. Không chạy đồng thời trên hai máy. Nếu không dùng CLI, nhập theo roadmap.md.

Tạo Project dạng Board, chọn Private, liên kết repo và thêm các Issue từ repo. Dùng Backlog, To Do, In Progress, In Review, Done. Chuyển M1 sang To Do. Mời thành viên và gán Assignees sau.

Tạo PR từ docs/project-setup vào develop. Xem Files changed, kiểm tra CI và nhờ người khác review. Chỉ ghép khi đạt. Template có thể chưa hiện khi chưa có trên nhánh mặc định, khi đó sao chép mẫu thủ công. Không đưa thẳng vào main.
