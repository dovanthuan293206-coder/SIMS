using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    /// <summary>SD-03 part B: assign students to a course based on their academic program (Admin only).</summary>
    [Authorize(Roles = RoleNames.Admin)]
    public class StudentCourseController : SimsControllerBase
    {
        private const int MaxCandidates = 100;

        private readonly ICourseService _courses;
        private readonly IEnrollmentService _enrollments;

        public StudentCourseController(ICourseService courses, IEnrollmentService enrollments)
        {
            _courses = courses;
            _enrollments = enrollments;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? courseId, string? q, bool showAll = false)
        {
            var model = new AssignViewModel
            {
                AllCourses = (await _courses.GetAllAsync()).Select(c => c.Course).ToList(),
                Keyword = q,
                ShowAll = showAll
            };

            if (!string.IsNullOrWhiteSpace(courseId))
            {
                var course = await _courses.GetByIdAsync(courseId);
                if (course is null)
                {
                    return NotFound();
                }

                model.Course = course;
                model.Enrolled = (await _enrollments.GetRosterAsync(courseId)).Count;
                model.Candidates = await _enrollments.GetCandidatesAsync(courseId, q, showAll, MaxCandidates);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(string courseId, List<string>? studentIds)
        {
            var course = await _courses.GetByIdAsync(courseId);
            if (course is null)
            {
                return NotFound();
            }

            if (studentIds is null || studentIds.Count == 0)
            {
                TempData["Error"] = "Please select at least one student.";
                return RedirectToAction(nameof(Index), new { courseId });
            }

            var result = await _enrollments.AssignStudentsAsync(courseId, studentIds);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.FirstMessage;
                return RedirectToAction(nameof(Index), new { courseId });
            }

            return View("Result", new AssignResultViewModel { Course = course, Result = result.Value! });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unenroll(string courseId, string studentId)
        {
            var result = await _enrollments.UnenrollAsync(courseId, studentId);
            if (result.Succeeded)
            {
                TempData["Success"] = "Student removed from the course.";
            }
            else
            {
                TempData["Error"] = result.FirstMessage;
            }

            return RedirectToAction("Roster", "Course", new { id = courseId });
        }
    }
}
