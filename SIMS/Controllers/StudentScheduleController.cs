using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;

namespace SIMS.Controllers
{
    /// <summary>Student: read-only weekly timetable of the courses they are enrolled in.</summary>
    [Authorize(Roles = RoleNames.Student)]
    public class StudentScheduleController : Controller
    {
        private readonly IScheduleService _schedule;
        private readonly IFacultyService _faculty;

        public StudentScheduleController(IScheduleService schedule, IFacultyService faculty)
        {
            _schedule = schedule;
            _faculty = faculty;
        }

        public async Task<IActionResult> Index(DateTime? date)
        {
            var studentId = User.FindFirst(ClaimNames.StudentId)?.Value;
            if (string.IsNullOrEmpty(studentId)) return Forbid();

            var week = await _schedule.BuildStudentWeekAsync(studentId, date ?? DateTime.Today);
            week.FacultyNames = (await _faculty.SearchAsync(null, null)).Items.ToDictionary(f => f.Id, f => f.Username);
            return View(week);
        }
    }
}
