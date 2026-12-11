using System.Globalization;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>A faculty member's weekly timetable: view a week, add / change / remove weekly class slots.</summary>
    public class ScheduleService : IScheduleService
    {
        private static readonly string[] TimeFormats = { @"hh\:mm", @"hh\:mm\:ss" };

        private readonly IScheduleRepository _schedule;
        private readonly ICourseRepository _courses;

        public ScheduleService(IScheduleRepository schedule, ICourseRepository courses)
        {
            _schedule = schedule;
            _courses = courses;
        }

        /// <summary>Monday of the week that contains the given date.</summary>
        public static DateTime MondayOf(DateTime date) => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        public async Task<WeekViewModel> BuildWeekAsync(TeachingActor actor, DateTime anyDayOfWeek)
        {
            var sessions = await _schedule.GetSessionsByFacultyAsync(actor.FacultyScope);
            return Week(anyDayOfWeek, sessions, await _schedule.GetCoursesByFacultyAsync(actor.FacultyScope), canMark: true);
        }

        public async Task<WeekViewModel> BuildStudentWeekAsync(string studentId, DateTime anyDayOfWeek) =>
            Week(anyDayOfWeek, await _schedule.GetSessionsByStudentAsync(studentId), Array.Empty<Course>(), canMark: false);

        private static WeekViewModel Week(DateTime anyDayOfWeek, IReadOnlyList<ClassSession> sessions, IReadOnlyList<Course> courses, bool canMark)
        {
            var monday = MondayOf(anyDayOfWeek);
            var days = Enumerable.Range(0, 7).Select(i =>
            {
                var date = monday.AddDays(i);
                var items = sessions.Where(s => s.DayOfWeek == date.DayOfWeek)
                    .OrderBy(s => s.StartTime)
                    .Select(s => new WeekSession(s, date, canMark && date <= DateTime.Today))
                    .ToList();
                return new WeekDay(date, items);
            }).ToList();

            return new WeekViewModel
            {
                WeekStart = monday,
                Days = days,
                Courses = courses
            };
        }

        public Task<IReadOnlyList<Course>> GetTeachingCoursesAsync(TeachingActor actor) =>
            _schedule.GetCoursesByFacultyAsync(actor.FacultyScope);

        public async Task<ClassSession?> GetSessionAsync(TeachingActor actor, int sessionId)
        {
            var s = await _schedule.GetSessionAsync(sessionId);
            return s is not null && actor.CanTeach(s.Course) ? s : null;
        }

        public async Task<Result> SaveSessionAsync(TeachingActor actor, SessionFormViewModel form)
        {
            var course = string.IsNullOrEmpty(form.CourseId) ? null : await _courses.GetByIdAsync(form.CourseId);
            if (course is null || !actor.CanTeach(course))
                return Result.Fail(nameof(form.CourseId), "You can only schedule courses that you are allowed to manage.");

            if (!Enum.IsDefined(form.DayOfWeek))
                return Result.Fail(nameof(form.DayOfWeek), "Invalid day of week.");

            if (!TimeSpan.TryParseExact(form.StartTime?.Trim(), TimeFormats, CultureInfo.InvariantCulture, out var start))
                return Result.Fail(nameof(form.StartTime), "Start time must look like 08:00.");
            if (!TimeSpan.TryParseExact(form.EndTime?.Trim(), TimeFormats, CultureInfo.InvariantCulture, out var end))
                return Result.Fail(nameof(form.EndTime), "End time must look like 10:00.");
            if (end <= start)
                return Result.Fail(nameof(form.EndTime), "End time must be after the start time.");

            ClassSession? existing = null;
            if (form.Id != 0)
            {
                existing = await GetSessionAsync(actor, form.Id);
                if (existing is null) return Result.Fail("This class slot was not found.");
            }

            var room = string.IsNullOrWhiteSpace(form.Room) ? null : form.Room.Trim();
            foreach (var other in (await _schedule.GetSessionsByDayAsync(form.DayOfWeek)).Where(o => o.Id != form.Id))
            {
                var overlaps = start < other.EndTime && other.StartTime < end;
                if (!overlaps) continue;

                if (course.FacultyId is not null && other.Course.FacultyId == course.FacultyId)
                    return Result.Fail(nameof(form.StartTime),
                        $"Overlaps with another class of this lecturer {other.Course.Code} ({other.StartTime:hh\\:mm}-{other.EndTime:hh\\:mm}).");
                if (room is not null && string.Equals(other.Room, room, StringComparison.OrdinalIgnoreCase))
                    return Result.Fail(nameof(form.Room),
                        $"Room {room} is already used by {other.Course.Code} at that time.");
            }

            var session = existing ?? new ClassSession();
            session.CourseId = course.CourseId;
            session.DayOfWeek = form.DayOfWeek;
            session.StartTime = start;
            session.EndTime = end;
            session.Room = room;

            try
            {
                if (existing is null) await _schedule.AddAsync(session);
                else await _schedule.UpdateAsync(session);
            }
            catch (DuplicateEntityException ex)
            {
                return Result.Fail(ex.Message);
            }
            return Result.Ok();
        }

        public async Task<Result> DeleteSessionAsync(TeachingActor actor, int sessionId)
        {
            if (!actor.IsAdmin) return Result.Fail("Only an administrator can delete a class slot.");
            if (await GetSessionAsync(actor, sessionId) is null) return Result.Fail("This class slot was not found.");
            return await _schedule.DeleteAsync(sessionId) ? Result.Ok() : Result.Fail("The class slot could not be deleted.");
        }
    }
}
