using Microsoft.EntityFrameworkCore;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class StudentRepository : EfRepositoryBase, IStudentRepository
    {
        public StudentRepository(SimsDbContext db) : base(db) { }

        public Task<Student?> GetByIdAsync(string studentId) =>
            Db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.StudentId == studentId);

        public async Task<Student> AddAsync(Student student)
        {
            Db.Students.Add(student);
            await SaveAsync();
            return student;
        }

        public async Task<bool> UpdateAsync(Student student)
        {
            if (!await Db.Students.AnyAsync(s => s.StudentId == student.StudentId))
            {
                return false;
            }

            Db.Students.Update(student);
            await SaveAsync();
            Db.Entry(student).State = EntityState.Detached;
            return true;
        }

        public async Task<bool> DeleteAsync(string studentId)
        {
            var rows = await Db.Students.Where(s => s.StudentId == studentId).ExecuteDeleteAsync();
            return rows > 0;
        }

        public Task<bool> ExistsByEmailOrIdNumberAsync(string email, string idNumber, string? excludeStudentId = null) =>
            Db.Students.AsNoTracking().AnyAsync(s =>
                (excludeStudentId == null || s.StudentId != excludeStudentId) &&
                (s.Email == email || s.IdNumber == idNumber));

        public async Task<string> GenerateNextIdAsync()
        {
            var last = await Db.Students.AsNoTracking()
                .OrderByDescending(s => s.StudentId)
                .Select(s => s.StudentId)
                .Take(1)
                .ToListAsync();
            return IdGenerator.NextAfter("SV", 5, last);
        }

        public async Task<PagedResult<Student>> SearchAsync(string? keyword, string? program, int page, int pageSize)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);
            var query = Db.Students.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(program))
            {
                query = query.Where(s => s.Program == program);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var k = keyword.Trim();
                query = query.Where(s => s.StudentId.Contains(k) || s.FullName.Contains(k) || s.Email.Contains(k) || s.IdNumber.Contains(k));
            }

            var total = await query.CountAsync();
            var items = await query.OrderBy(s => s.StudentId).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            return new PagedResult<Student>(items, page, pageSize, total);
        }

        public async Task<IReadOnlyList<Student>> GetCandidatesAsync(string courseId, string? keyword, string? program, int max)
        {
            var query = Db.Students.AsNoTracking()
                .Where(s => s.Status == StudentStatus.Active &&
                            !Db.Enrollments.Any(e => e.CourseId == courseId && e.StudentId == s.StudentId));

            if (!string.IsNullOrWhiteSpace(program))
            {
                query = query.Where(s => s.Program == program);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var k = keyword.Trim();
                query = query.Where(s => s.StudentId.Contains(k) || s.FullName.Contains(k) || s.Email.Contains(k));
            }

            return await query.OrderBy(s => s.StudentId).Take(max).ToListAsync();
        }

        public Task<int> CountAsync() => Db.Students.CountAsync();

        public async Task<IReadOnlyDictionary<string, int>> CountByProgramAsync() =>
            await Db.Students.AsNoTracking()
                .GroupBy(s => s.Program)
                .Select(g => new { Program = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Program, x => x.Count);
    }
}
