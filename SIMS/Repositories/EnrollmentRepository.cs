using Microsoft.EntityFrameworkCore;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class EnrollmentRepository : EfRepositoryBase, IEnrollmentRepository
    {
        public EnrollmentRepository(SimsDbContext db) : base(db) { }

        public Task<bool> ExistsAsync(string studentId, string courseId) =>
            Db.Enrollments.AsNoTracking().AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId);

        public Task<int> CountByCourseAsync(string courseId) =>
            Db.Enrollments.CountAsync(e => e.CourseId == courseId);

        public Task<int> CountAllAsync() => Db.Enrollments.CountAsync();

        public async Task<IReadOnlyDictionary<string, int>> CountsPerCourseAsync() =>
            await Db.Enrollments.AsNoTracking()
                .GroupBy(e => e.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CourseId, x => x.Count);

        public async Task<IReadOnlyList<Enrollment>> GetByCourseAsync(string courseId) =>
            await Db.Enrollments.AsNoTracking()
                .Include(e => e.Student)
                .Where(e => e.CourseId == courseId)
                .OrderBy(e => e.StudentId)
                .ToListAsync();

        public async Task<IReadOnlyList<Enrollment>> GetByStudentAsync(string studentId) =>
            await Db.Enrollments.AsNoTracking()
                .Include(e => e.Course)
                .Where(e => e.StudentId == studentId)
                .OrderBy(e => e.CourseId)
                .ToListAsync();

        public async Task<Enrollment> AddAsync(Enrollment enrollment)
        {
            Db.Enrollments.Add(enrollment);
            await SaveAsync();
            Db.Entry(enrollment).State = EntityState.Detached;
            return enrollment;
        }

        public async Task<bool> RemoveAsync(string studentId, string courseId) =>
            await Db.Enrollments.Where(e => e.StudentId == studentId && e.CourseId == courseId).ExecuteDeleteAsync() > 0;
    }
}
