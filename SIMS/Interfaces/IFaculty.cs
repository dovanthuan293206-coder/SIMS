using SIMS.Common;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Interfaces
{
    /// <summary>Admin use cases for faculty (lecturer) accounts. Only users whose role is Faculty are ever touched.</summary>
    public interface IFacultyService
    {
        Task<FacultyListViewModel> SearchAsync(string? keyword, string? status);
        Task<User?> FindAsync(int id);
        Task<Result> CreateAsync(FacultyFormViewModel form);
        Task<Result> UpdateAsync(FacultyFormViewModel form, int currentUserId);
        Task<Result> SetLockedAsync(int id, bool locked, int currentUserId);
        Task<Result> DeleteAsync(int id, int currentUserId);
    }
}
