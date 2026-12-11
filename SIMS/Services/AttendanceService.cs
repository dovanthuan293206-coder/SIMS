using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>Faculty take attendance for the classes they teach and review the history.</summary>
    public class AttendanceService : IAttendanceService
    {
        private sealed record ClassCheck(Course Course, IReadOnlyList<ClassSession> Sessions);

        private readonly ICourseRepository _courses;
        private readonly IScheduleRepository _schedule;
        private readonly IEnrollmentRepository _enrollments;
        private readonly IAttendanceRepository _attendance;

        public AttendanceService(ICourseRepository courses, IScheduleRepository schedule,
            IEnrollmentRepository enrollments, IAttendanceRepository attendance)
        {
            _courses = courses;
            _schedule = schedule;
            _enrollments = enrollments;
            _attendance = attendance;
        }

        public async Task<Result<AttendanceSheetViewModel>> GetSheetAsync(TeachingActor actor, string courseId, DateTime date)
        {
            var check = await CheckAsync(actor, courseId, date);
            if (!check.Succeeded) return Result<AttendanceSheetViewModel>.Fail(check.Errors);
            var course = check.Value!.Course;
            var sessions = check.Value.Sessions;

            var roster = await _enrollments.GetByCourseAsync(courseId);
            var saved = (await _attendance.GetByCourseDateAsync(courseId, date)).ToDictionary(a => a.StudentId);

            var sheet = new AttendanceSheetViewModel
            {
                Course = course,
                Date = date.Date,
                Sessions = sessions.Where(s => s.DayOfWeek == date.DayOfWeek).ToList(),
                AlreadySaved = saved.Count > 0,
                Rows = roster.Select(e => new AttendanceRow
                {
                    StudentId = e.StudentId,
                    FullName = e.Student.FullName,
                    Status = saved.TryGetValue(e.StudentId, out var r) ? r.Status : AttendanceStatus.Present,
                    Note = saved.TryGetValue(e.StudentId, out var r2) ? r2.Note : null
                }).ToList()
            };
            return Result<AttendanceSheetViewModel>.Ok(sheet);
        }

        public async Task<Result> SaveAsync(TeachingActor actor, AttendanceSaveModel model)
        {
            var check = await CheckAsync(actor, model.CourseId, model.Date);
            if (!check.Succeeded) return Result.Fail(check.Errors);

            var enrolled = (await _enrollments.GetByCourseAsync(model.CourseId)).Select(e => e.StudentId).ToHashSet();
            if (model.Rows.Count == 0) return Result.Fail("There are no students to mark.");
            if (model.Rows.Any(r => !enrolled.Contains(r.StudentId)))
                return Result.Fail("The list contains a student who is not enrolled in this course.");
            if (model.Rows.Any(r => !Enum.IsDefined(r.Status)))
                return Result.Fail("Invalid attendance status.");

            var now = DateTime.Now;
            var records = model.Rows
                .GroupBy(r => r.StudentId).Select(g => g.Last())
                .Select(r => new AttendanceRecord
                {
                    CourseId = model.CourseId,
                    StudentId = r.StudentId,
                    Date = model.Date.Date,
                    Status = r.Status,
                    Note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim()[..Math.Min(200, r.Note.Trim().Length)],
                    MarkedByUserId = actor.UserId,
                    MarkedAt = now
                }).ToList();

            try { await _attendance.SaveAsync(model.CourseId, model.Date, records); }
            catch (DuplicateEntityException ex) { return Result.Fail(ex.Message); }
            return Result.Ok();
        }

        public async Task<Result<AttendanceHistoryViewModel>> GetHistoryAsync(TeachingActor actor, string courseId)
        {
            var course = await _courses.GetByIdAsync(courseId);
            if (course is null || !actor.CanTeach(course))
                return Result<AttendanceHistoryViewModel>.Fail("You can only view attendance of courses that you are allowed to manage.");

            var roster = await _enrollments.GetByCourseAsync(courseId);
            var records = await _attendance.GetByCourseAsync(courseId);
            var byStudent = records.ToLookup(r => r.StudentId);

            var students = roster.Select(e =>
            {
                var rs = byStudent[e.StudentId].ToList();
                return new StudentAttendanceSummary(e.StudentId, e.Student.FullName,
                    rs.Count(r => r.Status == AttendanceStatus.Present), rs.Count(r => r.Status == AttendanceStatus.Late),
                    rs.Count(r => r.Status == AttendanceStatus.Excused), rs.Count(r => r.Status == AttendanceStatus.Absent));
            }).ToList();

            var dates = records.GroupBy(r => r.Date.Date).OrderByDescending(g => g.Key)
                .Select(g => new DateAttendanceSummary(g.Key,
                    g.Count(r => r.Status == AttendanceStatus.Present), g.Count(r => r.Status == AttendanceStatus.Late),
                    g.Count(r => r.Status == AttendanceStatus.Excused), g.Count(r => r.Status == AttendanceStatus.Absent)))
                .ToList();

            return Result<AttendanceHistoryViewModel>.Ok(new AttendanceHistoryViewModel { Course = course, Students = students, Dates = dates });
        }

        /// <summary>Own course, not a future date, and the course really has a class on that weekday.</summary>
        private async Task<Result<ClassCheck>> CheckAsync(TeachingActor actor, string courseId, DateTime date)
        {
            var course = string.IsNullOrEmpty(courseId) ? null : await _courses.GetByIdAsync(courseId);
            if (course is null || !actor.CanTeach(course))
                return Result<ClassCheck>.Fail("You can only take attendance for courses that you are allowed to manage.");
            if (date.Date > DateTime.Today)
                return Result<ClassCheck>.Fail("Date", "You cannot take attendance for a future date.");

            var sessions = await _schedule.GetSessionsByCourseAsync(courseId);
            if (!sessions.Any(s => s.DayOfWeek == date.DayOfWeek))
            {
                var days = sessions.Count == 0 ? "no weekly class slots yet" :
                    "classes on " + string.Join(", ", sessions.Select(s => s.DayOfWeek.ToString()).Distinct());
                return Result<ClassCheck>.Fail("Date",
                    $"{course.Code} has no class on {date:dddd dd/MM/yyyy} ({days}).");
            }
            return Result<ClassCheck>.Ok(new ClassCheck(course, sessions));
        }
    }
}
