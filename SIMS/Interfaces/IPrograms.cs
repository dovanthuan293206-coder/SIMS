using SIMS.Common;

namespace SIMS.Interfaces
{
    public record ProgramUsage(string Name, int Students, int Courses);

    public interface IProgramRepository
    {
        Task<List<ProgramUsage>> GetUsageAsync();
        Task AddAsync(string name);
        Task<bool> DeleteAsync(string name);
    }

    public interface IProgramService
    {
        Task<List<ProgramUsage>> GetAllAsync();
        Task<Result> AddAsync(string? name);
        Task<Result> DeleteAsync(string name);
        /// <summary>Reloads the list of programs used by forms and validators.</summary>
        Task RefreshAsync();
    }
}
