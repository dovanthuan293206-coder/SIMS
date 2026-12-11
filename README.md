# SIMS - Student Information Management System (ASP.NET Core MVC, EF Core, SQL Server)

Hoàn thiện từ project SIMS.sln của bạn (giữ cấu trúc, CoreUI, EF Core, Login).

## Cách chạy
1. Mở **Database/SIMS_Database.sql** trong SSMS và chạy (F5).
   CẢNH BÁO: script tạo DB `SimsDb` nếu chưa có, rồi XÓA và tạo lại các bảng Enrollments, Users, Courses, Students (kèm dữ liệu mẫu).
1b. Chạy tiếp **Database/Add_Schedule_Attendance.sql** (thêm giảng viên phụ trách khóa học, lịch học theo tuần, điểm danh + dữ liệu mẫu). Với DB đang dùng chỉ cần chạy file này, có thể chạy lại nhiều lần. **Bắt buộc**, nếu thiếu app sẽ lỗi khi đọc bảng Courses.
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
- SD-04 Quản lý giảng viên (chỉ Admin): menu **Faculty** - danh sách, tìm kiếm, lọc theo trạng thái, thêm/sửa, khóa/mở khóa, xóa. Giảng viên là tài khoản có `Role = Faculty` trong bảng `Users` nên không cần đổi database. `FacultyService` dùng lại `AccountService` (không lặp lại luật trùng username/email, băm mật khẩu) và không bao giờ sửa được tài khoản Admin/Student.
- SD-05 Giảng viên (đăng nhập faculty1/faculty2):
  - **My schedule**: xem lịch dạy theo tuần (nút Previous / This week / Next), thêm / sửa khung giờ học hằng tuần của khóa mình dạy (chỉ **Admin** mới được xóa khung giờ). Kiểm tra giờ kết thúc > giờ bắt đầu, không trùng giờ của chính giảng viên, không trùng phòng.
  - **Attendance**: điểm danh theo khóa học + ngày (Present / Late / Excused / Absent, có ghi chú), lưu lại là cập nhật, không tạo trùng; chỉ điểm danh được ngày đã có lịch và không phải ngày tương lai; trang History thống kê theo sinh viên (tỷ lệ chuyên cần) và theo ngày.
  - **Admin** dùng cùng hai màn hình My schedule / Attendance nhưng trên **mọi khóa học** (lịch hiện thêm tên giảng viên; điểm danh ghi người thực hiện là admin).
  - **Student**: menu **My timetable** - xem lịch học theo tuần của các khóa đã đăng ký (chỉ xem, có tên giảng viên và phòng).
  - Admin gán giảng viên phụ trách theo 3 cách: (1) menu **Faculty → Courses**: tick các khóa mà giảng viên đó dạy; (2) cột **Lecturer** trong danh sách khóa học: chọn nhanh từ danh sách thả xuống (tự lưu); (3) ô **Lecturer** khi tạo/sửa khóa học. Mỗi khóa có một giảng viên. Giảng viên chỉ thao tác được trên khóa của mình.
- Sidebar chia nhóm theo vai trò (Overview / People / Academics / System / My study), mỗi mục có icon riêng và đánh dấu mục đang mở.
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
