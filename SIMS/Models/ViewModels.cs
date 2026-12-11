using SIMS.Common;
using SIMS.SimsDB.Entities;

namespace SIMS.Models
{
    public sealed record CourseSummary(Course Course, int Enrolled)
    {
        public int FreeSeats => Math.Max(0, Course.Capacity - Enrolled);
        public bool IsFull => Enrolled >= Course.Capacity;
    }

    public sealed record AssignedItem(string StudentId, string FullName);
    public sealed record RejectedItem(string StudentId, string FullName, string Reason);
    public sealed record AssignResult(IReadOnlyList<AssignedItem> Assigned, IReadOnlyList<RejectedItem> Rejected);

    /// <summary>Facts about the course that an enrollment rule may need.</summary>
    public sealed record EnrollmentContext(int EnrolledCount, bool AlreadyEnrolled);

    public class StudentListViewModel
    {
        public PagedResult<Student> Students { get; set; } = new(Array.Empty<Student>(), 1, 1, 0);
        public string? Keyword { get; set; }
        public string? Program { get; set; }
    }

    public class StudentDetailsViewModel
    {
        public Student Student { get; set; } = null!;
        public IReadOnlyList<Enrollment> Courses { get; set; } = Array.Empty<Enrollment>();
    }

    public class CourseListViewModel
    {
        public IReadOnlyList<CourseSummary> Courses { get; set; } = Array.Empty<CourseSummary>();
        public string? Program { get; set; }
        /// <summary>Faculty user id -> username, to show who teaches each course.</summary>
        public IReadOnlyDictionary<int, string> FacultyNames { get; set; } = new Dictionary<int, string>();
    }

    public class RosterViewModel
    {
        public Course Course { get; set; } = null!;
        public IReadOnlyList<Enrollment> Entries { get; set; } = Array.Empty<Enrollment>();
    }

    public class AssignViewModel
    {
        public IReadOnlyList<Course> AllCourses { get; set; } = Array.Empty<Course>();
        public Course? Course { get; set; }
        public int Enrolled { get; set; }
        public IReadOnlyList<Student> Candidates { get; set; } = Array.Empty<Student>();
        public string? Keyword { get; set; }
        public bool ShowAll { get; set; }
    }

    public class AssignResultViewModel
    {
        public Course Course { get; set; } = null!;
        public AssignResult Result { get; set; } = null!;
    }

    public class DashboardViewModel
    {
        public string Role { get; set; } = string.Empty;
        public int TotalStudents { get; set; }
        public int TotalCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public IReadOnlyDictionary<string, int> StudentsByProgram { get; set; } = new Dictionary<string, int>();
        public IReadOnlyList<CourseSummary> Courses { get; set; } = Array.Empty<CourseSummary>();
        public Student? Profile { get; set; }
        public IReadOnlyList<Enrollment> MyCourses { get; set; } = Array.Empty<Enrollment>();
    }
}
