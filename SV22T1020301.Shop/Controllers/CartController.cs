using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;
using SV22T1020301.DataLayers.Interfaces;
using SV22T1020301.Models.Cart;
using SV22T1020301.Models.Sales;
using SV22T1020301.Shop.Models.ViewModels;
using SV22T1020301.Shop.AppCodes;


namespace SV22T1020301.Shop.Controllers
{
    public class CartController : Controller
    {
        private readonly IServiceProvider _serviceProvider;

        public CartController(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        private bool IsCustomerLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("CUSTOMER_NAME"));
        }

        private int GetCurrentCustomerId()
        {
            return HttpContext.Session.GetInt32("CUSTOMER_ID") ?? 0;
        }

        public IActionResult Index()
        {
            if (!IsCustomerLoggedIn())
            {
                TempData["Error"] = "Cần phải đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Cart") });
            }

            var model = new CartViewModel
            {
                Items = ShopCartService.GetCart(_serviceProvider)
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            if (!IsCustomerLoggedIn())
            {
                TempData["Error"] = "Cần phải đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Cart") });
            }

            var cart = ShopCartService.GetCart(_serviceProvider);
            if (cart == null || !cart.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn đang trống";
                return RedirectToAction("Index");
            }

            int customerId = HttpContext.Session.GetInt32("CUSTOMER_ID") ?? 0;
            var customer = await PartnerDataService.GetCustomerAsync(customerId);

            var provinces = await DictionaryDataService.ListProvincesAsync();
            ViewBag.Provinces = provinces;

            var model = new CheckoutViewModel
            {
                CustomerName = customer?.CustomerName ?? "",
                ContactName = customer?.ContactName ?? "",
                Email = customer?.Email ?? "",
                Phone = customer?.Phone ?? "",
                Province = customer?.Province ?? "",
                Address = customer?.Address ?? "",
                Items = cart
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            if (!IsCustomerLoggedIn())
            {
                TempData["Error"] = "Cần phải đăng nhập để sử dụng chức năng này";
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Checkout", "Cart") });
            }

            var cart = ShopCartService.GetCart(_serviceProvider);
            model.Items = cart;

            if (cart == null || !cart.Any())
            {
                TempData["Error"] = "Giỏ hàng của bạn đang trống";
                return RedirectToAction("Index");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();
                return View(model);
            }

            int customerId = GetCurrentCustomerId();

            var order = new Order
            {
                CustomerID = customerId,
                DeliveryProvince = model.Province?.Trim(),
                DeliveryAddress = model.Address?.Trim(),
                EmployeeID = null,
                AcceptTime = null,
                ShipperID = null,
                ShippedTime = null,
                FinishedTime = null
            };

            int orderId = await SalesDataService.AddOrderAsync(order);

            foreach (var item in cart)
            {
                await SalesDataService.AddDetailAsync(new OrderDetail
                {
                    OrderID = orderId,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                });
            }

            ShopCartService.ClearCart(_serviceProvider);

            TempData["Success"] = $"Đặt hàng thành công. Mã đơn hàng của bạn là #{orderId}";
            return RedirectToAction("Tracking", "Order", new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAjax(int productId, int quantity = 1)
        {
            if (!IsCustomerLoggedIn())
            {
                return Json(new
                {
                    success = false,
                    requireLogin = true,
                    message = "Cần phải đăng nhập để sử dụng chức năng này"
                });
            }

            if (quantity < 1)
                quantity = 1;

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
            {
                return Json(new
                {
                    success = false,
                    requireLogin = false,
                    message = "Sản phẩm không tồn tại"
                });
            }

            ShopCartService.AddToCart(_serviceProvider, new CartItem
            {
                ProductID = product.ProductID,
                ProductName = product.ProductName,
                Photo = product.Photo ?? "",
                SalePrice = product.Price,
                Quantity = quantity
            });

            return Json(new
            {
                success = true,
                requireLogin = false,
                message = $"Đã thêm \"{product.ProductName}\" vào giỏ hàng",
                cartCount = ShopCartService.GetCartCount(_serviceProvider)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateAjax(int productId, int quantity)
        {
            ShopCartService.UpdateQuantity(_serviceProvider, productId, quantity);

            var cart = ShopCartService.GetCart(_serviceProvider);
            var item = cart.FirstOrDefault(x => x.ProductID == productId);

            return Json(new
            {
                success = true,
                quantity = item?.Quantity ?? 0,
                itemTotal = item?.TotalPrice ?? 0,
                cartTotalQuantity = cart.Sum(x => x.Quantity),
                cartTotalAmount = cart.Sum(x => x.TotalPrice),
                cartCount = cart.Sum(x => x.Quantity)
            });
        }

        [HttpPost]
        public IActionResult Update(int productId, int quantity)
        {
            ShopCartService.UpdateQuantity(_serviceProvider, productId, quantity);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Remove(int productId)
        {
            ShopCartService.RemoveFromCart(_serviceProvider, productId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Clear()
        {
            ShopCartService.ClearCart(_serviceProvider);
            return RedirectToAction("Index");
        }
    }
}