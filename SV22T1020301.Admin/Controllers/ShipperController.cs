using SV22T1020301.Models.Common;
using SV22T1020301.Models.Partner;
using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;

namespace SV22T1020301.Admin.Controllers
{
    public class ShipperController : Controller
    {
        private const int PAGESIZE = 10;
        private const string SHIPPER_SEARCH = "ShipperSearchInput";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH);
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = PAGESIZE,
                    SearchValue = ""
                };

            return View(input);
        }
        /// <summary>
        /// Hiển thị danh sách người giao hàng
        /// </summary>
        /// <returns>View danh sách người giao hàng</returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListShippersAsync(input);
            ApplicationContext.SetSessionData(SHIPPER_SEARCH, input);
            return PartialView(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";

            var model = new Shipper()
            {
                ShipperID = 0
            };

            return View("Edit", model);
        }
        /// <summary>
        /// Hiển thị form tạo người giao hàng mới
        /// </summary>
        /// <returns>View tạo người giao hàng</returns>

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }
        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin người giao hàng
        /// </summary>
        /// <param name="id">Mã người giao hàng cần sửa</param>
        /// <returns>View chỉnh sửa người giao hàng</returns>

        [HttpPost]
        public async Task<IActionResult> SaveData(Shipper data)
        {
            try
            {
                ViewBag.Title = data.ShipperID == 0 ? "Bổ sung người giao hàng" : "Cập nhật thông tin người giao hàng";

                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Vui lòng nhập tên người giao hàng");

                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

                if (!ModelState.IsValid)
                    return View("Edit", data);
            }
            catch (Exception)
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau vài phút");
                return View("Edit", data);
            }

            if (data.ShipperID == 0)
                await PartnerDataService.AddShipperAsync(data);
            else
                await PartnerDataService.UpdateShipperAsync(data);

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            //POST: Thực hiện xóa dữ liệu
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteShipperAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa người giao hàng";
            ViewBag.CanDelete = !await PartnerDataService.IsUsedShipperAsync(id);
            return View(model);
        }
        /// <summary>
        /// Hiển thị xác nhận xóa người giao hàng
        /// </summary>
        /// <param name="id">Mã người giao hàng cần xóa</param>
        /// <returns>View xác nhận xóa</returns>
    }
}