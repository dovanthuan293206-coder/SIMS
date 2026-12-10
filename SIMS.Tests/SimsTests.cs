using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.Rules;
using SIMS.Security;
using SIMS.Services;
using SIMS.SimsDB.Entities;
using SIMS.Validators;
using Xunit;

namespace SIMS.Tests
{
    public class PasswordHasherTests
    {
        private readonly PasswordHasher _hasher = new();

        [Fact]
        public void Hash_then_Verify_succeeds_and_hash_is_salted()
        {
            var a = _hasher.Hash("Admin@123");
            var b = _hasher.Hash("Admin@123");
            Assert.NotEqual(a, b);
            Assert.True(_hasher.Verify("Admin@123", a));
        }

        [Fact]
        public void Verify_rejects_wrong_password_and_plain_text()
        {
            var hash = _hasher.Hash("Admin@123");
            Assert.False(_hasher.Verify("wrong", hash));
            Assert.False(_hasher.Verify("Admin@123", "Admin@123"));
        }
    }

    public class EnrollmentRuleTests
    {
        private static Student Stu(string program = "Computing", StudentStatus status = StudentStatus.Active) =>
            new() { StudentId = "SV1", FullName = "A", Program = program, Status = status };

        private static Course Crs(string program = "Computing", int capacity = 2) =>
            new() { CourseId = "C1", Code = "COMP1", Title = "T", Program = program, Capacity = capacity };

        [Fact] public void Program_mismatch_is_rejected() =>
            Assert.Equal("program mismatch", new ProgramMatchRule().Check(Stu("Business"), Crs(), new EnrollmentContext(0, false)));

        [Fact] public void Program_match_is_allowed() =>
            Assert.Null(new ProgramMatchRule().Check(Stu(), Crs(), new EnrollmentContext(0, false)));

        [Fact] public void Full_course_is_rejected() =>
            Assert.Equal("course full", new CourseCapacityRule().Check(Stu(), Crs(capacity: 2), new EnrollmentContext(2, false)));

        [Fact] public void Duplicate_is_rejected() =>
            Assert.Equal("duplicate enrollment", new DuplicateEnrollmentRule().Check(Stu(), Crs(), new EnrollmentContext(0, true)));

        [Fact] public void Inactive_student_is_rejected() =>
            Assert.NotNull(new ActiveStudentRule().Check(Stu(status: StudentStatus.Graduated), Crs(), new EnrollmentContext(0, false)));
    }

    public class ValidatorTests
    {
        private static StudentFormViewModel Valid() => new()
        {
            FullName = "Nguyen Van A", IdNumber = "012345678901", DateOfBirth = new DateTime(2004, 5, 1),
            Email = "a@b.com", Phone = "0901234567", Program = "Computing", EntryYear = 2024, Gpa = 3.2m
        };

        private readonly StudentValidator _validator = new(() => new DateTime(2026, 6, 1));

        [Fact] public void Valid_student_has_no_errors() => Assert.Empty(_validator.Validate(Valid()));

        [Fact]
        public void Invalid_fields_are_reported()
        {
            var f = Valid();
            f.Email = "bad"; f.IdNumber = "12"; f.Gpa = 5; f.Program = "Law";
            var fields = _validator.Validate(f).Select(e => e.Field).ToList();
            Assert.Contains("Email", fields);
            Assert.Contains("IdNumber", fields);
            Assert.Contains("Gpa", fields);
            Assert.Contains("Program", fields);
        }

        [Fact]
        public void Future_birth_date_is_rejected()
        {
            var f = Valid(); f.DateOfBirth = new DateTime(2030, 1, 1);
            Assert.Contains(_validator.Validate(f), e => e.Field == "DateOfBirth");
        }

        [Fact]
        public void Course_code_format_is_checked()
        {
            var f = new CourseFormViewModel { Code = "1", Title = "T", Credits = 3, Program = "Computing", Capacity = 10 };
            Assert.Contains(new CourseValidator().Validate(f), e => e.Field == "Code");
        }
    }

    public class EnrollmentServiceTests
    {
        private sealed class FakeCourses : ICourseRepository
        {
            public Course? Course;
            public Task<IReadOnlyList<Course>> GetAllAsync(string? program = null) => Task.FromResult<IReadOnlyList<Course>>(Course is null ? new List<Course>() : new List<Course> { Course });
            public Task<Course?> GetByIdAsync(string courseId) => Task.FromResult(Course?.CourseId == courseId ? Course : null);
            public Task<Course?> GetByCodeAsync(string code) => Task.FromResult(Course?.Code == code ? Course : null);
            public Task<Course> AddAsync(Course course) => Task.FromResult(course);
            public Task<bool> UpdateAsync(Course course) => Task.FromResult(true);
            public Task<bool> DeleteAsync(string courseId) => Task.FromResult(true);
            public Task<string> GenerateNextIdAsync() => Task.FromResult("C9");
        }

        private sealed class FakeStudents : IStudentRepository
        {
            public readonly List<Student> Items = new();
            public Task<Student?> GetByIdAsync(string id) => Task.FromResult(Items.FirstOrDefault(s => s.StudentId == id));
            public Task<Student> AddAsync(Student s) { Items.Add(s); return Task.FromResult(s); }
            public Task<bool> UpdateAsync(Student s) => Task.FromResult(true);
            public Task<bool> DeleteAsync(string id) => Task.FromResult(true);
            public Task<bool> ExistsByEmailOrIdNumberAsync(string email, string idNumber, string? exclude = null) => Task.FromResult(false);
            public Task<string> GenerateNextIdAsync() => Task.FromResult("SV9");
            public Task<PagedResult<Student>> SearchAsync(string? k, string? p, int page, int size) => Task.FromResult(new PagedResult<Student>(Items, page, size, Items.Count));
            public Task<IReadOnlyList<Student>> GetCandidatesAsync(string courseId, string? k, string? p, int max) => Task.FromResult<IReadOnlyList<Student>>(Items);
            public Task<int> CountAsync() => Task.FromResult(Items.Count);
            public Task<IReadOnlyDictionary<string, int>> CountByProgramAsync() => Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int>());
        }

        private sealed class FakeEnrollments : IEnrollmentRepository
        {
            public readonly List<Enrollment> Items = new();
            public Task<bool> ExistsAsync(string s, string c) => Task.FromResult(Items.Any(e => e.StudentId == s && e.CourseId == c));
            public Task<int> CountByCourseAsync(string c) => Task.FromResult(Items.Count(e => e.CourseId == c));
            public Task<IReadOnlyDictionary<string, int>> CountsPerCourseAsync() => Task.FromResult<IReadOnlyDictionary<string, int>>(Items.GroupBy(e => e.CourseId).ToDictionary(g => g.Key, g => g.Count()));
            public Task<int> CountAllAsync() => Task.FromResult(Items.Count);
            public Task<IReadOnlyList<Enrollment>> GetByCourseAsync(string c) => Task.FromResult<IReadOnlyList<Enrollment>>(Items.Where(e => e.CourseId == c).ToList());
            public Task<IReadOnlyList<Enrollment>> GetByStudentAsync(string s) => Task.FromResult<IReadOnlyList<Enrollment>>(Items.Where(e => e.StudentId == s).ToList());
            public Task<Enrollment> AddAsync(Enrollment e) { Items.Add(e); return Task.FromResult(e); }
            public Task<bool> RemoveAsync(string s, string c) => Task.FromResult(Items.RemoveAll(e => e.StudentId == s && e.CourseId == c) > 0);
        }

        private static (EnrollmentService svc, FakeEnrollments enr, FakeStudents stu) Build(int capacity)
        {
            var courses = new FakeCourses { Course = new Course { CourseId = "C1", Code = "COMP1", Title = "T", Program = "Computing", Capacity = capacity } };
            var students = new FakeStudents();
            var enr = new FakeEnrollments();
            var rules = new IEnrollmentRule[] { new ActiveStudentRule(), new ProgramMatchRule(), new CourseCapacityRule(), new DuplicateEnrollmentRule() };
            return (new EnrollmentService(courses, students, enr, rules), enr, students);
        }

        private static Student S(string id, string program = "Computing", StudentStatus st = StudentStatus.Active) =>
            new() { StudentId = id, FullName = id, Program = program, Status = st };

        [Fact]
        public async Task Assigns_matching_students_and_rejects_with_reasons()
        {
            var (svc, enr, stu) = Build(capacity: 2);
            stu.Items.AddRange(new[] { S("A"), S("B", "Business"), S("C"), S("D"), S("E", st: StudentStatus.Graduated) });

            var result = await svc.AssignStudentsAsync("C1", new[] { "A", "B", "C", "D", "E", "ZZ", "A" });

            Assert.True(result.Succeeded);
            Assert.Equal(new[] { "A", "C" }, result.Value!.Assigned.Select(x => x.StudentId));
            var reasons = result.Value.Rejected.ToDictionary(x => x.StudentId, x => x.Reason);
            Assert.Equal("program mismatch", reasons["B"]);
            Assert.Equal("course full", reasons["D"]);
            Assert.Contains("graduated", reasons["E"]);
            Assert.Equal("student not found", reasons["ZZ"]);
            Assert.Equal(2, enr.Items.Count);
        }

        [Fact]
        public async Task Already_enrolled_student_is_rejected_as_duplicate()
        {
            var (svc, enr, stu) = Build(capacity: 5);
            stu.Items.Add(S("A"));
            enr.Items.Add(new Enrollment { StudentId = "A", CourseId = "C1" });

            var result = await svc.AssignStudentsAsync("C1", new[] { "A" });

            Assert.Equal("duplicate enrollment", Assert.Single(result.Value!.Rejected).Reason);
        }

        [Fact]
        public async Task Unknown_course_fails()
        {
            var (svc, _, _) = Build(1);
            Assert.False((await svc.AssignStudentsAsync("NOPE", new[] { "A" })).Succeeded);
        }

        [Fact]
        public async Task Unenroll_removes_the_enrollment()
        {
            var (svc, enr, _) = Build(1);
            enr.Items.Add(new Enrollment { StudentId = "A", CourseId = "C1" });
            Assert.True((await svc.UnenrollAsync("C1", "A")).Succeeded);
            Assert.False((await svc.UnenrollAsync("C1", "A")).Succeeded);
        }
    }
}
