using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Interfaces;
using SIMS.Models;

namespace SIMS.Controllers
{
    /// <summary>SD-01: authentication (login / logout) + access denied page.</summary>
    [AllowAnonymous]
    public class LoginController : Controller
    {
        private readonly IUserService _userService;
        private readonly ITokenProvider _tokenProvider;

        public LoginController(IUserService service, ITokenProvider tokenProvider)
        {
            _userService = service;
            _tokenProvider = tokenProvider;
        }

        [HttpGet]
        public IActionResult Index(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl }); // hien thi 1 giao dien ra ngoai trinh dien
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // khong co loi nhap du lieu
                string username = model.Username.ToString().Trim();
                string password = model.Password.ToString().Trim();
                var user = await _userService.LoginUserAsync(username, password);
                if (user != null)
                {
                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        _tokenProvider.CreateToken(user));

                    // only local urls are allowed (prevents open-redirect attacks)
                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    {
                        return LocalRedirect(model.ReturnUrl);
                    }

                    // chuyen sang trang dashboard
                    return RedirectToAction("Index", "Dashboard");
                }

                ViewData["InvalidAccount"] = "Invalid username or password";
                Response.StatusCode = StatusCodes.Status401Unauthorized;
            }
            return View(model); // co loi tra lai giao dien form login
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Login");
        }

        /// <summary>SD-01 part B: the role is not allowed to open the requested page.</summary>
        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}
