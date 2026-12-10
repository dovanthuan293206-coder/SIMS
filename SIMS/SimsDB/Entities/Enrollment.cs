namespace SIMS.SimsDB.Entities
{
    /// <summary>Table "Enrollments": which student studies which course.</summary>
    public class Enrollment
    {
        public int Id { get; set; }
        public string StudentId { get; set; } = null!;
        public string CourseId { get; set; } = null!;
        public DateTime EnrolledDate { get; set; }

        public Student Student { get; set; } = null!;
        public Course Course { get; set; } = null!;
    }
}
