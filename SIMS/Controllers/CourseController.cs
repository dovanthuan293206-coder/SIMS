using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;
using SIMS.SimsDB.Entities;

namespace SIMS.Controllers
{
    /// <summary>SD-03 part A: course management (create / update / delete) + roster.</summary>
    [Authorize]
    public class CourseController : SimsControllerBase
    {
        private readonly ICourseService _courses;
        private readonly IEnrollmentService _enrollments;

        public CourseController(ICourseService courses, IEnrollmentService enrollments)
        {
            _courses = courses;
            _enrollments = enrollments;
        }

        public async Task<IActionResult> Index(string? program) =>
            View(new CourseListViewModel { Courses = await _courses.GetAllAsync(program), Program = program });

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public IActionResult Create() => View(new CourseFormViewModel());

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CourseFormViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await _courses.CreateAsync(form);
            if (!result.Succeeded)
            {
                AddErrors(result.Errors);
                return View(form);
            }

            TempData["Success"] = "Course created.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var course = await _courses.GetByIdAsync(id);
            if (course is null)
            {
                return NotFound();
            }

            return View(CourseFormViewModel.From(course));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, CourseFormViewModel form)
        {
            form.CourseId = id;
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var result = await _courses.UpdateAsync(form);
            if (!result.Succeeded)
            {
                AddErrors(result.Errors);
                return View(form);
            }

            TempData["Success"] = "Course updated.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public async Task<IActionResult> Delete(string id)
        {
            var course = await _courses.GetByIdAsync(id);
            if (course is null)
            {
                return NotFound();
            }

            return View(course);
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var result = await _courses.DeleteAsync(id);
            if (result.Succeeded)
            {
                TempData["Success"] = "Course deleted.";
            }
            else
            {
                TempData["Error"] = result.FirstMessage;
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = RoleNames.AdminOrFaculty)]
        public async Task<IActionResult> Roster(string id)
        {
            var course = await _courses.GetByIdAsync(id);
            if (course is null)
            {
                return NotFound();
            }

            return View(new RosterViewModel { Course = course, Entries = await _enrollments.GetRosterAsync(id) });
        }

        /// <summary>Student: every course the student is enrolled in (history), each with a link to its details.</summary>
        [Authorize(Roles = RoleNames.Student)]
        public async Task<IActionResult> MyCourses()
        {
            var studentId = User.FindFirstValue(ClaimNames.StudentId);
            if (string.IsNullOrEmpty(studentId))
            {
                return View(new List<Enrollment>());
            }

            return View(await _enrollments.GetCoursesOfStudentAsync(studentId));
        }

        /// <summary>Student: details of ONE course the student has taken. Other courses are not accessible.</summary>
        [Authorize(Roles = RoleNames.Student)]
        public async Task<IActionResult> MyCourseDetails(string id)
        {
            var studentId = User.FindFirstValue(ClaimNames.StudentId);
            if (string.IsNullOrEmpty(studentId))
            {
                return Forbid();
            }

            var mine = await _enrollments.GetCoursesOfStudentAsync(studentId);
            var entry = mine.FirstOrDefault(e => string.Equals(e.CourseId, id, StringComparison.OrdinalIgnoreCase));
            if (entry is null)
            {
                return NotFound();
            }

            return View(entry);
        }
    }
}
