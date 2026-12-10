using Microsoft.EntityFrameworkCore;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class CourseRepository : EfRepositoryBase, ICourseRepository
    {
        public CourseRepository(SimsDbContext db) : base(db) { }

        public async Task<IReadOnlyList<Course>> GetAllAsync(string? program = null)
        {
            var query = Db.Courses.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(program))
            {
                query = query.Where(c => c.Program == program);
            }

            return await query.OrderBy(c => c.Code).ToListAsync();
        }

        public Task<Course?> GetByIdAsync(string courseId) =>
            Db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.CourseId == courseId);

        public Task<Course?> GetByCodeAsync(string code) =>
            Db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Code == code);

        public async Task<Course> AddAsync(Course course)
        {
            Db.Courses.Add(course);
            await SaveAsync();
            return course;
        }

        public async Task<bool> UpdateAsync(Course course)
        {
            if (!await Db.Courses.AnyAsync(c => c.CourseId == course.CourseId))
            {
                return false;
            }

            Db.Courses.Update(course);
            await SaveAsync();
            Db.Entry(course).State = EntityState.Detached;
            return true;
        }

        public async Task<bool> DeleteAsync(string courseId) =>
            await Db.Courses.Where(c => c.CourseId == courseId).ExecuteDeleteAsync() > 0;

        public async Task<string> GenerateNextIdAsync()
        {
            var last = await Db.Courses.AsNoTracking()
                .OrderByDescending(c => c.CourseId)
                .Select(c => c.CourseId)
                .Take(1)
                .ToListAsync();
            return IdGenerator.NextAfter("C", 3, last);
        }
    }
}
