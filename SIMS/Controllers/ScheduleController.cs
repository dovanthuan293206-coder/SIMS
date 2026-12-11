using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    /// <summary>Faculty: weekly timetable of the courses they teach. Admin: every course. View and edit.</summary>
    [Authorize(Roles = RoleNames.AdminOrFaculty)]
    [AutoValidateAntiforgeryToken]
    public class ScheduleController : SimsControllerBase
    {
        private readonly IScheduleService _service;
        private readonly IFacultyService _faculty;

        public ScheduleController(IScheduleService service, IFacultyService faculty)
        {
            _service = service;
            _faculty = faculty;
        }

        private TeachingActor Actor => new(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), User.IsInRole(RoleNames.Admin));

        /// <summary>Shows the week that contains <paramref name="date"/> (today when empty).</summary>
        public async Task<IActionResult> Index(DateTime? date)
        {
            var week = await _service.BuildWeekAsync(Actor, date ?? DateTime.Today);
            week.FacultyNames = (await _faculty.SearchAsync(null, null)).Items.ToDictionary(f => f.Id, f => f.Username);
            return View(week);
        }

        [HttpGet]
        public async Task<IActionResult> Create(string? courseId, DayOfWeek? day)
        {
            var form = new SessionFormViewModel { CourseId = courseId };
            if (day.HasValue) form.DayOfWeek = day.Value;
            return await FormViewAsync(form);
        }

        [HttpPost]
        public async Task<IActionResult> Create(SessionFormViewModel form)
        {
            form.Id = 0;
            return await SaveAsync(form, "Class slot added.");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _service.GetSessionAsync(Actor, id);
            return s is null ? NotFound() : await FormViewAsync(SessionFormViewModel.From(s));
        }

        [HttpPost]
        public async Task<IActionResult> Edit(SessionFormViewModel form) => await SaveAsync(form, "Class slot updated.");

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var s = await _service.GetSessionAsync(Actor, id);
            return s is null ? NotFound() : View(s);
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _service.DeleteSessionAsync(Actor, id);
            if (result.Succeeded) TempData["Success"] = "Class slot deleted.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> SaveAsync(SessionFormViewModel form, string message)
        {
            if (ModelState.IsValid)
            {
                var result = await _service.SaveSessionAsync(Actor, form);
                if (result.Succeeded)
                {
                    TempData["Success"] = message;
                    return RedirectToAction(nameof(Index));
                }
                AddErrors(result.Errors);
            }
            return await FormViewAsync(form);
        }

        private async Task<IActionResult> FormViewAsync(SessionFormViewModel form)
        {
            form.Courses = await _service.GetTeachingCoursesAsync(Actor);
            return View("Form", form);
        }
    }
}
