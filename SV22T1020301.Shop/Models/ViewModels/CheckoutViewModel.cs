using System.ComponentModel.DataAnnotations;
using SV22T1020301.Models.Cart;

namespace SV22T1020301.Shop.Models.ViewModels
{
    public class CheckoutViewModel
    {
        [Display(Name = "Tên người nhận")]
        [Required(ErrorMessage = "Vui lòng nhập tên người nhận")]
        public string CustomerName { get; set; } = "";

        [Display(Name = "Người liên hệ")]
        public string ContactName { get; set; } = "";

        [Display(Name = "Email")]
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Display(Name = "Số điện thoại")]
        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        public string Phone { get; set; } = "";

        [Display(Name = "Tỉnh/Thành")]
        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành")]
        public string Province { get; set; } = "";

        [Display(Name = "Địa chỉ giao hàng")]
        [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng")]
        public string Address { get; set; } = "";

        public List<CartItem> Items { get; set; } = new();

        public int TotalQuantity => Items.Sum(x => x.Quantity);

        public decimal TotalAmount => Items.Sum(x => x.TotalPrice);
    }
}