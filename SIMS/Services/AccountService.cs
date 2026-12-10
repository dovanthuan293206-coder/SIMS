using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    /// <summary>Admin manages login accounts.</summary>
    public class AccountService : IAccountService
    {
        private const int MinPasswordLength = 8;
        private readonly IAccountRepository _accounts;
        private readonly IStudentRepository _students;
        private readonly IPasswordHasher _hasher;

        public AccountService(IAccountRepository accounts, IStudentRepository students, IPasswordHasher hasher)
        {
            _accounts = accounts;
            _students = students;
            _hasher = hasher;
        }

        public Task<List<User>> GetAllAsync() => _accounts.GetAllAsync();
        public Task<User?> FindAsync(int id) => _accounts.FindAsync(id);

        public async Task<Result> CreateAsync(AccountFormViewModel form)
        {
            if (string.IsNullOrWhiteSpace(form.Password))
                return Result.Fail("Password", "Password is required.");

            var user = new User { CreatedAt = DateTime.Now };
            var check = await ApplyAsync(user, form);
            return check.Succeeded ? await SaveAsync(() => _accounts.AddAsync(user)) : check;
        }

        public async Task<Result> UpdateAsync(AccountFormViewModel form, int currentUserId)
        {
            var user = await _accounts.FindAsync(form.Id);
            if (user is null) return Result.Fail("Account not found.");
            if (user.Id == currentUserId && (form.Locked || form.Role != RoleNames.Admin))
                return Result.Fail("You cannot lock your own account or remove your own Admin role.");

            var check = await ApplyAsync(user, form);
            return check.Succeeded ? await SaveAsync(() => _accounts.UpdateAsync(user)) : check;
        }

        public async Task<Result> DeleteAsync(int id, int currentUserId)
        {
            if (id == currentUserId) return Result.Fail("You cannot delete your own account.");
            var user = await _accounts.FindAsync(id);
            if (user is null) return Result.Fail("Account not found.");
            await _accounts.DeleteAsync(user);
            return Result.Ok();
        }

        private async Task<Result> ApplyAsync(User user, AccountFormViewModel form)
        {
            var username = form.Username.Trim();
            var email = form.Email.Trim().ToLowerInvariant();
            var password = form.Password?.Trim(); // login trims the password too
            var studentId = form.Role == RoleNames.Student ? form.StudentId?.Trim() : null;

            if (form.Role is not (RoleNames.Admin or RoleNames.Faculty or RoleNames.Student))
                return Result.Fail("Role", "Invalid role.");
            if (!string.IsNullOrEmpty(password) && password.Length < MinPasswordLength)
                return Result.Fail("Password", $"Password needs at least {MinPasswordLength} characters.");
            if (form.Role == RoleNames.Student &&
                (string.IsNullOrEmpty(studentId) || await _students.GetByIdAsync(studentId) is null))
                return Result.Fail("StudentId", "Enter an existing student ID (e.g. SV00001).");

            var others = (await _accounts.GetAllAsync()).Where(u => u.Id != user.Id).ToList();
            if (others.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                return Result.Fail("Username", "Username is already taken.");
            if (others.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                return Result.Fail("Email", "E-mail is already used.");
            if (studentId != null && others.Any(u => string.Equals(u.StudentId, studentId, StringComparison.OrdinalIgnoreCase)))
                return Result.Fail("StudentId", "This student already has an account.");

            user.Username = username;
            user.Email = email;
            user.Role = form.Role;
            user.StudentId = studentId;
            user.Phone = form.Phone?.Trim();
            user.Address = form.Address?.Trim();
            user.Status = (byte)(form.Locked ? 1 : 0);
            user.UpdatedAt = DateTime.Now;
            if (!string.IsNullOrEmpty(password)) user.Password = _hasher.Hash(password);
            return Result.Ok();
        }

        private static async Task<Result> SaveAsync(Func<Task> save)
        {
            try { await save(); return Result.Ok(); }
            catch (DuplicateEntityException ex) { return Result.Fail(ex.Message); }
        }
    }
}
