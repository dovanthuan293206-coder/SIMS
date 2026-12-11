using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    /// <summary>Faculty (own courses) and Admin (every course): take attendance and review it.</summary>
    [Authorize(Roles = RoleNames.AdminOrFaculty)]
    [AutoValidateAntiforgeryToken]
    public class AttendanceController : SimsControllerBase
    {
        private readonly IAttendanceService _attendance;
        private readonly IScheduleService _schedule;

        public AttendanceController(IAttendanceService attendance, IScheduleService schedule)
        {
            _attendance = attendance;
            _schedule = schedule;
        }

        private TeachingActor Actor => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), User.IsInRole(RoleNames.Admin));

        public async Task<IActionResult> Index()
        {
            var week = await _schedule.BuildWeekAsync(Actor, DateTime.Today);
            return View(new AttendanceHomeViewModel
            {
                Courses = week.Courses,
                Today = week.Days.First(d => d.Date == DateTime.Today).Sessions
            });
        }

        [HttpGet]
        public async Task<IActionResult> Take(string courseId, DateTime? date)
        {
            var result = await _attendance.GetSheetAsync(Actor, courseId, date ?? DateTime.Today);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.FirstMessage;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Value);
        }

        [HttpPost]
        public async Task<IActionResult> Take(AttendanceSaveModel model)
        {
            var result = await _attendance.SaveAsync(Actor, model);
            if (result.Succeeded) TempData["Success"] = "Attendance saved.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Take), new { courseId = model.CourseId, date = model.Date.ToString("yyyy-MM-dd") });
        }

        public async Task<IActionResult> History(string courseId)
        {
            var result = await _attendance.GetHistoryAsync(Actor, courseId);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.FirstMessage;
                return RedirectToAction(nameof(Index));
            }
            return View(result.Value);
        }
    }
}
