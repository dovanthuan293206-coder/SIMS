using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    [Authorize(Roles = RoleNames.Admin)]
    [AutoValidateAntiforgeryToken]
    public class AccountController : SimsControllerBase
    {
        private readonly IAccountService _service;
        public AccountController(IAccountService service) => _service = service;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index() => View(await _service.GetAllAsync());

        [HttpGet]
        public IActionResult Create() => View("Form", new AccountFormViewModel());

        [HttpPost]
        public async Task<IActionResult> Create(AccountFormViewModel form)
        {
            form.Id = 0;
            if (!ModelState.IsValid) return View("Form", form);
            return Done(await _service.CreateAsync(form), form, "Account created.");
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var u = await _service.FindAsync(id);
            if (u is null) return NotFound();
            return View("Form", new AccountFormViewModel
            {
                Id = u.Id, Username = u.Username, Email = u.Email, Role = u.Role,
                StudentId = u.StudentId, Phone = u.Phone, Address = u.Address, Locked = u.Status != 0
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(AccountFormViewModel form)
        {
            if (!ModelState.IsValid) return View("Form", form);
            return Done(await _service.UpdateAsync(form, CurrentUserId), form, "Account updated.");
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
            if (result.Succeeded) TempData["Success"] = "Account deleted.";
            else TempData["Error"] = result.FirstMessage;
            return RedirectToAction(nameof(Index));
        }

        private IActionResult Done(Result result, AccountFormViewModel form, string message)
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
