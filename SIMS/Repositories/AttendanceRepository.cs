using Microsoft.EntityFrameworkCore;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class AttendanceRepository : EfRepositoryBase, IAttendanceRepository
    {
        public AttendanceRepository(SimsDbContext db) : base(db) { }

        public async Task<IReadOnlyList<AttendanceRecord>> GetByCourseDateAsync(string courseId, DateTime date) =>
            await Db.Attendance.AsNoTracking()
                .Where(a => a.CourseId == courseId && a.Date == date.Date).ToListAsync();

        public async Task<IReadOnlyList<AttendanceRecord>> GetByCourseAsync(string courseId) =>
            await Db.Attendance.AsNoTracking().Where(a => a.CourseId == courseId).ToListAsync();

        public async Task SaveAsync(string courseId, DateTime date, IReadOnlyList<AttendanceRecord> records)
        {
            var day = date.Date;
            var existing = await Db.Attendance.Where(a => a.CourseId == courseId && a.Date == day).ToListAsync(); // tracked
            foreach (var r in records)
            {
                var row = existing.FirstOrDefault(a => a.StudentId == r.StudentId);
                if (row is null)
                {
                    Db.Attendance.Add(new AttendanceRecord
                    {
                        CourseId = courseId, StudentId = r.StudentId, Date = day, Status = r.Status,
                        Note = r.Note, MarkedByUserId = r.MarkedByUserId, MarkedAt = r.MarkedAt
                    });
                }
                else
                {
                    row.Status = r.Status;
                    row.Note = r.Note;
                    row.MarkedByUserId = r.MarkedByUserId;
                    row.MarkedAt = r.MarkedAt;
                }
            }
            await SaveAsync();
            Db.ChangeTracker.Clear();
        }
    }
}
