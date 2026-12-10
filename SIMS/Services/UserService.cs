using SIMS.Interfaces;
using SIMS.SimsDB.Entities;

namespace SIMS.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _repo;
        private readonly IPasswordHasher _hasher;

        public UserService(IUserRepository repository, IPasswordHasher hasher)
        {
            _repo = repository;
            _hasher = hasher;
        }

        public async Task<User?> LoginUserAsync(string username, string password)
        {
            var user = await _repo.GetUserByUsername(username);
            if (user == null) return null;
            if (user.Status != 0) return null; // account locked

            // xu ly giai ma MK: so sanh hash PBKDF2, khong so sanh mat khau thuong
            return _hasher.Verify(password, user.Password) ? user : null;
        }
    }
}
