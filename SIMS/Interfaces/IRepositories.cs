using SIMS.Common;
using SIMS.SimsDB.Entities;

namespace SIMS.Interfaces
{
    public interface IStudentRepository
    {
        Task<Student?> GetByIdAsync(string studentId);
        Task<Student> AddAsync(Student student);
        Task<bool> UpdateAsync(Student student);
        Task<bool> DeleteAsync(string studentId);
        Task<bool> ExistsByEmailOrIdNumberAsync(string email, string idNumber, string? excludeStudentId = null);
        Task<string> GenerateNextIdAsync();
        Task<PagedResult<Student>> SearchAsync(string? keyword, string? program, int page, int pageSize);

        /// <summary>Active students that are NOT yet enrolled in the course (optionally of one program only).</summary>
        Task<IReadOnlyList<Student>> GetCandidatesAsync(string courseId, string? keyword, string? program, int max);
        Task<int> CountAsync();
        Task<IReadOnlyDictionary<string, int>> CountByProgramAsync();
    }

    public interface ICourseRepository
    {
        Task<IReadOnlyList<Course>> GetAllAsync(string? program = null);
        Task<Course?> GetByIdAsync(string courseId);
        Task<Course?> GetByCodeAsync(string code);
        Task<Course> AddAsync(Course course);
        Task<bool> UpdateAsync(Course course);
        Task<bool> DeleteAsync(string courseId);
        Task<string> GenerateNextIdAsync();
    }

    public interface IEnrollmentRepository
    {
        Task<bool> ExistsAsync(string studentId, string courseId);
        Task<int> CountByCourseAsync(string courseId);
        Task<IReadOnlyDictionary<string, int>> CountsPerCourseAsync();
        Task<int> CountAllAsync();

        /// <summary>Enrollments of a course, with Student loaded.</summary>
        Task<IReadOnlyList<Enrollment>> GetByCourseAsync(string courseId);

        /// <summary>Enrollments of a student, with Course loaded.</summary>
        Task<IReadOnlyList<Enrollment>> GetByStudentAsync(string studentId);
        Task<Enrollment> AddAsync(Enrollment enrollment);
        Task<bool> RemoveAsync(string studentId, string courseId);
    }
}
