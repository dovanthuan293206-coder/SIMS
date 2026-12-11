using Microsoft.EntityFrameworkCore;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class ProgramRepository : EfRepositoryBase, IProgramRepository
    {
        public ProgramRepository(SimsDbContext db) : base(db) { }

        public async Task<List<ProgramUsage>> GetUsageAsync()
        {
            var names = await Db.Programs.AsNoTracking().Select(p => p.Name).ToListAsync();
            var students = await Db.Students.AsNoTracking().GroupBy(s => s.Program)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Name, x => x.Count, StringComparer.OrdinalIgnoreCase);
            var courses = await Db.Courses.AsNoTracking().GroupBy(c => c.Program)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Name, x => x.Count, StringComparer.OrdinalIgnoreCase);

            return names.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .Select(n => new ProgramUsage(n, students.GetValueOrDefault(n), courses.GetValueOrDefault(n)))
                .ToList();
        }

        public Task AddAsync(string name)
        {
            Db.Programs.Add(new AcademicProgram { Name = name, CreatedAt = DateTime.Now });
            return SaveAsync();
        }

        public async Task<bool> DeleteAsync(string name) =>
            await Db.Programs.Where(p => p.Name == name).ExecuteDeleteAsync() > 0;
    }
}
