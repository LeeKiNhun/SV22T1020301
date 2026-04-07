using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SV22T1020301.Shop.Models.ViewModels
{
    public class EditProfileViewModel
    {
        public int CustomerID { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên khách hàng")]
        [Display(Name = "Tên khách hàng")]
        public string CustomerName { get; set; } = "";

        [Display(Name = "Tên liên hệ")]
        public string ContactName { get; set; } = "";

        [Display(Name = "Tỉnh/Thành")]
        public string? Province { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        [Display(Name = "Địa chỉ")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Display(Name = "Điện thoại")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; } = "";

        public string Photo { get; set; } = "";

        [Display(Name = "Ảnh đại diện")]
        public IFormFile? PhotoFile { get; set; }
    }
}