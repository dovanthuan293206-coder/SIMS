using System.Text.RegularExpressions;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Validators
{
    public sealed class StudentValidator : IValidator<StudentFormViewModel>
    {
        private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
        private static readonly Regex IdNumberPattern = new(@"^\d{9,12}$", RegexOptions.Compiled);
        private static readonly Regex PhonePattern = new(@"^[0-9+\-\s]{8,15}$", RegexOptions.Compiled);

        private readonly Func<DateTime> _today;

        public StudentValidator() : this(() => DateTime.Today) { }
        public StudentValidator(Func<DateTime> today) { _today = today; }

        public IReadOnlyList<ValidationError> Validate(StudentFormViewModel f)
        {
            var errors = new List<ValidationError>();

            if (string.IsNullOrWhiteSpace(f.FullName))
                errors.Add(new(nameof(f.FullName), "Full name is required."));

            if (!IdNumberPattern.IsMatch(f.IdNumber?.Trim() ?? string.Empty))
                errors.Add(new(nameof(f.IdNumber), "ID number must contain 9 to 12 digits."));

            if (!EmailPattern.IsMatch(f.Email?.Trim() ?? string.Empty))
                errors.Add(new(nameof(f.Email), "E-mail format is invalid."));

            if (!string.IsNullOrWhiteSpace(f.Phone) && !PhonePattern.IsMatch(f.Phone.Trim()))
                errors.Add(new(nameof(f.Phone), "Phone number is invalid."));

            if (f.DateOfBirth is null)
            {
                errors.Add(new(nameof(f.DateOfBirth), "Date of birth is required."));
            }
            else
            {
                var today = _today().Date;
                var dob = f.DateOfBirth.Value.Date;
                var age = today.Year - dob.Year;
                if (dob > today.AddYears(-age)) age--;

                if (dob > today)
                    errors.Add(new(nameof(f.DateOfBirth), "Date of birth cannot be in the future."));
                else if (age < 16 || age > 100)
                    errors.Add(new(nameof(f.DateOfBirth), "Student age must be between 16 and 100."));
            }

            if (!AcademicPrograms.IsValid(f.Program))
                errors.Add(new(nameof(f.Program), "Academic program is not recognised."));

            if (f.EntryYear < 2000 || f.EntryYear > _today().Year + 1)
                errors.Add(new(nameof(f.EntryYear), "Entry year is out of range."));

            if (f.Gpa < 0 || f.Gpa > 4)
                errors.Add(new(nameof(f.Gpa), "GPA must be between 0 and 4."));

            return errors;
        }
    }

    public sealed class CourseValidator : IValidator<CourseFormViewModel>
    {
        private static readonly Regex CodePattern = new(@"^[A-Za-z]{3,5}\d{3,4}$", RegexOptions.Compiled);

        public IReadOnlyList<ValidationError> Validate(CourseFormViewModel f)
        {
            var errors = new List<ValidationError>();

            if (!CodePattern.IsMatch(f.Code?.Trim() ?? string.Empty))
                errors.Add(new(nameof(f.Code), "Course code must be 3-5 letters followed by 3-4 digits (e.g. COMP1801)."));

            if (string.IsNullOrWhiteSpace(f.Title))
                errors.Add(new(nameof(f.Title), "Title is required."));

            if (f.Credits < 1 || f.Credits > 30)
                errors.Add(new(nameof(f.Credits), "Credits must be between 1 and 30."));

            if (f.Capacity < 1 || f.Capacity > 500)
                errors.Add(new(nameof(f.Capacity), "Capacity must be between 1 and 500."));

            if (!AcademicPrograms.IsValid(f.Program))
                errors.Add(new(nameof(f.Program), "Academic program is not recognised."));

            return errors;
        }
    }
}
