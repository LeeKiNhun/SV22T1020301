using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;
using SV22T1020301.Models.Partner;
using SV22T1020301.Shop.Models.ViewModels;
using System.Security.Claims;

namespace SV22T1020301.Shop.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly IWebHostEnvironment _environment;

        public ProfileController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }
        private int? GetCurrentCustomerId()
        {
            var claimValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(claimValue, out int customerId))
                return customerId;
            return null;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            Customer? customer = await PartnerDataService.GetCustomerAsync(customerId.Value);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            return View(customer);
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            Customer? customer = await PartnerDataService.GetCustomerAsync(customerId.Value);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            var model = new EditProfileViewModel
            {
                CustomerID = customer.CustomerID,
                CustomerName = customer.CustomerName,
                ContactName = customer.ContactName,
                Province = customer.Province,
                Address = customer.Address,
                Phone = customer.Phone,
                Email = customer.Email,
                Photo = customer.Photo ?? ""
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                return View(model);
            }

            Customer? customer = await PartnerDataService.GetCustomerAsync(customerId.Value);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            // Nếu email thay đổi thì kiểm tra trùng
            if (!string.Equals(customer.Email, model.Email?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                bool isEmailAvailable = await PartnerDataService.IsEmailAvailableAsync(model.Email.Trim());
                if (!isEmailAvailable)
                {
                    ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng");
                    ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                    return View(model);
                }
            }

            if (model.PhotoFile != null && model.PhotoFile.Length > 0)
            {
                string extension = Path.GetExtension(model.PhotoFile.FileName).ToLower();
                string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.PhotoFile), "Chỉ chấp nhận file ảnh .jpg, .jpeg, .png, .webp");
                    ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                    return View(model);
                }

                if (model.PhotoFile.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError(nameof(model.PhotoFile), "Dung lượng ảnh tối đa là 2MB");
                    ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                    return View(model);
                }

                string folderPath = Path.Combine(_environment.WebRootPath, "images");
                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string newFileName = $"{Guid.NewGuid()}{extension}";
                string filePath = Path.Combine(folderPath, newFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.PhotoFile.CopyToAsync(stream);
                }

                if (!string.IsNullOrWhiteSpace(customer.Photo) && customer.Photo != "default-avatar.png")
                {
                    string oldFilePath = Path.Combine(folderPath, customer.Photo);
                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }

                customer.Photo = newFileName;
            }
            else if (string.IsNullOrWhiteSpace(customer.Photo))
            {
                customer.Photo = "default-avatar.png";
            }

            customer.CustomerName = model.CustomerName.Trim();
            customer.ContactName = string.IsNullOrWhiteSpace(model.ContactName)
                ? model.CustomerName.Trim()
                : model.ContactName.Trim();
            customer.Province = model.Province?.Trim();
            customer.Address = model.Address.Trim();
            customer.Phone = model.Phone.Trim();
            customer.Email = model.Email.Trim();

            await PartnerDataService.UpdateCustomerAsync(customer);

            // cập nhật lại session nếu cần
            HttpContext.Session.SetString("CUSTOMER_NAME", customer.CustomerName);
            HttpContext.Session.SetString("CUSTOMER_EMAIL", customer.Email);
            HttpContext.Session.SetString("CUSTOMER_PHOTO",
    string.IsNullOrWhiteSpace(customer.Photo) ? "default-avatar.png" : customer.Photo);

            TempData["SuccessMessage"] = "Cập nhật thông tin cá nhân thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var customerId = GetCurrentCustomerId();
            if (customerId == null)
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            Customer? customer = await PartnerDataService.GetCustomerAsync(customerId.Value);
            if (customer == null)
                return RedirectToAction("Login", "Account");

            bool validPassword = BCrypt.Net.BCrypt.Verify(model.CurrentPassword, customer.Password);
            if (!validPassword)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), "Mật khẩu hiện tại không đúng");
                return View(model);
            }

            customer.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
            await PartnerDataService.UpdateCustomerAsync(customer);

            TempData["SuccessMessage"] = "Đổi mật khẩu thành công.";
            return RedirectToAction(nameof(Index));
        }
    }
}