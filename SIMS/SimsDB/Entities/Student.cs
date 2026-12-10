namespace SIMS.SimsDB.Entities
{
    public enum StudentStatus
    {
        Active,
        Inactive,
        Graduated
    }

    /// <summary>Table "Students": personal details + academic record.</summary>
    public class Student
    {
        public string StudentId { get; set; } = null!;
        public string IdNumber { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public DateTime DateOfBirth { get; set; }
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public string Program { get; set; } = null!;
        public int EntryYear { get; set; }
        public decimal Gpa { get; set; }
        public StudentStatus Status { get; set; } = StudentStatus.Active;

        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}
