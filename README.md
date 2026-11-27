# CinemaTix – Bản tối ưu để dễ học

**Công nghệ:** ASP.NET Core MVC, .NET 10, ADO.NET (`Microsoft.Data.SqlClient`), SQL Server và Razor.

Đây là bản **rút gọn từ CinemaTix_DaSua_DaKiemTra**, giữ nguyên giao diện và toàn bộ chức năng: đăng ký, đăng nhập, phim đang/sắp chiếu, admin quản lý phim và suất chiếu, chọn ghế, QR mô phỏng và xác nhận vé. Không bổ sung chức năng mới.

## 1. Cách chạy từ đầu (chưa có database)

1. Mở **SQL Server Management Studio (SSMS)** và kết nối SQL Server (ví dụ `.\SQLEXPRESS` nếu máy cài SQL Express).
2. Chọn **File > Open > File**, mở `Database/CinemaTixDatabase.sql`, bấm **Execute / F5** đúng **một lần**.
3. Refresh mục **Databases**; phải thấy `CinemaTix` với **6 bảng**: `Movies`, `Users`, `Showtimes`, `Seats`, `Bookings`, `Tickets`.
4. Mở `appsettings.json`, đối chiếu `Server=.\\SQLEXPRESS` với đúng tên server đang kết nối trong SSMS. **Phải dùng cùng một instance SQL Server.**
5. Mở `CinemaTix.csproj` bằng Visual Studio có .NET 10, khôi phục NuGet và chạy website.

**Lưu ý:** `UpdateExistingDatabase.sql` chỉ dùng nếu bạn **đã có database từ bản cũ**; không chạy khi tạo mới. `AddSampleShowtime.sql` chỉ chạy nếu cần thêm suất chiếu mẫu khi suất cũ đã qua giờ. Không cần chạy cả 3 file.

Nếu Visual Studio báo `Cannot open database "CinemaTix" requested by the login`, nguyên nhân thường là chưa tạo database ở đúng server, hoặc account Windows chưa có quyền. Kiểm tra lại SSMS và chuỗi kết nối.

## 2. Nếu đã có database cũ

Sao lưu database trước. Chạy **chỉ** `Database/UpdateExistingDatabase.sql` để bổ sung `Bookings.UserID` và cập nhật mật khẩu admin mẫu khi chưa thay đổi; không xóa phim, tài khoản hay vé cũ. Đơn cũ có `UserID = NULL` vì không thể biết chính xác chủ tài khoản trước đó.

**Không chạy `CinemaTixDatabase.sql` trên database đã có dữ liệu** vì script có lệnh `CREATE DATABASE`.

## 3. Cấu trúc dễ học

| File/thư mục | Công dụng |
|---|---|
| `Program.cs` | Đăng ký MVC, Session và đường dẫn trang chủ |
| `Data/Db.cs` | Kết nối SQL, tạo câu lệnh có tham số, đọc dòng dữ liệu |
| `Data/PasswordHelper.cs` | Băm và kiểm tra mật khẩu bằng PBKDF2 |
| `Models/Models.cs` | 6 lớp tương ứng 6 bảng |
| `Controllers/HomeController.cs` | Hiển thị phim |
| `Controllers/AccountController.cs` | Đăng ký, đăng nhập, đăng xuất |
| `Controllers/AdminController.cs` | Quản lý phim và suất chiếu |
| `Controllers/BookingController.cs` | Suất chiếu, chọn ghế, thanh toán và xác nhận vé |
| `Views/` | Giao diện các trang theo tên Controller |
| `Database/` | Script tạo mới, cập nhật và thêm suất chiếu mẫu |
| `wwwroot/` | CSS và hình ảnh |

**Cách hiểu một lệnh SQL trong Controller:** `db.Open()` mở kết nối; `Db.Command(connection, "... WHERE MovieID=@id", ("@id", id))` tạo câu lệnh SQL có tham số; `ExecuteReader` đọc nhiều dòng, `ExecuteScalar` lấy một giá trị và `ExecuteNonQuery` ghi/xóa dữ liệu. Cuối hàm, `using` tự đóng kết nối.

## 4. Kiểm thử trên máy bạn

1. Mở trang chủ: nhìn thấy phim mẫu và suất chiếu tương lai.
2. Đăng ký một tài khoản, đăng nhập; chọn ghế `A1`, sang trang QR và nhấn xác nhận (chỉ là **thanh toán mô phỏng**).
3. Quay lại suất chiếu đó: `A1` phải được đánh dấu đã đặt; người khác không đặt trùng được.
4. Thử truy cập đường dẫn `/Booking/Success/<id>` khi đăng nhập tài khoản khác: phải bị từ chối.
5. Đăng nhập admin mẫu **nxb / 12345678**, thử thêm, sửa, xóa phim, thêm/xóa suất chiếu.
6. Thử thêm hai suất chiếu có giờ chồng nhau: hệ thống phải thông báo lỗi.
7. Nếu muốn kiểm tra SQL trực tiếp, mở SSMS rồi chạy `USE CinemaTix; SELECT * FROM Bookings; SELECT * FROM Tickets;`.

**Giới hạn:** Đã kiểm tra tĩnh các file và đối chiếu schema/luồng xử lý. Môi trường tạo bản ZIP không có .NET 10 SDK và SQL Server để chạy `dotnet build` hoặc kiểm thử web/SQL thực tế. Cần kiểm tra các bước trên bằng Visual Studio và SSMS trước khi nộp.
