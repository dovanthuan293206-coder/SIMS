using SIMS.Common;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Interfaces
{
    public interface IStudentService
    {
        Task<Result<string>> RegisterStudentAsync(StudentFormViewModel form);
        Task<Result> UpdateStudentAsync(StudentFormViewModel form);
        Task<Result> DeleteStudentAsync(string studentId);
        Task<Student?> GetByIdAsync(string studentId);
        Task<PagedResult<Student>> SearchAsync(string? keyword, string? program, int page, int pageSize);
    }

    public interface ICourseService
    {
        Task<IReadOnlyList<CourseSummary>> GetAllAsync(string? program = null);
        Task<Course?> GetByIdAsync(string courseId);
        Task<Result<string>> CreateAsync(CourseFormViewModel form);
        Task<Result> UpdateAsync(CourseFormViewModel form);
        Task<Result> DeleteAsync(string courseId);
    }

    public interface IEnrollmentService
    {
        Task<Result<AssignResult>> AssignStudentsAsync(string courseId, IEnumerable<string> studentIds);
        Task<IReadOnlyList<Enrollment>> GetRosterAsync(string courseId);
        Task<IReadOnlyList<Enrollment>> GetCoursesOfStudentAsync(string studentId);
        Task<IReadOnlyList<Student>> GetCandidatesAsync(string courseId, string? keyword, bool includeOtherPrograms, int max);
        Task<Result> UnenrollAsync(string courseId, string studentId);
    }

    public interface IDashboardService
    {
        Task<DashboardViewModel> BuildAsync(string role, string? studentId);
    }

    public interface IPasswordHasher
    {
        string Hash(string password);
        bool Verify(string password, string storedHash);
    }

    public interface ITokenProvider
    {
        /// <summary>Creates the identity (claims) stored in the auth cookie.</summary>
        System.Security.Claims.ClaimsPrincipal CreateToken(User user);
    }

    public interface IValidator<in T>
    {
        IReadOnlyList<ValidationError> Validate(T value);
    }

    public interface IStudentFactory
    {
        Task<Student> CreateAsync(StudentFormViewModel form);
        Student Apply(Student existing, StudentFormViewModel form);
    }

    /// <summary>Strategy: one enrollment rule. Returns null when allowed, otherwise the rejection reason.</summary>
    public interface IEnrollmentRule
    {
        string? Check(Student student, Course course, EnrollmentContext context);
    }
}
