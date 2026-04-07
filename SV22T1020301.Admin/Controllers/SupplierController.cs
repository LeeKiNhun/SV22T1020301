using SV22T1020301.Models.Common;
using SV22T1020301.Models.Partner;
using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;

namespace SV22T1020301.Admin.Controllers
{
    public class SupplierController : Controller
    {
        private const int PAGESIZE = 10;
        private const string SUPPLIER_SEARCH = "SupplierSearchInput";

        /// <summary>
        /// Nhập đầu vào tìm kiếm -> Hiển thị kết quả
        /// </summary>
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SUPPLIER_SEARCH);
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
        /// Hiển thị danh sách nhà cung cấp theo điều kiện tìm kiếm
        /// </summary>
        /// <param name="input">Thông tin tìm kiếm và phân trang</param>
        /// <returns>PartialView danh sách nhà cung cấp</returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListSuppliersAsync(input);
            ApplicationContext.SetSessionData(SUPPLIER_SEARCH, input);
            return PartialView(result);
        }

        /// <summary>
        /// Hiển thị form tạo nhà cung cấp mới
        /// </summary>
        /// <returns>View tạo nhà cung cấp</returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhà cung cấp";

            var model = new Supplier()
            {
                SupplierID = 0
            };

            return View("Edit", model);
        }

        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin nhà cung cấp
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần sửa</param>
        /// <returns>View chỉnh sửa nhà cung cấp</returns>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhà cung cấp";

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View("Edit", model);
        }

        /// <summary>
        /// Lưu dữ liệu nhà cung cấp (thêm mới hoặc cập nhật)
        /// </summary>
        /// <param name="data">Dữ liệu nhà cung cấp</param>
        /// <returns>Redirect về trang danh sách hoặc hiển thị lại form nếu lỗi</returns>
        [HttpPost]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            try
            {
                ViewBag.Title = data.SupplierID == 0 ? "Bổ sung nhà cung cấp" : "Cập nhật thông tin nhà cung cấp";

                if (string.IsNullOrWhiteSpace(data.SupplierName))
                    ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên nhà cung cấp");

                if (string.IsNullOrWhiteSpace(data.ContactName))
                    ModelState.AddModelError(nameof(data.ContactName), "Vui lòng nhập tên người liên hệ");

                if (string.IsNullOrWhiteSpace(data.Address))
                    ModelState.AddModelError(nameof(data.Address), "Vui lòng nhập địa chỉ");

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

            if (data.SupplierID == 0)
                await PartnerDataService.AddSupplierAsync(data);
            else
                await PartnerDataService.UpdateSupplierAsync(data);

            return RedirectToAction("Index");
        }

        /// <summary>
        /// Hiển thị xác nhận xóa nhà cung cấp và thực hiện xóa
        /// </summary>
        /// <param name="id">Mã nhà cung cấp cần xóa</param>
        /// <returns>View xác nhận hoặc Redirect về danh sách</returns>
        public async Task<IActionResult> Delete(int id)
        {
            // Nếu là POST thì thực hiện xóa
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteSupplierAsync(id);
                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa nhà cung cấp";
            ViewBag.CanDelete = !await PartnerDataService.IsUsedsupplierAsync(id);

            return View(model);
        }
    }
}