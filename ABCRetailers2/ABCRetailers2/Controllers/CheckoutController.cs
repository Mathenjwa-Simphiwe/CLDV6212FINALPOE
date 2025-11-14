using Microsoft.AspNetCore.Mvc;

namespace ABCRetailers2.Controllers
{
    public class CheckoutController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
