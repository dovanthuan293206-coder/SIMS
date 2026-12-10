using SIMS.Models;
using SIMS.Services;
using SIMS.Interfaces;
using SIMS.SimsDB.Entities;
using Xunit;

namespace SIMS.Tests
{
    public class AccountServiceTests
    {
        private sealed class FakeAccounts : IAccountRepository
        {
            public List<User> Items = new();
            public Task<List<User>> GetAllAsync() => Task.FromResult(Items.ToList());
            public Task<User?> FindAsync(int id) => Task.FromResult(Items.FirstOrDefault(u => u.Id == id));
            public Task AddAsync(User u) { u.Id = Items.Count + 1; Items.Add(u); return Task.CompletedTask; } // the database would assign the identity
            public Task UpdateAsync(User u) => Task.CompletedTask;
            public Task DeleteAsync(User u) { Items.Remove(u); return Task.CompletedTask; }
        }

        private readonly FakeAccounts _repo = new();
        // Faculty accounts never touch the student repository
        private AccountService Service() => new(_repo, null!, new Security.PasswordHasher());
        private static AccountFormViewModel Form(string name) =>
            new() { Username = name, Email = name + "@sims.vn", Password = "Secret@123", Role = "Faculty" };

        [Fact]
        public async Task Create_stores_a_hashed_password()
        {
            Assert.True((await Service().CreateAsync(Form("teacher"))).Succeeded);
            Assert.NotEqual("Secret@123", _repo.Items.Single().Password);
        }

        [Fact]
        public async Task Create_rejects_duplicate_username()
        {
            await Service().CreateAsync(Form("teacher"));
            var second = Form("TEACHER");
            second.Email = "other@sims.vn"; // only the username clashes, so only that rule can reject it
            var result = await Service().CreateAsync(second);
            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Field == "Username");
        }

        [Fact]
        public async Task Admin_cannot_delete_own_account()
        {
            _repo.Items.Add(new User { Id = 1 });
            Assert.False((await Service().DeleteAsync(1, currentUserId: 1)).Succeeded);
            Assert.Single(_repo.Items);
        }

        [Fact]
        public async Task Update_keeps_the_old_password_when_the_field_is_empty()
        {
            await Service().CreateAsync(Form("teacher"));
            var user = _repo.Items.Single(); user.Id = 5;
            var oldHash = user.Password;

            var edit = Form("teacher"); edit.Id = 5; edit.Password = "";
            Assert.True((await Service().UpdateAsync(edit, currentUserId: 1)).Succeeded);
            Assert.Equal(oldHash, _repo.Items.Single().Password);
        }

        [Fact]
        public async Task Admin_cannot_remove_the_own_admin_role()
        {
            _repo.Items.Add(new User { Id = 1, Username = "admin", Email = "a@sims.vn", Role = "Admin" });
            var edit = Form("admin"); edit.Id = 1; edit.Role = "Faculty";
            Assert.False((await Service().UpdateAsync(edit, currentUserId: 1)).Succeeded);
        }
    }
}
