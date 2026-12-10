using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;

namespace SIMS.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IDashboardService _dashboard;

        public DashboardController(IDashboardService dashboard)
        {
            _dashboard = dashboard;
        }

        /// <summary>Role dashboard (Admin / Faculty / Student).</summary>
        public async Task<IActionResult> Index()
        {
            var role = User.FindFirstValue(ClaimTypes.Role) ?? RoleNames.Student;
            var model = await _dashboard.BuildAsync(role, User.FindFirstValue(ClaimNames.StudentId));
            return View(model);
        }
    }
}
