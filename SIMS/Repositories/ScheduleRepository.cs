using Microsoft.EntityFrameworkCore;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class ScheduleRepository : EfRepositoryBase, IScheduleRepository
    {
        public ScheduleRepository(SimsDbContext db) : base(db) { }

        public async Task<IReadOnlyList<Course>> GetCoursesByFacultyAsync(int? facultyId) =>
            await Db.Courses.AsNoTracking().Where(c => facultyId == null || c.FacultyId == facultyId).OrderBy(c => c.Code).ToListAsync();

        public async Task<IReadOnlyList<ClassSession>> GetSessionsByFacultyAsync(int? facultyId) =>
            await Db.ClassSessions.AsNoTracking().Include(s => s.Course)
                .Where(s => facultyId == null || s.Course.FacultyId == facultyId)
                .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime).ToListAsync();

        public async Task<IReadOnlyList<ClassSession>> GetSessionsByStudentAsync(string studentId) =>
            await Db.ClassSessions.AsNoTracking().Include(s => s.Course)
                .Where(s => Db.Enrollments.Any(e => e.StudentId == studentId && e.CourseId == s.CourseId))
                .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime).ToListAsync();

        public async Task<IReadOnlyList<ClassSession>> GetSessionsByCourseAsync(string courseId) =>
            await Db.ClassSessions.AsNoTracking().Include(s => s.Course)
                .Where(s => s.CourseId == courseId)
                .OrderBy(s => s.DayOfWeek).ThenBy(s => s.StartTime).ToListAsync();

        public async Task<IReadOnlyList<ClassSession>> GetSessionsByDayAsync(DayOfWeek day) =>
            await Db.ClassSessions.AsNoTracking().Include(s => s.Course)
                .Where(s => s.DayOfWeek == day).ToListAsync();

        public Task<ClassSession?> GetSessionAsync(int id) =>
            Db.ClassSessions.AsNoTracking().Include(s => s.Course).FirstOrDefaultAsync(s => s.Id == id);

        public async Task AddAsync(ClassSession session)
        {
            session.Course = null!; // only the foreign key is written
            Db.ClassSessions.Add(session);
            await SaveAsync();
            Db.Entry(session).State = EntityState.Detached;
        }

        public async Task UpdateAsync(ClassSession session)
        {
            session.Course = null!;
            Db.ClassSessions.Update(session);
            await SaveAsync();
            Db.Entry(session).State = EntityState.Detached;
        }

        public async Task<bool> DeleteAsync(int id) =>
            await Db.ClassSessions.Where(s => s.Id == id).ExecuteDeleteAsync() > 0;
    }
}
