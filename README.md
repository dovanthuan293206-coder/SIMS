# SIMS - Student Information Management System (ASP.NET Core MVC, EF Core, SQL Server)

Hoàn thiện từ project SIMS.sln của bạn (giữ cấu trúc, CoreUI, EF Core, Login).

## Cách chạy
1. Mở **Database/SIMS_Database.sql** trong SSMS và chạy (F5).
   CẢNH BÁO: script tạo DB `SimsDb` nếu chưa có, rồi XÓA và tạo lại các bảng Enrollments, Users, Courses, Students (kèm dữ liệu mẫu).
2. Kiểm tra chuỗi kết nối trong `SIMS/appsettings.json` (mặc định `Server=DOTHUAN2006\SQLEXPRESS;Database=SimsDb;Trusted_Connection=True;`).
3. Chạy: mở SIMS.sln trong Visual Studio bấm F5, hoặc `dotnet run --project SIMS`.
4. Test: `dotnet test` (cần tải gói NuGet xunit).

## Tài khoản mẫu
| Vai trò | Username | Mật khẩu |
|---|---|---|
| Admin | admin | Admin@123 |
| Faculty | faculty1, faculty2 | Faculty@123 |
| Student | student1 ... student10 | Student@123 |

Mật khẩu được băm PBKDF2-SHA256 (muối ngẫu nhiên) trong cột `Users.Password`. Tài khoản cũ lưu mật khẩu thô sẽ không đăng nhập được - hãy chạy lại script SQL.
`Users.Status`: 0 = hoạt động.

## Chức năng
- SD-01 Đăng nhập + phân quyền: Admin (toàn quyền), Faculty (xem sinh viên/khóa học/danh sách lớp), Student (chỉ xem hồ sơ và khóa học của mình). Trang bị cấm chuyển tới Access denied.
- SD-02 Đăng ký sinh viên: Student/Create (kiểm tra hợp lệ, email/CCCD trùng, mã SVxxxxx tự sinh), danh sách có tìm kiếm + lọc chương trình + phân trang, xem/sửa/xóa.
- SD-03 Quản lý khóa học (thêm/sửa/xóa, danh sách lớp) và gán sinh viên theo chương trình học (menu "Assign Students to Courses"). Lý do từ chối: program mismatch, course full, duplicate enrollment, student inactive/graduated, student not found.
- Dashboard theo vai trò.

## SOLID / mẫu thiết kế (cho báo cáo)
- Repository + DIP/ISP: `Interfaces/IRepositories.cs`, `Repositories/*`.
- Factory: `Factories/StudentFactory.cs`.
- Strategy + OCP: `Rules/EnrollmentRules.cs` (thêm luật mới = thêm class + đăng ký ở Program.cs), `Validators/*`.
- SRP: controller mỏng, logic ở `Services/*`; `Result<T>` cho kết quả.

## Ảnh chụp màn hình nên đưa vào báo cáo
Login, Dashboard, Student/Create (lỗi + thành công), Student list tìm kiếm, StudentCourse Result (assigned/rejected), kết quả `dotnet test`.

## Lưu ý trung thực
Code được viết mà chưa biên dịch/chạy thử trong môi trường của tôi (không có .NET SDK). Nếu Visual Studio báo lỗi build, hãy gửi lại thông báo lỗi để sửa.
