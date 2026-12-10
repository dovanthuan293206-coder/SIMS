using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>
    /// SD-03 part B: assign students to a course based on their academic program.
    /// The eligibility checks are injected as IEnrollmentRule strategies (checked in registration order).
    /// </summary>
    public class EnrollmentService : IEnrollmentService
    {
        private readonly ICourseRepository _courses;
        private readonly IStudentRepository _students;
        private readonly IEnrollmentRepository _enrollments;
        private readonly IReadOnlyList<IEnrollmentRule> _rules;

        public EnrollmentService(
            ICourseRepository courses,
            IStudentRepository students,
            IEnrollmentRepository enrollments,
            IEnumerable<IEnrollmentRule> rules)
        {
            _courses = courses;
            _students = students;
            _enrollments = enrollments;
            _rules = rules.ToList();
        }

        public async Task<Result<AssignResult>> AssignStudentsAsync(string courseId, IEnumerable<string> studentIds)
        {
            var course = await _courses.GetByIdAsync(courseId);
            if (course is null)
            {
                return Result<AssignResult>.Fail("Course not found.");
            }

            var assigned = new List<AssignedItem>();
            var rejected = new List<RejectedItem>();
            var enrolledCount = await _enrollments.CountByCourseAsync(course.CourseId);

            foreach (var studentId in studentIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var student = await _students.GetByIdAsync(studentId);
                if (student is null)
                {
                    rejected.Add(new RejectedItem(studentId, "(unknown)", "student not found"));
                    continue;
                }

                var context = new EnrollmentContext(enrolledCount, await _enrollments.ExistsAsync(student.StudentId, course.CourseId));
                var reason = _rules.Select(rule => rule.Check(student, course, context)).FirstOrDefault(r => r is not null);
                if (reason is not null)
                {
                    rejected.Add(new RejectedItem(student.StudentId, student.FullName, reason));
                    continue;
                }

                try
                {
                    await _enrollments.AddAsync(new Enrollment
                    {
                        StudentId = student.StudentId,
                        CourseId = course.CourseId,
                        EnrolledDate = DateTime.Today
                    });
                    enrolledCount++;
                    assigned.Add(new AssignedItem(student.StudentId, student.FullName));
                }
                catch (DuplicateEntityException)
                {
                    rejected.Add(new RejectedItem(student.StudentId, student.FullName, "duplicate enrollment"));
                }
            }

            return Result<AssignResult>.Ok(new AssignResult(assigned, rejected));
        }

        public Task<IReadOnlyList<Enrollment>> GetRosterAsync(string courseId) => _enrollments.GetByCourseAsync(courseId);

        public Task<IReadOnlyList<Enrollment>> GetCoursesOfStudentAsync(string studentId) => _enrollments.GetByStudentAsync(studentId);

        public async Task<IReadOnlyList<Student>> GetCandidatesAsync(string courseId, string? keyword, bool includeOtherPrograms, int max)
        {
            var course = await _courses.GetByIdAsync(courseId);
            if (course is null)
            {
                return Array.Empty<Student>();
            }

            return await _students.GetCandidatesAsync(courseId, keyword, includeOtherPrograms ? null : course.Program, max);
        }

        public async Task<Result> UnenrollAsync(string courseId, string studentId) =>
            await _enrollments.RemoveAsync(studentId, courseId) ? Result.Ok() : Result.Fail("Enrollment not found.");
    }
}
