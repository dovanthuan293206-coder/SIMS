using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    /// <summary>Admin-only management of faculty (lecturer) accounts.</summary>
    [Authorize(Roles = RoleNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class FacultyController : SimsControllerBase
    {
        private readonly IFacultyService _service;
        private readonly ITeachingAssignmentService _assignments;

        public FacultyController(IFacultyService service, ITeachingAssignmentService assignments)
        {
            _service = service;
            _assignments = assignments;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index(string? q, string? status) =>
            View(await _service.SearchAsync(q, status));

        [HttpGet]
        public IActionResult Create() => View("Form", new FacultyFormViewModel());

        [HttpPost]
        public async Task<IActionResult> Create(FacultyFormViewModel form)
        {
            if (!ModelState.IsValid) return View("Form", form);
            return Done(await _service.CreateAsync(form), form, "Faculty member added.");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var u = await _service.FindAsync(id);
            if (u is null) return NotFound();
            return View("Form", new FacultyFormViewModel
            {
                Id = u.Id, Username = u.Username, Email = u.Email,
                Phone = u.Phone, Address = u.Address, Locked = u.Status != 0
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(FacultyFormViewModel form)
        {
            if (!ModelState.IsValid) return View("Form", form);
            return Done(await _service.UpdateAsync(form, CurrentUserId), form, "Faculty member updated.");
        }

        /// <summary>Which courses does this lecturer teach? Tick the courses and save.</summary>
        [HttpGet]
        public async Task<IActionResult> Courses(int id)
        {
            var model = await _assignments.GetForFacultyAsync(id);
            return model is null ? NotFound() : View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Courses(int id, string[]? courseIds)
        {
            var result = await _assignments.AssignCoursesAsync(id, courseIds ?? Array.Empty<string>());
            if (result.Succeeded) TempData["Success"] = "Teaching assignments saved.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Courses), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> SetLocked(int id, bool locked)
        {
            var result = await _service.SetLockedAsync(id, locked, CurrentUserId);
            if (result.Succeeded) TempData["Success"] = locked ? "Account locked." : "Account unlocked.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var u = await _service.FindAsync(id);
            return u is null ? NotFound() : View(u);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var result = await _service.DeleteAsync(id, CurrentUserId);
            if (result.Succeeded) TempData["Success"] = "Faculty member deleted.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index));
        }

        private IActionResult Done(Result result, FacultyFormViewModel form, string message)
        {
            if (!result.Succeeded)
            {
                AddErrors(result.Errors);
                return View("Form", form);
            }
            TempData["Success"] = message;
            return RedirectToAction(nameof(Index));
        }
    }
}
