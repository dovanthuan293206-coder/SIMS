using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>
    /// Faculty management = account management restricted to the Faculty role.
    /// It reuses <see cref="IAccountService"/> so username/e-mail uniqueness and password hashing stay in one place (DRY).
    /// </summary>
    public class FacultyService : IFacultyService
    {
        private readonly IAccountService _accounts;

        public FacultyService(IAccountService accounts) => _accounts = accounts;

        public async Task<FacultyListViewModel> SearchAsync(string? keyword, string? status)
        {
            var all = (await _accounts.GetAllAsync()).Where(IsFaculty).ToList();
            IEnumerable<User> query = all;

            var k = keyword?.Trim();
            if (!string.IsNullOrEmpty(k))
            {
                query = query.Where(u =>
                    u.Username.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                    (u.Phone?.Contains(k, StringComparison.OrdinalIgnoreCase) ?? false));
            }
            if (status == "active") query = query.Where(u => u.Status == 0);
            else if (status == "locked") query = query.Where(u => u.Status != 0);

            return new FacultyListViewModel
            {
                Items = query.ToList(),
                Keyword = keyword,
                Status = status,
                Total = all.Count,
                ActiveCount = all.Count(u => u.Status == 0),
                LockedCount = all.Count(u => u.Status != 0)
            };
        }

        public async Task<User?> FindAsync(int id)
        {
            var user = await _accounts.FindAsync(id);
            return user is not null && IsFaculty(user) ? user : null;
        }

        public Task<Result> CreateAsync(FacultyFormViewModel form)
        {
            form.Id = 0;
            return _accounts.CreateAsync(ToAccountForm(form));
        }

        public async Task<Result> UpdateAsync(FacultyFormViewModel form, int currentUserId)
        {
            if (await FindAsync(form.Id) is null) return Result.Fail("Faculty member not found.");
            return await _accounts.UpdateAsync(ToAccountForm(form), currentUserId);
        }

        public async Task<Result> SetLockedAsync(int id, bool locked, int currentUserId)
        {
            var user = await FindAsync(id);
            if (user is null) return Result.Fail("Faculty member not found.");
            var form = new FacultyFormViewModel
            {
                Id = user.Id, Username = user.Username, Email = user.Email,
                Phone = user.Phone, Address = user.Address, Locked = locked
            };
            return await _accounts.UpdateAsync(ToAccountForm(form), currentUserId);
        }

        public async Task<Result> DeleteAsync(int id, int currentUserId)
        {
            if (await FindAsync(id) is null) return Result.Fail("Faculty member not found.");
            return await _accounts.DeleteAsync(id, currentUserId);
        }

        private static bool IsFaculty(User u) => u.Role == RoleNames.Faculty;

        private static AccountFormViewModel ToAccountForm(FacultyFormViewModel f) => new()
        {
            Id = f.Id,
            Username = f.Username,
            Email = f.Email,
            Password = f.Password,
            Role = RoleNames.Faculty,   // always Faculty: this screen can never create or change an Admin
            StudentId = null,
            Phone = f.Phone,
            Address = f.Address,
            Locked = f.Locked
        };
    }
}
