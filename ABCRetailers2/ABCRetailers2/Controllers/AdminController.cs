using Microsoft.AspNetCore.Mvc;
using ABCRetailers2.Services;
using ABCRetailers2.Models;

namespace ABCRetailers2.Controllers
{
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        public async Task<IActionResult> Index()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Auth");

            var dashboard = new AdminDashboard
            {
                TotalUsers = await _adminService.GetTotalUsersCountAsync(),
                TotalOrders = await _adminService.GetTotalOrdersCountAsync(),
                PendingOrders = await _adminService.GetPendingOrdersCountAsync(),
                TotalRevenue = await _adminService.GetTotalRevenueAsync(),
                RecentOrders = await _adminService.GetRecentOrdersAsync(5)
            };

            return View(dashboard);
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }
    }
}
