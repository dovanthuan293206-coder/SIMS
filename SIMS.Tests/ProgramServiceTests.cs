using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Services;
using Xunit;

namespace SIMS.Tests
{
    public class ProgramServiceTests
    {
        private sealed class FakePrograms : IProgramRepository
        {
            // the four built-in majors are always present, so the static program list used by the other tests is not disturbed
            public readonly List<ProgramUsage> Rows = new()
            {
                new("Computing", 5, 2), new("Business", 0, 0), new("Graphic Design", 0, 0), new("Hospitality Management", 0, 0)
            };
            public Task<List<ProgramUsage>> GetUsageAsync() => Task.FromResult(Rows.ToList());
            public Task AddAsync(string name) { Rows.Add(new ProgramUsage(name, 0, 0)); return Task.CompletedTask; }
            public Task<bool> DeleteAsync(string name) => Task.FromResult(Rows.RemoveAll(p => p.Name == name) > 0);
        }

        private readonly FakePrograms _repo = new();
        private ProgramService Service() => new(_repo);

        [Fact]
        public async Task Add_valid_program_stores_it_and_makes_it_available_to_the_forms()
        {
            var result = await Service().AddAsync("  Robotics   Engineering ");

            Assert.True(result.Succeeded);
            Assert.Contains(_repo.Rows, p => p.Name == "Robotics Engineering");
            Assert.True(AcademicPrograms.IsValid("Robotics Engineering"));
        }

        [Fact]
        public async Task Add_rejects_a_duplicate_ignoring_case()
        {
            var result = await Service().AddAsync("computing");

            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Field == "Name");
            Assert.Equal(4, _repo.Rows.Count);
        }

        [Fact]
        public async Task Add_rejects_an_empty_name()
        {
            Assert.False((await Service().AddAsync("   ")).Succeeded);
            Assert.False((await Service().AddAsync(null)).Succeeded);
        }

        [Fact]
        public async Task Add_rejects_unsafe_characters()
        {
            Assert.False((await Service().AddAsync("<script>")).Succeeded);
            Assert.Equal(4, _repo.Rows.Count);
        }

        [Fact]
        public async Task Delete_is_blocked_when_students_or_courses_use_the_program()
        {
            var result = await Service().DeleteAsync("Computing");

            Assert.False(result.Succeeded);
            Assert.Equal(4, _repo.Rows.Count);
        }

        [Fact]
        public async Task Delete_removes_an_unused_program()
        {
            _repo.Rows.Add(new ProgramUsage("Marine Biology", 0, 0));

            Assert.True((await Service().DeleteAsync("Marine Biology")).Succeeded);
            Assert.DoesNotContain(_repo.Rows, p => p.Name == "Marine Biology");
        }

        [Fact]
        public async Task The_last_program_cannot_be_deleted()
        {
            _repo.Rows.Clear();
            _repo.Rows.Add(new ProgramUsage("Business", 0, 0));

            Assert.False((await Service().DeleteAsync("Business")).Succeeded);
            Assert.Single(_repo.Rows);
        }
    }
}
