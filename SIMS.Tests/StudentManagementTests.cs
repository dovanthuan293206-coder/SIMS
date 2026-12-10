using SIMS.Common;
using SIMS.Factories;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.Services;
using SIMS.SimsDB.Entities;
using SIMS.Validators;
using Xunit;

namespace SIMS.Tests
{
    internal sealed class StubStudents : IStudentRepository
    {
        public readonly List<Student> Items = new();
        public bool EmailOrIdTaken;
        public int Added, Updated;
        public Task<Student?> GetByIdAsync(string id) => Task.FromResult(Items.FirstOrDefault(s => s.StudentId == id));
        public Task<Student> AddAsync(Student s) { Added++; Items.Add(s); return Task.FromResult(s); }
        public Task<bool> UpdateAsync(Student s) { Updated++; return Task.FromResult(true); }
        public Task<bool> DeleteAsync(string id) => Task.FromResult(Items.RemoveAll(s => s.StudentId == id) > 0);
        public Task<bool> ExistsByEmailOrIdNumberAsync(string e, string n, string? ex = null) => Task.FromResult(EmailOrIdTaken);
        public Task<string> GenerateNextIdAsync() => Task.FromResult("SV00007");
        public Task<PagedResult<Student>> SearchAsync(string? k, string? p, int page, int size) => Task.FromResult(new PagedResult<Student>(Items, page, size, Items.Count));
        public Task<IReadOnlyList<Student>> GetCandidatesAsync(string c, string? k, string? p, int max) => Task.FromResult<IReadOnlyList<Student>>(Items);
        public Task<int> CountAsync() => Task.FromResult(Items.Count);
        public Task<IReadOnlyDictionary<string, int>> CountByProgramAsync() =>
            Task.FromResult<IReadOnlyDictionary<string, int>>(Items.GroupBy(s => s.Program).ToDictionary(g => g.Key, g => g.Count()));
    }

    internal sealed class StubEnrollments : IEnrollmentRepository
    {
        public readonly List<Enrollment> Items = new();
        public Task<bool> ExistsAsync(string s, string c) => Task.FromResult(Items.Any(e => e.StudentId == s && e.CourseId == c));
        public Task<int> CountByCourseAsync(string c) => Task.FromResult(Items.Count(e => e.CourseId == c));
        public Task<IReadOnlyDictionary<string, int>> CountsPerCourseAsync() => Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int>());
        public Task<int> CountAllAsync() => Task.FromResult(Items.Count);
        public Task<IReadOnlyList<Enrollment>> GetByCourseAsync(string c) => Task.FromResult<IReadOnlyList<Enrollment>>(Items.Where(e => e.CourseId == c).ToList());
        public Task<IReadOnlyList<Enrollment>> GetByStudentAsync(string s) => Task.FromResult<IReadOnlyList<Enrollment>>(Items.Where(e => e.StudentId == s).ToList());
        public Task<Enrollment> AddAsync(Enrollment e) { Items.Add(e); return Task.FromResult(e); }
        public Task<bool> RemoveAsync(string s, string c) => Task.FromResult(Items.RemoveAll(e => e.StudentId == s && e.CourseId == c) > 0);
    }

    internal static class StudentData
    {
        public static StudentFormViewModel Form() => new()
        {
            FullName = "  Nguyen Van A ", IdNumber = "012345678901", DateOfBirth = new DateTime(2004, 5, 1),
            Email = " A@B.COM ", Phone = "  ", Program = "Computing", EntryYear = 2024, Gpa = 3.456m
        };

        public static Student Existing(string program = "Computing") => new()
        {
            StudentId = "SV00001", IdNumber = "000000001", FullName = "Old Name", Email = "old@sims.vn",
            Program = program, EntryYear = 2023, DateOfBirth = new DateTime(2003, 1, 1)
        };
    }

    public class StudentFactoryTests
    {
        [Fact]
        public async Task Create_generates_id_and_normalises_the_input()
        {
            var student = await new StudentFactory(new StubStudents()).CreateAsync(StudentData.Form());

            Assert.Equal("SV00007", student.StudentId);
            Assert.Equal("Nguyen Van A", student.FullName);
            Assert.Equal("a@b.com", student.Email);
            Assert.Null(student.Phone);
            Assert.Equal(3.46m, student.Gpa);
            Assert.Equal(StudentStatus.Active, student.Status);
        }

        [Fact]
        public void Apply_overwrites_the_fields_but_keeps_the_student_id()
        {
            var form = StudentData.Form();
            form.Status = StudentStatus.Graduated;

            var result = new StudentFactory(new StubStudents()).Apply(StudentData.Existing(), form);

            Assert.Equal("SV00001", result.StudentId);
            Assert.Equal("Nguyen Van A", result.FullName);
            Assert.Equal(StudentStatus.Graduated, result.Status);
        }
    }

    public class StudentServiceTests
    {
        private readonly StubStudents _students = new();
        private readonly StubEnrollments _enrollments = new();

        private StudentService Service() => new(_students, _enrollments,
            new StudentValidator(() => new DateTime(2026, 6, 1)), new StudentFactory(_students));

        [Fact]
        public async Task Register_valid_student_saves_it_and_returns_the_new_id()
        {
            var result = await Service().RegisterStudentAsync(StudentData.Form());

            Assert.True(result.Succeeded);
            Assert.Equal("SV00007", result.Value);
            Assert.Equal(1, _students.Added);
        }

        [Fact]
        public async Task Register_invalid_form_returns_errors_and_saves_nothing()
        {
            var form = StudentData.Form();
            form.Email = "bad";
            form.Gpa = 9;

            var result = await Service().RegisterStudentAsync(form);

            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Field == "Email");
            Assert.Contains(result.Errors, e => e.Field == "Gpa");
            Assert.Equal(0, _students.Added);
        }

        [Fact]
        public async Task Register_rejects_a_duplicate_email_or_id_number()
        {
            _students.EmailOrIdTaken = true;

            var result = await Service().RegisterStudentAsync(StudentData.Form());

            Assert.False(result.Succeeded);
            Assert.Equal(0, _students.Added);
        }

        [Fact]
        public async Task Update_blocks_a_program_change_while_the_student_is_enrolled()
        {
            _students.Items.Add(StudentData.Existing("Computing"));
            _enrollments.Items.Add(new Enrollment { StudentId = "SV00001", CourseId = "C1" });
            var form = StudentData.Form();
            form.StudentId = "SV00001";
            form.Program = "Business";

            var result = await Service().UpdateStudentAsync(form);

            Assert.False(result.Succeeded);
            Assert.Contains(result.Errors, e => e.Field == "Program");
            Assert.Equal(0, _students.Updated);
        }

        [Fact]
        public async Task Update_of_an_unknown_student_fails()
        {
            var form = StudentData.Form();
            form.StudentId = "SV99999";
            Assert.False((await Service().UpdateStudentAsync(form)).Succeeded);
        }

        [Fact]
        public async Task Delete_is_blocked_when_the_student_has_enrollments()
        {
            _students.Items.Add(StudentData.Existing());
            _enrollments.Items.Add(new Enrollment { StudentId = "SV00001", CourseId = "C1" });

            Assert.False((await Service().DeleteStudentAsync("SV00001")).Succeeded);
            Assert.Single(_students.Items);
        }

        [Fact]
        public async Task Delete_removes_a_student_without_enrollments()
        {
            _students.Items.Add(StudentData.Existing());

            Assert.True((await Service().DeleteStudentAsync("SV00001")).Succeeded);
            Assert.Empty(_students.Items);
        }
    }

    public class DashboardServiceTests
    {
        private sealed class StubCourses : ICourseService
        {
            public Task<IReadOnlyList<CourseSummary>> GetAllAsync(string? program = null) =>
                Task.FromResult<IReadOnlyList<CourseSummary>>(new[]
                {
                    new CourseSummary(new Course { CourseId = "C1", Capacity = 30 }, 2),
                    new CourseSummary(new Course { CourseId = "C2", Capacity = 30 }, 1)
                });
            public Task<Course?> GetByIdAsync(string id) => Task.FromResult<Course?>(null);
            public Task<Result<string>> CreateAsync(CourseFormViewModel f) => Task.FromResult(Result<string>.Ok("C3"));
            public Task<Result> UpdateAsync(CourseFormViewModel f) => Task.FromResult(Result.Ok());
            public Task<Result> DeleteAsync(string id) => Task.FromResult(Result.Ok());
        }

        private readonly StubStudents _students = new();
        private readonly StubEnrollments _enrollments = new();
        private DashboardService Service() => new(_students, _enrollments, new StubCourses());

        [Fact]
        public async Task Admin_dashboard_shows_the_totals_and_students_per_program()
        {
            _students.Items.AddRange(new[] { StudentData.Existing("Computing"), StudentData.Existing("Computing"), StudentData.Existing("Business") });
            _enrollments.Items.AddRange(new[]
            {
                new Enrollment { StudentId = "A", CourseId = "C1" },
                new Enrollment { StudentId = "B", CourseId = "C1" },
                new Enrollment { StudentId = "A", CourseId = "C2" }
            });

            var model = await Service().BuildAsync(RoleNames.Admin, null);

            Assert.Equal(3, model.TotalStudents);
            Assert.Equal(2, model.TotalCourses);
            Assert.Equal(3, model.TotalEnrollments);
            Assert.Equal(2, model.StudentsByProgram["Computing"]);
        }

        [Fact]
        public async Task Student_dashboard_shows_only_the_own_profile_and_courses()
        {
            _students.Items.Add(StudentData.Existing());
            _enrollments.Items.Add(new Enrollment { StudentId = "SV00001", CourseId = "C1" });
            _enrollments.Items.Add(new Enrollment { StudentId = "OTHER", CourseId = "C1" });

            var model = await Service().BuildAsync(RoleNames.Student, "SV00001");

            Assert.Equal("SV00001", model.Profile!.StudentId);
            Assert.Single(model.MyCourses);
            Assert.Equal(0, model.TotalStudents);
        }
    }
}
