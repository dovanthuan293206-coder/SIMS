namespace SIMS.SimsDB.Entities
{
    public enum AttendanceStatus
    {
        Present,
        Absent,
        Late,
        Excused
    }

    /// <summary>Table "Attendance": whether one student attended one course on one date.</summary>
    public class AttendanceRecord
    {
        public int Id { get; set; }
        public string CourseId { get; set; } = null!;
        public string StudentId { get; set; } = null!;
        public DateTime Date { get; set; }
        public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
        public string? Note { get; set; }

        /// <summary>Users.Id of the faculty member who recorded it.</summary>
        public int? MarkedByUserId { get; set; }
        public DateTime MarkedAt { get; set; }
    }
}
