using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
        private readonly IFacultyService _faculty;
        private readonly ITeachingAssignmentService _assignments;

        public CourseController(ICourseService courses, IEnrollmentService enrollments, IFacultyService faculty, ITeachingAssignmentService assignments)
        {
            _courses = courses;
            _enrollments = enrollments;
            _faculty = faculty;
            _assignments = assignments;
        }

        public async Task<IActionResult> Index(string? program)
        {
            var faculty = (await _faculty.SearchAsync(null, null)).Items;
            return View(new CourseListViewModel
            {
                Courses = await _courses.GetAllAsync(program),
                Program = program,
                FacultyNames = faculty.ToDictionary(f => f.Id, f => f.Username)
            });
        }

        private async Task<bool> LecturerIsValidAsync(CourseFormViewModel form)
        {
            if (form.FacultyId is not int id) return true;
            var ok = (await _faculty.SearchAsync(null, null)).Items.Any(f => f.Id == id);
            if (!ok) ModelState.AddModelError(nameof(form.FacultyId), "Please choose a valid lecturer.");
            return ok;
        }

        /// <summary>Fills the "Lecturer" drop-down of the course form and shows the form.</summary>
        private async Task<IActionResult> FormViewAsync(CourseFormViewModel form)
        {
            var faculty = (await _faculty.SearchAsync(null, null)).Items;
            ViewData["Faculty"] = faculty.Select(f => new SelectListItem(f.Username + (f.Status != 0 ? " (locked)" : ""), f.Id.ToString())).ToList();
            return View(form);
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpGet]
        public async Task<IActionResult> Create() => await FormViewAsync(new CourseFormViewModel());

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CourseFormViewModel form)
        {
            if (!ModelState.IsValid || !await LecturerIsValidAsync(form))
            {
                return await FormViewAsync(form);
            }

            var result = await _courses.CreateAsync(form);
            if (!result.Succeeded)
            {
                AddErrors(result.Errors);
                return await FormViewAsync(form);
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

            return await FormViewAsync(CourseFormViewModel.From(course));
        }

        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, CourseFormViewModel form)
        {
            form.CourseId = id;
            if (!ModelState.IsValid || !await LecturerIsValidAsync(form))
            {
                return await FormViewAsync(form);
            }

            var result = await _courses.UpdateAsync(form);
            if (!result.Succeeded)
            {
                AddErrors(result.Errors);
                return await FormViewAsync(form);
            }

            TempData["Success"] = "Course updated.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Quick assign from the course list: empty lecturer = unassign.</summary>
        [Authorize(Roles = RoleNames.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetLecturer(string id, int? facultyId, string? program)
        {
            var result = await _assignments.SetLecturerAsync(id, facultyId);
            if (result.Succeeded) TempData["Success"] = facultyId is null ? "Lecturer removed from the course." : "Lecturer assigned.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index), new { program });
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
