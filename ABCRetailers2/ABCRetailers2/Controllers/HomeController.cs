using System.Diagnostics;
using ABCRetailers2.Models;
using ABCRetailers2.Services;
using ABCRetailers2.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ABCRetailers2.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IAzureStorageService _storageService;

        public HomeController(ILogger<HomeController> logger, IAzureStorageService storageService)
        {
            _logger = logger;
            _storageService = storageService;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var viewModel = new HomeViewModel
                {
                    FeaturedProducts = (await _storageService.GetEntitiesAsync<Product>("Products"))
                                        .Take(5).ToList(),
                    CustomerCount = (await _storageService.GetEntitiesAsync<Customer>("Customers")).Count,
                    ProductCount = (await _storageService.GetEntitiesAsync<Product>("Products")).Count,
                    OrderCount = (await _storageService.GetEntitiesAsync<Order>("Orders")).Count
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading home page data");
                return View(new HomeViewModel());
            }
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
