using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Factories
{
    /// <summary>Factory pattern: the one place that knows how a Student is built (id, defaults, normalisation).</summary>
    public sealed class StudentFactory : IStudentFactory
    {
        private readonly IStudentRepository _students;

        public StudentFactory(IStudentRepository students)
        {
            _students = students;
        }

        /// <summary>New student: generated StudentId, status = Active.</summary>
        public async Task<Student> CreateAsync(StudentFormViewModel form) => new()
        {
            StudentId = await _students.GenerateNextIdAsync(),
            IdNumber = form.IdNumber.Trim(),
            FullName = form.FullName.Trim(),
            DateOfBirth = form.DateOfBirth!.Value.Date,
            Email = form.Email.Trim().ToLowerInvariant(),
            Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim(),
            Program = form.Program,
            EntryYear = form.EntryYear,
            Gpa = Math.Round(form.Gpa, 2),
            Status = StudentStatus.Active
        };

        public Student Apply(Student existing, StudentFormViewModel form)
        {
            existing.IdNumber = form.IdNumber.Trim();
            existing.FullName = form.FullName.Trim();
            existing.DateOfBirth = form.DateOfBirth!.Value.Date;
            existing.Email = form.Email.Trim().ToLowerInvariant();
            existing.Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : form.Phone.Trim();
            existing.Program = form.Program;
            existing.EntryYear = form.EntryYear;
            existing.Gpa = Math.Round(form.Gpa, 2);
            existing.Status = form.Status;
            return existing;
        }
    }
}
