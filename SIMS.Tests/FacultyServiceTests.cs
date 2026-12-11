using SIMS.Models;
using SIMS.Services;
using SIMS.Interfaces;
using SIMS.SimsDB.Entities;
using Xunit;

namespace SIMS.Tests
{
    public class FacultyServiceTests
    {
        private sealed class FakeAccounts : IAccountRepository
        {
            public List<User> Items = new();
            public Task<List<User>> GetAllAsync() => Task.FromResult(Items.ToList());
            public Task<User?> FindAsync(int id) => Task.FromResult(Items.FirstOrDefault(u => u.Id == id));
            public Task AddAsync(User u) { u.Id = Items.Count + 1; Items.Add(u); return Task.CompletedTask; }
            public Task UpdateAsync(User u) => Task.CompletedTask;
            public Task DeleteAsync(User u) { Items.Remove(u); return Task.CompletedTask; }
        }

        private readonly FakeAccounts _repo = new();
        private FacultyService Service() => new(new AccountService(_repo, null!, new Security.PasswordHasher()));
        private static FacultyFormViewModel Form(string name) =>
            new() { Username = name, Email = name + "@sims.vn", Password = "Secret@123" };

        [Fact]
        public async Task Create_always_makes_a_faculty_account()
        {
            Assert.True((await Service().CreateAsync(Form("teacher"))).Succeeded);
            Assert.Equal("Faculty", _repo.Items.Single().Role);
        }

        [Fact]
        public async Task Search_returns_only_faculty_and_filters_by_keyword()
        {
            _repo.Items.Add(new User { Id = 1, Username = "boss", Email = "boss@sims.vn", Role = "Admin" });
            await Service().CreateAsync(Form("anna"));
            await Service().CreateAsync(Form("bob"));

            Assert.Equal(2, (await Service().SearchAsync(null, null)).Items.Count);
            var found = await Service().SearchAsync("ann", null);
            Assert.Equal("anna", found.Items.Single().Username);
            Assert.Equal(2, found.Total);
        }

        [Fact]
        public async Task Cannot_edit_or_delete_a_non_faculty_account()
        {
            _repo.Items.Add(new User { Id = 7, Username = "boss", Email = "boss@sims.vn", Role = "Admin" });
            var edit = Form("boss"); edit.Id = 7;
            Assert.False((await Service().UpdateAsync(edit, currentUserId: 1)).Succeeded);
            Assert.False((await Service().DeleteAsync(7, currentUserId: 1)).Succeeded);
            Assert.Single(_repo.Items);
        }

        [Fact]
        public async Task SetLocked_locks_the_account_and_keeps_the_password()
        {
            await Service().CreateAsync(Form("teacher"));
            var user = _repo.Items.Single();
            var hash = user.Password;

            Assert.True((await Service().SetLockedAsync(user.Id, true, currentUserId: 99)).Succeeded);
            Assert.Equal(1, _repo.Items.Single().Status);
            Assert.Equal(hash, _repo.Items.Single().Password);
        }
    }
}
