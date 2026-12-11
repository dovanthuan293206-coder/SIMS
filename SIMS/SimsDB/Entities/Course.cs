namespace SIMS.SimsDB.Entities
{
    /// <summary>Table "Courses": a course offered for one academic program.</summary>
    public class Course
    {
        public string CourseId { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string Title { get; set; } = null!;
        public int Credits { get; set; }
        public string Program { get; set; } = null!;
        public int Capacity { get; set; }

        /// <summary>Users.Id of the faculty member who teaches this course (null = not assigned yet).</summary>
        public int? FacultyId { get; set; }

        public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    }
}
