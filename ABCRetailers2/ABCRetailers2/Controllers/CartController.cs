using Microsoft.AspNetCore.Mvc;
using ABCRetailers2.Services;
using ABCRetailers2.Models;

namespace ABCRetailers2.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IOrderBridgeService _orderBridgeService;

        public CartController(ICartService cartService, IOrderBridgeService orderBridgeService)
        {
            _cartService = cartService;
            _orderBridgeService = orderBridgeService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
                return RedirectToAction("Login", "Auth");

            var cartItems = await _cartService.GetCartAsync(userId);
            return View(cartItems);
        }

        [HttpPost]
        public async Task<JsonResult> AddToCart([FromBody] CartItemRequest request)
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
                return Json(new { success = false, message = "Please login first" });

            try
            {
                var cartItem = new CartItem
                {
                    ProductId = request.ProductId,
                    ProductName = request.ProductName,
                    UnitPrice = request.UnitPrice,
                    Quantity = request.Quantity
                };

                await _cartService.AddToCartAsync(userId, cartItem);
                return Json(new { success = true, message = "Product added to cart" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private Guid GetCurrentUserId()
        {
            var userIdStr = HttpContext.Session.GetString("UserId");
            return Guid.TryParse(userIdStr, out var userId) ? userId : Guid.Empty;
        }
        }
    }
