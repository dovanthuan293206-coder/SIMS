using SIMS.Interfaces;
using SIMS.Models;
using SIMS.Services;
using SIMS.SimsDB.Entities;
using Xunit;

namespace SIMS.Tests
{
    internal sealed class TeachingFakes
    {
        public readonly List<Course> Courses = new();
        public readonly List<ClassSession> Sessions = new();
        public readonly List<Enrollment> Enrollments = new();
        public readonly List<AttendanceRecord> Attendance = new();

        public CourseRepo CoursesRepo => new(this);
        public ScheduleRepo Schedule => new(this);
        public EnrollmentRepo EnrollmentsRepo => new(this);
        public AttendanceRepo AttendanceRepo => new(this);

        public sealed class CourseRepo : ICourseRepository
        {
            private readonly TeachingFakes _f; public CourseRepo(TeachingFakes f) => _f = f;
            public Task<IReadOnlyList<Course>> GetAllAsync(string? program = null) => Task.FromResult<IReadOnlyList<Course>>(_f.Courses.ToList());
            public Task<Course?> GetByIdAsync(string id) => Task.FromResult(_f.Courses.FirstOrDefault(c => c.CourseId == id));
            public Task<Course?> GetByCodeAsync(string code) => Task.FromResult(_f.Courses.FirstOrDefault(c => c.Code == code));
            public Task<Course> AddAsync(Course c) => Task.FromResult(c);
            public Task<bool> UpdateAsync(Course c) => Task.FromResult(true);
            public Task<bool> DeleteAsync(string id) => Task.FromResult(true);
            public Task<string> GenerateNextIdAsync() => Task.FromResult("C99");
        }

        public sealed class ScheduleRepo : IScheduleRepository
        {
            private readonly TeachingFakes _f; public ScheduleRepo(TeachingFakes f) => _f = f;
            private ClassSession WithCourse(ClassSession s) { s.Course = _f.Courses.First(c => c.CourseId == s.CourseId); return s; }
            public Task<IReadOnlyList<Course>> GetCoursesByFacultyAsync(int? id) => Task.FromResult<IReadOnlyList<Course>>(_f.Courses.Where(c => id == null || c.FacultyId == id).ToList());
            public Task<IReadOnlyList<ClassSession>> GetSessionsByFacultyAsync(int? id) => Task.FromResult<IReadOnlyList<ClassSession>>(_f.Sessions.Select(WithCourse).Where(s => id == null || s.Course.FacultyId == id).ToList());
            public Task<IReadOnlyList<ClassSession>> GetSessionsByStudentAsync(string studentId) => Task.FromResult<IReadOnlyList<ClassSession>>(_f.Sessions.Where(s => _f.Enrollments.Any(e => e.StudentId == studentId && e.CourseId == s.CourseId)).Select(WithCourse).ToList());
            public Task<IReadOnlyList<ClassSession>> GetSessionsByCourseAsync(string id) => Task.FromResult<IReadOnlyList<ClassSession>>(_f.Sessions.Where(s => s.CourseId == id).Select(WithCourse).ToList());
            public Task<IReadOnlyList<ClassSession>> GetSessionsByDayAsync(DayOfWeek d) => Task.FromResult<IReadOnlyList<ClassSession>>(_f.Sessions.Where(s => s.DayOfWeek == d).Select(WithCourse).ToList());
            public Task<ClassSession?> GetSessionAsync(int id) => Task.FromResult(_f.Sessions.Where(s => s.Id == id).Select(WithCourse).FirstOrDefault());
            public Task AddAsync(ClassSession s) { s.Id = _f.Sessions.Count + 1; _f.Sessions.Add(s); return Task.CompletedTask; }
            public Task UpdateAsync(ClassSession s) => Task.CompletedTask;
            public Task<bool> DeleteAsync(int id) => Task.FromResult(_f.Sessions.RemoveAll(s => s.Id == id) > 0);
        }

        public sealed class EnrollmentRepo : IEnrollmentRepository
        {
            private readonly TeachingFakes _f; public EnrollmentRepo(TeachingFakes f) => _f = f;
            public Task<bool> ExistsAsync(string s, string c) => Task.FromResult(false);
            public Task<int> CountByCourseAsync(string c) => Task.FromResult(_f.Enrollments.Count(e => e.CourseId == c));
            public Task<IReadOnlyDictionary<string, int>> CountsPerCourseAsync() => Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int>());
            public Task<int> CountAllAsync() => Task.FromResult(_f.Enrollments.Count);
            public Task<IReadOnlyList<Enrollment>> GetByCourseAsync(string c) => Task.FromResult<IReadOnlyList<Enrollment>>(_f.Enrollments.Where(e => e.CourseId == c).ToList());
            public Task<IReadOnlyList<Enrollment>> GetByStudentAsync(string s) => Task.FromResult<IReadOnlyList<Enrollment>>(new List<Enrollment>());
            public Task<Enrollment> AddAsync(Enrollment e) => Task.FromResult(e);
            public Task<bool> RemoveAsync(string s, string c) => Task.FromResult(true);
        }

        public sealed class AttendanceRepo : IAttendanceRepository
        {
            private readonly TeachingFakes _f; public AttendanceRepo(TeachingFakes f) => _f = f;
            public Task<IReadOnlyList<AttendanceRecord>> GetByCourseDateAsync(string c, DateTime d) => Task.FromResult<IReadOnlyList<AttendanceRecord>>(_f.Attendance.Where(a => a.CourseId == c && a.Date == d.Date).ToList());
            public Task<IReadOnlyList<AttendanceRecord>> GetByCourseAsync(string c) => Task.FromResult<IReadOnlyList<AttendanceRecord>>(_f.Attendance.Where(a => a.CourseId == c).ToList());
            public Task SaveAsync(string c, DateTime d, IReadOnlyList<AttendanceRecord> records)
            {
                foreach (var r in records)
                {
                    _f.Attendance.RemoveAll(a => a.CourseId == c && a.StudentId == r.StudentId && a.Date == d.Date);
                    _f.Attendance.Add(r);
                }
                return Task.CompletedTask;
            }
        }

        public const int Me = 2, Other = 3;

        public TeachingFakes()
        {
            Courses.Add(new Course { CourseId = "C1", Code = "COMP1801", Title = "Programming", FacultyId = Me });
            Courses.Add(new Course { CourseId = "C2", Code = "BUSI1801", Title = "Management", FacultyId = Other });
            Enrollments.Add(new Enrollment { StudentId = "SV1", CourseId = "C1", Student = new Student { StudentId = "SV1", FullName = "An" } });
            Enrollments.Add(new Enrollment { StudentId = "SV2", CourseId = "C1", Student = new Student { StudentId = "SV2", FullName = "Binh" } });
        }
    }

    public class ScheduleServiceTests
    {
        private static readonly TeachingActor AsMe = new(TeachingFakes.Me, false), AsOther = new(TeachingFakes.Other, false), AsAdmin = new(1, true);
        private readonly TeachingFakes _f = new();
        private ScheduleService Service() => new(_f.Schedule, _f.CoursesRepo);

        private static SessionFormViewModel Form(string course, DayOfWeek day, string start, string end, string? room = "A1") =>
            new() { CourseId = course, DayOfWeek = day, StartTime = start, EndTime = end, Room = room };

        [Fact]
        public void MondayOf_returns_the_monday_of_that_week()
        {
            Assert.Equal(new DateTime(2026, 12, 7), ScheduleService.MondayOf(new DateTime(2026, 12, 13))); // Sunday
            Assert.Equal(new DateTime(2026, 12, 7), ScheduleService.MondayOf(new DateTime(2026, 12, 7)));
        }

        [Fact]
        public async Task Faculty_can_add_a_slot_for_own_course()
        {
            Assert.True((await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "08:00", "10:00"))).Succeeded);
            Assert.Single(_f.Sessions);
        }

        [Fact]
        public async Task Faculty_cannot_schedule_someone_elses_course()
        {
            var result = await Service().SaveSessionAsync(AsMe, Form("C2", DayOfWeek.Monday, "08:00", "10:00"));
            Assert.False(result.Succeeded);
            Assert.Empty(_f.Sessions);
        }

        [Fact]
        public async Task End_time_must_be_after_start_time()
        {
            var result = await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "10:00", "09:00"));
            Assert.Contains(result.Errors, e => e.Field == "EndTime");
        }

        [Fact]
        public async Task Overlapping_slots_of_the_same_teacher_are_rejected()
        {
            await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "08:00", "10:00"));
            var result = await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "09:00", "11:00", "A2"));
            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Field == "StartTime");
        }

        [Fact]
        public async Task The_same_room_cannot_be_used_twice_at_the_same_time()
        {
            await Service().SaveSessionAsync(AsOther, Form("C2", DayOfWeek.Monday, "08:00", "10:00", "A1"));
            var result = await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "09:00", "11:00", "a1"));
            Assert.Contains(result.Errors, e => e.Field == "Room");
        }

        [Fact]
        public async Task Editing_a_slot_does_not_clash_with_itself()
        {
            await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "08:00", "10:00"));
            var edit = Form("C1", DayOfWeek.Monday, "08:30", "10:30");
            edit.Id = _f.Sessions.Single().Id;
            Assert.True((await Service().SaveSessionAsync(AsMe, edit)).Succeeded);
            Assert.Equal(new TimeSpan(8, 30, 0), _f.Sessions.Single().StartTime);
        }

        [Fact]
        public async Task Week_view_puts_each_slot_on_the_right_date()
        {
            await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Wednesday, "08:00", "10:00"));
            var week = await Service().BuildWeekAsync(AsMe, new DateTime(2026, 12, 10));
            Assert.Equal(7, week.Days.Count);
            Assert.Equal(new DateTime(2026, 12, 9), week.Days.Single(d => d.Sessions.Count == 1).Date);
        }

        [Fact]
        public async Task Only_an_admin_can_delete_a_class_slot()
        {
            await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "08:00", "10:00"));
            var id = _f.Sessions.Single().Id;

            Assert.False((await Service().DeleteSessionAsync(AsMe, id)).Succeeded);
            Assert.Single(_f.Sessions);
            Assert.True((await Service().DeleteSessionAsync(AsAdmin, id)).Succeeded);
            Assert.Empty(_f.Sessions);
        }

        [Fact]
        public async Task Admin_can_schedule_any_course()
        {
            Assert.True((await Service().SaveSessionAsync(AsAdmin, Form("C2", DayOfWeek.Friday, "08:00", "10:00"))).Succeeded);
            Assert.Single(_f.Sessions);
        }

        [Fact]
        public async Task Admin_week_shows_the_classes_of_every_lecturer()
        {
            await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "08:00", "10:00", "A1"));
            await Service().SaveSessionAsync(AsOther, Form("C2", DayOfWeek.Tuesday, "08:00", "10:00", "B1"));
            Assert.Equal(1, (await Service().BuildWeekAsync(AsMe, new DateTime(2026, 12, 10))).SessionCount);
            Assert.Equal(2, (await Service().BuildWeekAsync(AsAdmin, new DateTime(2026, 12, 10))).SessionCount);
        }

        [Fact]
        public async Task Student_week_only_has_enrolled_courses_and_no_attendance_links()
        {
            await Service().SaveSessionAsync(AsMe, Form("C1", DayOfWeek.Monday, "08:00", "10:00", "A1"));
            await Service().SaveSessionAsync(AsOther, Form("C2", DayOfWeek.Tuesday, "08:00", "10:00", "B1"));

            var week = await Service().BuildStudentWeekAsync("SV1", new DateTime(2026, 12, 10)); // SV1 is enrolled in C1 only
            Assert.Equal(1, week.SessionCount);
            Assert.All(week.Days.SelectMany(d => d.Sessions), s => Assert.False(s.CanTakeAttendance));
            Assert.Equal(0, (await Service().BuildStudentWeekAsync("SV9", new DateTime(2026, 12, 10))).SessionCount);
        }
    }

    public class AttendanceServiceTests
    {
        private static readonly TeachingActor AsMe = new(TeachingFakes.Me, false), AsOther = new(TeachingFakes.Other, false), AsAdmin = new(1, true);
        private readonly TeachingFakes _f = new();
        private AttendanceService Service() => new(_f.CoursesRepo, _f.Schedule, _f.EnrollmentsRepo, _f.AttendanceRepo);

        // the Monday before today, so the date is never in the future
        private static DateTime LastMonday()
        {
            var d = DateTime.Today.AddDays(-1);
            while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(-1);
            return d;
        }

        private void Monday() => _f.Sessions.Add(new ClassSession { Id = 1, CourseId = "C1", DayOfWeek = DayOfWeek.Monday, StartTime = new(8, 0, 0), EndTime = new(10, 0, 0) });

        private static AttendanceSaveModel Save(DateTime date, params (string id, AttendanceStatus st)[] rows) => new()
        {
            CourseId = "C1", Date = date,
            Rows = rows.Select(r => new AttendanceRow { StudentId = r.id, Status = r.st }).ToList()
        };

        [Fact]
        public async Task Sheet_lists_enrolled_students_as_present_by_default()
        {
            Monday();
            var sheet = await Service().GetSheetAsync(AsMe, "C1", LastMonday());
            Assert.True(sheet.Succeeded);
            Assert.Equal(2, sheet.Value!.Rows.Count);
            Assert.All(sheet.Value.Rows, r => Assert.Equal(AttendanceStatus.Present, r.Status));
        }

        [Fact]
        public async Task Cannot_take_attendance_for_another_teachers_course()
        {
            Monday();
            Assert.False((await Service().GetSheetAsync(AsOther, "C1", LastMonday())).Succeeded);
        }

        [Fact]
        public async Task Cannot_take_attendance_on_a_day_without_class()
        {
            Monday();
            Assert.False((await Service().GetSheetAsync(AsMe, "C1", LastMonday().AddDays(1))).Succeeded);
        }

        [Fact]
        public async Task Cannot_take_attendance_for_the_future()
        {
            Monday();
            var next = DateTime.Today.AddDays(1);
            while (next.DayOfWeek != DayOfWeek.Monday) next = next.AddDays(1);
            Assert.False((await Service().GetSheetAsync(AsMe, "C1", next)).Succeeded);
        }

        [Fact]
        public async Task Saving_twice_updates_instead_of_duplicating()
        {
            Monday();
            var day = LastMonday();
            Assert.True((await Service().SaveAsync(AsMe, Save(day, ("SV1", AttendanceStatus.Absent), ("SV2", AttendanceStatus.Present)))).Succeeded);
            Assert.True((await Service().SaveAsync(AsMe, Save(day, ("SV1", AttendanceStatus.Late), ("SV2", AttendanceStatus.Present)))).Succeeded);
            Assert.Equal(2, _f.Attendance.Count);
            Assert.Equal(AttendanceStatus.Late, _f.Attendance.Single(a => a.StudentId == "SV1").Status);
        }

        [Fact]
        public async Task Rejects_a_student_who_is_not_enrolled()
        {
            Monday();
            Assert.False((await Service().SaveAsync(AsMe, Save(LastMonday(), ("SV9", AttendanceStatus.Present)))).Succeeded);
            Assert.Empty(_f.Attendance);
        }

        [Fact]
        public async Task History_counts_each_status_per_student()
        {
            Monday();
            await Service().SaveAsync(AsMe, Save(LastMonday(), ("SV1", AttendanceStatus.Absent), ("SV2", AttendanceStatus.Present)));
            await Service().SaveAsync(AsMe, Save(LastMonday().AddDays(-7), ("SV1", AttendanceStatus.Present), ("SV2", AttendanceStatus.Late)));

            var history = (await Service().GetHistoryAsync(AsMe, "C1")).Value!;
            var an = history.Students.Single(s => s.StudentId == "SV1");
            Assert.Equal(1, an.Absent);
            Assert.Equal(50, an.Rate);
            Assert.Equal(100, history.Students.Single(s => s.StudentId == "SV2").Rate);
            Assert.Equal(2, history.Dates.Count);
        }

        [Fact]
        public async Task Admin_can_take_attendance_for_any_course_and_is_recorded_as_the_marker()
        {
            Monday();
            var admin = new TeachingActor(1, true);
            Assert.True((await Service().SaveAsync(admin, Save(LastMonday(), ("SV1", AttendanceStatus.Present)))).Succeeded);
            Assert.Equal(1, _f.Attendance.Single().MarkedByUserId);
        }
    }
}
