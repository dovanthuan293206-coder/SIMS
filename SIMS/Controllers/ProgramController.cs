using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;

namespace SIMS.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class ProgramController : SimsControllerBase
    {
        private readonly IProgramService _service;
        public ProgramController(IProgramService service) => _service = service;

        public async Task<IActionResult> Index() => View(await _service.GetAllAsync());

        [HttpPost]
        public async Task<IActionResult> Create(string? name)
        {
            var result = await _service.AddAsync(name);
            if (result.Succeeded) TempData["Success"] = "Program added.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string name)
        {
            var result = await _service.DeleteAsync(name);
            if (result.Succeeded) TempData["Success"] = "Program deleted.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index));
        }
    }
}
