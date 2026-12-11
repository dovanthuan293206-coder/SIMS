using System.Text.RegularExpressions;
using SIMS.Common;
using SIMS.Interfaces;

namespace SIMS.Services
{
    /// <summary>Admin manages the majors (academic programs) that students and courses use.</summary>
    public class ProgramService : IProgramService
    {
        private static readonly Regex NamePattern = new(@"^[\p{L}0-9][\p{L}0-9 &\-]{1,49}$", RegexOptions.Compiled);
        private readonly IProgramRepository _programs;

        public ProgramService(IProgramRepository programs) => _programs = programs;

        public Task<List<ProgramUsage>> GetAllAsync() => _programs.GetUsageAsync();

        public async Task RefreshAsync() =>
            AcademicPrograms.Load((await _programs.GetUsageAsync()).Select(p => p.Name));

        public async Task<Result> AddAsync(string? name)
        {
            var clean = Regex.Replace(name ?? "", @"\s+", " ").Trim();
            if (clean.Length == 0) return Result.Fail("Name", "Program name is required.");
            if (!NamePattern.IsMatch(clean))
                return Result.Fail("Name", "Use 2 to 50 letters, digits, spaces, & or -.");

            var all = await _programs.GetUsageAsync();
            if (all.Any(p => p.Name.Equals(clean, StringComparison.OrdinalIgnoreCase)))
                return Result.Fail("Name", "This program already exists.");

            try { await _programs.AddAsync(clean); }
            catch (DuplicateEntityException ex) { return Result.Fail("Name", ex.Message); }

            await RefreshAsync();
            return Result.Ok();
        }

        public async Task<Result> DeleteAsync(string name)
        {
            var all = await _programs.GetUsageAsync();
            var program = all.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (program is null) return Result.Fail("Program not found.");
            if (all.Count == 1) return Result.Fail("The last program cannot be deleted.");
            if (program.Students + program.Courses > 0)
                return Result.Fail($"{program.Name} is used by {program.Students} student(s) and {program.Courses} course(s). Move or delete them first.");

            await _programs.DeleteAsync(program.Name);
            await RefreshAsync();
            return Result.Ok();
        }
    }
}
