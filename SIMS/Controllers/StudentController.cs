using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    /// <summary>SD-02: student registration (+ list / details / edit / delete). Thin controller: logic is in the service.</summary>
    [Authorize]
    public class StudentController : SimsControllerBase
    {
        private const int PageSize = 15;

        private readonly IStudentService _students;
        private readonly IEnrollmentService _enrollments;

        public StudentController(IStudentService students, IEnrollmentService enrollments)
        {
            _students = students;
            _enrollments = enrollments;
        }

        [Authorize(Roles = RoleNames.AdminOrFaculty)]
        public async Task<IActionResult> Index(string? q, string? program, int page = 1)
        {
            var result = await _students.SearchAsync(q, program, page, PageSize);
            return View(new StudentListViewModel { Students = result, Keyword = q, Program = program });
        }

        public async Task<IActionResult> Details(string id)
        {
            // a student may only open his/her own record
            if (User.IsInRole(RoleNames.Student) &&
                !string.Equals(User.FindFirstValue(ClaimNames.StudentId), id, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            var student = await _students.GetByIdAsync(id);
            if (student is null)
            {
                return NotFound();
            }

            return View(new StudentDetailsViewModel { Student = student, Courses = await _enrollments.GetCoursesOfStudentAsync(id) });
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public IActionResult Create() => View(new StudentFormViewModel());

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudentFormViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form); // field errors (basic format)
            }

            var result = await _students.RegisterStudentAsync(form);
            if (!result.Succeeded)
            {
                AddErrors(result.Errors); // business errors (validator / duplicate)
                return View(form);
            }

            TempData["Success"] = "Student registered successfully.";
            return RedirectToAction(nameof(Details), new { id = result.Value });
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var student = await _students.GetByIdAsync(id);
            if (student is null)
            {
                return NotFound();
            }

            return View(StudentFormViewModel.From(student));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, StudentFormViewModel form)
        {
            form.StudentId = id;
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await _students.UpdateStudentAsync(form);
            if (!result.Succeeded)
            {
                AddErrors(result.Errors);
                return View(form);
            }

            TempData["Success"] = "Student updated.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public async Task<IActionResult> Delete(string id)
        {
            var student = await _students.GetByIdAsync(id);
            if (student is null)
            {
                return NotFound();
            }

            return View(student);
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var result = await _students.DeleteStudentAsync(id);
            if (result.Succeeded)
            {
                TempData["Success"] = "Student deleted.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
