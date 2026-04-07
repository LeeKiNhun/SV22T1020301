using SV22T1020301.Models.Partner;
using SV22T1020301.Shop.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;
using System.Security.Claims;

namespace SV22T1020301.Shop.Controllers
{

    public class AccountController : Controller

    {

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("CUSTOMER_NAME")))
                return RedirectToAction("Index", "Home");

            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
            return View();
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("CUSTOMER_NAME")))
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                return View(model);
            }
                
           
            bool isEmailAvailable = await PartnerDataService.IsEmailAvailableAsync(model.Email);
            if (!isEmailAvailable)
            {
                ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng");
                ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                return View(model);
            }

            var customer = new Customer
            {
                CustomerName = model.CustomerName.Trim(),
                ContactName = string.IsNullOrWhiteSpace(model.ContactName)
                    ? model.CustomerName.Trim()
                    : model.ContactName.Trim(),
                Province = model.Province?.Trim(),
                Address = model.Address.Trim(),
                Phone = model.Phone.Trim(),
                Email = model.Email.Trim(),
                Password = BCrypt.Net.BCrypt.HashPassword(model.Password),
                IsLocked = false
            };

            await PartnerDataService.AddCustomerAsync(customer);

            TempData["SuccessMessage"] = "Đăng ký tài khoản thành công. Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            Customer? customer = await PartnerDataService.GetCustomerByEmailAsync(model.Email);
            if (customer == null)
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng");
                return View(model);
            }

            if (customer.IsLocked)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản của bạn đang bị khóa");
                return View(model);
            }

            bool validPassword = BCrypt.Net.BCrypt.Verify(model.Password, customer.Password);
            if (!validPassword)
            {
                ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, customer.CustomerID.ToString()),
                new Claim(ClaimTypes.Name, customer.CustomerName),
                new Claim(ClaimTypes.Email, customer.Email),
                new Claim(ClaimTypes.Role, "Customer")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties
            );

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            HttpContext.Session.SetInt32("CUSTOMER_ID", customer.CustomerID);
            HttpContext.Session.SetString("CUSTOMER_NAME", customer.CustomerName);
            HttpContext.Session.SetString("CUSTOMER_EMAIL", customer.Email);
            HttpContext.Session.SetString("CUSTOMER_PHOTO",
    string.IsNullOrWhiteSpace(customer.Photo) ? "default-avatar.png" : customer.Photo);

            // nếu có avatar thì lưu luôn

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}