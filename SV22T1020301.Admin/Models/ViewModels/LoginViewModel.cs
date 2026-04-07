using System.ComponentModel.DataAnnotations;

namespace SV22T1020301.Admin.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Phải nhập tài khoản")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Phải nhập mật khẩu")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
    }
}
