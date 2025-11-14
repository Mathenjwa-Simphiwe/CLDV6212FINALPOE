using ABCRetailers2.Models;
using ABCRetailers2.Services;
using Microsoft.AspNetCore.Mvc;



namespace ABCRetailers2.Controllers
{
    public class ProductController : Controller
    {
        private readonly IAzureStorageService _storageService;

        public ProductController(IAzureStorageService storageService)
        {
            _storageService = storageService;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _storageService.GetEntitiesAsync<Product>("Products");
            return View(products);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Product product, IFormFile imageFile)
        {
            if (ModelState.IsValid)
            {
                product.ProductId = Guid.NewGuid().ToString();
                await _storageService.UpsertEntityAsync("Products", product);
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }
    }
}
