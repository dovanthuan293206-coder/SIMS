using System.ComponentModel.DataAnnotations;
using SIMS.SimsDB.Entities;

namespace SIMS.Models
{
    /// <summary>Who is using the teaching screens: a faculty member (own courses only) or an admin (every course).</summary>
    public sealed record TeachingActor(int UserId, bool IsAdmin)
    {
        /// <summary>Faculty id to filter by; null = no filter (admin).</summary>
        public int? FacultyScope => IsAdmin ? null : UserId;
        public bool CanTeach(Course c) => IsAdmin || c.FacultyId == UserId;
    }

    /// <summary>One class on one concrete date of the displayed week.</summary>
    public sealed record WeekSession(ClassSession Session, DateTime Date, bool CanTakeAttendance);

    public sealed record WeekDay(DateTime Date, IReadOnlyList<WeekSession> Sessions)
    {
        public bool IsToday => Date.Date == DateTime.Today;
    }

    public class WeekViewModel
    {
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd => WeekStart.AddDays(6);
        public IReadOnlyList<WeekDay> Days { get; set; } = Array.Empty<WeekDay>();
        public IReadOnlyList<Course> Courses { get; set; } = Array.Empty<Course>();
        /// <summary>Faculty user id -> username (shown to admins and students).</summary>
        public IReadOnlyDictionary<int, string> FacultyNames { get; set; } = new Dictionary<int, string>();
        public int SessionCount => Days.Sum(d => d.Sessions.Count);
    }

    public class SessionFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please choose a course.")]
        [Display(Name = "Course")]
        public string? CourseId { get; set; }

        [Display(Name = "Day of week")]
        public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

        [Required(ErrorMessage = "Start time is required (HH:mm).")]
        [Display(Name = "Start time")]
        public string? StartTime { get; set; } = "08:00";

        [Required(ErrorMessage = "End time is required (HH:mm).")]
        [Display(Name = "End time")]
        public string? EndTime { get; set; } = "10:00";

        [StringLength(30)]
        public string? Room { get; set; }

        /// <summary>Courses the faculty member may choose from (filled by the controller, never posted).</summary>
        public IReadOnlyList<Course>? Courses { get; set; }

        public static SessionFormViewModel From(ClassSession s) => new()
        {
            Id = s.Id,
            CourseId = s.CourseId,
            DayOfWeek = s.DayOfWeek,
            StartTime = s.StartTime.ToString(@"hh\:mm"),
            EndTime = s.EndTime.ToString(@"hh\:mm"),
            Room = s.Room
        };
    }

    public class AttendanceRow
    {
        public string StudentId { get; set; } = "";
        public string? FullName { get; set; }
        public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
        [StringLength(200)]
        public string? Note { get; set; }
    }

    /// <summary>Posted by the attendance sheet.</summary>
    public class AttendanceSaveModel
    {
        public string CourseId { get; set; } = "";
        public DateTime Date { get; set; }
        public List<AttendanceRow> Rows { get; set; } = new();
    }

    public class AttendanceSheetViewModel
    {
        public Course Course { get; set; } = null!;
        public DateTime Date { get; set; }
        public IReadOnlyList<ClassSession> Sessions { get; set; } = Array.Empty<ClassSession>();
        public bool AlreadySaved { get; set; }
        public List<AttendanceRow> Rows { get; set; } = new();
    }

    public sealed record StudentAttendanceSummary(string StudentId, string FullName, int Present, int Late, int Excused, int Absent)
    {
        public int Total => Present + Late + Excused + Absent;
        /// <summary>Percentage of classes attended (present or late).</summary>
        public double Rate => Total == 0 ? 0 : Math.Round(100.0 * (Present + Late) / Total, 1);
    }

    public sealed record DateAttendanceSummary(DateTime Date, int Present, int Late, int Excused, int Absent);

    public class AttendanceHistoryViewModel
    {
        public Course Course { get; set; } = null!;
        public IReadOnlyList<StudentAttendanceSummary> Students { get; set; } = Array.Empty<StudentAttendanceSummary>();
        public IReadOnlyList<DateAttendanceSummary> Dates { get; set; } = Array.Empty<DateAttendanceSummary>();
    }

    public sealed record AssignableCourse(Course Course, bool Mine, string? OtherLecturer);

    public class FacultyAssignViewModel
    {
        public User Faculty { get; set; } = null!;
        public IReadOnlyList<AssignableCourse> Courses { get; set; } = Array.Empty<AssignableCourse>();
    }

    public class AttendanceHomeViewModel
    {
        public IReadOnlyList<Course> Courses { get; set; } = Array.Empty<Course>();
        public IReadOnlyList<WeekSession> Today { get; set; } = Array.Empty<WeekSession>();
    }
}

namespace SIMS.Models
{
    public static class SessionText
    {
        /// <summary>"08:00 - 10:00"</summary>
        public static string Range(this ClassSession s) =>
            s.StartTime.ToString("hh\\:mm") + " - " + s.EndTime.ToString("hh\\:mm");

        public static string Slug(this DateTime d) => d.ToString("yyyy-MM-dd");
    }
}
