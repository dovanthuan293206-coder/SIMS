using SIMS.Common;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Interfaces
{
    public interface IScheduleRepository
    {
        Task<IReadOnlyList<Course>> GetCoursesByFacultyAsync(int? facultyId);

        /// <summary>Weekly sessions of the courses taught by the faculty member (null = every course), Course loaded.</summary>
        Task<IReadOnlyList<ClassSession>> GetSessionsByFacultyAsync(int? facultyId);

        /// <summary>Weekly sessions of every course the student is enrolled in, Course loaded.</summary>
        Task<IReadOnlyList<ClassSession>> GetSessionsByStudentAsync(string studentId);
        Task<IReadOnlyList<ClassSession>> GetSessionsByCourseAsync(string courseId);
        Task<IReadOnlyList<ClassSession>> GetSessionsByDayAsync(DayOfWeek day);
        Task<ClassSession?> GetSessionAsync(int id);
        Task AddAsync(ClassSession session);
        Task UpdateAsync(ClassSession session);
        Task<bool> DeleteAsync(int id);
    }

    public interface IAttendanceRepository
    {
        Task<IReadOnlyList<AttendanceRecord>> GetByCourseDateAsync(string courseId, DateTime date);
        Task<IReadOnlyList<AttendanceRecord>> GetByCourseAsync(string courseId);

        /// <summary>Insert or update one record per student for that course and date.</summary>
        Task SaveAsync(string courseId, DateTime date, IReadOnlyList<AttendanceRecord> records);
    }

    /// <summary>Faculty use cases: weekly timetable (view + edit).</summary>
    public interface IScheduleService
    {
        Task<WeekViewModel> BuildWeekAsync(TeachingActor actor, DateTime anyDayOfWeek);
        Task<WeekViewModel> BuildStudentWeekAsync(string studentId, DateTime anyDayOfWeek);
        Task<IReadOnlyList<Course>> GetTeachingCoursesAsync(TeachingActor actor);
        Task<ClassSession?> GetSessionAsync(TeachingActor actor, int sessionId);
        Task<Result> SaveSessionAsync(TeachingActor actor, SessionFormViewModel form);
        Task<Result> DeleteSessionAsync(TeachingActor actor, int sessionId);
    }

    /// <summary>Faculty use cases: take and review attendance of their own courses.</summary>
    public interface IAttendanceService
    {
        Task<Result<AttendanceSheetViewModel>> GetSheetAsync(TeachingActor actor, string courseId, DateTime date);
        Task<Result> SaveAsync(TeachingActor actor, AttendanceSaveModel model);
        Task<Result<AttendanceHistoryViewModel>> GetHistoryAsync(TeachingActor actor, string courseId);
    }

    /// <summary>Admin: decide which faculty member teaches which course.</summary>
    public interface ITeachingAssignmentService
    {
        Task<FacultyAssignViewModel?> GetForFacultyAsync(int facultyId);

        /// <summary>The selected courses become this lecturer's; courses of the lecturer that are not selected become unassigned.</summary>
        Task<Result> AssignCoursesAsync(int facultyId, IReadOnlyCollection<string> courseIds);

        /// <summary>Set (or clear with null) the lecturer of one course.</summary>
        Task<Result> SetLecturerAsync(string courseId, int? facultyId);
    }
}
