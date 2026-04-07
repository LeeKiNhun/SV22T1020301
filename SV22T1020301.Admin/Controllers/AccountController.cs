using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020301.Admin.Models.ViewModels;
using SV22T1020301.BusinessLayers;
using SV22T1020301.Models.Security;

namespace SV22T1020301.Admin.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _configuration;

        public AccountController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Login()
        {
            ViewBag.Title = "Đăng nhập";
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            ViewBag.Title = "Đăng nhập";

            if (!ModelState.IsValid)
                return View(model);

            string userName = model.Username?.Trim() ?? "";
            string password = model.Password ?? "";

            UserAccount? userAccount = await SecurityDataService.AuthorizeAsync(userName, password);

            if (userAccount == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu");
                return View(model);
            }

            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,
                UserName = userAccount.UserName,
                DisplayName = userAccount.DisplayName,
                Email = userAccount.Email,
                Photo = userAccount.Photo,
                Roles = string.IsNullOrWhiteSpace(userAccount.RoleNames)
                    ? new List<string>()
                    : userAccount.RoleNames
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(role => role.Trim())
                        .ToList()
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal());

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            ViewBag.Title = "Đổi mật khẩu";
            return View(new ChangePasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            ViewBag.Title = "Đổi mật khẩu";

            if (!ModelState.IsValid)
                return View(model);

            var userData = User.GetUserData();
            if (userData == null || string.IsNullOrWhiteSpace(userData.UserName))
                return RedirectToAction("Login");

            var userName = userData.UserName.Trim();

            var account = await SecurityDataService.AuthorizeAsync(userName, model.OldPassword);
            if (account == null)
            {
                ModelState.AddModelError(nameof(model.OldPassword), "Mật khẩu cũ không đúng");
                return View(model);
            }

            bool result = await SecurityDataService.ChangePasswordAsync(userName, model.NewPassword);
            if (!result)
            {
                ModelState.AddModelError("", "Đổi mật khẩu thất bại");
                return View(model);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            ViewBag.Title = "Quên mật khẩu";
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        public IActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            ViewBag.Title = "Quên mật khẩu";

            if (!ModelState.IsValid)
                return View(model);

            ViewBag.Message = "Chức năng quên mật khẩu hiện chưa triển khai";
            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPassword()
        {
            ViewBag.Title = "Đặt lại mật khẩu";
            return View(new ResetPasswordViewModel());
        }

        [HttpPost]
        public IActionResult ResetPassword(ResetPasswordViewModel model)
        {
            ViewBag.Title = "Đặt lại mật khẩu";

            if (!ModelState.IsValid)
                return View(model);

            ViewBag.Message = "Chức năng đặt lại mật khẩu hiện chưa triển khai";
            return View(model);
        }
    }

    public class EmployeeLoginInfo
    {
        public int EmployeeID { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Photo { get; set; }
        public bool IsWorking { get; set; }
    }
}