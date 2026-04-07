using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SV22T1020301.Admin.Models;

namespace SV22T1020301.Admin.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public IActionResult Index()
        {
            ViewBag.Title = "Trang chủ";
            return View();
        }
        /// <summary>
        /// Hiển thị trang chủ của hệ thống quản trị
        /// </summary>
        /// <returns>View trang chủ</returns>
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
