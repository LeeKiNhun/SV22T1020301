using SV22T1020301.Models.Common;
using SV22T1020301.Models.Partner;
using Microsoft.AspNetCore.Mvc;
using SV22T1020301.BusinessLayers;
using System.Threading.Tasks;

namespace SV22T1020301.Admin.Controllers
{
    public class CustomerController : Controller
    {
        private const int PAGESIZE = 10;
        /// <summary>
        /// Nhập đầu vào tìm kiếm -> Hiển thị kết quả
        /// </summary>
        /// <returns></returns>      
        private const string CUSTOMER_SEARCH = "CustomerSearchInput";
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CUSTOMER_SEARCH);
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
        /// Hiển thị danh sách khách hàng
        /// </summary>
        /// <returns>View danh sách khách hàng</returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);///Lưu điều kiện lại
            return PartialView(result);
        }
        /// <summary>
        /// Tìm kiếm và trả về kết quả
        /// </summary>
        /// <returns></returns>
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung khách hàng";

            var model = new Customer()
            {
                CustomerID = 0
            };

            return View("Edit", model);
        }
        /// <summary>
        /// Hiển thị form tạo khách hàng mới
        /// </summary>
        /// <returns>View tạo khách hàng</returns>


        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }
        /// <summary>
        /// Hiển thị form chỉnh sửa thông tin khách hàng
        /// </summary>
        /// <param name="id">Mã khách hàng cần sửa</param>
        /// <returns>View chỉnh sửa khách hàng</returns>

        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data) // binding du lieu 
        {
            try
            {
                ViewBag.Title = data.CustomerID == 0 ? "Bổ sung khách hàng" : "Cập nhật thông tin khách hàng";
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên khách hàng ");
                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Email không được để trống ");
                if (string.IsNullOrEmpty(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                // Nếu dữ liệu không hợp lệ thì trả lại (cho View) để nhập lại
                if (!ModelState.IsValid)
                    return View("Edit", data);
                //(TÙY CHỌN) hiệu chỉnh dữ liệu theo quy định của hệ thống 
                if (string.IsNullOrWhiteSpace(data.ContactName)) data.ContactName = data.CustomerName;
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";
            }
            catch (Exception ex)
            {
                // Ghi log lỗi với các thôgn tin nằm trong Exception 
                // ex.Message
                // ex.StackTrace
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau vài phút");
                return View("Edit", data);
            }

            //  Kiểm tra tính đúng của dữ liệu
            // Sử dụng ModelState để lưu thông tin lỗi và chuyển động báo lỗi ra View
            // Giả thiết : Yêu cầu phải nhập tên, email và tỉnh thành

            // Lưu dữ liệu vào CSDL
            if (data.CustomerID == 0)
                await PartnerDataService.AddCustomerAsync(data);
            else
                await PartnerDataService.UpdateCustomerAsync(data);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(int id)
        {
            //POST: Thực hiện xóa dữ liệu
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction("Index");
            }
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            ViewBag.Title = "Xóa khách hàng";
            ViewBag.CanDelete = !await PartnerDataService.IsUsedCustomerAsync(id);
            return View(model);
        }
        /// <summary>
        /// Hiển thị xác nhận xóa khách hàng
        /// </summary>
        /// <param name="id">Mã khách hàng cần xóa</param>
        /// <returns>View xác nhận xóa</returns>


        public IActionResult ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu";
            return View();
        }
        /// <summary>
        /// Hiển thị form thay đổi mật khẩu khách hàng
        /// </summary>
        /// <param name="id">Mã khách hàng cần đổi mật khẩu</param>
        /// <returns>View đổi mật khẩu</returns>

    }
}