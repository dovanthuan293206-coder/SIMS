namespace SIMS.SimsDB.Entities
{
    /// <summary>Table "ClassSessions": one weekly time slot of a course (repeats every week).</summary>
    public class ClassSession
    {
        public int Id { get; set; }
        public string CourseId { get; set; } = null!;
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string? Room { get; set; }

        public Course Course { get; set; } = null!;
    }
}
