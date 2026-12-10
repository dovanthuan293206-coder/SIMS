using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Services
{
    /// <summary>Builds the role specific home page (Admin / Faculty / Student).</summary>
    public class DashboardService : IDashboardService
    {
        private readonly IStudentRepository _students;
        private readonly IEnrollmentRepository _enrollments;
        private readonly ICourseService _courses;

        public DashboardService(IStudentRepository students, IEnrollmentRepository enrollments, ICourseService courses)
        {
            _students = students;
            _enrollments = enrollments;
            _courses = courses;
        }

        public async Task<DashboardViewModel> BuildAsync(string role, string? studentId)
        {
            if (role == RoleNames.Student)
            {
                var profile = string.IsNullOrEmpty(studentId) ? null : await _students.GetByIdAsync(studentId);
                return new DashboardViewModel
                {
                    Role = role,
                    Profile = profile,
                    MyCourses = profile is null ? Array.Empty<SimsDB.Entities.Enrollment>() : await _enrollments.GetByStudentAsync(profile.StudentId)
                };
            }

            var courses = await _courses.GetAllAsync();
            return new DashboardViewModel
            {
                Role = role,
                TotalStudents = await _students.CountAsync(),
                TotalCourses = courses.Count,
                TotalEnrollments = await _enrollments.CountAllAsync(),
                StudentsByProgram = await _students.CountByProgramAsync(),
                Courses = courses
            };
        }
    }
}
