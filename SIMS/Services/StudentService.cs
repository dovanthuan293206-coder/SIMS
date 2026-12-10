using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>SD-02: validate -> check duplicate -> create with factory -> save.</summary>
    public class StudentService : IStudentService
    {
        private readonly IStudentRepository _students;
        private readonly IEnrollmentRepository _enrollments;
        private readonly IValidator<StudentFormViewModel> _validator;
        private readonly IStudentFactory _factory;

        public StudentService(
            IStudentRepository students,
            IEnrollmentRepository enrollments,
            IValidator<StudentFormViewModel> validator,
            IStudentFactory factory)
        {
            _students = students;
            _enrollments = enrollments;
            _validator = validator;
            _factory = factory;
        }

        public async Task<Result<string>> RegisterStudentAsync(StudentFormViewModel form)
        {
            var errors = _validator.Validate(form);
            if (errors.Count > 0)
            {
                return Result<string>.Fail(errors);
            }

            if (await _students.ExistsByEmailOrIdNumberAsync(form.Email.Trim().ToLowerInvariant(), form.IdNumber.Trim()))
            {
                return Result<string>.Fail("Student already exists (same e-mail or ID number).");
            }

            var student = await _factory.CreateAsync(form);
            try
            {
                await _students.AddAsync(student);
            }
            catch (DuplicateEntityException ex)
            {
                return Result<string>.Fail(ex.Message);
            }

            return Result<string>.Ok(student.StudentId);
        }

        public async Task<Result> UpdateStudentAsync(StudentFormViewModel form)
        {
            if (string.IsNullOrWhiteSpace(form.StudentId))
            {
                return Result.Fail("Student id is missing.");
            }

            var errors = _validator.Validate(form);
            if (errors.Count > 0)
            {
                return Result.Fail(errors);
            }

            var existing = await _students.GetByIdAsync(form.StudentId);
            if (existing is null)
            {
                return Result.Fail("Student not found.");
            }

            if (await _students.ExistsByEmailOrIdNumberAsync(form.Email.Trim().ToLowerInvariant(), form.IdNumber.Trim(), existing.StudentId))
            {
                return Result.Fail("Another student already uses this e-mail or ID number.");
            }

            // changing the program would break the "student program = course program" rule of existing enrollments
            if (!string.Equals(existing.Program, form.Program, StringComparison.OrdinalIgnoreCase) &&
                (await _enrollments.GetByStudentAsync(existing.StudentId)).Count > 0)
            {
                return Result.Fail("Program", "The academic program cannot be changed while the student is enrolled in courses.");
            }

            try
            {
                await _students.UpdateAsync(_factory.Apply(existing, form));
            }
            catch (DuplicateEntityException ex)
            {
                return Result.Fail(ex.Message);
            }

            return Result.Ok();
        }

        public async Task<Result> DeleteStudentAsync(string studentId)
        {
            if (await _students.GetByIdAsync(studentId) is null)
            {
                return Result.Fail("Student not found.");
            }

            //if ((await _enrollments.GetByStudentAsync(studentId)).Count > 0)
            //{
            //    return Result.Fail("This student is enrolled in courses. Remove the enrollments first.");
            //}

            return await _students.DeleteAsync(studentId) ? Result.Ok() : Result.Fail("Student could not be deleted.");
        }

        public Task<Student?> GetByIdAsync(string studentId) => _students.GetByIdAsync(studentId);

        public Task<PagedResult<Student>> SearchAsync(string? keyword, string? program, int page, int pageSize) =>
            _students.SearchAsync(keyword, program, page, pageSize);
    }
}
