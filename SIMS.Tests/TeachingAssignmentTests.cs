using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.Services;
using SIMS.SimsDB.Entities;
using Xunit;

namespace SIMS.Tests
{
    public class TeachingAssignmentTests
    {
        private sealed class FakeFaculty : IFacultyService
        {
            public readonly List<User> Items = new()
            {
                new User { Id = 2, Username = "lecturer-a", Email = "a@sims.vn", Role = "Faculty" },
                new User { Id = 3, Username = "lecturer-b", Email = "b@sims.vn", Role = "Faculty" }
            };
            public Task<FacultyListViewModel> SearchAsync(string? k, string? s) => Task.FromResult(new FacultyListViewModel { Items = Items });
            public Task<User?> FindAsync(int id) => Task.FromResult(Items.FirstOrDefault(u => u.Id == id));
            public Task<Result> CreateAsync(FacultyFormViewModel f) => Task.FromResult(Result.Ok());
            public Task<Result> UpdateAsync(FacultyFormViewModel f, int u) => Task.FromResult(Result.Ok());
            public Task<Result> SetLockedAsync(int id, bool l, int u) => Task.FromResult(Result.Ok());
            public Task<Result> DeleteAsync(int id, int u) => Task.FromResult(Result.Ok());
        }

        private readonly TeachingFakes _f = new();   // C1 -> user 2, C2 -> user 3
        private TeachingAssignmentService Service() => new(_f.CoursesRepo, new FakeFaculty());

        [Fact]
        public async Task Ticked_courses_move_to_the_lecturer_and_unticked_ones_are_released()
        {
            // lecturer 2 currently teaches C1; ticking only C2 moves C2 to 2 and releases C1
            Assert.True((await Service().AssignCoursesAsync(2, new[] { "C2" })).Succeeded);
            Assert.Null(_f.Courses.Single(c => c.CourseId == "C1").FacultyId);
            Assert.Equal(2, _f.Courses.Single(c => c.CourseId == "C2").FacultyId);
        }

        [Fact]
        public async Task Courses_of_other_lecturers_that_are_not_ticked_stay_untouched()
        {
            Assert.True((await Service().AssignCoursesAsync(2, new[] { "C1" })).Succeeded);
            Assert.Equal(3, _f.Courses.Single(c => c.CourseId == "C2").FacultyId);
        }

        [Fact]
        public async Task Unknown_course_or_lecturer_is_rejected()
        {
            Assert.False((await Service().AssignCoursesAsync(2, new[] { "C404" })).Succeeded);
            Assert.False((await Service().AssignCoursesAsync(99, new[] { "C1" })).Succeeded);
            Assert.Equal(2, _f.Courses.Single(c => c.CourseId == "C1").FacultyId);
        }

        [Fact]
        public async Task SetLecturer_assigns_and_clears()
        {
            Assert.True((await Service().SetLecturerAsync("C1", 3)).Succeeded);
            Assert.Equal(3, _f.Courses.Single(c => c.CourseId == "C1").FacultyId);
            Assert.True((await Service().SetLecturerAsync("C1", null)).Succeeded);
            Assert.Null(_f.Courses.Single(c => c.CourseId == "C1").FacultyId);
            Assert.False((await Service().SetLecturerAsync("C1", 99)).Succeeded);
        }

        [Fact]
        public async Task Assign_page_shows_which_course_belongs_to_whom()
        {
            var model = (await Service().GetForFacultyAsync(2))!;
            Assert.True(model.Courses.Single(c => c.Course.CourseId == "C1").Mine);
            Assert.Equal("lecturer-b", model.Courses.Single(c => c.Course.CourseId == "C2").OtherLecturer);
        }
    }
}
