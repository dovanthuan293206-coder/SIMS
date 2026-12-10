using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SIMS.Common;
using SIMS.SimsDB;

namespace SIMS.Repositories
{
    public abstract class EfRepositoryBase
    {
        private const int UniqueConstraintViolation = 2627;
        private const int UniqueIndexViolation = 2601;

        protected readonly SimsDbContext Db;

        protected EfRepositoryBase(SimsDbContext db)
        {
            Db = db;
        }

        /// <summary>SaveChanges that turns a SQL "unique constraint" error into <see cref="DuplicateEntityException"/>.</summary>
        protected async Task<int> SaveAsync()
        {
            try
            {
                return await Db.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sql &&
                                               (sql.Number == UniqueConstraintViolation || sql.Number == UniqueIndexViolation))
            {
                Db.ChangeTracker.Clear();
                throw new DuplicateEntityException("A record with the same unique value already exists.");
            }
        }
    }
}
