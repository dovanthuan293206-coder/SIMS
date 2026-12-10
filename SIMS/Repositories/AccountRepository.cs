using Microsoft.EntityFrameworkCore;
using SIMS.Interfaces;
using SIMS.SimsDB;
using SIMS.SimsDB.Entities;

namespace SIMS.Repositories
{
    public class AccountRepository : EfRepositoryBase, IAccountRepository
    {
        public AccountRepository(SimsDbContext db) : base(db) { }

        public Task<List<User>> GetAllAsync() => Db.Users.AsNoTracking().OrderBy(u => u.Username).ToListAsync();
        public Task<User?> FindAsync(int id) => Db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        public Task AddAsync(User user) { Db.Users.Add(user); return SaveAsync(); }
        public Task UpdateAsync(User user) { Db.Users.Update(user); return SaveAsync(); }
        public Task DeleteAsync(User user) { Db.Users.Remove(user); return SaveAsync(); }
    }
}
