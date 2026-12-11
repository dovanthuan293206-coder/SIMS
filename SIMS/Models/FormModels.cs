using System.ComponentModel.DataAnnotations;
using SIMS.SimsDB.Entities;

namespace SIMS.Models
{
    public class StudentFormViewModel
    {
        /// <summary>Empty when registering; filled when editing.</summary>
        public string? StudentId { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "ID number is required.")]
        [StringLength(20)]
        [Display(Name = "ID number")]
        public string IdNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Display(Name = "Date of birth")]
        public DateTime? DateOfBirth { get; set; }

        [Required(ErrorMessage = "E-mail is required.")]
        [EmailAddress(ErrorMessage = "E-mail format is invalid.")]
        [StringLength(150)]
        [Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Phone { get; set; }

        [Required(ErrorMessage = "Please choose an academic program.")]
        [Display(Name = "Academic program")]
        public string Program { get; set; } = string.Empty;

        [Range(2000, 2100, ErrorMessage = "Entry year must be between 2000 and 2100.")]
        [Display(Name = "Entry year")]
        public int EntryYear { get; set; } = DateTime.Today.Year;

        [Range(typeof(decimal), "0", "4", ErrorMessage = "GPA must be between 0 and 4.")]
        [Display(Name = "GPA (0 - 4)")]
        public decimal Gpa { get; set; }

        public StudentStatus Status { get; set; } = StudentStatus.Active;

        public static StudentFormViewModel From(Student s) => new()
        {
            StudentId = s.StudentId,
            FullName = s.FullName,
            IdNumber = s.IdNumber,
            DateOfBirth = s.DateOfBirth,
            Email = s.Email,
            Phone = s.Phone,
            Program = s.Program,
            EntryYear = s.EntryYear,
            Gpa = s.Gpa,
            Status = s.Status
        };
    }

    public class CourseFormViewModel
    {
        public string? CourseId { get; set; }

        [Required(ErrorMessage = "Course code is required.")]
        [StringLength(20)]
        [Display(Name = "Course code")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Title is required.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Range(1, 30, ErrorMessage = "Credits must be between 1 and 30.")]
        public int Credits { get; set; } = 3;

        [Required(ErrorMessage = "Please choose an academic program.")]
        [Display(Name = "Academic program")]
        public string Program { get; set; } = string.Empty;

        [Range(1, 500, ErrorMessage = "Capacity must be between 1 and 500.")]
        public int Capacity { get; set; } = 30;

        [Display(Name = "Lecturer")]
        public int? FacultyId { get; set; }

        public static CourseFormViewModel From(Course c) => new()
        {
            CourseId = c.CourseId,
            Code = c.Code,
            Title = c.Title,
            Credits = c.Credits,
            Program = c.Program,
            Capacity = c.Capacity,
            FacultyId = c.FacultyId
        };
    }
}
