using SV22T1020301.Admin;
using SV22T1020301.BusinessLayers;
using SV22T1020301.Models.Catalog;
using SV22T1020301.Models.Common;
using SV22T1020301.Models.Sales;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020301.BusinessLayers;
using System.Threading.Tasks;

namespace SV22T1020301.Admin.Controllers
{
    public class OrderController : Controller
    {
        private const string PRODUCT_SEARCH = "SearchSellProduct";
        private const int PRODUCT_PAGE_SIZE = 3;
        private const int LARGE_PAGE_SIZE = 10000;

        private async Task<List<SelectListItem>> GetCustomersAsync()
        {
            var list = new List<SelectListItem>()
            {
                new SelectListItem() { Value = "0", Text = "-- Chọn khách hàng --" }
            };

            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 1000,
                SearchValue = ""
            };

            var result = await PartnerDataService.ListCustomersAsync(input);
            foreach (var item in result.DataItems)
            {
                list.Add(new SelectListItem()
                {
                    Value = item.CustomerID.ToString(),
                    Text = item.CustomerName
                });
            }

            return list;
        }

        public IActionResult Index()
        {
            ViewBag.Title = "Đơn hàng";

            var input = new OrderSearchInput()
            {
                Page = 1,
                PageSize = 10,
                SearchValue = ""
            };

            return View(input);
        }

        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input.Page <= 0) input.Page = 1;
            if (input.PageSize <= 0) input.PageSize = 10;

            ApplicationContext.SetSessionData("OrderSearchInput", input);

            var result = await SalesDataService.ListOrdersAsync(input);
            return PartialView(result);
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Lập đơn hàng";

            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = PRODUCT_PAGE_SIZE,
                    SearchValue = ""
                };
            }

            ViewBag.Customers = await GetCustomersAsync();
            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return PartialView(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết đơn hàng";

            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
            return View(model);
        }

        public IActionResult EditCartItem(int productId = 0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productId, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));

            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            ShoppingCartService.UpdateCartItem(productId, quantity, salePrice);
            return Json(new ApiResult(1));
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng không hợp lệ"));

            if (price < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng đã ngừng bán"));

            ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
            {
                ProductID = productID,
                Quantity = quantity,
                SalePrice = price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = string.IsNullOrWhiteSpace(product.Photo) ? "nophoto.png" : product.Photo
            });

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public IActionResult DeleteCartItem(int productId = 0)
        {
            var item = ShoppingCartService.GetCartItem(productId);
            return PartialView(item);
        }

        [HttpPost]
        public IActionResult DeleteCartItemConfirmed(int productId, string? confirm = null)
        {
            ShoppingCartService.RemoveCartItem(productId);
            return Json(new ApiResult(1));
        }

        [HttpGet]
        public IActionResult ClearCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return PartialView(cart);
        }

        [HttpPost]
        public IActionResult ClearCartConfirmed(string? confirm = null)
        {
            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartService.GetShoppingCart();

            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng trống, không thể lập đơn hàng"));

            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành giao hàng"));

            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            var order = new Order()
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province,
                DeliveryAddress = address
            };

            int orderID = await SalesDataService.AddOrderAsync(order);
            if (orderID <= 0)
                return Json(new ApiResult(0, "Không thể lưu đơn hàng vào cơ sở dữ liệu"));

            foreach (var item in cart)
            {
                bool ok = await SalesDataService.AddDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = item.ProductID,
                    Quantity = item.Quantity,
                    SalePrice = item.SalePrice
                });

                if (!ok)
                    return Json(new ApiResult(0, $"Không thể lưu chi tiết mặt hàng {item.ProductName}"));
            }

            ShoppingCartService.ClearCart();
            return Json(new ApiResult(1, "Lập đơn hàng thành công"));
        }

        [HttpGet]
        public async Task<IActionResult> Accept(int id)
        {
            ViewBag.Title = "Duyệt đơn hàng";
            var model = await SalesDataService.GetOrderAsync(id);

            if (model == null)
                return RedirectToAction("Index");

            if (model.Status != OrderStatusEnum.New)
                return RedirectToAction("Detail", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AcceptConfirmed(int id)
        {
            int employeeID = GetCurrentEmployeeId();
            if (employeeID == 0)
                return Json(new ApiResult(0, "Không xác định được nhân viên đang đăng nhập"));

            bool result = await SalesDataService.AcceptOrderAsync(id, employeeID);
            if (!result)
                return Json(new ApiResult(0, "Không thể duyệt đơn hàng"));

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> Shipping(int id)
        {
            ViewBag.Title = "Giao hàng";
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            if (model.Status != OrderStatusEnum.Accepted)
                return RedirectToAction("Detail", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ShippingConfirmed(int id, int shipperID = 0)
        {
            if (shipperID == 0)
                return Json(new ApiResult(0, "Vui lòng chọn người giao hàng"));

            bool result = await SalesDataService.ShipOrderAsync(id, shipperID);
            if (!result)
                return Json(new ApiResult(0, "Không thể chuyển giao hàng"));

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> Finish(int id)
        {
            ViewBag.Title = "Hoàn tất đơn hàng";
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            if (model.Status != OrderStatusEnum.Accepted)
                return RedirectToAction("Detail", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> FinishConfirmed(int id)
        {
            bool result = await SalesDataService.CompleteOrderAsync(id);
            if (!result)
                return Json(new ApiResult(0, "Không thể hoàn tất đơn hàng"));

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> Reject(int id)
        {
            ViewBag.Title = "Từ chối đơn hàng";
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            if (model.Status != OrderStatusEnum.New)
                return RedirectToAction("Detail", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> RejectConfirmed(int id, string description = "")
        {
            int employeeID = GetCurrentEmployeeId();
            if (employeeID == 0)
                return Json(new ApiResult(0, "Không xác định được nhân viên đang đăng nhập"));

            bool result = await SalesDataService.RejectOrderAsync(id, employeeID);
            if (!result)
                return Json(new ApiResult(0, "Không thể từ chối đơn hàng"));

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(int id)
        {
            ViewBag.Title = "Hủy đơn hàng";
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            if (model.Status != OrderStatusEnum.New && model.Status != OrderStatusEnum.Accepted)
                return RedirectToAction("Detail", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> CancelConfirmed(int id)
        {
            bool result = await SalesDataService.CancelOrderAsync(id);
            if (!result)
                return Json(new ApiResult(0, "Không thể hủy đơn hàng"));

            return Json(new ApiResult(1));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            ViewBag.Title = "Xóa đơn hàng";
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            if (model.Status != OrderStatusEnum.Cancelled && model.Status != OrderStatusEnum.Rejected)
                return RedirectToAction("Detail", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            bool result = await SalesDataService.DeleteOrderAsync(id);
            if (!result)
                return Json(new ApiResult(0, "Không thể xóa đơn hàng"));

            return Json(new ApiResult(1));
        }

        private int GetCurrentEmployeeId()
        {
            var userData = User.GetUserData();
            if (userData == null)
                return 0;

            if (string.IsNullOrWhiteSpace(userData.UserId))
                return 0;

            int employeeID;
            return int.TryParse(userData.UserId, out employeeID) ? employeeID : 0;
        }
    }
}