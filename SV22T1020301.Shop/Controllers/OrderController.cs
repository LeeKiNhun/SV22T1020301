using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;
using SV22T1020301.Models.Sales;

namespace SV22T1020301.Shop.Controllers
{
    public class OrderController : Controller
    {
        private bool IsCustomerLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("CUSTOMER_NAME"));
        }

        private int GetCurrentCustomerId()
        {
            return HttpContext.Session.GetInt32("CUSTOMER_ID") ?? 0;
        }

        public async Task<IActionResult> Index(int page = 1)
        {
            if (!IsCustomerLoggedIn())
            {
                TempData["Error"] = "Cần phải đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Order") });
            }

            var input = new OrderSearchInput
            {
                Page = page <= 0 ? 1 : page,
                PageSize = 10,
                SearchValue = "",
                CustomerID = GetCurrentCustomerId()
            };

            var result = await SalesDataService.ListOrdersAsync(input);
            return View(result);
        }

        public async Task<IActionResult> Tracking(int id)
        {
            if (!IsCustomerLoggedIn())
            {
                TempData["Error"] = "Cần phải đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Tracking", "Order", new { id }) });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return NotFound();

            int customerId = GetCurrentCustomerId();
            if (order.CustomerID != customerId)
                return Forbid();

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            if (!IsCustomerLoggedIn())
            {
                TempData["Error"] = "Cần phải đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Account");
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return NotFound();

            int customerId = GetCurrentCustomerId();
            if (order.CustomerID != customerId)
                return Forbid();

            bool result = await SalesDataService.CancelOrderAsync(id);
            TempData[result ? "Success" : "Error"] = result
                ? "Đã hủy đơn hàng thành công"
                : "Không thể hủy đơn hàng ở trạng thái hiện tại";

            return RedirectToAction("Tracking", new { id });
        }
    }
}