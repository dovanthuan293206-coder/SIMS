using SIMS.Common;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Interfaces
{
    public interface IAccountRepository
    {
        Task<List<User>> GetAllAsync();
        Task<User?> FindAsync(int id);
        Task AddAsync(User user);
        Task UpdateAsync(User user);
        Task DeleteAsync(User user);
    }

    public interface IAccountService
    {
        Task<List<User>> GetAllAsync();
        Task<User?> FindAsync(int id);
        Task<Result> CreateAsync(AccountFormViewModel form);
        Task<Result> UpdateAsync(AccountFormViewModel form, int currentUserId);
        Task<Result> DeleteAsync(int id, int currentUserId);
    }
}
