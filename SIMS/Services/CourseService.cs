using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>SD-03 part A: manage courses (create / update / delete).</summary>
    public class CourseService : ICourseService
    {
        private readonly ICourseRepository _courses;
        private readonly IEnrollmentRepository _enrollments;
        private readonly IValidator<CourseFormViewModel> _validator;

        public CourseService(ICourseRepository courses, IEnrollmentRepository enrollments, IValidator<CourseFormViewModel> validator)
        {
            _courses = courses;
            _enrollments = enrollments;
            _validator = validator;
        }

        public async Task<IReadOnlyList<CourseSummary>> GetAllAsync(string? program = null)
        {
            var counts = await _enrollments.CountsPerCourseAsync(); // one query for all courses (no N+1)
            var courses = await _courses.GetAllAsync(program);
            return courses.Select(c => new CourseSummary(c, counts.TryGetValue(c.CourseId, out var n) ? n : 0)).ToList();
        }

        public Task<Course?> GetByIdAsync(string courseId) => _courses.GetByIdAsync(courseId);

        public async Task<Result<string>> CreateAsync(CourseFormViewModel form)
        {
            var errors = _validator.Validate(form);
            if (errors.Count > 0)
            {
                return Result<string>.Fail(errors);
            }

            var code = form.Code.Trim().ToUpperInvariant();
            if (await _courses.GetByCodeAsync(code) is not null)
            {
                return Result<string>.Fail(nameof(form.Code), "Course code already exists.");
            }

            var course = new Course
            {
                CourseId = await _courses.GenerateNextIdAsync(),
                Code = code,
                Title = form.Title.Trim(),
                Credits = form.Credits,
                Program = form.Program,
                Capacity = form.Capacity,
                FacultyId = form.FacultyId
            };

            try
            {
                await _courses.AddAsync(course);
            }
            catch (DuplicateEntityException ex)
            {
                return Result<string>.Fail(ex.Message);
            }

            return Result<string>.Ok(course.CourseId);
        }

        public async Task<Result> UpdateAsync(CourseFormViewModel form)
        {
            if (string.IsNullOrWhiteSpace(form.CourseId))
            {
                return Result.Fail("Course id is missing.");
            }

            var errors = _validator.Validate(form);
            if (errors.Count > 0)
            {
                return Result.Fail(errors);
            }

            var existing = await _courses.GetByIdAsync(form.CourseId);
            if (existing is null)
            {
                return Result.Fail("Course not found.");
            }

            var code = form.Code.Trim().ToUpperInvariant();
            var sameCode = await _courses.GetByCodeAsync(code);
            if (sameCode is not null && sameCode.CourseId != existing.CourseId)
            {
                return Result.Fail(nameof(form.Code), "Course code already exists.");
            }

            var enrolled = await _enrollments.CountByCourseAsync(existing.CourseId);
            if (form.Capacity < enrolled)
            {
                return Result.Fail(nameof(form.Capacity), $"Capacity cannot be lower than the {enrolled} students already enrolled.");
            }

            if (enrolled > 0 && !string.Equals(existing.Program, form.Program, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail(nameof(form.Program), "The program cannot be changed while students are enrolled.");
            }

            existing.Code = code;
            existing.Title = form.Title.Trim();
            existing.Credits = form.Credits;
            existing.Program = form.Program;
            existing.Capacity = form.Capacity;
            existing.FacultyId = form.FacultyId;

            try
            {
                await _courses.UpdateAsync(existing);
            }
            catch (DuplicateEntityException ex)
            {
                return Result.Fail(ex.Message);
            }

            return Result.Ok();
        }

        public async Task<Result> DeleteAsync(string courseId)
        {
            if (await _courses.GetByIdAsync(courseId) is null)
            {
                return Result.Fail("Course not found.");
            }

            if (await _enrollments.CountByCourseAsync(courseId) > 0)
            {
                return Result.Fail("This course has enrolled students. Remove them before deleting the course.");
            }

            return await _courses.DeleteAsync(courseId) ? Result.Ok() : Result.Fail("Course could not be deleted.");
        }
    }
}
