using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public interface ICartService
    {
        /// <summary>
        /// Gets all cart items for a specific user
        /// </summary>
        Task<List<CartItem>> GetCartAsync(Guid userId);

        /// <summary>
        /// Gets a specific cart item by its ID
        /// </summary>
        Task<CartItem> GetCartItemAsync(Guid cartId);

        /// <summary>
        /// Adds an item to the user's cart or updates quantity if item already exists
        /// </summary>
        Task AddToCartAsync(Guid userId, CartItem item);

        /// <summary>
        /// Removes an item from the cart
        /// </summary>
        Task RemoveFromCartAsync(Guid cartId);

        /// <summary>
        /// Updates the quantity of a cart item
        /// </summary>
        Task UpdateCartQuantityAsync(Guid cartId, int quantity);

        /// <summary>
        /// Clears all items from the user's cart
        /// </summary>
        Task ClearCartAsync(Guid userId);

        /// <summary>
        /// Gets the total number of items in the user's cart
        /// </summary>
        Task<int> GetCartItemCountAsync(Guid userId);

        /// <summary>
        /// Calculates the total price of all items in the user's cart
        /// </summary>
        Task<decimal> GetCartTotalAsync(Guid userId);

        /// <summary>
        /// Checks if a product already exists in the user's cart
        /// </summary>
        Task<bool> ProductExistsInCartAsync(Guid userId, string productId);

        /// <summary>
        /// Merges temporary cart items with user's cart after login
        /// </summary>
        Task MergeCartAsync(Guid userId, List<CartItem> temporaryCartItems);

        /// <summary>
        /// Gets cart summary (item count and total price)
        /// </summary>
        Task<CartSummary> GetCartSummaryAsync(Guid userId);
    }

    /// <summary>
    /// Represents a cart summary with item count and total price
    /// </summary>
    public class CartSummary
    {
        public int ItemCount { get; set; }
        public decimal TotalPrice { get; set; }
        public List<CartItem> Items { get; set; } = new List<CartItem>();
    }
}
