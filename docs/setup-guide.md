# Kiểm tra môi trường Windows

Tại thư mục gốc, dùng PowerShell với SDK .NET 10 ổn định.

~~~powershell
dotnet --list-sdks
dotnet build QuizSync.slnx -c Release
dotnet run --project src/QuizSync.Server
dotnet run --project src/QuizSync.Client
~~~

Server chỉ in thông báo rồi thoát. Client mở cửa sổ trống. Đây là khung kiểm tra cài đặt, chưa kết nối mạng. CI chỉ kiểm tra build và mẫu JSON, chưa kiểm thử trò chơi. Không commit bin, obj hoặc khóa AI.
