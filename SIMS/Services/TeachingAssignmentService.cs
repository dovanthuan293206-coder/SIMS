using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Services
{
    /// <summary>Admin assigns lecturers to courses (one lecturer per course).</summary>
    public class TeachingAssignmentService : ITeachingAssignmentService
    {
        private readonly ICourseRepository _courses;
        private readonly IFacultyService _faculty;

        public TeachingAssignmentService(ICourseRepository courses, IFacultyService faculty)
        {
            _courses = courses;
            _faculty = faculty;
        }

        public async Task<FacultyAssignViewModel?> GetForFacultyAsync(int facultyId)
        {
            var user = await _faculty.FindAsync(facultyId);
            if (user is null) return null;

            var names = (await _faculty.SearchAsync(null, null)).Items.ToDictionary(f => f.Id, f => f.Username);
            var courses = (await _courses.GetAllAsync()).Select(c => new AssignableCourse(
                c,
                c.FacultyId == facultyId,
                c.FacultyId is int other && other != facultyId && names.TryGetValue(other, out var n) ? n : null)).ToList();
            return new FacultyAssignViewModel { Faculty = user, Courses = courses };
        }

        public async Task<Result> AssignCoursesAsync(int facultyId, IReadOnlyCollection<string> courseIds)
        {
            if (await _faculty.FindAsync(facultyId) is null) return Result.Fail("Faculty member not found.");

            var all = await _courses.GetAllAsync();
            var wanted = courseIds.ToHashSet();
            if (wanted.Any(id => all.All(c => c.CourseId != id))) return Result.Fail("The list contains an unknown course.");

            foreach (var course in all)
            {
                var want = wanted.Contains(course.CourseId);
                if (want && course.FacultyId != facultyId) course.FacultyId = facultyId;
                else if (!want && course.FacultyId == facultyId) course.FacultyId = null;
                else continue;
                await _courses.UpdateAsync(course);
            }
            return Result.Ok();
        }

        public async Task<Result> SetLecturerAsync(string courseId, int? facultyId)
        {
            var course = await _courses.GetByIdAsync(courseId);
            if (course is null) return Result.Fail("Course not found.");
            if (facultyId is int id && await _faculty.FindAsync(id) is null) return Result.Fail("Please choose a valid lecturer.");

            course.FacultyId = facultyId;
            return await _courses.UpdateAsync(course) ? Result.Ok() : Result.Fail("The course could not be updated.");
        }
    }
}
