using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Rules
{
    // Strategy + OCP: to add a new rule, write a new class and register it in Program.cs.
    // EnrollmentService does not change.

    public sealed class ActiveStudentRule : IEnrollmentRule
    {
        public string? Check(Student student, Course course, EnrollmentContext context) =>
            student.Status == StudentStatus.Active ? null : $"student is {student.Status.ToString().ToLowerInvariant()}";
    }

    public sealed class ProgramMatchRule : IEnrollmentRule
    {
        public string? Check(Student student, Course course, EnrollmentContext context) =>
            string.Equals(student.Program, course.Program, StringComparison.OrdinalIgnoreCase) ? null : "program mismatch";
    }

    public sealed class CourseCapacityRule : IEnrollmentRule
    {
        public string? Check(Student student, Course course, EnrollmentContext context) =>
            context.EnrolledCount >= course.Capacity ? "course full" : null;
    }

    public sealed class DuplicateEnrollmentRule : IEnrollmentRule
    {
        public string? Check(Student student, Course course, EnrollmentContext context) =>
            context.AlreadyEnrolled ? "duplicate enrollment" : null;
    }
}
